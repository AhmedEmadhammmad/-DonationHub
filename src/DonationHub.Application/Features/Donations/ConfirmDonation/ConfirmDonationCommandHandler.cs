using System.Security.Cryptography;
using DonationHub.Application.Common.Caching;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DonationHub.Application.Features.Donations.ConfirmDonation;

/// <summary>
/// Executes atomic confirmation of a pending donation with unique-index-backed receipt generation,
/// concurrency-safe campaign RaisedAmount updates, auto-completion, and late-payment warning logging (DON-06..DON-08).
/// </summary>
public sealed class ConfirmDonationCommandHandler(
    IGenericRepository<Donation> donationRepository,
    IGenericRepository<Campaign> campaignRepository,
    IAppDbContext context,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IOptions<DonationOptions> donationOptions,
    ILogger<ConfirmDonationCommandHandler> logger,
    ICacheService? cacheService = null) : IRequestHandler<ConfirmDonationCommand, Result<DonationDto>>
{
    private const int MaxRetries = 3;

    public async Task<Result<DonationDto>> Handle(
        ConfirmDonationCommand request,
        CancellationToken cancellationToken)
    {
        var options = donationOptions.Value;

        for (var attempt = 1; attempt <= MaxRetries; attempt++)
        {
            await unitOfWork.BeginTransactionAsync(cancellationToken);

            try
            {
                var donation = await donationRepository.GetByIdAsync(request.DonationId, cancellationToken);
                if (donation is null)
                {
                    await unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return Result.Failure<DonationDto>(DonationErrors.NotFound);
                }

                if (donation.Status != DonationStatus.Pending)
                {
                    await unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return Result.Failure<DonationDto>(DonationErrors.InvalidState);
                }

                var campaign = await campaignRepository.GetByIdAsync(donation.CampaignId, cancellationToken);
                if (campaign is null)
                {
                    await unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return Result.Failure<DonationDto>(CampaignErrors.NotFound);
                }

                var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
                var receiptNumber = await GenerateReceiptNumberCandidateAsync(nowUtc.Year, attempt, cancellationToken);

                var isTimedOut = nowUtc > donation.CreatedAt.AddMinutes(options.PendingTimeoutMinutes);
                var isCampaignClosedOrExpired = campaign.Status != CampaignStatus.Active || campaign.EndDate <= nowUtc;

                if (isTimedOut || isCampaignClosedOrExpired)
                {
                    logger.LogWarning(
                        "Late payment confirmed for Donation {DonationId} on Campaign {CampaignId} (CampaignStatus={CampaignStatus}, TimedOut={TimedOut}).",
                        donation.Id,
                        campaign.Id,
                        campaign.Status,
                        isTimedOut);

                    campaign.RegisterLateDonation(donation.Amount, nowUtc);
                }
                else
                {
                    campaign.RegisterSuccessfulDonation(donation.Amount, nowUtc);
                }

                donation.MarkAsSucceeded(receiptNumber, nowUtc);

                donationRepository.Update(donation);
                campaignRepository.Update(campaign);

                await unitOfWork.CommitTransactionAsync(cancellationToken);
                await CacheKeys.InvalidateCampaignAsync(cacheService, campaign.Id, cancellationToken);

                return Result.Success(donation.ToDto(campaign.TitleEn));
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxRetries)
            {
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
                logger.LogWarning(
                    "Concurrency conflict while confirming Donation {DonationId} (Attempt {Attempt}/{MaxRetries}). Retrying.",
                    request.DonationId,
                    attempt,
                    MaxRetries);
            }
            catch (DbUpdateConcurrencyException)
            {
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result.Failure<DonationDto>(CampaignErrors.ConcurrencyConflict);
            }
            catch (DbUpdateException) when (attempt < MaxRetries)
            {
                // Unique Index collision on ReceiptNumber under concurrent commits -> rollback and retry with a fresh candidate (SRS §9.4)
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
                logger.LogWarning(
                    "Unique constraint conflict (ReceiptNumber) while confirming Donation {DonationId} (Attempt {Attempt}/{MaxRetries}). Retrying.",
                    request.DonationId,
                    attempt,
                    MaxRetries);
            }
            catch
            {
                await unitOfWork.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        return Result.Failure<DonationDto>(CampaignErrors.ConcurrencyConflict);
    }

    private async Task<string> GenerateReceiptNumberCandidateAsync(int year, int attempt, CancellationToken cancellationToken)
    {
        var prefix = $"DN-{year}-";
        var baseCount = await context.Donations
            .AsNoTracking()
            .CountAsync(d => d.ReceiptNumber != null && d.ReceiptNumber.StartsWith(prefix), cancellationToken);

        // On retry after a concurrent unique-index collision, add a cryptographic offset to avoid repeated collisions.
        var offset = attempt == 1 ? 1 : RandomNumberGenerator.GetInt32(2, 100);
        var sequence = baseCount + offset;

        var candidate = $"{prefix}{sequence:D6}";
        while (await context.Donations.AsNoTracking().AnyAsync(d => d.ReceiptNumber == candidate, cancellationToken))
        {
            sequence++;
            candidate = $"{prefix}{sequence:D6}";
        }

        return candidate;
    }
}
