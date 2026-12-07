using System.Security.Claims;
using DonationHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;

namespace DonationHub.Api.Authorization;

/// <summary>
/// Grants campaign management access to Administrators or the CampaignManager who created the campaign (CMP-07).
/// </summary>
public sealed class CampaignOwnershipHandler
    : AuthorizationHandler<CampaignOwnershipRequirement, Campaign>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CampaignOwnershipRequirement requirement,
        Campaign resource)
    {
        if (context.User.IsInRole("Admin"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (context.User.IsInRole("CampaignManager"))
        {
            var userIdClaim = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (Guid.TryParse(userIdClaim, out var currentUserId) &&
                resource.CreatedByUserId == currentUserId)
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}
