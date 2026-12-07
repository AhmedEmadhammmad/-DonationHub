using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using MediatR;

namespace DonationHub.Application.Features.Donations.FailDonation;

/// <summary>
/// Transitions a pending donation to the immutable Failed terminal state (DON-06).
/// </summary>
public sealed class FailDonationCommandHandler(
    IGenericRepository<Donation> donationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<FailDonationCommand, Result<DonationDto>>
{
    public async Task<Result<DonationDto>> Handle(
        FailDonationCommand request,
        CancellationToken cancellationToken)
    {
        var donation = await donationRepository.GetByIdAsync(request.DonationId, cancellationToken);
        if (donation is null)
        {
            return Result.Failure<DonationDto>(DonationErrors.NotFound);
        }

        if (donation.Status != DonationStatus.Pending)
        {
            return Result.Failure<DonationDto>(DonationErrors.InvalidState);
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        donation.MarkAsFailed(request.Reason, nowUtc);

        donationRepository.Update(donation);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(donation.ToDto());
    }
}
