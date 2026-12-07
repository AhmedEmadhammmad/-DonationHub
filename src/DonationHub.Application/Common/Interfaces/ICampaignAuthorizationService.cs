using DonationHub.Domain.Entities;

namespace DonationHub.Application.Common.Interfaces;

/// <summary>
/// Evaluates whether the current authenticated user is authorized to manage a specific campaign resource (CMP-07).
/// </summary>
public interface ICampaignAuthorizationService
{
    Task<bool> CanManageCampaignAsync(Campaign campaign, CancellationToken cancellationToken = default);
}
