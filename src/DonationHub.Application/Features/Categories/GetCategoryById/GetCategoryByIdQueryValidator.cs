using FluentValidation;

namespace DonationHub.Application.Features.Categories.GetCategoryById;

/// <summary>
/// Validates the category identifier supplied to the detail query (CAT-03).
/// </summary>
public sealed class GetCategoryByIdQueryValidator : AbstractValidator<GetCategoryByIdQuery>
{
    public GetCategoryByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Category ID is required.");
    }
}
