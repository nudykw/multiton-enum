using Microsoft.AspNetCore.WebUtilities;
using MultitonEnums.Blazor.Samples.Domain;

namespace MultitonEnums.Blazor.Samples.Client;

/// <summary>Builds language-switch links that keep the current filters and page in the query string.</summary>
public static class CultureLinks
{
    /// <summary>Returns the current URL with the culture replaced; every other query parameter is kept.</summary>
    public static string For(Uri currentUri, string culture)
    {
        ArgumentNullException.ThrowIfNull(currentUri);

        if (!currentUri.IsAbsoluteUri)
        {
            return $"/?culture={Uri.EscapeDataString(culture)}";
        }

        var parameters = new List<string>();

        foreach (var pair in QueryHelpers.ParseQuery(currentUri.Query))
        {
            if (string.Equals(pair.Key, "culture", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (var value in pair.Value)
            {
                parameters.Add($"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(value ?? string.Empty)}");
            }
        }

        parameters.Add($"culture={Uri.EscapeDataString(culture)}");

        return "/?" + string.Join('&', parameters);
    }
}
