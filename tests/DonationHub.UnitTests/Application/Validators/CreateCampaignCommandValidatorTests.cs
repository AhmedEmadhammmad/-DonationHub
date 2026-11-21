using DonationHub.Application.Features.Campaigns.CreateCampaign;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace DonationHub.UnitTests.Application.Validators;

/// <summary>
/// Input-shape validation for CMP-01 — Sprint 2 test 9.
/// Business rules stay in the entity; this validator only checks shape.
/// </summary>
public class CreateCampaignCommandValidatorTests
{
    private readonly CreateCampaignCommandValidator _validator = new();

    private static CreateCampaignCommand ValidCommand() => new(
        CampaignFactory.TitleAr,
        CampaignFactory.TitleEn,
        CampaignFactory.DescriptionAr,
        CampaignFactory.DescriptionEn,
        GoalAmount: 1000m,
        EndDate: TestClock.FixedNowUtc.AddDays(30),
        CategoryId: CampaignFactory.CategoryId,
        CreatedByUserId: CampaignFactory.UserId);

    [Fact]
    public void ValidCommand_Passes()
    {
        // Act
        var result = _validator.TestValidate(ValidCommand());

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void MissingArabicTitle_Fails()
    {
        // Arrange
        var command = ValidCommand() with { TitleAr = string.Empty };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.TitleAr);
    }

    [Fact]
    public void WhitespaceEnglishTitle_Fails()
    {
        // Arrange
        var command = ValidCommand() with { TitleEn = "   " };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.TitleEn);
    }

    [Fact]
    public void MissingDescriptions_Fail()
    {
        // Arrange
        var command = ValidCommand() with { DescriptionAr = "", DescriptionEn = "" };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.DescriptionAr);
        result.ShouldHaveValidationErrorFor(x => x.DescriptionEn);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(0.001)]
    public void NonPositiveGoal_Fails(decimal goalAmount)
    {
        // Arrange
        var command = ValidCommand() with { GoalAmount = goalAmount };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.GoalAmount);
    }

    [Fact]
    public void MinimumOneCentGoal_Passes()
    {
        // Arrange
        var command = ValidCommand() with { GoalAmount = 0.01m };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.GoalAmount);
    }

    [Fact]
    public void EmptyCategoryId_Fails()
    {
        // Arrange
        var command = ValidCommand() with { CategoryId = Guid.Empty };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.CategoryId);
    }

    [Fact]
    public void EmptyCreatedByUserId_Fails()
    {
        // Arrange
        var command = ValidCommand() with { CreatedByUserId = Guid.Empty };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.CreatedByUserId);
    }

    [Fact]
    public void TitleLongerThanLimit_Fails()
    {
        // Arrange
        var command = ValidCommand() with { TitleAr = new string('ع', 201) };

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.TitleAr);
    }
}
