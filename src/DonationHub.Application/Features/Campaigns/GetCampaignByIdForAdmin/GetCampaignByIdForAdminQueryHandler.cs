using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Application.Features.Campaigns.GetCampaignByIdForAdmin;

/// <summary>
/// Handles retrieving full bilingual campaign details including RowVersion for administrative updates (CMP-02, CMP-10).
/// </summary>
public sealed class GetCampaignByIdForAdminQueryHandler(
    IAppDbContext context,
    ICampaignAuthorizationService campaignAuthorizationService) : IRequestHandler<GetCampaignByIdForAdminQuery, Result<CampaignAdminDto>>
{
    public async Task<Result<CampaignAdminDto>> Handle(
        GetCampaignByIdForAdminQuery request,
        CancellationToken cancellationToken)
    {
        var campaign = await context.Campaigns
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (campaign is null || !await campaignAuthorizationService.CanManageCampaignAsync(campaign, cancellationToken))
        {
            return Result.Failure<CampaignAdminDto>(CampaignErrors.NotFound);
        }

        return Result.Success(new CampaignAdminDto
        {
            Id = campaign.Id,
            TitleAr = campaign.TitleAr,
            TitleEn = campaign.TitleEn,
            DescriptionAr = campaign.DescriptionAr,
            DescriptionEn = campaign.DescriptionEn,
            GoalAmount = campaign.GoalAmount,
            RaisedAmount = campaign.RaisedAmount,
            EndDate = campaign.EndDate,
            CategoryId = campaign.CategoryId,
            Status = campaign.Status.ToString(),
            RowVersion = Convert.ToBase64String(campaign.RowVersion),
            CreatedAt = campaign.CreatedAt,
            UpdatedAt = campaign.UpdatedAt
        });
    }
}
