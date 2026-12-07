using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;

namespace DonationHub.Application.Features.Donations.ConfirmDonation;

/// <summary>
/// Atomically confirms a pending donation, generates a unique receipt number, and increments campaign RaisedAmount (DON-03, DON-04, DON-05).
/// </summary>
public sealed record ConfirmDonationCommand(Guid DonationId) : IRequest<Result<DonationDto>>;
