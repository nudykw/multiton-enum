using System.Globalization;

namespace MultitonEnums.Blazor.Samples.Domain;

/// <summary>The two languages of the sample and the fallback rule used by every localized value.</summary>
public static class Cultures
{
    public const string English = "en";
    public const string Ukrainian = "uk";

    /// <summary>Gets the cultures accepted by the request-localization middleware.</summary>
    public static IReadOnlyList<string> Supported { get; } = [English, Ukrainian];

    /// <summary>Normalizes any culture name to one of the supported cultures, English being the fallback.</summary>
    public static CultureInfo Resolve(string? culture)
    {
        var name = culture?.Trim();
        var isUkrainian = name is not null
            && (name.Equals(Ukrainian, StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("uk-", StringComparison.OrdinalIgnoreCase));

        return CultureInfo.GetCultureInfo(isUkrainian ? Ukrainian : English);
    }

    /// <summary>Normalizes a <see cref="CultureInfo"/> to one of the supported cultures.</summary>
    public static CultureInfo Resolve(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return Resolve(culture.Name);
    }
}
