using System.ComponentModel.DataAnnotations;

namespace DonationHub.Application.Common.Options;

/// <summary>
/// Strongly-typed configuration options governing allowed CORS origins and policy naming.
/// </summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "DonationHubCors";

    [Required(ErrorMessage = "Cors:AllowedOrigins is required.")]
    [MinLength(1, ErrorMessage = "At least one allowed CORS origin must be configured.")]
    public string[] AllowedOrigins { get; init; } = [];
}
