using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;

using static SCSTelemetryHub.Tray.UiLanguage;

namespace SCSTelemetryHub.Tray;

internal sealed record ServerSnapshot(
    [property: JsonRequired] int Game,
    [property: JsonRequired] bool Connected,
    bool Paused,
    [property: JsonRequired] bool Simulated,
    JsonElement? Vehicle);

internal sealed class ServerProcess : IDisposable
{
    private const int Port = 5180;
    public const string DashboardUrl = "http://127.0.0.1:5180/dashboards/overview.html";
    private readonly HttpClient _client = new()
    {
        BaseAddress = new Uri("http://127.0.0.1:5180"),
        Timeout = TimeSpan.FromSeconds(2)
    };
    private readonly Queue<string> _output = new();
    private Process? _process;

    public bool IsOwned => _process is { HasExited: false };
    public string? ExitMessage { get; private set; }

    public void Start(bool demo)
    {
        if (IsOwned) return;
        ReadExit();
        ExitMessage = null;
        bool allowLan = File.Exists(Path.Combine(AppContext.BaseDirectory, "lan-enabled"));
        if (PortIsOccupied(allowLan ? IPAddress.Any : IPAddress.Loopback))
            throw new InvalidOperationException(T("PortBusy", Port));

        string directory = Path.Combine(AppContext.BaseDirectory, "server");
        string executable = Path.Combine(directory, "SCSTelemetryHub.Server.exe");
        if (!File.Exists(executable))
            throw new FileNotFoundException(T("MissingServer"), executable);

        var startInfo = new ProcessStartInfo(executable)
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add("--urls");
        startInfo.ArgumentList.Add(allowLan ? $"http://0.0.0.0:{Port}" : $"http://127.0.0.1:{Port}");
        startInfo.ArgumentList.Add($"--Telemetry:Demo={demo.ToString().ToLowerInvariant()}");
        startInfo.ArgumentList.Add("--Telemetry:StopWithStdin=true");

        lock (_output) _output.Clear();
        var process = new Process { StartInfo = startInfo };
        process.OutputDataReceived += CaptureOutput;
        process.ErrorDataReceived += CaptureOutput;
        try
        {
            process.Start();
            _process = process;
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }
        catch
        {
            if (_process == process) process.StandardInput.Close();
            _process = null;
            process.Dispose();
            throw;
        }
    }

    public async Task StopAsync()
    {
        var process = _process;
        if (process is null) return;
        try
        {
            if (!process.HasExited)
            {
                process.StandardInput.Close();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                try
                {
                    await process.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException) when (timeout.IsCancellationRequested)
                {
                    if (!process.HasExited)
                    {
                        try { process.Kill(); }
                        catch (InvalidOperationException) when (process.HasExited) { }
                    }
                    await process.WaitForExitAsync();
                }
            }
        }
        finally
        {
            _process = null;
            process.Dispose();
        }
    }

    public async Task<ServerSnapshot?> ReadSnapshotAsync()
    {
        try
        {
            return await _client.GetFromJsonAsync<ServerSnapshot>("/api/v1/telemetry");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            return null;
        }
    }

    public void ReadExit()
    {
        if (_process is not { HasExited: true } process) return;
        lock (_output)
        {
            string details = string.Join(Environment.NewLine, _output);
            ExitMessage = T("ServerExited", process.ExitCode);
            if (details.Length > 0) ExitMessage += Environment.NewLine + details;
        }
        _process = null;
        process.Dispose();
    }

    private static bool PortIsOccupied(IPAddress address) =>
        IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(endpoint =>
            endpoint.Port == Port && endpoint.AddressFamily == AddressFamily.InterNetwork &&
            (address.Equals(IPAddress.Any) || endpoint.Address.Equals(IPAddress.Any) || endpoint.Address.Equals(address)));

    private void CaptureOutput(object sender, DataReceivedEventArgs args)
    {
        if (string.IsNullOrWhiteSpace(args.Data)) return;
        lock (_output)
        {
            _output.Enqueue(args.Data);
            if (_output.Count > 10) _output.Dequeue();
        }
    }

    public void Dispose()
    {
        _process?.Dispose();
        _client.Dispose();
    }
}
