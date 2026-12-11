using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.WebUtilities;
using MultitonEnums.Blazor.Samples;
using MultitonEnums.Blazor.Samples.Contracts;

namespace MultitonEnums.Blazor.Tests;

/// <summary>Hosts the board on a random port and talks to it over HTTP.</summary>
internal sealed class BoardSession : IAsyncDisposable
{
    private readonly WebApplication application;
    private readonly HttpClientHandler handler;

    private BoardSession(WebApplication application, HttpClientHandler handler, HttpClient client)
    {
        this.application = application;
        this.handler = handler;
        Client = client;
    }

    public HttpClient Client { get; }

    public static async Task<BoardSession> StartAsync()
    {
        var application = BlazorHost.Build(
        [
            "--Logging:LogLevel:Default=Warning",
            "--Logging:LogLevel:Microsoft=Warning"
        ]);
        application.Urls.Add("http://127.0.0.1:0");
        await application.StartAsync();

        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            CheckCertificateRevocationList = true
        };

        var client = new HttpClient(handler, disposeHandler: false)
        {
            BaseAddress = new Uri(application.Urls.First())
        };

        return new BoardSession(application, handler, client);
    }

    public async Task<TodoTaskPageDto> GetTasksAsync(
        string culture,
        string? filter = null,
        string? orderBy = null,
        int page = 1,
        int pageSize = 50)
    {
        var uri = QueryHelpers.AddQueryString("api/tasks", new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["culture"] = culture,
            ["filter"] = filter,
            ["orderBy"] = orderBy,
            ["page"] = page.ToString(CultureInfo.InvariantCulture),
            ["pageSize"] = pageSize.ToString(CultureInfo.InvariantCulture)
        });

        var result = await Client.GetFromJsonAsync<TodoTaskPageDto>(new Uri(uri, UriKind.Relative), CancellationToken.None);

        return result ?? throw new InvalidOperationException("The task page response body was empty.");
    }

    /// <summary>Fetches an HTML page and decodes the numeric entities the Razor encoder produces.</summary>
    public async Task<string> GetHtmlAsync(string path)
    {
        using var response = await Client.GetAsync(new Uri(path, UriKind.Relative), CancellationToken.None);
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(CancellationToken.None);
        return WebUtility.HtmlDecode(html);
    }

    public async Task<HttpResponseMessage> PostFormAsync(string path, IReadOnlyDictionary<string, string> fields)
    {
        using var content = new FormUrlEncodedContent(fields);
        return await Client.PostAsync(new Uri(path, UriKind.Relative), content, CancellationToken.None);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        handler.Dispose();
        await application.StopAsync();
        await application.DisposeAsync();
    }
}
