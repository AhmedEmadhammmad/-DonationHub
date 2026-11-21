using DonationHub.Domain.Exceptions;
using DonationHub.Domain.ValueObjects;
using FluentAssertions;

namespace DonationHub.UnitTests.Domain;

/// <summary>
/// Money value object: no negative amounts, currency safety and 2-decimal rounding.
/// </summary>
public class MoneyTests
{
    [Fact]
    public void From_NegativeAmount_Throws()
    {
        // Act
        var act = () => Money.From(-0.01m);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*cannot be negative*");
    }

    [Fact]
    public void From_RoundsToTwoDecimals()
    {
        // Act
        var money = Money.From(10.005m);

        // Assert
        money.Amount.Should().Be(10.01m);
        money.Currency.Should().Be("USD");
    }

    [Fact]
    public void Add_SameCurrency_ReturnsSum()
    {
        // Arrange
        var left = Money.From(10.25m);
        var right = Money.From(5.50m);

        // Act
        var result = left + right;

        // Assert
        result.Amount.Should().Be(15.75m);
    }

    [Fact]
    public void Add_DifferentCurrency_Throws()
    {
        // Arrange
        var usd = Money.From(10m, "USD");
        var sar = Money.From(10m, "SAR");

        // Act
        var act = () => usd.Add(sar);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*different currencies*");
    }

    [Fact]
    public void Subtract_LargerAmount_Throws()
    {
        // Arrange
        var small = Money.From(5m);
        var large = Money.From(10m);

        // Act
        var act = () => small.Subtract(large);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Cannot subtract*");
    }

    [Fact]
    public void Equality_IsValueBased()
    {
        // Arrange
        var first = Money.From(25.00m);
        var second = Money.From(25.00m);

        // Assert
        first.Should().Be(second);
    }
}
