using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Application.Features.Donations.GetCampaignDonations;

public sealed class GetCampaignDonationsQueryHandler(
    IAppDbContext context,
    ICampaignAuthorizationService campaignAuthorizationService) : IRequestHandler<GetCampaignDonationsQuery, Result<PagedList<DonationDto>>>
{
    public async Task<Result<PagedList<DonationDto>>> Handle(
        GetCampaignDonationsQuery request,
        CancellationToken cancellationToken)
    {
        var campaign = await context.Campaigns
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CampaignId, cancellationToken);

        if (campaign is null || !await campaignAuthorizationService.CanManageCampaignAsync(campaign, cancellationToken))
        {
            return Result.Failure<PagedList<DonationDto>>(CampaignErrors.NotFound);
        }

        var query = context.Donations
            .AsNoTracking()
            .Where(d => d.CampaignId == request.CampaignId);

        if (request.Status.HasValue)
        {
            query = query.Where(d => d.Status == request.Status.Value);
        }

        var projected = query
            .OrderByDescending(d => d.CreatedAt)
            .ThenBy(d => d.Id)
            .Select(d => new DonationDto
            {
                Id = d.Id,
                CampaignId = d.CampaignId,
                DonorUserId = d.DonorUserId,
                Amount = d.Amount,
                Status = d.Status.ToString(),
                CreatedAt = d.CreatedAt,
                CompletedAt = d.CompletedAt,
                ReceiptNumber = d.ReceiptNumber,
                FailureReason = d.FailureReason
            });

        var paged = await PagedList<DonationDto>.CreateAsync(
            projected,
            request.Page,
            request.PageSize,
            cancellationToken);

        return Result.Success(paged);
    }
}
