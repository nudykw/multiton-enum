using System.Net;
using System.Net.Http.Json;
using MultitonEnums.Blazor.Samples.Contracts;

namespace MultitonEnums.Blazor.Tests;

public sealed class BoardApiTests
{
    [Fact]
    public async Task GetTasks_WithEnglishCulture_ReturnsEnglishStatusTitles()
    {
        await using var session = await BoardSession.StartAsync();

        var page = await session.GetTasksAsync("en");

        Assert.Equal(8, page.TotalCount);
        Assert.Contains("Done", page.Items.Select(task => task.StatusTitle));
        Assert.Contains("In progress", page.Items.Select(task => task.StatusTitle));
        Assert.DoesNotContain(page.Items, task => task.StatusTitle.Any(character => character > '\u007f'));
    }

    [Fact]
    public async Task GetTasks_WithUkrainianCulture_ReturnsUkrainianStatusTitles()
    {
        await using var session = await BoardSession.StartAsync();

        var page = await session.GetTasksAsync("uk");

        Assert.Equal(8, page.TotalCount);
        Assert.Contains("Виконано", page.Items.Select(task => task.StatusTitle));
        Assert.Contains("У роботі", page.Items.Select(task => task.StatusTitle));
        Assert.All(page.Items, task => Assert.False(string.IsNullOrWhiteSpace(task.StatusDescription)));
    }

    [Fact]
    public async Task GetTasks_FilteredByLocalizedStatus_OnlyMatchesTheSelectedLanguage()
    {
        await using var session = await BoardSession.StartAsync();

        var english = await session.GetTasksAsync("en", filter: "status=Done");
        var ukrainianWithEnglishValue = await session.GetTasksAsync("uk", filter: "status=Done");
        var ukrainian = await session.GetTasksAsync("uk", filter: "status=Виконано");

        Assert.Equal(2, english.TotalCount);
        Assert.All(english.Items, task => Assert.Equal("Done", task.StatusName));
        Assert.Equal(0, ukrainianWithEnglishValue.TotalCount);
        Assert.Equal(2, ukrainian.TotalCount);
        Assert.All(ukrainian.Items, task => Assert.Equal("Виконано", task.StatusTitle));
    }

    [Fact]
    public async Task GetTasks_FilteredByStatusDescription_SearchesTheLocalizedDescription()
    {
        await using var session = await BoardSession.StartAsync();

        var english = await session.GetTasksAsync("en", filter: "statusDescription=*depend");
        var ukrainian = await session.GetTasksAsync("uk", filter: "statusDescription=*залежн");
        var wrongLanguage = await session.GetTasksAsync("en", filter: "statusDescription=*залежн");

        Assert.Equal(2, english.TotalCount);
        Assert.All(english.Items, task => Assert.Equal("Blocked", task.StatusName));
        Assert.Equal(2, ukrainian.TotalCount);
        Assert.All(ukrainian.Items, task => Assert.Equal("Заблоковано", task.StatusTitle));
        Assert.Equal(0, wrongLanguage.TotalCount);
    }

    [Fact]
    public async Task GetTasks_OrderedByStatus_UsesTheAlphabetOfTheRequestedCulture()
    {
        await using var session = await BoardSession.StartAsync();

        var english = await session.GetTasksAsync("en", orderBy: "status");
        var ukrainian = await session.GetTasksAsync("uk", orderBy: "status");

        Assert.Equal(
            ["Blocked", "Blocked", "Done", "Done", "In progress", "In progress", "New", "New"],
            english.Items.Select(task => task.StatusTitle));

        Assert.Equal(
            ["Виконано", "Виконано", "Заблоковано", "Заблоковано", "Нове", "Нове", "У роботі", "У роботі"],
            ukrainian.Items.Select(task => task.StatusTitle));
    }

