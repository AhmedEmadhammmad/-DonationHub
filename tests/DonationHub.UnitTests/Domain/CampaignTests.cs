using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using DonationHub.Domain.Exceptions;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;

namespace DonationHub.UnitTests.Domain;

/// <summary>
/// Campaign invariants (SRS §4.5: 1, 2, 6, 7, 8, 9) — Sprint 2 tests 1–4 and 7.
/// </summary>
public class CampaignTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Create_WithNonPositiveGoal_Throws(decimal goalAmount)
    {
        // Arrange
        var now = TestClock.FixedNowUtc;

        // Act
        var act = () => CampaignFactory.Create(goalAmount: goalAmount, nowUtc: now);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*greater than zero*");
    }

    [Fact]
    public void Create_WithGoalBelowOneCent_Throws()
    {
        // Arrange: 0.001 passes a raw "> 0" check but rounds to 0.00 in decimal(18,2).
        var now = TestClock.FixedNowUtc;

        // Act
        var act = () => CampaignFactory.Create(goalAmount: 0.001m, nowUtc: now);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*greater than zero*");
    }

    [Fact]
    public void Create_WithPastEndDate_Throws()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;

        // Act
        var act = () => CampaignFactory.Create(endDateUtc: now.AddMinutes(-1), nowUtc: now);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*future*");
    }

    [Fact]
    public void Create_WithEndDateEqualToNow_Throws()
    {
        // Arrange: boundary — the end date must be strictly in the future.
        var now = TestClock.FixedNowUtc;

        // Act
        var act = () => CampaignFactory.Create(endDateUtc: now, nowUtc: now);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*future*");
    }

    [Fact]
    public void Create_WithValidInput_StartsActiveWithZeroRaised()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;

        // Act
        var campaign = CampaignFactory.Create(goalAmount: 1000m, nowUtc: now);

        // Assert
        campaign.Status.Should().Be(CampaignStatus.Active);
        campaign.RaisedAmount.Should().Be(0.00m);
        campaign.GoalAmount.Should().Be(1000m);
        campaign.TitleAr.Should().Be(CampaignFactory.TitleAr);
        campaign.CreatedAt.Should().Be(now);
    }

    [Fact]
    public void Update_WithGoalBelowRaisedAmount_Throws()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 1000m, nowUtc: now);
        campaign.RegisterSuccessfulDonation(400m, now);

        // Act
        var act = () => campaign.Update(
            "عنوان", "Title", "وصف", "Description",
            newGoalAmount: 399m,
            newEndDateUtc: now.AddDays(40),
            newCategoryId: CampaignFactory.CategoryId,
            nowUtc: now);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*below already RaisedAmount*");
    }

    [Fact]
    public void Update_CompletedCampaign_Throws()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 100m, nowUtc: now);
        campaign.RegisterSuccessfulDonation(100m, now);
        campaign.Status.Should().Be(CampaignStatus.Completed);

        // Act
        var act = () => campaign.Update(
            "عنوان", "Title", "وصف", "Description",
            newGoalAmount: 200m,
            newEndDateUtc: now.AddDays(40),
            newCategoryId: CampaignFactory.CategoryId,
            nowUtc: now);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*finished campaign*");
    }

    [Fact]
    public void Update_ExpiredCampaign_Throws()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 1000m, endDateUtc: now.AddDays(1), nowUtc: now);
        campaign.Expire(now.AddDays(2));

        // Act
        var act = () => campaign.Update(
            "عنوان", "Title", "وصف", "Description",
            newGoalAmount: 2000m,
            newEndDateUtc: now.AddDays(40),
            newCategoryId: CampaignFactory.CategoryId,
            nowUtc: now.AddDays(2));

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*finished campaign*");
    }

    [Fact]
    public void Update_WithSubCentGoal_Throws()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 1000m, nowUtc: now);

        // Act
        var act = () => campaign.Update(
            "عنوان", "Title", "وصف", "Description",
            newGoalAmount: 0.004m,
            newEndDateUtc: now.AddDays(40),
            newCategoryId: CampaignFactory.CategoryId,
            nowUtc: now);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*greater than zero*");
    }

    [Fact]
    public void RegisterSuccessfulDonation_WhenGoalReached_MarksCampaignCompleted()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 500m, nowUtc: now);

        // Act
        campaign.RegisterSuccessfulDonation(500m, now);

        // Assert
        campaign.Status.Should().Be(CampaignStatus.Completed);
        campaign.RaisedAmount.Should().Be(500m);
    }

    [Fact]
    public void RegisterSuccessfulDonation_AboveGoal_KeepsFullAmountAndCompletes()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 100m, nowUtc: now);

        // Act
        campaign.RegisterSuccessfulDonation(150m, now);

        // Assert
        campaign.Status.Should().Be(CampaignStatus.Completed);
        campaign.RaisedAmount.Should().Be(150m);
    }

    [Fact]
    public void RegisterSuccessfulDonation_OnCompletedCampaign_Throws()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 100m, nowUtc: now);
        campaign.RegisterSuccessfulDonation(100m, now);

        // Act
        var act = () => campaign.RegisterSuccessfulDonation(10m, now);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Cannot accept donations*");
    }

    [Fact]
    public void RegisterSuccessfulDonation_AfterEndDate_Throws()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 1000m, endDateUtc: now.AddDays(1), nowUtc: now);

        // Act
        var act = () => campaign.RegisterSuccessfulDonation(10m, now.AddDays(2));

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*expired campaign*");
    }

    [Fact]
    public void Expire_BeforeEndDate_Throws()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 1000m, endDateUtc: now.AddDays(5), nowUtc: now);

        // Act
        var act = () => campaign.Expire(now.AddDays(1));

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*before its end date*");
    }

    [Fact]
    public void Expire_CompletedCampaign_Throws()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var campaign = CampaignFactory.Create(goalAmount: 100m, nowUtc: now);
        campaign.RegisterSuccessfulDonation(100m, now);

        // Act
        var act = () => campaign.Expire(now.AddDays(60));

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*already completed*");
    }

    [Fact]
    public void EnsureCanBePhysicallyDeleted_WithDonations_Throws()
    {
        // Arrange
        var campaign = CampaignFactory.Create();

        // Act
        var act = () => campaign.EnsureCanBePhysicallyDeleted(hasDonations: true);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*cannot be physically deleted*");
    }
}
