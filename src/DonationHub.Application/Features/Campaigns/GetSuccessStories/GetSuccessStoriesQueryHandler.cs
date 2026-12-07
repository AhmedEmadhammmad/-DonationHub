using DonationHub.Application.Common;
using DonationHub.Application.Common.Caching;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Application.Features.Campaigns.GetSuccessStories;

/// <summary>
/// Handles retrieving paginated, filtered, and sorted completed campaigns with language-aware caching (CMP-04, CMP-08, CMP-09).
/// </summary>
public sealed class GetSuccessStoriesQueryHandler(
    IAppDbContext context,
    ICacheService? cacheService = null) : IRequestHandler<GetSuccessStoriesQuery, Result<PagedList<CampaignPublicDto>>>
{
    public async Task<Result<PagedList<CampaignPublicDto>>> Handle(GetSuccessStoriesQuery request, CancellationToken cancellationToken)
    {
        var isArabic = ContentLanguage.IsArabic(request.AcceptLanguage);
        var (page, pageSize) = PaginationDefaults.Normalize(request.Page, request.PageSize);

        string? cacheKey = null;
        if (cacheService is not null)
        {
            var version = await CacheKeys.GetCampaignsListVersionAsync(cacheService, cancellationToken);
            cacheKey = CacheKeys.SuccessStoriesList(
                version, isArabic, page, pageSize,
                request.CategoryId, request.Search, request.SortBy, request.SortDirection);

            var cached = await cacheService.GetAsync<PagedList<CampaignPublicDto>>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                return Result.Success(cached);
            }
        }

        var query = context.Campaigns
            .AsNoTracking()
            .Where(c => c.Status == CampaignStatus.Completed)
            .ApplyCampaignFilters(request.CategoryId, request.Search, isArabic)
            .ApplyCampaignSorting(request.SortBy, request.SortDirection, defaultSortBy: "updatedat", defaultDescending: true)
            .Select(c => new CampaignPublicDto
            {
                Id = c.Id,
                Title = isArabic ? c.TitleAr : c.TitleEn,
                Description = isArabic ? c.DescriptionAr : c.DescriptionEn,
                GoalAmount = c.GoalAmount,
                RaisedAmount = c.RaisedAmount,
                ProgressPercent = 100m,
                DaysLeft = 0,
                EndDate = c.EndDate,
                CategoryId = c.CategoryId,
                Status = c.Status.ToString()
            });

        var paged = await PagedList<CampaignPublicDto>.CreateAsync(
            query,
            page,
            pageSize,
            cancellationToken);

        if (cacheService is not null && cacheKey is not null)
        {
            await cacheService.SetAsync(cacheKey, paged, cancellationToken: cancellationToken);
        }

        return Result.Success(paged);
    }
}
