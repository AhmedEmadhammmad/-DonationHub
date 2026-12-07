using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;

namespace DonationHub.Application.Features.Donations.CreateDonation;

/// <summary>
/// Command to initiate a pending donation against an active campaign (DON-01, DON-02).
/// </summary>
public sealed record CreateDonationCommand(
    Guid CampaignId,
    Guid DonorUserId,
    decimal Amount) : IRequest<Result<DonationDto>>;
