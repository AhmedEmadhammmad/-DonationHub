using FluentValidation;

namespace DonationHub.Application.Features.Categories.DeleteCategory;

/// <summary>
/// Validates the category identifier supplied to the delete command (CAT-04).
/// </summary>
public sealed class DeleteCategoryCommandValidator : AbstractValidator<DeleteCategoryCommand>
{
    public DeleteCategoryCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Category ID is required.");
    }
}
