using System.Globalization;

namespace MultitonEnums.Blazor.Samples.Domain;

/// <summary>A piece of sample text that exists in both supported languages.</summary>
public sealed record LocalizedText(string English, string Ukrainian)
{
    /// <summary>Returns the text for the requested culture; every culture other than Ukrainian falls back to English.</summary>
    public string Get(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        return culture.TwoLetterISOLanguageName == Cultures.Ukrainian ? Ukrainian : English;
    }
}
