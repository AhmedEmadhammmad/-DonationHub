using DonationHub.Application.Common;
using DonationHub.Application.Common.Caching;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Domain.Common;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Application.Features.Campaigns.GetActiveCampaigns;

/// <summary>
/// Handles retrieving paginated, filtered, and sorted public campaigns with language-aware list caching (CMP-04, CMP-08, CMP-09, CMP-11).
/// </summary>
public sealed class GetActiveCampaignsQueryHandler(
    IAppDbContext context,
    TimeProvider timeProvider,
    ICacheService? cacheService = null) : IRequestHandler<GetActiveCampaignsQuery, Result<PagedList<CampaignPublicDto>>>
{
    public async Task<Result<PagedList<CampaignPublicDto>>> Handle(GetActiveCampaignsQuery request, CancellationToken cancellationToken)
    {
        var isArabic = ContentLanguage.IsArabic(request.AcceptLanguage);
        var (page, pageSize) = PaginationDefaults.Normalize(request.Page, request.PageSize);

        string? cacheKey = null;
        if (cacheService is not null)
        {
            var version = await CacheKeys.GetCampaignsListVersionAsync(cacheService, cancellationToken);
            cacheKey = CacheKeys.CampaignsList(
                version, isArabic, page, pageSize,
                request.CategoryId, request.Status, request.Search, request.SortBy, request.SortDirection);

            var cached = await cacheService.GetAsync<PagedList<CampaignPublicDto>>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                return Result.Success(cached);
            }
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var baseQuery = context.Campaigns.AsNoTracking();

        baseQuery = request.Status.HasValue
            ? baseQuery.Where(c => c.Status == request.Status.Value)
            : baseQuery.Where(c => c.Status == CampaignStatus.Active && c.EndDate > nowUtc);

        var pagedTyped = await PagedList<CampaignPublicProjection>.CreateAsync(
            baseQuery
                .ApplyCampaignFilters(request.CategoryId, request.Search, isArabic)
                .ApplyCampaignSorting(request.SortBy, request.SortDirection, defaultSortBy: "enddate", defaultDescending: false)
                .Select(c => new CampaignPublicProjection(
                    c.Id,
                    isArabic ? c.TitleAr : c.TitleEn,
                    isArabic ? c.DescriptionAr : c.DescriptionEn,
                    c.GoalAmount,
                    c.RaisedAmount,
                    c.EndDate,
                    c.CategoryId,
                    c.Status.ToString())),
            page,
            pageSize,
            cancellationToken);

        var items = pagedTyped.Items.Select(c => new CampaignPublicDto
        {
            Id = c.Id,
            Title = c.Title,
            Description = c.Description,
            GoalAmount = c.GoalAmount,
            RaisedAmount = c.RaisedAmount,
            ProgressPercent = CampaignCalculations.ProgressPercent(c.RaisedAmount, c.GoalAmount),
            DaysLeft = CampaignCalculations.DaysLeft(c.EndDate, nowUtc),
            EndDate = c.EndDate,
            CategoryId = c.CategoryId,
            Status = c.Status
        }).ToList();

        var response = new PagedList<CampaignPublicDto>(items, pagedTyped.Page, pagedTyped.PageSize, pagedTyped.TotalCount);

        if (cacheService is not null && cacheKey is not null)
        {
            await cacheService.SetAsync(cacheKey, response, cancellationToken: cancellationToken);
        }

        return Result.Success(response);
    }

    private sealed record CampaignPublicProjection(
        Guid Id,
        string Title,
        string Description,
        decimal GoalAmount,
        decimal RaisedAmount,
        DateTime EndDate,
        Guid CategoryId,
        string Status);
}
