using System.Net.WebSockets;
using System.Text.Json;
using SCSTelemetryHub.Core;
using SCSTelemetryHub.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});
builder.Services.AddSingleton<TelemetrySnapshotStore>();
if (builder.Configuration.GetValue<bool>("Telemetry:Demo"))
{
    builder.Services.AddHostedService<DemoTelemetryService>();
}
else if (OperatingSystem.IsWindows())
{
    builder.Services.AddHostedService<LiveTelemetryService>();
}

var app = builder.Build();

if (Directory.Exists(app.Environment.WebRootPath))
{
    app.UseStaticFiles();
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

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTimeOffset.UtcNow
}));

app.MapGet("/api/v1/telemetry", (TelemetrySnapshotStore store) => Results.Ok(store.Current));

app.Map("/api/v1/stream", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    var store = context.RequestServices.GetRequiredService<TelemetrySnapshotStore>();
    using var socket = await context.WebSockets.AcceptWebSocketAsync();

    while (socket.State == WebSocketState.Open && !context.RequestAborted.IsCancellationRequested)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(store.Current, JsonSerializerOptions.Web);
        await socket.SendAsync(payload, WebSocketMessageType.Text, true, context.RequestAborted);
        await Task.Delay(TimeSpan.FromMilliseconds(100), context.RequestAborted);
    }
});

app.Run();

public partial class Program;
