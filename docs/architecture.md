# Architecture

## Design goals

- Keep the game-process workload small and keep networking in the server.
- Keep HTTP and dashboard code out of the native plugin.
- Version the binary boundary before adding the full telemetry schema.
- Preserve compatibility within a protocol major version.
- Represent vehicles generically so trucks, cars, and buses can coexist.
- Treat gameplay events as an ordered stream instead of snapshot properties.
- Allow the server and dashboard to evolve independently from the plugin.

## Components

### Native plugin

The C++ plugin subscribes to the SDK 1.17 channel catalog, plus configuration,
gameplay and frame events. Indexed subscriptions follow runtime wheel and
selector counts. The plugin assembles a snapshot roughly every 100 ms at
frame end and skips the write if the server is reading. The native plugin
publishes the binary vehicle data and the extended SDK JSON over shared memory.
Optional local diagnostics use a bounded queue and a worker for filesystem I/O.
The worker watches the per-user setting and rotates the game-specific logs.

### Shared-memory protocol

Every mapping starts with a fixed header containing a magic value, protocol
version, structure sizes, sequence number, timestamp, and capability flags.
Readers must validate the header before accessing the snapshot.

ETS2 uses `Local\SCSTelemetryHub.v1.ets2` and ATS uses
`Local\SCSTelemetryHub.v1.ats`. Each has a named mutex with a `.lock`
suffix so the server can copy a complete snapshot before interpreting it.
Protocol 1.1 appends a length-prefixed UTF-8 JSON object after the fixed vehicle
snapshot. The server validates the length before reading. The existing binary
prefix allows the server to read basic snapshots from older plugins.
Protocol 1.2 adds per-field availability flags to the existing binary snapshot.
The API returns `null` for unknown vehicle values. For earlier plugins,
the server uses available SDK channels to distinguish reported zeroes and false
values from defaults in the binary snapshot.

### Server

The ASP.NET Core server owns the public API. A background service polls the
game mappings and publishes validated snapshots to the shared store. If both
games are connected, the server prefers an unpaused game. If both have the
same pause state, it keeps the current game and uses the freshest snapshot
only for the initial selection. The server reports disconnected if no recent
snapshot is available. Demo mode fills the same store with simulated snapshots.

WebSocket clients share one serialized payload per snapshot. The server
resends the current frame once a second during idle periods and acknowledges
a client's close frame. The HTTP host must match the local listener, and
browser WebSocket connections must originate from that dashboard origin.

### Dashboard

The server serves HTML, CSS and JavaScript modules directly from `wwwroot`.
The Telemetry Overview is the default view. The chooser also links to the
driving, phone, trip, vehicle, events and telemetry views. The browser uses
the WebSocket for live updates and falls back to REST polling.

For World of Trucks contracts, the browser can store a manually entered
deadline locally. If a new game session reports the same contract details,
the user can confirm that the original timer should resume.

## Compatibility

The first-party API lives under `/api/v1`. A separate compatibility adapter
may later expose the legacy Funbit JSON shape without constraining the new
domain model.
