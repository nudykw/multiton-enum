namespace MultitonEnums.Blazor.Tests;

/// <summary>Reads the rendered task table without a browser or an HTML parser dependency.</summary>
internal static class BoardHtml
{
    private const string TableStart = "<table class=\"tasks\">";
    private const string TableEnd = "</table>";
    private const string RowStart = "<tr><td class=\"task\">";
    private const string StatusChipStart = "<span class=\"chip\" title=\"";

    public static string TableBody(string html)
    {
        var start = html.IndexOf(TableStart, StringComparison.Ordinal);
        Assert.True(start >= 0, "The page did not render the task table.");

        var end = html.IndexOf(TableEnd, start, StringComparison.Ordinal);
        Assert.True(end > start, "The task table was not closed.");

        return html[start..(end + TableEnd.Length)];
    }

    public static int RowCount(string html) => Count(TableBody(html), RowStart);

    /// <summary>Returns the localized status value of every row, in the rendered order.</summary>
    public static IReadOnlyList<string> StatusTitles(string html) => ReadChipParts(TableBody(html), readTitle: false);

    /// <summary>Returns the localized status description of every row (the chip tooltip).</summary>
    public static IReadOnlyList<string> StatusDescriptions(string html) => ReadChipParts(TableBody(html), readTitle: true);

    public static bool HasStatusChip(string html, string title, string description) =>
        TableBody(html).Contains($"<span class=\"chip\" title=\"{description}\">{title}</span>", StringComparison.Ordinal);

    private static List<string> ReadChipParts(string body, bool readTitle)
    {
        var values = new List<string>();
        var position = 0;

        while ((position = body.IndexOf(StatusChipStart, position, StringComparison.Ordinal)) >= 0)
        {
            var titleEnd = body.IndexOf('"', position + StatusChipStart.Length);
            var textStart = body.IndexOf('>', titleEnd) + 1;
            var textEnd = body.IndexOf("</span>", textStart, StringComparison.Ordinal);

            values.Add(readTitle
                ? body[(position + StatusChipStart.Length)..titleEnd]
                : body[textStart..textEnd]);

            position = textEnd;
        }

        return values;
    }

    private static int Count(string text, string marker)
    {
        var count = 0;
        var position = 0;

        while ((position = text.IndexOf(marker, position, StringComparison.Ordinal)) >= 0)
        {
            count++;
            position += marker.Length;
        }

        return count;
    }
}
