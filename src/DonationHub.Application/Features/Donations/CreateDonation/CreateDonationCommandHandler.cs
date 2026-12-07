using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace DonationHub.Application.Features.Donations.CreateDonation;

/// <summary>
/// Validates donation bounds and campaign state, then persists a new Pending donation (DON-01, DON-02).
/// </summary>
public sealed class CreateDonationCommandHandler(
    IGenericRepository<Campaign> campaignRepository,
    IGenericRepository<Donation> donationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IOptions<DonationOptions> donationOptions) : IRequestHandler<CreateDonationCommand, Result<DonationDto>>
{
    public async Task<Result<DonationDto>> Handle(
        CreateDonationCommand request,
        CancellationToken cancellationToken)
    {
        var options = donationOptions.Value;
        var normalizedAmount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero);

        if (normalizedAmount < options.MinAmount || normalizedAmount > options.MaxAmount)
        {
            return Result.Failure<DonationDto>(DonationErrors.AmountOutOfRange);
        }

        var campaign = await campaignRepository.GetByIdAsync(request.CampaignId, cancellationToken);
        if (campaign is null)
        {
            return Result.Failure<DonationDto>(CampaignErrors.NotFound);
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        if (campaign.Status != CampaignStatus.Active || campaign.EndDate <= nowUtc)
        {
            return Result.Failure<DonationDto>(CampaignErrors.NotActive);
        }

        var donation = Donation.Create(
            Guid.NewGuid(),
            campaign.Id,
            request.DonorUserId,
            normalizedAmount,
            nowUtc,
            options.MinAmount,
            options.MaxAmount);

        await donationRepository.AddAsync(donation, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(donation.ToDto());
    }
}
