using DonationHub.Application.Common;
using DonationHub.Application.Common.Caching;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Categories.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DonationHub.Application.Features.Categories.GetCategories;

/// <summary>
/// Handles paginated category retrieval using AsNoTracking, culture localization, and cache-aside caching (CAT-03, CMP-08, CMP-09, CMP-11).
/// </summary>
public sealed class GetCategoriesQueryHandler(
    IAppDbContext context,
    ICacheService? cacheService = null,
    IOptions<CachingOptions>? cachingOptions = null)
    : IRequestHandler<GetCategoriesQuery, Result<PagedList<CategoryPublicDto>>>
{
    public async Task<Result<PagedList<CategoryPublicDto>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
    {
        var isArabic = ContentLanguage.IsCurrentCultureArabic();
        var (page, pageSize) = PaginationDefaults.Normalize(request.Page, request.PageSize);

        string? cacheKey = null;
        if (cacheService is not null)
        {
            var version = await CacheKeys.GetCategoriesListVersionAsync(cacheService, cancellationToken);
            cacheKey = CacheKeys.CategoriesList(version, isArabic, page, pageSize, request.Search, request.SortDirection);

            var cached = await cacheService.GetAsync<PagedList<CategoryPublicDto>>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                return Result.Success(cached);
            }
        }

        var query = context.Categories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            query = isArabic
                ? query.Where(c => c.NameAr.ToLower().Contains(term))
                : query.Where(c => c.NameEn.ToLower().Contains(term));
        }

        var isDescending = string.Equals(request.SortDirection?.Trim(), "desc", StringComparison.OrdinalIgnoreCase);
        query = (isArabic, isDescending) switch
        {
            (true, true) => query.OrderByDescending(c => c.NameAr).ThenBy(c => c.Id),
            (true, false) => query.OrderBy(c => c.NameAr).ThenBy(c => c.Id),
            (false, true) => query.OrderByDescending(c => c.NameEn).ThenBy(c => c.Id),
            (false, false) => query.OrderBy(c => c.NameEn).ThenBy(c => c.Id)
        };

        var projected = query.Select(c => new CategoryPublicDto
        {
            Id = c.Id,
            Name = isArabic ? c.NameAr : c.NameEn,
            Description = isArabic ? c.DescriptionAr : c.DescriptionEn
        });

        var paged = await PagedList<CategoryPublicDto>.CreateAsync(
            projected,
            page,
            pageSize,
            cancellationToken);

        if (cacheService is not null && cacheKey is not null)
        {
            var opts = cachingOptions?.Value;
            var absolute = opts is not null ? TimeSpan.FromMinutes(opts.CategoryExpirationMinutes) : (TimeSpan?)null;
            var sliding = opts is not null ? TimeSpan.FromMinutes(opts.SlidingExpirationMinutes) : (TimeSpan?)null;
            await cacheService.SetAsync(cacheKey, paged, absolute, sliding, cancellationToken);
        }

        return Result.Success(paged);
    }
}
