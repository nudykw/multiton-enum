using System.Globalization;
using MultitonEnums.Blazor.Samples.Data;
using MultitonEnums.Blazor.Samples.Domain;

namespace MultitonEnums.Blazor.Samples.Endpoints;

/// <summary>
/// HTML form endpoints of the server-rendered board. They mutate the store and redirect back to the
/// list, so the page works without JavaScript and without the Blazor client script.
/// </summary>
/// <remarks>
/// These endpoints intentionally read the form manually instead of using <c>[FromForm]</c>: minimal
/// API form binding enables antiforgery validation, and the sample posts from plain HTML forms.
/// A production board should add a token and validate it.
/// </remarks>
public static class BoardEndpoints
{
    private const string ReturnUrlField = "returnUrl";
    private const string TitleRequiredNotice = "TitleRequired";

    public static IEndpointRouteBuilder MapBoardEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/board");

        group.MapPost("/create", CreateAsync);
        group.MapPost("/advance", AdvanceAsync);
        group.MapPost("/status", ChangeStatusAsync);
        group.MapPost("/delete", DeleteAsync);

        return endpoints;
    }

    private static async Task<IResult> CreateAsync(HttpRequest request, InMemoryTodoStore store)
    {
        var form = await request.ReadFormAsync().ConfigureAwait(false);
        var returnUrl = ResolveReturnUrl(form);
        var title = form["title"].ToString().Trim();

        if (title.Length == 0)
        {
            return Results.Redirect(AppendNotice(returnUrl, TitleRequiredNotice));
        }

        var status = TodoStatus.TryFromName(form["status"].ToString(), out var parsedStatus)
            ? parsedStatus
            : TodoStatus.New;

        var priority = TodoPriority.TryFromName(form["priority"].ToString(), out var parsedPriority)
            ? parsedPriority
            : TodoPriority.Normal;

        var dueDate = DateOnly.TryParse(
            form["dueDate"].ToString(),
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsedDueDate)
            ? parsedDueDate
            : (DateOnly?)null;

        store.Add(title, form["description"].ToString().Trim(), status, priority, dueDate);

        return Results.Redirect(returnUrl);
    }

    private static async Task<IResult> AdvanceAsync(HttpRequest request, InMemoryTodoStore store)
    {
        var form = await request.ReadFormAsync().ConfigureAwait(false);
        var returnUrl = ResolveReturnUrl(form);

        if (TryReadId(form, out var id) && store.Find(id) is { } task)
        {
            var next = task.Status.Match(
                _ => TodoStatus.InProgress,
                _ => TodoStatus.Done,
                _ => TodoStatus.InProgress,
                _ => TodoStatus.Done);

            store.Update(id, task.Title, task.Description, next, task.Priority, task.DueDate);
        }

        return Results.Redirect(returnUrl);
    }

    private static async Task<IResult> ChangeStatusAsync(HttpRequest request, InMemoryTodoStore store)
    {
        var form = await request.ReadFormAsync().ConfigureAwait(false);
        var returnUrl = ResolveReturnUrl(form);

        if (TryReadId(form, out var id)
            && store.Find(id) is { } task
            && TodoStatus.TryFromName(form["status"].ToString(), out var status))
        {
            store.Update(id, task.Title, task.Description, status, task.Priority, task.DueDate);
        }

        return Results.Redirect(returnUrl);
    }

    private static async Task<IResult> DeleteAsync(HttpRequest request, InMemoryTodoStore store)
    {
        var form = await request.ReadFormAsync().ConfigureAwait(false);
        var returnUrl = ResolveReturnUrl(form);

        if (TryReadId(form, out var id))
        {
            store.Delete(id);
        }

        return Results.Redirect(returnUrl);
    }

    private static bool TryReadId(IFormCollection form, out int id) =>
        int.TryParse(form["id"].ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id);

    private static string ResolveReturnUrl(IFormCollection form)
    {
        var candidate = form[ReturnUrlField].ToString();
        return IsLocalUrl(candidate) ? candidate : "/";
    }

    private static bool IsLocalUrl(string? url) =>
        !string.IsNullOrEmpty(url)
        && url[0] == '/'
        && (url.Length == 1 || url[1] != '/');

    private static string AppendNotice(string returnUrl, string notice) =>
        returnUrl.Contains('?', StringComparison.Ordinal)
            ? $"{returnUrl}&notice={Uri.EscapeDataString(notice)}"
            : $"{returnUrl}?notice={Uri.EscapeDataString(notice)}";
}
