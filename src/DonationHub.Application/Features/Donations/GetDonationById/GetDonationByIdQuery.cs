using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;

namespace DonationHub.Application.Features.Donations.GetDonationById;

/// <summary>
/// Retrieves a single donation by ID for the owning donor or an Administrator, returning 404 otherwise (DON-04).
/// </summary>
public sealed record GetDonationByIdQuery(
    Guid DonationId,
    Guid RequestingUserId,
    bool IsAdmin,
    string? AcceptLanguage = null) : IRequest<Result<DonationDto>>;
