using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Enums;
using MediatR;

namespace DonationHub.Application.Features.Campaigns.GetActiveCampaigns;

/// <summary>
/// Query retrieving a paginated, filtered, and sorted list of public campaigns localized per Accept-Language (CMP-04, CMP-08, CMP-09, CMP-11).
/// </summary>
public sealed record GetActiveCampaignsQuery(
    string? AcceptLanguage = null,
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize,
    Guid? CategoryId = null,
    CampaignStatus? Status = null,
    string? Search = null,
    string? SortBy = null,
    string? SortDirection = null) : IRequest<Result<PagedList<CampaignPublicDto>>>;
