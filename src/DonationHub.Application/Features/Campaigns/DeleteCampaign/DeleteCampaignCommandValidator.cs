using FluentValidation;

namespace DonationHub.Application.Features.Campaigns.DeleteCampaign;

/// <summary>
/// Validates the campaign identifier supplied to the soft-delete command (CMP-03).
/// </summary>
public sealed class DeleteCampaignCommandValidator : AbstractValidator<DeleteCampaignCommand>
{
    public DeleteCampaignCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Campaign ID is required.");
    }
}
