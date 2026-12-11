using System.Globalization;
using MultitonEnums.Blazor.Samples.Domain;

namespace MultitonEnums.Blazor.Samples.Client;

/// <summary>
/// The language of the current request. <c>UseRequestLocalization</c> has already negotiated it
/// (<c>?culture=uk</c>, a cookie or <c>Accept-Language</c>), so one scoped instance per request is
/// enough and both the layout and the page see the same culture.
/// </summary>
public sealed class CultureState
{
    public CultureState()
    {
        var current = CultureInfo.CurrentUICulture;

        Code = current.TwoLetterISOLanguageName == Cultures.Ukrainian ? Cultures.Ukrainian : Cultures.English;
        Culture = Cultures.Resolve(current);
        Text = UiStrings.For(Code);
    }

    /// <summary>Gets the supported language code: <c>en</c> or <c>uk</c>.</summary>
    public string Code { get; }

    public CultureInfo Culture { get; }

    public UiStrings Text { get; }
}
