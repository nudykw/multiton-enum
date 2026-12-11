using System.Globalization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using MultitonEnums.Blazor.Samples.Contracts;

namespace MultitonEnums.Blazor.Samples.Client;

/// <summary>
/// Calls the board API over HTTP for the Blazor UI. Every call carries the culture selected in the
/// request, so the server returns the localized value and applies the matching filter/collation.
/// </summary>
public sealed class TasksApiClient(IHttpClientFactory httpClientFactory, NavigationManager navigation)
{
    public async Task<TodoTaskPageDto> GetTasksAsync(TodoQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var uri = QueryHelpers.AddQueryString("api/tasks", new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["culture"] = query.Culture,
            ["filter"] = query.Filter,
            ["orderBy"] = query.OrderBy,
            ["page"] = query.Page.ToString(CultureInfo.InvariantCulture),
            ["pageSize"] = query.PageSize.ToString(CultureInfo.InvariantCulture)
        });

        using var client = CreateClient();
        using var response = await client.GetAsync(Relative(uri), cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);

        return await response.Content.ReadFromJsonAsync<TodoTaskPageDto>(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The task page response body was empty.");
    }

    public async Task<TodoOptionsDto> GetOptionsAsync(string culture, CancellationToken cancellationToken = default)
    {
        var uri = QueryHelpers.AddQueryString("api/tasks/options", "culture", culture);

        using var client = CreateClient();
        using var response = await client.GetAsync(Relative(uri), cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);

        return await response.Content.ReadFromJsonAsync<TodoOptionsDto>(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The task options response body was empty.");
    }

    public async Task<TodoTaskDto> CreateTaskAsync(
        SaveTodoTaskRequest request,
        string culture,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var uri = QueryHelpers.AddQueryString("api/tasks", "culture", culture);

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync(Relative(uri), request, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);

        return await response.Content.ReadFromJsonAsync<TodoTaskDto>(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The created task response body was empty.");
    }

    public async Task<TodoTaskDto> UpdateTaskAsync(
        int id,
        SaveTodoTaskRequest request,
        string culture,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var uri = QueryHelpers.AddQueryString($"api/tasks/{id}", "culture", culture);

        using var client = CreateClient();
        using var response = await client.PutAsJsonAsync(Relative(uri), request, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);

        return await response.Content.ReadFromJsonAsync<TodoTaskDto>(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The updated task response body was empty.");
    }

    public async Task<TodoTaskDto> AdvanceTaskAsync(int id, string culture, CancellationToken cancellationToken = default)
    {
        var uri = QueryHelpers.AddQueryString($"api/tasks/{id}/advance", "culture", culture);

        using var client = CreateClient();
        using var response = await client.PostAsync(Relative(uri), content: null, cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);

        return await response.Content.ReadFromJsonAsync<TodoTaskDto>(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The advanced task response body was empty.");
    }

    public async Task DeleteTaskAsync(int id, string culture, CancellationToken cancellationToken = default)
    {
        var uri = QueryHelpers.AddQueryString($"api/tasks/{id}", "culture", culture);

        using var client = CreateClient();
        using var response = await client.DeleteAsync(Relative(uri), cancellationToken).ConfigureAwait(false);
        await EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private HttpClient CreateClient()
    {
        var client = httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(navigation.BaseUri);
        return client;
    }

    private static Uri Relative(string path) => new(path, UriKind.Relative);

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var detail = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        throw new HttpRequestException(
            $"The API answered {(int)response.StatusCode} ({response.ReasonPhrase}): {detail}",
            inner: null,
            statusCode: response.StatusCode);
    }
}
