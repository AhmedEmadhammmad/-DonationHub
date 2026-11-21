using DonationHub.Domain.Entities;
using DonationHub.Domain.Exceptions;
using DonationHub.UnitTests.TestSupport;
using FluentAssertions;

namespace DonationHub.UnitTests.Domain;

/// <summary>
/// Category invariants including the CAT-04 / Invariant 10 deletion guard — Sprint 2 test 8.
/// </summary>
public class CategoryTests
{
    [Fact]
    public void EnsureCanBeDeleted_WithCampaigns_Throws()
    {
        // Arrange
        var category = Category.Create(Guid.NewGuid(), "صحة", "Health", TestClock.FixedNowUtc);

        // Act
        var act = () => category.EnsureCanBeDeleted(hasCampaigns: true);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*associated campaigns*");
    }

    [Fact]
    public void EnsureCanBeDeleted_WithoutCampaigns_DoesNotThrow()
    {
        // Arrange
        var category = Category.Create(Guid.NewGuid(), "صحة", "Health", TestClock.FixedNowUtc);

        // Act
        var act = () => category.EnsureCanBeDeleted(hasCampaigns: false);

        // Assert
        act.Should().NotThrow();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankArabicName_Throws(string nameAr)
    {
        // Arrange & Act
        var act = () => Category.Create(Guid.NewGuid(), nameAr, "Health", TestClock.FixedNowUtc);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Arabic name*");
    }

    [Fact]
    public void Create_WithNameLongerThanLimit_Throws()
    {
        // Arrange
        var tooLong = new string('x', Category.MaxNameLength + 1);

        // Act
        var act = () => Category.Create(Guid.NewGuid(), "صحة", tooLong, TestClock.FixedNowUtc);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage($"*{Category.MaxNameLength}*");
    }

    [Fact]
    public void Create_WithEmptyId_Throws()
    {
        // Act
        var act = () => Category.Create(Guid.Empty, "صحة", "Health", TestClock.FixedNowUtc);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Id cannot be empty*");
    }

    [Fact]
    public void Update_WithValidNames_UpdatesTimestamp()
    {
        // Arrange
        var now = TestClock.FixedNowUtc;
        var category = Category.Create(Guid.NewGuid(), "صحة", "Health", now);

        // Act
        category.Update("تعليم", "Education", null, null, now.AddHours(1));

        // Assert
        category.NameAr.Should().Be("تعليم");
        category.NameEn.Should().Be("Education");
        category.UpdatedAt.Should().Be(now.AddHours(1));
    }
}
