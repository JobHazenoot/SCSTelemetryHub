using System.ComponentModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using SCSTelemetryHub.Core;

namespace SCSTelemetryHub.Server;

internal sealed partial class GameSessionInfo
{
    private const int LogTailSize = 4 * 1024 * 1024;
    private readonly Dictionary<GameId, Session> _sessions = new();
    private readonly int _sessionId = GetSessionId();

    public TelemetrySnapshot Enrich(TelemetrySnapshot snapshot)
    {
        if (!_sessions.TryGetValue(snapshot.Game, out var session))
        {
            session = new Session();
            _sessions.Add(snapshot.Game, session);
        }

        var tick = Environment.TickCount64;
        if (tick >= session.NextCheck)
        {
            session.NextCheck = tick + 3000;
            Refresh(snapshot.Game, session);
        }
        return snapshot with { GameVersion = session.Version, Units = session.Units };
    }

    private void Refresh(GameId game, Session session)
    {
        var (processName, directory) = game == GameId.AmericanTruckSimulator
            ? ("amtrucks", "American Truck Simulator")
            : ("eurotrucks2", "Euro Truck Simulator 2");
        var processes = Process.GetProcessesByName(processName);
        try
        {
            var process = processes.FirstOrDefault(candidate => candidate.SessionId == _sessionId);
            if (process is null) return;

            var started = process.StartTime.ToUniversalTime();
            if (session.Started != started)
            {
                session.Started = started;
                session.Units = null;
                session.LogModified = default;
                session.Version = null;
            }
            session.Version ??= TryReadVersion(process);

            var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (documents.Length > 0)
                RefreshLog(Path.Combine(documents, directory, "game.log.txt"), started, session);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            // The game can exit, or its files can become unavailable, between reads.
        }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }
    }

    private static void RefreshLog(string path, DateTime started, Session session)
    {
        var modified = File.GetLastWriteTimeUtc(path);
        if (modified == session.LogModified || modified < started.AddSeconds(-2)) return;

        using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (stream.Length > LogTailSize) stream.Seek(-LogTailSize, SeekOrigin.End);
        using var reader = new StreamReader(stream);
        if (stream.Position > 0) reader.ReadLine();
        session.Units = ReadUnits(reader, session.Units);
        session.LogModified = modified;
    }

    internal static string? ReadVersion(string executable)
    {
        var file = FileVersionInfo.GetVersionInfo(executable);
        return file.FileMajorPart > 0
            ? $"{file.FileMajorPart}.{file.FileMinorPart}.{file.FileBuildPart}.{file.FilePrivatePart}" : null;
    }

    private static string? TryReadVersion(Process process)
    {
        try { return process.MainModule?.FileName is { } executable ? ReadVersion(executable) : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }

    internal static GameUnits? ReadUnits(TextReader reader, GameUnits? previous = null)
    {
        var units = previous ?? new GameUnits();
        while (reader.ReadLine() is { } line)
        {
            var match = UnitSetting().Match(line);
            if (!match.Success) continue;

            var value = match.Groups[2].Value;
            units = match.Groups[1].Value switch
            {
                "mph" when value is "0" or "1" => units with { Miles = value == "1" },
                "gallon" when value is "0" or "1" => units with { Gallons = value == "1" },
                "fahrenheit" when value is "0" or "1" => units with { Fahrenheit = value == "1" },
                "pounds" when value is "kg" or "lb" or "lb_only" or "lb_short" =>
                    units with { Pounds = value != "kg" },
                _ => units
            };
        }
        return units == new GameUnits() ? null : units;
    }

    private static int GetSessionId()
    {
        using var process = Process.GetCurrentProcess();
        return process.SessionId;
    }

    [GeneratedRegex(@"^\d+:\d{2}:\d{2}\.\d+\s+: uset g_(mph|gallon|fahrenheit|pounds) ""([^""]+)""\s*$")]
    private static partial Regex UnitSetting();

    private sealed class Session
    {
        public long NextCheck { get; set; }
        public DateTime Started { get; set; }
        public DateTime LogModified { get; set; }
        public string? Version { get; set; }
        public GameUnits? Units { get; set; }
    }
}
