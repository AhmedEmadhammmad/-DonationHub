using DonationHub.Application.Common.Interfaces;
using DonationHub.Application.Common.Options;
using DonationHub.Application.Features.Auth.Login;
using DonationHub.Domain.Common.Errors;
using DonationHub.Domain.Entities;
using DonationHub.Infrastructure.Persistence;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;

namespace DonationHub.UnitTests.Application.Handlers;

/// <summary>
/// Unit tests for LoginCommandHandler â€” Sprint 2 test 16 (IDN-12 user enumeration defense).
/// </summary>
public class LoginCommandHandlerTests
{
    private readonly Mock<IGenericRepository<RefreshToken>> _refreshTokenRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<ITokenService> _tokenServiceMock = new();
    private readonly IOptions<JwtOptions> _jwtOptions = Options.Create(new JwtOptions
    {
        Issuer = "DonationHub",
        Audience = "DonationHubUsers",
        SecretKey = "super-secret-key-that-is-at-least-32-chars-long",
        ExpiryMinutes = 60,
        RefreshTokenExpiryDays = 7
    });
    private readonly TimeProvider _timeProvider = TestClock.Create();

    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task Handle_WhenUserDoesNotExist_ReturnsInvalidCredentials()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var handler = new LoginCommandHandler(
            context,
            _refreshTokenRepoMock.Object,
            _unitOfWorkMock.Object,
            _passwordHasherMock.Object,
            _tokenServiceMock.Object,
            _jwtOptions,
            _timeProvider);

        var command = new LoginCommand("nonexistent@example.com", "Password123!");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(AuthErrors.InvalidCredentials.Code);
        result.Error.Message.Should().Be(AuthErrors.InvalidCredentials.Message);
    }

    [Fact]
    public async Task Handle_WhenPasswordIsWrong_ReturnsExactSameInvalidCredentials_AsUnknownUser()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var user = ApplicationUser.Create(
            Guid.NewGuid(),
            "donor@example.com",
            "donor@example.com",
            "Valid Donor",
            "hashed-password",
            TestClock.FixedNowUtc);

        context.Users.Add(user);
        await context.SaveChangesAsync();

        // Password verification fails
        _passwordHasherMock
            .Setup(h => h.VerifyPassword("WrongPassword123!", "hashed-password"))
            .Returns(false);

        var handler = new LoginCommandHandler(
            context,
            _refreshTokenRepoMock.Object,
            _unitOfWorkMock.Object,
            _passwordHasherMock.Object,
            _tokenServiceMock.Object,
            _jwtOptions,
            _timeProvider);

        var command = new LoginCommand("donor@example.com", "WrongPassword123!");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert (IDN-12: code and message MUST be completely identical to prevent enumeration)
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(AuthErrors.InvalidCredentials.Code);
        result.Error.Message.Should().Be(AuthErrors.InvalidCredentials.Message);
    }
}
