using DonationHub.Application.Common;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Application.Features.Donations.GetAdminDonations;

public sealed class GetAdminDonationsQueryHandler(
    IAppDbContext context) : IRequestHandler<GetAdminDonationsQuery, Result<PagedList<DonationDto>>>
{
    public async Task<Result<PagedList<DonationDto>>> Handle(
        GetAdminDonationsQuery request,
        CancellationToken cancellationToken)
    {
        var isArabic = ContentLanguage.IsArabic(request.AcceptLanguage);

        var query = context.Donations.AsNoTracking();

        if (request.Status.HasValue)
        {
            query = query.Where(d => d.Status == request.Status.Value);
        }

        if (request.CampaignId.HasValue)
        {
            query = query.Where(d => d.CampaignId == request.CampaignId.Value);
        }

        if (request.DonorId.HasValue)
        {
            query = query.Where(d => d.DonorUserId == request.DonorId.Value);
        }

        if (request.From.HasValue)
        {
            query = query.Where(d => d.CreatedAt >= request.From.Value);
        }

        if (request.To.HasValue)
        {
            query = query.Where(d => d.CreatedAt <= request.To.Value);
        }

        var projected = query
            .OrderByDescending(d => d.CreatedAt)
            .ThenBy(d => d.Id)
            .Select(d => new DonationDto
            {
                Id = d.Id,
                CampaignId = d.CampaignId,
                CampaignTitle = context.Campaigns
                    .IgnoreQueryFilters()
                    .Where(c => c.Id == d.CampaignId)
                    .Select(c => isArabic ? c.TitleAr : c.TitleEn)
                    .FirstOrDefault(),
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
