using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Categories.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;

namespace DonationHub.Application.Features.Categories.GetCategories;

/// <summary>
/// Query retrieving paginated, filtered, and sorted categories localized for public listing (CAT-03, CMP-08, CMP-11).
/// </summary>
public sealed record GetCategoriesQuery(
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize,
    string? Search = null,
    string? SortDirection = null) : IRequest<Result<PagedList<CategoryPublicDto>>>;
