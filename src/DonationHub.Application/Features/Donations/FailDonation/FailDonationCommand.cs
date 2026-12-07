using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;

namespace DonationHub.Application.Features.Donations.FailDonation;

/// <summary>
/// Marks a pending donation as Failed with an explicit failure reason (DON-06).
/// </summary>
public sealed record FailDonationCommand(Guid DonationId, string Reason) : IRequest<Result<DonationDto>>;
