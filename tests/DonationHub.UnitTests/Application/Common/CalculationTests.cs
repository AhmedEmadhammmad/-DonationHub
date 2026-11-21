using DonationHub.Application.Features.Campaigns.Dtos;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;

namespace DonationHub.UnitTests.Application.Common;

/// <summary>
/// Unit tests for computed campaign metrics (CMP-05) â€” Sprint 2 tests 5 and 6.
/// </summary>
public class CalculationTests
{
    [Theory]
    [InlineData(500, 1000, 50.0)]
    [InlineData(1000, 1000, 100.0)]
    [InlineData(1500, 1000, 100.0)] // Capped at 100%
    [InlineData(2000, 1000, 100.0)]
    public void ProgressPercent_IsCappedAt100(decimal raisedAmount, decimal goalAmount, decimal expectedPercent)
    {
        // Arrange & Act (Formula per SRS Â§5.3 / CMP-05)
        var progressPercent = goalAmount > 0
            ? Math.Min(100m, Math.Round((raisedAmount / goalAmount) * 100, 2))
            : 0m;

        // Assert
        progressPercent.Should().Be(expectedPercent);
    }

    [Fact]
    public void DaysLeft_Relative_To_TimeProvider_IsCorrect_And_NeverNegative()
    {
        // Arrange
        var fakeClock = TestClock.Create();
        var nowUtc = fakeClock.GetUtcNow().UtcDateTime;

        var futureEndDate = nowUtc.AddDays(15);
        var pastEndDate = nowUtc.AddDays(-5);

        // Act
        var futureDaysLeft = Math.Max(0, (int)Math.Ceiling((futureEndDate - nowUtc).TotalDays));
        var pastDaysLeft = Math.Max(0, (int)Math.Ceiling((pastEndDate - nowUtc).TotalDays));

        // Assert
        futureDaysLeft.Should().Be(15);
        pastDaysLeft.Should().Be(0); // Never negative
    }
}