    [Fact]
    public async Task GetTasks_WithPaging_ReturnsTheRequestedPageAndTheTotalCount()
    {
        await using var session = await BoardSession.StartAsync();

        var first = await session.GetTasksAsync("en", page: 1, pageSize: 3);
        var last = await session.GetTasksAsync("en", page: 3, pageSize: 3);

        Assert.Equal(8, first.TotalCount);
        Assert.Equal(3, first.Items.Count);
        Assert.Equal(2, last.Items.Count);
    }

    [Fact]
    public async Task GetOptions_WithUkrainianCulture_ReturnsLocalizedTitlesAndDescriptions()
    {
        await using var session = await BoardSession.StartAsync();

        using var response = await session.Client.GetAsync(new Uri("api/tasks/options?culture=uk", UriKind.Relative), CancellationToken.None);
        response.EnsureSuccessStatusCode();

        var options = await response.Content.ReadFromJsonAsync<TodoOptionsDto>(CancellationToken.None)
            ?? throw new InvalidOperationException("The options response body was empty.");

        var blocked = Assert.Single(options.Statuses, option => option.Name == "Blocked");
        Assert.Equal("Заблоковано", blocked.Title);
        Assert.Contains("залежність", blocked.Description, StringComparison.Ordinal);
        Assert.All(options.Priorities, priority => Assert.Equal(string.Empty, priority.Description));
    }

    [Fact]
    public async Task GetOptions_WithoutCultureParameter_UsesAcceptLanguage()
    {
        await using var session = await BoardSession.StartAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("api/tasks/options", UriKind.Relative));
        request.Headers.AcceptLanguage.ParseAdd("uk-UA");

        using var response = await session.Client.SendAsync(request, CancellationToken.None);
        response.EnsureSuccessStatusCode();

        var options = await response.Content.ReadFromJsonAsync<TodoOptionsDto>(CancellationToken.None)
            ?? throw new InvalidOperationException("The options response body was empty.");

        Assert.Contains(options.Statuses, option => option.Title == "Заблоковано");
    }

    [Fact]
    public async Task PostTask_WithJsonStatusName_CreatesALocalizedTask()
    {
        await using var session = await BoardSession.StartAsync();

        using var response = await session.Client.PostAsJsonAsync(
            new Uri("api/tasks?culture=uk", UriKind.Relative),
            new { title = "Task from JSON", status = "InProgress", priority = "High", dueDate = "2026-12-20" },
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<TodoTaskDto>(CancellationToken.None)
            ?? throw new InvalidOperationException("The created task response body was empty.");

        Assert.Equal("У роботі", created.StatusTitle);
        Assert.Equal("Високий", created.PriorityTitle);

        var page = await session.GetTasksAsync("uk", filter: "title=*Task from JSON");

        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task AdvanceTask_MovesTheTaskThroughTheWorkflow()
    {
        await using var session = await BoardSession.StartAsync();

        var advanced = await PostForTaskAsync(session, "api/tasks/2/advance?culture=en");
        var completed = await PostForTaskAsync(session, "api/tasks/2/advance?culture=en");

        Assert.Equal("InProgress", advanced.StatusName);
        Assert.Equal("Done", completed.StatusName);
    }

    [Fact]
    public async Task GetTasks_WithUnknownFilterField_ReturnsBadRequest()
    {
        await using var session = await BoardSession.StartAsync();

        using var response = await session.Client.GetAsync(
            new Uri("api/tasks?culture=en&filter=unknown=1", UriKind.Relative),
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetTasks_WithUnknownOrderByField_ReturnsBadRequest()
    {
        await using var session = await BoardSession.StartAsync();

        using var response = await session.Client.GetAsync(
            new Uri("api/tasks?culture=en&orderBy=unknown", UriKind.Relative),
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<TodoTaskDto> PostForTaskAsync(BoardSession session, string path)
    {
        using var response = await session.Client.PostAsync(new Uri(path, UriKind.Relative), content: null, CancellationToken.None);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TodoTaskDto>(CancellationToken.None)
            ?? throw new InvalidOperationException("The task response body was empty.");
    }
}
