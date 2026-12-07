using System.Globalization;

namespace DonationHub.Application.Common;

/// <summary>
/// Resolves request culture for bilingual public content selection, search, and cache keys (CMP-11).
/// Uses ASP.NET Core RequestLocalization (CultureInfo.CurrentUICulture) as the single source of truth,
/// and supports explicit language overrides in unit tests with RFC 9110 quality-weight ordering.
/// </summary>
public static class ContentLanguage
{
    public const string English = "en";
    public const string Arabic = "ar";

    public static string CurrentCulture() =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals(Arabic, StringComparison.OrdinalIgnoreCase)
            ? Arabic
            : English;

    public static bool IsCurrentCultureArabic() =>
        CurrentCulture() == Arabic;

    public static string FromAcceptLanguage(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return CurrentCulture();
        }

        var match = header
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select((segment, index) => ParseSegment(segment, index))
            .Where(x => x.Quality > 0 && (x.Primary == Arabic || x.Primary == English))
            .OrderByDescending(x => x.Quality)
            .ThenBy(x => x.Index)
            .FirstOrDefault();

        return match.Primary ?? English;
    }

    public static bool IsArabic(string? acceptLanguageHeader = null) =>
        FromAcceptLanguage(acceptLanguageHeader) == Arabic;

    private static (string? Primary, double Quality, int Index) ParseSegment(string segment, int index)
    {
        var parts = segment.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var primary = parts[0].Split('-')[0].Trim().ToLowerInvariant();
        var quality = 1.0;

        for (var i = 1; i < parts.Length; i++)
        {
            if (parts[i].StartsWith("q=", StringComparison.OrdinalIgnoreCase) &&
                double.TryParse(parts[i][2..], NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            {
                quality = parsed;
                break;
            }
        }

        return (primary, quality, index);
    }
}
