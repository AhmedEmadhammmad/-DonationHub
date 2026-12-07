using System.Security.Claims;
using Asp.Versioning;
using DonationHub.Api.Extensions;
using DonationHub.Application.Common.Options;
using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Donations.ConfirmDonation;
using DonationHub.Application.Features.Donations.CreateDonation;
using DonationHub.Application.Features.Donations.Dtos;
using DonationHub.Application.Features.Donations.FailDonation;
using DonationHub.Application.Features.Donations.GetAdminDonations;
using DonationHub.Application.Features.Donations.GetCampaignDonations;
using DonationHub.Application.Features.Donations.GetDonationById;
using DonationHub.Application.Features.Donations.GetMyDonations;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DonationHub.Api.Controllers;

/// <summary>
/// Exposes donation lifecycle and history endpoints via CQRS slices (DON-01..DON-08).
/// </summary>
[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}")]
public class DonationsController(ISender mediator) : ControllerBase
{
    /// <summary>
    /// Initiates a new pending donation for an active campaign under donation rate limiting (DON-01, DON-02).
    /// Returns 201 Created with Location header pointing to GET /api/v1/donations/{id}.
    /// </summary>
    [HttpPost("campaigns/{campaignId:guid}/donations")]
    [Authorize(Roles = "Donor,CampaignManager,Admin")]
    [EnableRateLimiting(RateLimitOptions.DonationsPolicy)]
    [ProducesResponseType(typeof(DonationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> CreateDonation(
        Guid campaignId,
        [FromBody] CreateDonationRequestDto request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var donorUserId))
        {
            return Unauthorized();
        }

        var result = await mediator.Send(
            new CreateDonationCommand(campaignId, donorUserId, request.Amount),
            cancellationToken);

        return result.ToCreatedAtActionResult(
            this,
            nameof(GetDonationById),
            new { id = result.IsSuccess ? result.Value.Id : Guid.Empty });
    }

    /// <summary>
    /// Retrieves paginated donation history for the current authenticated user including localized campaign titles (DON-03, CMP-08).
    /// </summary>
    [HttpGet("donations/mine")]
    [Authorize]
    [ProducesResponseType(typeof(PagedList<DonationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyDonations(
        [FromQuery] int page = PaginationDefaults.DefaultPage,
        [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
        [FromQuery] DonationStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var donorUserId))
        {
            return Unauthorized();
        }

        var result = await mediator.Send(
            new GetMyDonationsQuery(donorUserId, null, page, pageSize, status),
            cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Retrieves a single donation by ID for the owning donor or an Admin; returns 404 Donation.NotFound otherwise (DON-04).
    /// </summary>
    [HttpGet("donations/{id:guid}", Name = nameof(GetDonationById))]
    [Authorize]
    [ProducesResponseType(typeof(DonationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDonationById(Guid id, CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var currentUserId))
        {
            return Unauthorized();
        }

        var isAdmin = User.IsInRole("Admin");
        var result = await mediator.Send(
            new GetDonationByIdQuery(id, currentUserId, isAdmin),
            cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Admin-only paginated list of all donations with status, campaignId, donorId, and date range filters (DON-05, CMP-08).
    /// </summary>
    [HttpGet("admin/donations")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PagedList<DonationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAdminDonations(
        [FromQuery] int page = PaginationDefaults.DefaultPage,
        [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
        [FromQuery] DonationStatus? status = null,
        [FromQuery] Guid? campaignId = null,
        [FromQuery] Guid? donorId = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetAdminDonationsQuery(page, pageSize, status, campaignId, donorId, from, to),
            cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// TEMPORARY STUB (Sprints 3-4, removed in Sprint 5 when Stripe webhooks are integrated):
    /// Atomically marks a pending donation as succeeded, assigns a unique receipt number, and updates campaign RaisedAmount (DON-06..DON-08).
    /// </summary>
    [HttpPost("admin/donations/{id:guid}/mark-succeeded")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(DonationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkDonationSucceeded(Guid id, CancellationToken cancellationToken) =>
        (await mediator.Send(new ConfirmDonationCommand(id), cancellationToken)).ToActionResult(this);

    /// <summary>
    /// Marks a pending donation as failed with a recorded failure reason.
    /// </summary>
    [HttpPost("admin/donations/{id:guid}/fail")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(DonationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> FailDonation(
        Guid id,
        [FromBody] FailDonationRequestDto request,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new FailDonationCommand(id, request.Reason), cancellationToken)).ToActionResult(this);

    /// <summary>
    /// Retrieves paginated donations for a campaign accessible to Admins or the owning CampaignManager (CMP-07, CMP-08).
    /// </summary>
    [HttpGet("campaigns/{campaignId:guid}/donations")]
    [Authorize(Roles = "Admin,CampaignManager")]
    [ProducesResponseType(typeof(PagedList<DonationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCampaignDonations(
        Guid campaignId,
        [FromQuery] int page = PaginationDefaults.DefaultPage,
        [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
        [FromQuery] DonationStatus? status = null,
        CancellationToken cancellationToken = default) =>
        (await mediator.Send(new GetCampaignDonationsQuery(campaignId, page, pageSize, status), cancellationToken))
        .ToActionResult(this);
}
