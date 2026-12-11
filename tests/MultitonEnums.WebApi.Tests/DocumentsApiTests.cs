using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using MultitonEnums.WebApi.Samples;
using MultitonEnums.WebApi.Samples.Data;
using MultitonEnums.WebApi.Samples.Models;

namespace MultitonEnums.WebApi.Tests;

public sealed class DocumentsApiTests
{
    [Fact]
    public async Task GetDocuments_WithGridifyFilterByName_ReturnsOnlyMatching()
    {
        await using var session = await ApiSession.StartAsync();

        var documents = await session.Client.GetFromJsonAsync<List<DocumentDto>>("/documents?filter=status=Approved", CancellationToken.None);

        Assert.NotNull(documents);
        Assert.NotEmpty(documents);
        Assert.All(documents, document => Assert.Equal(DocumentStatus.Approved, document.Status));
    }

    [Fact]
    public async Task GetDocuments_WithGridifyFilterByNumber_ReturnsOnlyMatching()
    {
        await using var session = await ApiSession.StartAsync();

        var documents = await session.Client.GetFromJsonAsync<List<DocumentDto>>("/documents?filter=status=2", CancellationToken.None);

        Assert.NotNull(documents);
        Assert.NotEmpty(documents);
        Assert.All(documents, document => Assert.Equal(DocumentStatus.Approved, document.Status));
    }

    [Fact]
    public async Task GetDocuments_WithGridifyOrderBy_OrdersByMemberValue()
    {
        await using var session = await ApiSession.StartAsync();

        var documents = await session.Client.GetFromJsonAsync<List<DocumentDto>>("/documents?orderBy=status", CancellationToken.None);

        Assert.NotNull(documents);
        Assert.Equal(
            [DocumentStatus.Draft, DocumentStatus.Approved, DocumentStatus.Rejected],
            documents.Select(document => document.Status));
    }

    [Fact]
    public async Task GetByStatus_WithQueryStringName_BindsTheMember()
    {
        await using var session = await ApiSession.StartAsync();

        var documents = await session.Client.GetFromJsonAsync<List<DocumentDto>>("/documents/by-status?status=Approved", CancellationToken.None);

        Assert.NotNull(documents);
        Assert.NotEmpty(documents);
        Assert.All(documents, document => Assert.Equal(DocumentStatus.Approved, document.Status));
    }

    [Fact]
    public async Task PostDocument_WithJsonName_ReturnsCreatedWithTheTextualStatus()
    {
        await using var session = await ApiSession.StartAsync();

        var response = await session.Client.PostAsJsonAsync(
            "/documents",
            new { Title = "Created via JSON", Status = "Approved" },
            CancellationToken.None);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<DocumentDto>(CancellationToken.None);

        Assert.NotNull(created);
        Assert.Equal(DocumentStatus.Approved, created.Status);
        Assert.Contains("\"Approved\"", await response.Content.ReadAsStringAsync(CancellationToken.None), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetActions_ForApprovedDocument_ReturnsArchiveAction()
    {
        await using var session = await ApiSession.StartAsync();

        var actions = await session.Client.GetFromJsonAsync<List<string>>("/documents/2/actions", CancellationToken.None);

        Assert.NotNull(actions);
        Assert.Contains("archive", actions);
    }

    private sealed class ApiSession : IAsyncDisposable
    {
        private readonly WebApplication application;

        private ApiSession(WebApplication application, HttpClient client)
        {
            this.application = application;
            Client = client;
        }

        public HttpClient Client { get; }

        public static async Task<ApiSession> StartAsync()
        {
            var application = ApiHost.Build([]);
            application.Urls.Add("http://127.0.0.1:0");
            await application.StartAsync();

            return new ApiSession(application, new HttpClient { BaseAddress = new Uri(application.Urls.First()) });
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await application.StopAsync();
            await application.DisposeAsync();
        }
    }
}
