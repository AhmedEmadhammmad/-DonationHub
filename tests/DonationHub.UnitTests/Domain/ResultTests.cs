using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using FluentAssertions;

namespace DonationHub.UnitTests.Domain;

/// <summary>
/// Result pattern guards: success and failure states cannot contradict each other.
/// </summary>
public class ResultTests
{
    [Fact]
    public void Success_CarriesNoError()
    {
        // Act
        var result = Result.Success();

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().Be(Error.None);
    }

    [Fact]
    public void Failure_CarriesCatalogueError()
    {
        // Act
        var result = Result.Failure(CampaignErrors.NotFound);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(CampaignErrors.NotFound);
    }

    [Fact]
    public void SuccessOfT_ExposesValue()
    {
        // Act
        var result = Result.Success("payload");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("payload");
    }

    [Fact]
    public void FailureOfT_AccessingValue_Throws()
    {
        // Arrange
        var result = Result.Failure<string>(CampaignErrors.NotFound);

        // Act
        var act = () => result.Value;

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Error_ImplicitlyConvertsToFailedResult()
    {
        // Act
        Result<string> result = CampaignErrors.NotFound;

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Campaign.NotFound");
    }

    [Fact]
    public void ValidationError_PreservesFieldDictionary()
    {
        // Arrange
        var fields = new Dictionary<string, string[]>
        {
            ["TitleAr"] = ["Arabic title is required."]
        };

        // Act
        var error = Error.Validation("Validation.Failed", "Invalid input.", fields);

        // Assert
        error.Type.Should().Be(ErrorType.Validation);
        error.ValidationErrors.Should().ContainKey("TitleAr");
    }
}
