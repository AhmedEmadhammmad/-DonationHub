using DonationHub.Application.Common;
using DonationHub.Application.Common.Caching;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using DonationHub.Application.Features.Categories.Dtos;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DonationHub.Application.Features.Categories.GetCategoryById;

/// <summary>
/// Handles single category retrieval using direct AsNoTracking and culture-aware projection (CAT-03, CMP-11).
/// </summary>
public sealed class GetCategoryByIdQueryHandler(
    IAppDbContext context,
    ICacheService? cacheService = null,
    IOptions<CachingOptions>? cachingOptions = null)
    : IRequestHandler<GetCategoryByIdQuery, Result<CategoryPublicDto>>
{
    public async Task<Result<CategoryPublicDto>> Handle(GetCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var isArabic = ContentLanguage.IsCurrentCultureArabic();
        var cacheKey = CacheKeys.CategoryById(request.Id, isArabic);

        if (cacheService is not null)
        {
            var cached = await cacheService.GetAsync<CategoryPublicDto>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                return Result.Success(cached);
            }
        }

        var category = await context.Categories
            .AsNoTracking()
            .Where(c => c.Id == request.Id)
            .Select(c => new CategoryPublicDto
            {
                Id = c.Id,
                Name = isArabic ? c.NameAr : c.NameEn,
                Description = isArabic ? c.DescriptionAr : c.DescriptionEn
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (category is null)
        {
            return Result.Failure<CategoryPublicDto>(CategoryErrors.NotFound);
        }

        if (cacheService is not null)
        {
            var opts = cachingOptions?.Value;
            var absolute = opts is not null ? TimeSpan.FromMinutes(opts.CategoryExpirationMinutes) : (TimeSpan?)null;
            var sliding = opts is not null ? TimeSpan.FromMinutes(opts.SlidingExpirationMinutes) : (TimeSpan?)null;
            await cacheService.SetAsync(cacheKey, category, absolute, sliding, cancellationToken);
        }

        return Result.Success(category);
    }
}
