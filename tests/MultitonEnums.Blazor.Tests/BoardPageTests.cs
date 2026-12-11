using System.Net;

namespace MultitonEnums.Blazor.Tests;

public sealed class BoardPageTests
{
    [Fact]
    public async Task HomePage_WithUkrainianCulture_RendersTheLocalizedBoard()
    {
        await using var session = await BoardSession.StartAsync();

        var html = await session.GetHtmlAsync("/?culture=uk");

        Assert.Contains("<html lang=\"uk\">", html, StringComparison.Ordinal);
        Assert.Contains("Дошка задач", html, StringComparison.Ordinal);
        Assert.Contains("Описи статусів", html, StringComparison.Ordinal);
        Assert.Equal(5, BoardHtml.RowCount(html));
        Assert.Equal(["Заблоковано", "Виконано", "У роботі", "Нове", "Виконано"], BoardHtml.StatusTitles(html));
    }

    [Fact]
    public async Task HomePage_WithEnglishCulture_RendersTheEnglishBoard()
    {
        await using var session = await BoardSession.StartAsync();

        var html = await session.GetHtmlAsync("/?culture=en");

        Assert.Contains("<html lang=\"en\">", html, StringComparison.Ordinal);
        Assert.Contains("Task board", html, StringComparison.Ordinal);
        Assert.Equal(["Blocked", "Done", "In progress", "New", "Done"], BoardHtml.StatusTitles(html));
    }

    [Fact]
    public async Task HomePage_OrderedByStatus_RendersADifferentOrderPerLanguage()
    {
        await using var session = await BoardSession.StartAsync();

        var english = await session.GetHtmlAsync("/?culture=en&sort=status");
        var ukrainian = await session.GetHtmlAsync("/?culture=uk&sort=status");

        Assert.Equal(["Blocked", "Blocked", "Done", "Done", "In progress"], BoardHtml.StatusTitles(english));
        Assert.Equal(["Виконано", "Виконано", "Заблоковано", "Заблоковано", "Нове"], BoardHtml.StatusTitles(ukrainian));
    }

    [Fact]
    public async Task HomePage_WithDescriptionFilter_ShowsOnlyTheBlockedStatus()
    {
        await using var session = await BoardSession.StartAsync();

        var html = await session.GetHtmlAsync("/?culture=uk&description=залежн");

        Assert.Equal(2, BoardHtml.RowCount(html));
        Assert.All(BoardHtml.StatusTitles(html), title => Assert.Equal("Заблоковано", title));
        Assert.All(BoardHtml.StatusDescriptions(html), description => Assert.Contains("залежність", description, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Board_CreateFormPost_AddsTheTaskAndRedirectsBack()
    {
        await using var session = await BoardSession.StartAsync();

        using var response = await session.PostFormAsync("/board/create", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["title"] = "Нова задача з форми",
            ["description"] = "Створено через HTML-форму",
            ["status"] = "InProgress",
            ["priority"] = "High",
            ["dueDate"] = "2026-12-20",
            ["returnUrl"] = "/?culture=uk"
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/?culture=uk", response.Headers.Location?.OriginalString);

        var html = await session.GetHtmlAsync("/?culture=uk");

        Assert.Contains("Нова задача з форми", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Board_CreateFormPost_WithoutTitle_ShowsTheLocalizedNotice()
    {
        await using var session = await BoardSession.StartAsync();

        using var response = await session.PostFormAsync("/board/create", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["title"] = "   ",
            ["returnUrl"] = "/?culture=uk"
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/?culture=uk&notice=TitleRequired", response.Headers.Location?.OriginalString);

        var html = await session.GetHtmlAsync("/?culture=uk&notice=TitleRequired");

        Assert.Contains("Введіть назву", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Board_StatusAndDeleteFormPosts_ChangeTheStore()
    {
        await using var session = await BoardSession.StartAsync();

        using var statusResponse = await session.PostFormAsync("/board/status", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["id"] = "3",
            ["status"] = "Done",
            ["returnUrl"] = "/?culture=en"
        });

        Assert.Equal(HttpStatusCode.Redirect, statusResponse.StatusCode);

        var done = await session.GetTasksAsync("en", filter: "status=Done");
        Assert.Equal(3, done.TotalCount);

        using var deleteResponse = await session.PostFormAsync("/board/delete", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["id"] = "4",
            ["returnUrl"] = "/?culture=en"
        });

        Assert.Equal(HttpStatusCode.Redirect, deleteResponse.StatusCode);

        var remaining = await session.GetTasksAsync("en");
        Assert.Equal(7, remaining.TotalCount);
    }

    [Fact]
    public async Task Board_CreateFormPost_WithForeignReturnUrl_RedirectsHome()
    {
        await using var session = await BoardSession.StartAsync();

        using var response = await session.PostFormAsync("/board/create", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["title"] = "Safe redirect",
            ["returnUrl"] = "https://example.invalid/steal"
        });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task HomePage_LanguageSwitchLink_KeepsFiltersAndReplacesTheCulture()
    {
        await using var session = await BoardSession.StartAsync();

        var html = await session.GetHtmlAsync("/?culture=en&search=report&sort=status");

        Assert.Contains("href=\"/?search=report&sort=status&culture=uk\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/?search=report&sort=status&culture=en\"", html, StringComparison.Ordinal);
    }
}
