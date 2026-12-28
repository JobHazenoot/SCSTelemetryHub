using System.Globalization;
using SCSTelemetryHub.Core;

namespace SCSTelemetryHub.Core.Tests;

public sealed class UiLanguagePreferenceTests
{
    [Theory]
    [InlineData("", "nl-NL", "nl")]
    [InlineData("", "de-DE", "en")]
    [InlineData("en", "nl-NL", "en")]
    [InlineData("nl", "en-US", "nl")]
    public void ResolvesTheSavedPreferenceBeforeTheSystemLanguage(
        string preference, string systemLanguage, string expected)
    {
        Assert.Equal(expected, UiLanguagePreference.Resolve(preference, CultureInfo.GetCultureInfo(systemLanguage)));
    }
}
