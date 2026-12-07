using System.Globalization;
using DonationHub.Application.Common;
using DonationHub.Application.Resources;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace DonationHub.UnitTests.Application.Common;

/// <summary>
/// Unit tests verifying bilingual .resx resource localization and culture resolution (CMP-11).
/// </summary>
public class LocalizationTests
{
    private static IStringLocalizer<SharedMessages> CreateLocalizer()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization();
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IStringLocalizer<SharedMessages>>();
    }

    [Fact]
    public void SharedMessages_ResolvesArabicAndEnglish_ForErrorCodes()
    {
        var localizer = CreateLocalizer();
        var originalUi = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("en");
            localizer["Campaign.NotFound"].Value.Should().Be("Campaign was not found.");
            ContentLanguage.CurrentCulture().Should().Be("en");

            CultureInfo.CurrentUICulture = new CultureInfo("ar");
            localizer["Campaign.NotFound"].Value.Should().Be("الحملة غير موجودة.");
            ContentLanguage.CurrentCulture().Should().Be("ar");

            // Unsupported culture falls back to English
            CultureInfo.CurrentUICulture = new CultureInfo("fr");
            localizer["Campaign.NotFound"].Value.Should().Be("Campaign was not found.");
            ContentLanguage.CurrentCulture().Should().Be("en");
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUi;
        }
    }

    [Theory]
    [InlineData("ar", "ar")]
    [InlineData("ar-EG", "ar")]
    [InlineData("en", "en")]
    [InlineData("fr", "en")]
    [InlineData("fr, ar", "ar")]
    [InlineData("en-US;q=0.5, ar-SA;q=0.9", "ar")]
    public void FromAcceptLanguage_MatchesAspNetCoreRequestLocalizationRules(string header, string expectedCulture)
    {
        ContentLanguage.FromAcceptLanguage(header).Should().Be(expectedCulture);
    }
}
