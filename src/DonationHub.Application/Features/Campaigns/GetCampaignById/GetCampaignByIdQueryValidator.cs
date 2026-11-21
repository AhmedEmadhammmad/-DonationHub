using FluentValidation;

namespace DonationHub.Application.Features.Campaigns.GetCampaignById;

/// <summary>
/// Validates the campaign identifier supplied to the detail query (CMP-05).
/// </summary>
public sealed class GetCampaignByIdQueryValidator : AbstractValidator<GetCampaignByIdQuery>
{
    public GetCampaignByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Campaign ID is required.");
    }
}
