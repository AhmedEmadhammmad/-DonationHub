using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Enums;
using MediatR;

namespace DonationHub.Application.Features.Donations.GetCampaignDonations;

/// <summary>
/// Retrieves paginated donations for a specific campaign under resource-based ownership authorization (DON-08, CMP-07, CMP-08).
/// </summary>
public sealed record GetCampaignDonationsQuery(
    Guid CampaignId,
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize,
    DonationStatus? Status = null) : IRequest<Result<PagedList<DonationDto>>>;
