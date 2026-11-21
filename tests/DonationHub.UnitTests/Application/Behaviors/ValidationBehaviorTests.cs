using DonationHub.Application.Common.Behaviors;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Common.Results;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Moq;

namespace DonationHub.UnitTests.Application.Behaviors;

/// <summary>
/// Unit tests for MediatR ValidationBehavior pipeline â€” Sprint 2 test 15.
/// </summary>
public class ValidationBehaviorTests
{
    public record TestCommand(string Name) : IRequest<Result>;

    [Fact]
    public async Task Handle_WhenValidationFails_ShortCircuits_AndNeverCallsNext()
    {
        // Arrange
        var validatorMock = new Mock<IValidator<TestCommand>>();
        var validationFailure = new ValidationFailure("Name", "Name is required.");

        validatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<TestCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult([validationFailure]));

        var behavior = new ValidationBehavior<TestCommand, Result>([validatorMock.Object]);
        var nextDelegateMock = new Mock<RequestHandlerDelegate<Result>>();

        var command = new TestCommand(string.Empty);

        // Act
        var result = await behavior.Handle(command, nextDelegateMock.Object, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ValidationErrors.Failed.Code);
        result.Error.ValidationErrors.Should().ContainKey("Name");

        // Ensure handler delegate is NEVER called
        nextDelegateMock.Verify(next => next(), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenValidationPasses_CallsNextDelegate()
    {
        // Arrange
        var validatorMock = new Mock<IValidator<TestCommand>>();

        validatorMock
            .Setup(v => v.ValidateAsync(It.IsAny<ValidationContext<TestCommand>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult());

        var behavior = new ValidationBehavior<TestCommand, Result>([validatorMock.Object]);
        var nextDelegateMock = new Mock<RequestHandlerDelegate<Result>>();
        var expectedResult = Result.Success();

        nextDelegateMock.Setup(d => d()).ReturnsAsync(expectedResult);

        // Act
        var result = await behavior.Handle(new TestCommand("ValidName"), nextDelegateMock.Object, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        nextDelegateMock.Verify(d => d(), Times.Once);
    }
}
