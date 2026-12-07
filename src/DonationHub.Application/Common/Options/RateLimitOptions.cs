using System.ComponentModel.DataAnnotations;

namespace DonationHub.Application.Common.Options;

/// <summary>
/// Strongly-typed configuration options governing named rate limiting policies and quotas.
/// </summary>
public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimiting";

    public const string GlobalPolicy = "global";
    public const string AuthPolicy = "auth";
    public const string DonationsPolicy = "donations";

    [Range(1, 100000, ErrorMessage = "GlobalPermitLimit must be between 1 and 100000.")]
    public int GlobalPermitLimit { get; init; } = 100;

    [Range(1, 100000, ErrorMessage = "AuthPermitLimit must be between 1 and 100000.")]
    public int AuthPermitLimit { get; init; } = 10;

    [Range(1, 100000, ErrorMessage = "DonationsPermitLimit must be between 1 and 100000.")]
    public int DonationsPermitLimit { get; init; } = 20;

    [Range(1, 3600, ErrorMessage = "WindowSeconds must be between 1 and 3600.")]
    public int WindowSeconds { get; init; } = 60;
}
