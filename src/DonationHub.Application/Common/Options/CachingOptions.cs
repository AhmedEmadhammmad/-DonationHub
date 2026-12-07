using System.ComponentModel.DataAnnotations;

namespace DonationHub.Application.Common.Options;

/// <summary>
/// Configures caching provider selection (In-Memory vs Redis) and expiration durations (CMP-09).
/// </summary>
public sealed class CachingOptions
{
    public const string SectionName = "Caching";

    public bool UseRedis { get; init; } = true;

    [Required]
    public string InstanceName { get; init; } = "DonationHub:";

    [Range(1, 1440)]
    public int DefaultExpirationMinutes { get; init; } = 5;

    [Range(1, 1440)]
    public int SlidingExpirationMinutes { get; init; } = 2;

    [Range(1, 1440)]
    public int CategoryExpirationMinutes { get; init; } = 15;
}
