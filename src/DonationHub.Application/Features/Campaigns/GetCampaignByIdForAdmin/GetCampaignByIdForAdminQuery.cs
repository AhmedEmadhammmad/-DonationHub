using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Domain.Common.Results;
using MediatR;

namespace DonationHub.Application.Features.Campaigns.GetCampaignByIdForAdmin;

/// <summary>
/// Query to retrieve full bilingual campaign details and RowVersion token for admin editing (CMP-02, CMP-10, CMP-11).
/// </summary>
public sealed record GetCampaignByIdForAdminQuery(Guid Id) : IRequest<Result<CampaignAdminDto>>;
