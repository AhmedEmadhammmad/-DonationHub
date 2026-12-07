using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Enums;
using MediatR;

namespace DonationHub.Application.Features.Donations.GetAdminDonations;

/// <summary>
/// Admin-only paginated donations query supporting status, campaignId, donorId, and date range filtering (DON-05, CMP-08).
/// </summary>
public sealed record GetAdminDonationsQuery(
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize,
    DonationStatus? Status = null,
    Guid? CampaignId = null,
    Guid? DonorId = null,
    DateTime? From = null,
    DateTime? To = null,
    string? AcceptLanguage = null) : IRequest<Result<PagedList<DonationDto>>>;
