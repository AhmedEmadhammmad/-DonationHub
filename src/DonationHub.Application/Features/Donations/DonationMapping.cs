using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Entities;

namespace DonationHub.Application.Features.Donations;

internal static class DonationMapping
{
    public static DonationDto ToDto(this Donation donation, string? campaignTitle = null) => new()
    {
        Id = donation.Id,
        CampaignId = donation.CampaignId,
        CampaignTitle = campaignTitle,
        DonorUserId = donation.DonorUserId,
        Amount = donation.Amount,
        Status = donation.Status.ToString(),
        CreatedAt = donation.CreatedAt,
        CompletedAt = donation.CompletedAt,
        ReceiptNumber = donation.ReceiptNumber,
        FailureReason = donation.FailureReason
    };
}
