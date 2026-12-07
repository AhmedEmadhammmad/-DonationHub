using FluentValidation;

namespace DonationHub.Application.Features.Campaigns.GetCampaignByIdForAdmin;

/// <summary>
/// Validates that the requested campaign identifier is non-empty.
/// </summary>
public sealed class GetCampaignByIdForAdminQueryValidator : AbstractValidator<GetCampaignByIdForAdminQuery>
{
    public GetCampaignByIdForAdminQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Campaign Id is required.");
    }
}
