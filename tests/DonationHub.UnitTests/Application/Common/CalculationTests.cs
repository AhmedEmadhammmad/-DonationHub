using DonationHub.Domain.Common;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;

namespace DonationHub.UnitTests.Application.Common;

/// <summary>
/// Unit tests for computed campaign metrics (CMP-05) — Sprint 2 tests 5 and 6.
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
        // Act
        var progressPercent = CampaignCalculations.ProgressPercent(raisedAmount, goalAmount);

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
        var futureDaysLeft = CampaignCalculations.DaysLeft(futureEndDate, nowUtc);
        var pastDaysLeft = CampaignCalculations.DaysLeft(pastEndDate, nowUtc);

        // Assert
        futureDaysLeft.Should().Be(15);
        pastDaysLeft.Should().Be(0); // Never negative
    }
}
