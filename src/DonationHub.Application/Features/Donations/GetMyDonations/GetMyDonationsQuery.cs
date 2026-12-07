using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Domain.Common.Results;
using DonationHub.Domain.Enums;
using MediatR;

namespace DonationHub.Application.Features.Donations.GetMyDonations;

/// <summary>
/// Retrieves paginated donation history for the currently authenticated donor with localized campaign title (DON-03, CMP-08).
/// </summary>
public sealed record GetMyDonationsQuery(
    Guid DonorUserId,
    string? AcceptLanguage = null,
    int Page = PaginationDefaults.DefaultPage,
    int PageSize = PaginationDefaults.DefaultPageSize,
    DonationStatus? Status = null) : IRequest<Result<PagedList<DonationDto>>>;
