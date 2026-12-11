using MultitonEnums.WebApi.Samples.Data;
using MultitonEnums.WebApi.Samples.Models;

namespace MultitonEnums.WebApi.Samples;

/// <summary>Builds the API without running it, so tests can host it on a random port.</summary>
public static class ApiHost
{
    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // AddApplicationPart keeps controllers working when the host is built from another
        // entry assembly (for example, from an integration test process).
        builder.Services.AddControllers().AddApplicationPart(typeof(ApiHost).Assembly);
        builder.Services.AddSingleton(_ => InMemoryDocuments.WithSamples());

        var app = builder.Build();

        app.MapControllers();

        app.MapGet("/", () => Results.Ok(new
        {
            service = "multiton-enum WebApi sample",
            statuses = DocumentStatus.All.Select(status => status.Name)
        }));

        return app;
    }
}
