using FluentValidation;

namespace DonationHub.Application.Features.Donations.FailDonation;

public sealed class FailDonationCommandValidator : AbstractValidator<FailDonationCommand>
{
    public FailDonationCommandValidator()
    {
        RuleFor(x => x.DonationId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}
