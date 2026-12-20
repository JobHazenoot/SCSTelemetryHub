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

## License

SCS Telemetry Hub is licensed under the [MIT License](LICENSE).
