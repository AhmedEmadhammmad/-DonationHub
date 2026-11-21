using FluentValidation;

namespace DonationHub.Application.Features.Auth.GetCurrentUser;

/// <summary>
/// Validates the authenticated user identifier supplied to the profile query (IDN-09).
/// </summary>
public sealed class GetCurrentUserQueryValidator : AbstractValidator<GetCurrentUserQuery>
{
    public GetCurrentUserQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required.");
    }
}
