using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;

namespace DonationHub.Application.Features.Campaigns.GetSuccessStories;

/// <summary>
/// Query retrieving a paginated, filtered, and sorted list of completed campaigns (CMP-04, CMP-08, CMP-11).
/// </summary>
public sealed record GetSuccessStoriesQuery(
    string? AcceptLanguage = null,
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize,
    Guid? CategoryId = null,
    string? Search = null,
    string? SortBy = null,
    string? SortDirection = null) : IRequest<Result<PagedList<CampaignPublicDto>>>;
