using System.Security.Claims;
using Asp.Versioning;
using DonationHub.Api.Extensions;
using DonationHub.Application.Common.Pagination;
using DonationHub.Application.Features.Campaigns.CreateCampaign;
using DonationHub.Application.Features.Campaigns.DeleteCampaign;
using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.Application.Features.Campaigns.GetActiveCampaigns;
using DonationHub.Application.Features.Campaigns.GetCampaignById;
using DonationHub.Application.Features.Campaigns.GetCampaignByIdForAdmin;
using DonationHub.Application.Features.Campaigns.GetMyCampaigns;
using DonationHub.Application.Features.Campaigns.GetSuccessStories;
using DonationHub.Application.Features.Campaigns.UpdateCampaign;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DonationHub.Api.Controllers;

/// <summary>
/// Exposes crowdfunding campaign management and public browsing endpoints via CQRS slices (CMP-01...CMP-06).
/// </summary>
[ApiController]
[ApiVersion(1.0)]
[Route("api/v{version:apiVersion}/campaigns")]
public class CampaignsController(ISender mediator) : ControllerBase
{
    /// <summary>
    /// Creates a new campaign under Administrator authorization (CMP-01, CMP-06).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,CampaignManager")]
    [ProducesResponseType(typeof(CampaignAdminDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateCampaign(
        [FromBody] CreateCampaignRequestDto request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var createdByUserId))
        {
            return Unauthorized();
        }

        var command = new CreateCampaignCommand(
            request.TitleAr,
            request.TitleEn,
            request.DescriptionAr,
            request.DescriptionEn,
            request.GoalAmount,
            request.EndDate,
            request.CategoryId,
            createdByUserId);

        var result = await mediator.Send(command, cancellationToken);
        return result.ToCreatedAtActionResult(
            this,
            nameof(GetCampaignById),
            new { id = result.IsSuccess ? result.Value.Id : Guid.Empty });
    }

    /// <summary>
    /// Updates campaign details and enforces optimistic concurrency using RowVersion token (CMP-02, CMP-10).
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,CampaignManager")]
    [ProducesResponseType(typeof(CampaignAdminDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateCampaign(
        Guid id,
        [FromBody] UpdateCampaignRequestDto request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateCampaignCommand(
            id,
            request.TitleAr,
            request.TitleEn,
            request.DescriptionAr,
            request.DescriptionEn,
            request.GoalAmount,
            request.EndDate,
            request.CategoryId,
            request.RowVersion);

        var result = await mediator.Send(command, cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Soft deletes an existing campaign (CMP-03).
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin,CampaignManager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCampaign(Guid id, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteCampaignCommand(id), cancellationToken)).ToActionResult(this);

    /// <summary>
    /// Retrieves active public campaigns localized by Accept-Language header with pagination, filtering, and sorting (CMP-04, CMP-08, CMP-11).
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedList<CampaignPublicDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActiveCampaigns(
        [FromQuery] int page = PaginationDefaults.DefaultPage,
        [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] CampaignStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetActiveCampaignsQuery(null, page, pageSize, categoryId, status, search, sortBy, sortDirection),
            cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Retrieves completed campaigns (success stories) for public browsing with pagination, filtering, and sorting (CMP-04, CMP-08).
    /// </summary>
    [HttpGet("success-stories")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedList<CampaignPublicDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSuccessStories(
        [FromQuery] int page = PaginationDefaults.DefaultPage,
        [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(
            new GetSuccessStoriesQuery(null, page, pageSize, categoryId, search, sortBy, sortDirection),
            cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Retrieves details of an individual campaign with calculated metrics (CMP-05, CMP-11).
    /// </summary>
    [HttpGet("{id:guid}", Name = nameof(GetCampaignById))]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CampaignPublicDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCampaignById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCampaignByIdQuery(id), cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Retrieves paginated campaigns created by the current authenticated manager or admin across all statuses (CMP-07, CMP-08).
    /// </summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Admin,CampaignManager")]
    [ProducesResponseType(typeof(PagedList<CampaignAdminDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMyCampaigns(
        [FromQuery] int page = PaginationDefaults.DefaultPage,
        [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
        [FromQuery] CampaignStatus? status = null,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        CancellationToken cancellationToken = default)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var currentUserId))
        {
            return Unauthorized();
        }

        var result = await mediator.Send(
            new GetMyCampaignsQuery(currentUserId, page, pageSize, status, categoryId, search, sortBy, sortDirection),
            cancellationToken);
        return result.ToActionResult(this);
    }

    /// <summary>
    /// Retrieves full bilingual campaign details and RowVersion token for administrative editing (CMP-02, CMP-07, CMP-10, CMP-11).
    /// </summary>
    [HttpGet("{id:guid}/admin")]
    [Authorize(Roles = "Admin,CampaignManager")]
    [ProducesResponseType(typeof(CampaignAdminDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCampaignByIdForAdmin(Guid id, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetCampaignByIdForAdminQuery(id), cancellationToken)).ToActionResult(this);
}
