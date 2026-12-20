# SCS Telemetry Hub

SCS Telemetry Hub is an open-source telemetry server and dashboard for games
that expose the SCS Software Telemetry SDK. The project is being built from
scratch as a modern successor to legacy telemetry web servers.

> [!IMPORTANT]
> This is an unofficial community project. It is not affiliated with,
> endorsed by, or supported by SCS Software.

## Status

The project is in its initial foundation phase. The repository currently
contains:

- a versioned shared-memory protocol;
- a native C++ plugin scaffold;
- an ASP.NET Core server targeting .NET 10 LTS;
- REST health and telemetry endpoints;
- a WebSocket telemetry stream;
- unit tests and continuous integration.

The native scaffold is not yet a loadable SCS telemetry plugin. Integration
with the official SDK is the next milestone.

## Architecture

```text
ETS2 / ATS
    -> native C++ telemetry plugin
    -> versioned shared memory
    -> ASP.NET Core server
    -> REST / WebSocket
    -> browser dashboard and external clients
```

See [docs/architecture.md](docs/architecture.md) for the design principles.

## Requirements

- Visual Studio 2026 with ASP.NET and C++ desktop workloads
- .NET 11 SDK (the applications target .NET 10)
- CMake support for Visual Studio
- Node.js LTS later, when the dashboard implementation starts

## Build

```powershell
dotnet restore SCSTelemetryHub.slnx
dotnet build SCSTelemetryHub.slnx --configuration Release
dotnet test SCSTelemetryHub.slnx --configuration Release
```

Configure the native scaffold from Visual Studio or with CMake:

```powershell
cmake --preset windows-x64
cmake --build --preset windows-x64-release
```

## Run

```powershell
dotnet run --project src/SCSTelemetryHub.Server
```

Initial endpoints:

- `GET /`
- `GET /api/health`
- `GET /api/v1/telemetry`
- `WS /api/v1/stream`

## Dashboard development with demo telemetry

Start the server from the repository root with demo mode enabled:

```powershell
dotnet run --project src/SCSTelemetryHub.Server -- --Telemetry:Demo=true --urls http://localhost:5180
```

In Visual Studio, you can also set `Telemetry__Demo=true` as an environment
variable in the server's debug profile. Demo mode is off by default.

Open [the demo dashboard](http://localhost:5180/dashboard.html) to see the
live stream. You can put your own HTML, CSS and JavaScript in
`src/SCSTelemetryHub.Server/wwwroot`. Serving these files from the same
origin lets the page use the API directly:

```javascript
const snapshot = await fetch('/api/v1/telemetry').then(response => response.json());
console.log(snapshot.vehicle?.speedKph);

const streamUrl = new URL('/api/v1/stream', location.href);
streamUrl.protocol = location.protocol === 'https:' ? 'wss:' : 'ws:';
const stream = new WebSocket(streamUrl);
stream.onmessage = ({ data }) => console.log(JSON.parse(data).vehicle);
```

Both endpoints return the same snapshot format. In demo mode, `simulated`
is true and `vehicle` contains speed in km/h, engine RPM, gear (0 for
neutral), fuel level (0–100), steering (−1 left to +1 right), throttle and
brake (0–1), and the blinking left and right indicators. The simulated
ETS2 drive repeats every 40 seconds. With demo mode off, the current server
returns a disconnected snapshot with `simulated: false` and `vehicle: null`.

## License

SCS Telemetry Hub is licensed under the [MIT License](LICENSE).
