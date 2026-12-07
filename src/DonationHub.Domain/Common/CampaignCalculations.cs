namespace DonationHub.Domain.Common;

/// <summary>
/// Pure domain calculation helpers for campaign progress and remaining duration (CMP-05).
/// </summary>
public static class CampaignCalculations
{
    /// <summary>
    /// Computes completion percentage capped at 100%.
    /// </summary>
    public static decimal ProgressPercent(decimal raisedAmount, decimal goalAmount) =>
        goalAmount <= 0
            ? 0m
            : Math.Min(100m, Math.Round((raisedAmount / goalAmount) * 100m, 2));

    /// <summary>
    /// Computes remaining days relative to <paramref name="utcNow"/>, never negative.
    /// </summary>
    public static int DaysLeft(DateTime endDateUtc, DateTime utcNow)
    {
        var remaining = endDateUtc - utcNow;
        return remaining <= TimeSpan.Zero ? 0 : (int)Math.Ceiling(remaining.TotalDays);
    }
}
