using Microsoft.AspNetCore.Authorization;

namespace DonationHub.Api.Authorization;

/// <summary>
/// Authorization requirement verifying ownership or administrative privilege over a campaign resource (CMP-07).
/// </summary>
public sealed class CampaignOwnershipRequirement : IAuthorizationRequirement;
