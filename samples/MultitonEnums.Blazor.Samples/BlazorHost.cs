using System.Globalization;
using Microsoft.AspNetCore.Localization;
using MultitonEnums.Blazor.Samples.Client;
using MultitonEnums.Blazor.Samples.Components;
using MultitonEnums.Blazor.Samples.Data;
using MultitonEnums.Blazor.Samples.Domain;
using MultitonEnums.Blazor.Samples.Endpoints;
using MultitonEnums.Blazor.Samples.Query;

namespace MultitonEnums.Blazor.Samples;

/// <summary>Builds the board without running it, so tests can host it on a random port.</summary>
public static class BlazorHost
{
    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddRazorComponents();

        // AddApplicationPart keeps controllers working when the host is built from another entry
        // assembly (for example, from an integration test process).
        builder.Services.AddControllers().AddApplicationPart(typeof(BlazorHost).Assembly);

        // `?culture=uk`, a cookie or Accept-Language decide the request culture; the API and the
        // localized values read it through CultureInfo.CurrentUICulture.
        builder.Services.AddOptions<RequestLocalizationOptions>().Configure(options =>
        {
            options.DefaultRequestCulture = new RequestCulture(Cultures.English);
            options.SupportedCultures =
            [
                CultureInfo.GetCultureInfo(Cultures.English),
                CultureInfo.GetCultureInfo(Cultures.Ukrainian)
            ];
            options.SupportedUICultures = options.SupportedCultures;
        });

        builder.Services.AddSingleton(_ => InMemoryTodoStore.WithSamples());
        builder.Services.AddScoped<TodoQueryService>();
        builder.Services.AddScoped<CultureState>();
        builder.Services.AddHttpClient();
        builder.Services.AddScoped<TasksApiClient>();

        var app = builder.Build();

        app.UseRequestLocalization();

        // `dotnet run` serves wwwroot; a host started from a folder without a web root (tests,
        // tools) has no CSS to serve and StaticFileMiddleware would only warn about it.
        if (!string.IsNullOrEmpty(app.Environment.WebRootPath) && Directory.Exists(app.Environment.WebRootPath))
        {
            app.UseStaticFiles();
        }

        app.UseAntiforgery();

        app.MapControllers();
        app.MapRazorComponents<App>();
        app.MapBoardEndpoints();

        return app;
    }
}
