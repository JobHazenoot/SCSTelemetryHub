# Architecture

## Design goals

- Keep the game-process workload small and keep networking in the server.
- Keep the native plugin independent from HTTP, JSON, and user-interface code.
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
frame end and skips the write if the server is reading. SDK callbacks
perform no network or disk I/O.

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

### Server

The ASP.NET Core server owns the public API. A background service polls the
game mappings and publishes validated snapshots to the shared store. If both
games are connected, the server prefers an unpaused game, then the freshest
snapshot. The server reports disconnected if no recent snapshot is available.
Demo mode fills the same store with simulated snapshots instead.

### Dashboard

The dashboard will be a TypeScript PWA served by the server. It will consume
REST for configuration and WebSocket messages for live data.

## Compatibility

The first-party API lives under `/api/v1`. A separate compatibility adapter
may later expose the legacy Funbit JSON shape without constraining the new
domain model.
