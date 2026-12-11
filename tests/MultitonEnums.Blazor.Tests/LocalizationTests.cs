using System.Globalization;
using MultitonEnums.Blazor.Samples.Client;
using MultitonEnums.Blazor.Samples.Domain;

namespace MultitonEnums.Blazor.Tests;

public sealed class LocalizationTests
{
    [Fact]
    public void Resolve_NormalizesSupportedCulturesAndFallsBackToEnglish()
    {
        Assert.Equal("uk", Cultures.Resolve("uk-UA").TwoLetterISOLanguageName);
        Assert.Equal("en", Cultures.Resolve("en-US").TwoLetterISOLanguageName);
        Assert.Equal("en", Cultures.Resolve("de-DE").TwoLetterISOLanguageName);
        Assert.Equal("en", Cultures.Resolve((string?)null).TwoLetterISOLanguageName);
    }

    [Fact]
    public void LocalizedText_ReturnsUkrainianOnlyForUkrainianCulture()
    {
        var text = new LocalizedText("English text", "Український текст");

        Assert.Equal("Український текст", text.Get(CultureInfo.GetCultureInfo("uk")));
        Assert.Equal("English text", text.Get(CultureInfo.GetCultureInfo("en")));
        Assert.Equal("English text", text.Get(CultureInfo.GetCultureInfo("de")));
    }

    [Fact]
    public void UiStrings_ForUkrainian_ReturnsUkrainianChrome()
    {
        Assert.Equal("Дошка задач", UiStrings.For("uk").AppTitle);
        Assert.Equal("Task board", UiStrings.For("en").AppTitle);
    }

    [Fact]
    public void CultureLinks_ReplacesTheCultureAndKeepsEveryOtherParameter()
    {
        var link = CultureLinks.For(new Uri("http://127.0.0.1:5099/?search=report&culture=en&sort=status"), "uk");

        Assert.Equal("/?search=report&sort=status&culture=uk", link);
    }
}
