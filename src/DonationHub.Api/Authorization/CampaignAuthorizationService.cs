using DonationHub.Application.Common.Interfaces;
using DonationHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;

namespace DonationHub.Api.Authorization;

/// <summary>
/// Bridges Application-layer handlers with ASP.NET Core resource-based authorization (CMP-07).
/// </summary>
public sealed class CampaignAuthorizationService(
    IAuthorizationService authorizationService,
    IHttpContextAccessor httpContextAccessor) : ICampaignAuthorizationService
{
    private static readonly CampaignOwnershipRequirement Requirement = new();

    public async Task<bool> CanManageCampaignAsync(
        Campaign campaign,
        CancellationToken cancellationToken = default)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user is null)
        {
            return false;
        }

        var result = await authorizationService.AuthorizeAsync(user, campaign, Requirement);
        return result.Succeeded;
    }
}
