using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Enums;
using MediatR;

namespace DonationHub.Application.Features.Campaigns.GetMyCampaigns;

/// <summary>
/// Query to retrieve paginated campaigns created by the current authenticated manager/admin across all statuses (CMP-07, CMP-08).
/// </summary>
public sealed record GetMyCampaignsQuery(
    Guid UserId,
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize,
    CampaignStatus? Status = null,
    Guid? CategoryId = null,
    string? Search = null,
    string? SortBy = null,
    string? SortDirection = null) : IRequest<Result<PagedList<CampaignAdminDto>>>;
