using System.Net.WebSockets;
using System.Text.Json;
using SCSTelemetryHub.Core;

namespace SCSTelemetryHub.Server;

internal sealed class TelemetryFrames(TelemetrySnapshotStore store)
{
    private readonly object _gate = new();
    private TelemetrySnapshot? _snapshot;
    private byte[] _payload = [];

    public ReadOnlyMemory<byte> Current()
    {
        lock (_gate)
        {
            var current = store.Current;
            if (!ReferenceEquals(current, _snapshot))
            {
                _payload = JsonSerializer.SerializeToUtf8Bytes(current, JsonSerializerOptions.Web);
                _snapshot = current;
            }
            return _payload;
        }
    }
}

internal static class TelemetryStream
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);

    public static async Task RunAsync(WebSocket socket, TelemetryFrames frames, CancellationToken stoppingToken)
    {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var closed = AwaitCloseAsync(socket, lifetime.Token);
        try
        {
            ReadOnlyMemory<byte> sent = default;
            long lastSend = 0;
            while (!closed.IsCompleted && socket.State == WebSocketState.Open)
            {
                var frame = frames.Current();
                long now = Environment.TickCount64;
                if (!frame.Equals(sent) || now - lastSend >= 1000)
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                    timeout.CancelAfter(TimeSpan.FromSeconds(5));
                    try { await socket.SendAsync(frame, WebSocketMessageType.Text, true, timeout.Token); }
                    catch (WebSocketException) when (socket.State == WebSocketState.CloseReceived) { break; }
                    sent = frame;
                    lastSend = now;
                }
                await Task.WhenAny(closed, Task.Delay(Interval, lifetime.Token));
                lifetime.Token.ThrowIfCancellationRequested();
            }

            var close = await closed;
            if (socket.State == WebSocketState.CloseReceived)
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(5));
                await socket.CloseOutputAsync(close.CloseStatus ?? WebSocketCloseStatus.NormalClosure, null, timeout.Token);
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException) { }
        finally
        {
            await lifetime.CancelAsync();
            try { await closed; }
            catch (OperationCanceledException) { }
            catch (WebSocketException) { }
        }
    }

    private static async Task<WebSocketReceiveResult> AwaitCloseAsync(WebSocket socket, CancellationToken token)
    {
        var buffer = new ArraySegment<byte>(new byte[1024]);
        WebSocketReceiveResult received;
        do { received = await socket.ReceiveAsync(buffer, token); }
        while (received.MessageType != WebSocketMessageType.Close);
        return received;
    }
}
