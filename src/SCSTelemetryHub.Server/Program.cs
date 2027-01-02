using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting.Server;
using SCSTelemetryHub.Core;
using SCSTelemetryHub.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});
builder.Services.AddSingleton<TelemetrySnapshotStore>();
builder.Services.AddSingleton<TelemetryFrames>();
if (builder.Configuration.GetValue<bool>("Telemetry:Demo"))
{
    builder.Services.AddHostedService<DemoTelemetryService>();
}
else if (OperatingSystem.IsWindows())
{
    builder.Services.AddHostedService<LiveTelemetryService>();
}
if (builder.Configuration.GetValue<bool>("Telemetry:StopWithStdin"))
{
    builder.Services.AddHostedService<TrayShutdownService>();
}

var app = builder.Build();

app.Use(async (context, next) =>
{
    if (!DashboardRequest.HasLocalHost(context))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    await next(context);
});

if (Directory.Exists(app.Environment.WebRootPath))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = static context =>
            context.Context.Response.Headers.CacheControl = "no-cache"
    });
}

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});

app.MapGet("/", () => Results.Ok(new
{
    name = "SCS Telemetry Hub",
    description = "Unofficial telemetry server for SCS Software games",
    apiVersion = "v1"
}));

app.MapGet("/dashboard.html", (HttpContext context) => Results.LocalRedirect(
    "/dashboards/overview.html" + context.Request.QueryString));

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTimeOffset.UtcNow
}));

app.MapGet("/api/v1/telemetry", (TelemetrySnapshotStore store) => Results.Ok(store.Current));
app.MapGet("/api/v1/dashboard-addresses", (HttpContext context, IServer server) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(DashboardNetwork.GetUrls(context, server));
});
app.MapGet("/api/v1/ui-language", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new
    {
        language = UiLanguagePreference.Resolve(UiLanguagePreference.Read(), CultureInfo.CurrentUICulture)
    });
});

app.Map("/api/v1/stream", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    if (!DashboardRequest.HasSameOrigin(context.Request))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    var frames = context.RequestServices.GetRequiredService<TelemetryFrames>();
    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
        context.RequestAborted, app.Lifetime.ApplicationStopping);

    await TelemetryStream.RunAsync(socket, frames, cancellation.Token);
});

app.Run();

public partial class Program;
