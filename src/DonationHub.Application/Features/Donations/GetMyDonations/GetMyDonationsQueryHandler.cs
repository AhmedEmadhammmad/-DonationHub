using DonationHub.Application.Common;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Application.Features.Donations.GetMyDonations;

public sealed class GetMyDonationsQueryHandler(
    IAppDbContext context) : IRequestHandler<GetMyDonationsQuery, Result<PagedList<DonationDto>>>
{
    public async Task<Result<PagedList<DonationDto>>> Handle(
        GetMyDonationsQuery request,
        CancellationToken cancellationToken)
    {
        var isArabic = ContentLanguage.IsArabic(request.AcceptLanguage);

        var donationsQuery = context.Donations
            .AsNoTracking()
            .Where(d => d.DonorUserId == request.DonorUserId);

        if (request.Status.HasValue)
        {
            donationsQuery = donationsQuery.Where(d => d.Status == request.Status.Value);
        }

        var projected = donationsQuery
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
