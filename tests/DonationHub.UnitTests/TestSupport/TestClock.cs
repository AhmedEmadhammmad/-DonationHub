using DonationHub.Domain.Entities;
using Microsoft.Extensions.Time.Testing;

namespace DonationHub.UnitTests.TestSupport;

/// <summary>
/// Deterministic clock and entity factories shared by the unit tests.
/// No test reads the real system clock.
/// </summary>
internal static class TestClock
{
    public static readonly DateTimeOffset FixedNow =
        new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

    public static DateTime FixedNowUtc => FixedNow.UtcDateTime;

    public static FakeTimeProvider Create(DateTimeOffset? now = null) => new(now ?? FixedNow);
}

/// <summary>
/// Builds valid domain aggregates so each test only varies the field it is asserting on.
/// </summary>
internal static class CampaignFactory
{
    public static readonly Guid CategoryId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid UserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public const string TitleAr = "حملة صحية";
    public const string TitleEn = "Health campaign";
    public const string DescriptionAr = "وصف عربي";
    public const string DescriptionEn = "English description";

    public static Campaign Create(
        decimal goalAmount = 1000m,
        DateTime? endDateUtc = null,
        DateTime? nowUtc = null,
        Guid? categoryId = null)
    {
        var now = nowUtc ?? TestClock.FixedNowUtc;

        return Campaign.Create(
            Guid.NewGuid(),
            TitleAr,
            TitleEn,
            DescriptionAr,
            DescriptionEn,
            goalAmount,
            endDateUtc ?? now.AddDays(30),
            categoryId ?? CategoryId,
            UserId,
            now);
    }
}
