# SCS Telemetry Hub

SCS Telemetry Hub is an open-source telemetry server and dashboard for games
that expose the SCS Software Telemetry SDK. The project is being built from
scratch as a modern successor to legacy telemetry web servers.

> [!IMPORTANT]
> This is an unofficial community project. It is not affiliated with,
> endorsed by, or supported by SCS Software.

## Download

[Download the Windows x64 installer from GitHub Releases](https://github.com/JobHazenoot/SCSTelemetryHub/releases/latest).
The installer includes the .NET runtime.

## Status

The project is in its initial foundation phase. The repository currently
contains:

- a versioned shared-memory protocol;
- a native Windows x64 plugin for ETS2 and ATS;
- an ASP.NET Core server targeting .NET 10 LTS;
- REST health and telemetry endpoints;
- a WebSocket telemetry stream;
- unit tests and continuous integration.

Live snapshots include the dashboard fields and the official SDK output.
A profile with a configured vehicle is needed for the driving channels.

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

The Windows installer includes .NET. Installing and using the app on
Windows x64 does not require the .NET SDK, runtime or Visual Studio.

### Build tools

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

Download the [official SCS Telemetry SDK 1.17](https://modding.scssoft.com/wiki/Documentation/Engine/SDK/Telemetry)
and extract it into `external/scs-sdk`. The plugin build expects
`external/scs-sdk/include/scssdk_telemetry.h` and retains the SDK license
alongside the DLL. Use `SCS_SDK_ROOT` to configure another SDK location.
Build the native plugin from Visual Studio or with CMake:

```powershell
cmake --preset windows-x64
cmake --build --preset windows-x64-release
```

## Windows setup

Close ETS2 and ATS before installing. The English/Dutch setup installs the
tray app, the dashboard server and their .NET 10 runtimes. It adds a Start Menu
shortcut and installs the plugin in detected Steam games when the game folders
are writable. The installer reports the result separately for each game. A game
still running, an alternate location or a protected folder can be handled
afterward through the tray app. For a new installation, setup defaults to
**Install for all users** under Program Files and requests administrator
approval. Choose **Install for me only** to install under
`%LOCALAPPDATA%\Programs` without administrator approval. When updating an
existing installation, setup uses its current install mode.

Two optional setup tasks are available:

- **Start the tray app and telemetry server when I sign in to Windows** enables startup
  for your Windows account. The tray app starts in the background and starts
  the server in live mode. You can change this setting in the tray app.
- **Allow dashboards from other devices on my private local network** is
  available in the all-users installation. It enables network listening and
  creates an inbound Windows Firewall rule for the server executable on
  TCP port 5180, limited to the local subnet and the Private network profile.
  Leave it unchecked for dashboards on this PC only. To change it later,
  run setup again. The uninstaller removes the setup's firewall rule.

When updating, setup can close the installed tray app and server to replace
their files. On the final page, select **Open SCS Telemetry Hub** to reopen
the tray app.

The tray app checks GitHub Releases when it starts. Use **Check for updates…**
in its tray menu to check manually. When a newer installer is available,
the menu offers its download link.

To build the unsigned installer, first extract the SCS SDK as described above
and install [Inno Setup 6](https://jrsoftware.org/isinfo.php), then run:

```powershell
./installer/Build-Setup.ps1
```

The installer is written to `out/setup`. The uninstaller removes the app and
plugins originally installed by setup whose files still match. Game files and
tray settings are preserved.

Pushing a stable version tag such as `v0.1.5` runs the **Windows setup** workflow.
GitHub Actions uses the tag as the installer version and attaches the Windows
x64 installer to the corresponding GitHub release. Running the workflow
manually builds a downloadable Actions artifact for testing.

## Live telemetry on Windows

### From the system tray

Build the native Release plugin and the .NET solution, then launch
`src/SCSTelemetryHub.Tray/bin/Release/net10.0-windows/SCSTelemetryHub.Tray.exe`.
You can also select **SCSTelemetryHub.Tray** as the startup project in
Visual Studio. The build places the server and dashboard alongside the tray app.

- Use **Start server** and **Stop server** to control the local server.
  Select **Start in demo mode** before starting to test without a game.
- Use **Open dashboard** to open the dashboard picker in your default browser.
  **Copy URL** copies the picker address.
- The status window shows the detected ETS2 and ATS folders and whether
  each game is providing telemetry. Use **Choose folder…** for a manual override.
  Close the relevant game before installing or updating its plugin.
- Close the status window to keep the app in the system tray. Double-click
  the icon to reopen it. Use **Exit** in the tray menu to exit and stop
  the server started by the app.
- The tray app follows the Windows display language and falls back to English.
  Use the tray menu’s **Language** entry to select English or Dutch explicitly,
  then exit and reopen the app.

The tray app uses local port 5180. If you have an existing server running on
that port, stop it before starting a tray-managed server.

With private network access enabled in setup, run `ipconfig` on the PC to
find the IPv4 address of the active network adapter. On a device on the same
local network, open `http://<PC IPv4 address>:5180/dashboards.html`.
The tray app's **Copy URL** button copies the address for use on the PC itself.

### From the command line

1. Close ETS2 and ATS. Copy `scs-telemetry-hub.dll` from
   `out/build/windows-x64/native/SCSTelemetryHub.Plugin/Release` to each
   game's `bin/win_x64/plugins` folder. Create the folder if needed.
2. Start the server in live mode:

   ```powershell
   dotnet run --project src/SCSTelemetryHub.Server -- --urls http://localhost:5180
   ```

3. Start either game, acknowledge the SDK prompt if it appears, and load a
   profile with a vehicle. Open the [dashboard picker](http://localhost:5180/dashboards.html)
   or the [JSON snapshot](http://localhost:5180/api/v1/telemetry).
   Live snapshots show `simulated: false` and `game: 1` for ETS2 or `game: 2` for ATS.

### Full SDK output

The REST snapshot and WebSocket messages include an `sdk` object when the
updated plugin is connected:

- `channels` holds the official channel names and SDK units. Indexed channels
  have objects keyed by index, such as `sdk.channels["trailer.0.wheel.on_ground"]["0"]`.
- `configurations` holds the latest attributes per SDK configuration ID. This
  includes truck, trailers, controls, cargo jobs and game-specific jobs when sent.
  An empty object means the SDK cleared that configuration.
- `frame` contains the SDK's frame flags and clocks. Placement channels have
  `position` and `orientation` objects. Directions and angles retain SDK units.
- `events` holds up to the latest 128 gameplay events, each with its ID,
  sequence and SDK attributes. Use `sessionStartedUnixMicroseconds` and the
  event's `sequence` to deduplicate across snapshots. `eventSequence` is the
  latest event number. Gaps after reconnecting indicate events have aged out.

The plugin subscribes to all 109 documented SDK 1.17 channel definitions and
expands trailer channels up to the SDK limit. Channels are included when the
game supplies a value, including real zeroes and false values. The SDK
documentation in the download lists the meaning, unit and availability of
each value. The `vehicle` object still provides the original dashboard units.
Demo mode continues to supply the original simulated dashboard fields.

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

Open the [dashboard picker](http://localhost:5180/dashboards.html) and choose
the driving dashboard, compact phone view, tablet trip and job overview, or
telemetry monitor. Demo mode includes a freight job to preview the tablet view.
Each dashboard has a direct URL. With local network access enabled in setup,
choose **Open on another device** in the picker for the network address and
QR code. Different devices can use different dashboards for the same session.
The driving views and trip overview use kilometres in ETS2 and miles in ATS.
`/dashboard.html` redirects to `/dashboards/driving.html` for existing bookmarks.

The built-in dashboards use the tray app’s language preference from
`GET /api/v1/ui-language`. Refresh the page after changing that preference.
You can put your own HTML, CSS and JavaScript in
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
