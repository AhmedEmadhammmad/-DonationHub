using DonationHub.Application.Common;
using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DonationHub.Application.Features.Donations.GetDonationById;

public sealed class GetDonationByIdQueryHandler(
    IAppDbContext context) : IRequestHandler<GetDonationByIdQuery, Result<DonationDto>>
{
    public async Task<Result<DonationDto>> Handle(
        GetDonationByIdQuery request,
        CancellationToken cancellationToken)
    {
        var donation = await context.Donations
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.DonationId, cancellationToken);

        // DON-04 & Security Rule: Return 404 Donation.NotFound (not 403) when owned by another user.
        if (donation is null || (!request.IsAdmin && donation.DonorUserId != request.RequestingUserId))
        {
            return Result.Failure<DonationDto>(DonationErrors.NotFound);
        }

        var isArabic = ContentLanguage.IsArabic(request.AcceptLanguage);
        var campaignTitle = await context.Campaigns
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(c => c.Id == donation.CampaignId)
            .Select(c => isArabic ? c.TitleAr : c.TitleEn)
            .FirstOrDefaultAsync(cancellationToken);

        return Result.Success(donation.ToDto(campaignTitle));
    }
}
