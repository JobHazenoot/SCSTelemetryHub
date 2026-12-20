# Architecture

## Design goals

- Keep all game-process work bounded, deterministic, and allocation-free.
- Keep the native plugin independent from HTTP, JSON, and user-interface code.
- Version the binary boundary before adding the full telemetry schema.
- Preserve compatibility within a protocol major version.
- Represent vehicles generically so trucks, cars, and buses can coexist.
- Treat gameplay events as an ordered stream instead of snapshot properties.
- Allow the server and dashboard to evolve independently from the plugin.

## Components

### Native plugin

The C++ plugin subscribes to official SCS SDK channels and events. It writes
the latest state to a double-buffered shared-memory snapshot and appends
one-shot gameplay events to a bounded ring buffer. It never performs network
or file-system work from an SDK callback.

### Shared-memory protocol

Every mapping starts with a fixed header containing a magic value, protocol
version, structure sizes, sequence number, timestamp, and capability flags.
Readers must validate the header before accessing the snapshot.

The initial Windows mapping name is `Local\\SCSTelemetryHub.v1`.

### Server

The ASP.NET Core server owns the public API. A background service will read
validated snapshots, map native values to the public model, retain events,
and broadcast updates with backpressure.

### Dashboard

The dashboard will be a TypeScript PWA served by the server. It will consume
REST for configuration and WebSocket messages for live data.

## Compatibility

The first-party API lives under `/api/v1`. A separate compatibility adapter
may later expose the legacy Funbit JSON shape without constraining the new
domain model.
