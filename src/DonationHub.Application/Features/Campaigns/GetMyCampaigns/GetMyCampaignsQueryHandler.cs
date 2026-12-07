using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Application.Features.Campaigns.GetMyCampaigns;

/// <summary>
/// Returns paginated campaigns owned by the requesting user in both Arabic and English across all statuses (CMP-07, CMP-08).
/// </summary>
public sealed class GetMyCampaignsQueryHandler(
    IAppDbContext context) : IRequestHandler<GetMyCampaignsQuery, Result<PagedList<CampaignAdminDto>>>
{
    public async Task<Result<PagedList<CampaignAdminDto>>> Handle(
        GetMyCampaignsQuery request,
        CancellationToken cancellationToken)
    {
        var query = context.Campaigns
            .AsNoTracking()
            .Where(c => c.CreatedByUserId == request.UserId);

        if (request.Status.HasValue)
        {
            query = query.Where(c => c.Status == request.Status.Value);
        }

        query = query
            .ApplyCampaignFilters(request.CategoryId, request.Search)
            .ApplyCampaignSorting(request.SortBy, request.SortDirection, defaultSortBy: "createdat", defaultDescending: true);

        var paged = await PagedList<Domain.Entities.Campaign>.CreateAsync(
            query,
            request.Page,
            request.PageSize,
            cancellationToken);

        var dtos = paged.Items.Select(c => new CampaignAdminDto
        {
            Id = c.Id,
            TitleAr = c.TitleAr,
            TitleEn = c.TitleEn,
            DescriptionAr = c.DescriptionAr,
            DescriptionEn = c.DescriptionEn,
            GoalAmount = c.GoalAmount,
            RaisedAmount = c.RaisedAmount,
            EndDate = c.EndDate,
            CategoryId = c.CategoryId,
            Status = c.Status.ToString(),
            RowVersion = Convert.ToBase64String(c.RowVersion),
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        }).ToList();

        return Result.Success(new PagedList<CampaignAdminDto>(dtos, paged.Page, paged.PageSize, paged.TotalCount));
    }
}
