using FluentValidation;

namespace DonationHub.Application.Features.Donations.CreateDonation;

public sealed class CreateDonationCommandValidator : AbstractValidator<CreateDonationCommand>
{
    public CreateDonationCommandValidator()
    {
        RuleFor(x => x.CampaignId).NotEmpty();
        RuleFor(x => x.DonorUserId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
    }
}
