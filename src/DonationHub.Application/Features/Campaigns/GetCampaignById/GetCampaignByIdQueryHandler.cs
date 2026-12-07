using DonationHub.Application.Common;
using DonationHub.Application.Common.Caching;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Domain.Common;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Application.Features.Campaigns.GetCampaignById;

/// <summary>
/// Handles retrieving individual campaign with localized fields and computed metrics (CMP-05, CMP-11).
/// </summary>
public sealed class GetCampaignByIdQueryHandler(
    IAppDbContext context,
    TimeProvider timeProvider,
    ICacheService? cacheService = null) : IRequestHandler<GetCampaignByIdQuery, Result<CampaignPublicDto>>
{
    public async Task<Result<CampaignPublicDto>> Handle(GetCampaignByIdQuery request, CancellationToken cancellationToken)
    {
        var isArabic = ContentLanguage.IsArabic(request.AcceptLanguage);
        var cacheKey = CacheKeys.CampaignById(request.Id, isArabic);

        if (cacheService is not null)
        {
            var cached = await cacheService.GetAsync<CampaignPublicDto>(cacheKey, cancellationToken);
            if (cached is not null)
            {
                return Result.Success(cached);
            }
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        var campaign = await context.Campaigns
            .AsNoTracking()
            .Where(c => c.Id == request.Id)
            .Select(c => new
            {
                c.Id,
                Title = isArabic ? c.TitleAr : c.TitleEn,
                Description = isArabic ? c.DescriptionAr : c.DescriptionEn,
                c.GoalAmount,
                c.RaisedAmount,
                c.EndDate,
                c.CategoryId,
                Status = c.Status.ToString()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (campaign is null)
        {
            return Result.Failure<CampaignPublicDto>(CampaignErrors.NotFound);
        }

        var dto = new CampaignPublicDto
        {
            Id = campaign.Id,
            Title = campaign.Title,
            Description = campaign.Description,
            GoalAmount = campaign.GoalAmount,
            RaisedAmount = campaign.RaisedAmount,
            ProgressPercent = CampaignCalculations.ProgressPercent(campaign.RaisedAmount, campaign.GoalAmount),
            DaysLeft = CampaignCalculations.DaysLeft(campaign.EndDate, nowUtc),
            EndDate = campaign.EndDate,
            CategoryId = campaign.CategoryId,
            Status = campaign.Status
        };

        if (cacheService is not null)
        {
            await cacheService.SetAsync(cacheKey, dto, cancellationToken: cancellationToken);
        }

        return Result.Success(dto);
    }
}
