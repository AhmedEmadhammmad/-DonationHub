using DonationHub.Application.Features.Auth.RegisterDonor;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace DonationHub.UnitTests.Application.Validators;

/// <summary>
/// Password complexity and registration input rules â€” Sprint 2 test 10.
/// </summary>
public class RegisterDonorCommandValidatorTests
{
    private readonly RegisterDonorCommandValidator _validator = new();

    private static RegisterDonorCommand CommandWithPassword(string password) => new(
        Email: "donor@example.com",
        Password: password,
        FullName: "Test Donor",
        PreferredLanguage: "en");

    [Theory]
    [InlineData("Pass1")]          // < 8 characters
    [InlineData("password123")]     // Missing uppercase
    [InlineData("PASSWORD123")]     // Missing lowercase
    [InlineData("PasswordOnly")]    // Missing digit
    [InlineData("")]                // Empty
    public void Password_BreakingPolicy_FailsValidation(string weakPassword)
    {
        // Arrange
        var command = CommandWithPassword(weakPassword);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Password);
    }

    [Theory]
    [InlineData("P@ssw0rd123")]
    [InlineData("StrongPass1")]
    [InlineData("Secure999Abc")]
    public void Password_MeetingPolicy_PassesValidation(string strongPassword)
    {
        // Arrange
        var command = CommandWithPassword(strongPassword);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Password);
    }
}
