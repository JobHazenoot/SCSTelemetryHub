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

## Guides

- [User guide](docs/user-guide.md) for installing and using SCS Telemetry Hub.
- [Dashboard development guide](docs/dashboard-guide.md) for building a dashboard, with a working HTML example.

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
- Node.js 24 to run the dashboard browser tests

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
shortcut and installs the plugin in detected Steam games with the permissions
of the account that started setup. The installer reports the result separately
for each game. If setup was started from an elevated process, open the tray app
normally from the Start menu to install the plugins. Game folders must be
writable by that Windows account. On a PC with User Account Control disabled,
use the tray app's plugin buttons to manage plugins in local game folders
without directory links or junctions. For a new installation, setup defaults to
**Install for all users** under Program Files and requests administrator
approval. Choose **Install for me only** to install under
`%LOCALAPPDATA%\Programs` without administrator approval. When updating an
existing installation, setup uses its current install mode.

Two optional setup tasks are available:

- **Start the tray app and telemetry server when I sign in to Windows** enables startup
  for your Windows account. Setup reads your current preference when updating.
  The tray app starts in the background and starts the server in live mode.
  You can change this setting in the tray app.
- **Allow dashboards from other devices on my private local network** is
  available in the all-users installation. It enables network listening and
  creates an inbound Windows Firewall rule for the server executable on
  TCP port 5180, limited to the local subnet and the Private network profile.
  Leave it unchecked for dashboards on this PC only. To change it later,
  run setup again. The uninstaller removes the setup's firewall rule.

When updating, setup can close the installed tray app and server to replace
their files, then restart what was running. If Windows startup is enabled,
setup starts both automatically. Otherwise, when neither was running, you can
select **Open SCS Telemetry Hub** on the final page to open the tray app.
An upgrade also preserves demo mode when the running server was using it.

The tray app checks GitHub Releases when it starts. Use **Check for updates…**
in its tray menu to check manually. When a newer installer is available,
the menu offers its download link.

To build the unsigned installer, first extract the SCS SDK as described above
and install [Inno Setup 6](https://jrsoftware.org/isinfo.php), then run:

```powershell
./installer/Build-Setup.ps1
```

The installer is written to `out/setup`. Setup and the tray app share a
per-user record of the plugins they install. If a game already has a
different unmanaged copy, use the tray app to review and confirm replacement.
For an all-users installation, close both games and use **Help →
Remove managed plugins** in the tray app before uninstalling. A per-user
uninstall attempts the same cleanup automatically. Cleanup checks that files
still match the versions installed by SCS Telemetry Hub.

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
- Use **Open dashboard** to open the Telemetry Overview in your default browser.
  The dashboard chooser lists the other views. When LAN access is enabled, it
  prioritizes addresses on network adapters with a gateway for use on phones
  and tablets.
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

The Telemetry Overview shows the connected game's telemetry API revision.
Hover over it for the SDK release, the plugin's target API, the negotiated
plugin API and the game's API revision included in the SDK headers. The game
patch version is a separate field. The built-in browser API is version `v1`.

The plugin subscribes to all 109 documented SDK 1.17 channel definitions and
expands trailer channels up to the SDK limit. Channels are included when the
game supplies a value, including real zeroes and false values. The SDK
documentation in the download lists the meaning, unit and availability of
each value. The `vehicle` object still provides the original dashboard units.
Demo mode continues to supply the original simulated dashboard fields.

### Local diagnostics

In the tray app settings, select **Diagnostics → Record game telemetry locally**.
Recording is off by default and the setting persists for your Windows account.
Install the updated game plugin once for each game. After that, switching
recording on or off takes effect during a running game within about a second.
Recording works with the dashboard server stopped.

Use **Open log folder** to find `ets2-telemetry.jsonl` and `ats-telemetry.jsonl`.
Each game keeps the active file and two rotated files of up to 4 MiB each.
The logs capture raw gameplay events and configuration changes, a sample of
channels and configurations when recording starts and every 30 seconds when
the game supplies frames, and rejected channel subscriptions. Records include
the game's API versions, a session identifier and a UTC timestamp in Unix
microseconds. Under heavy load or on a write failure, a `dropped` record
reports loss once the plugin can write again.

Log files stay in `%LOCALAPPDATA%\SCSTelemetryHub\logs` and are outside the
dashboard API. They may include vehicle position, license plates and job
details. Review the files before sharing them. An existing
`gameplay-events.jsonl` from an older plugin can be kept or deleted separately.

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

The tray app opens the [Telemetry overview](http://localhost:5180/dashboards/overview.html)
by default. Use the [dashboard picker](http://localhost:5180/dashboards.html) for the driving and phone views,
dedicated vehicle and trip views, the ten latest game events or the telemetry monitor.
Demo mode includes a freight job and sample events.
Each dashboard has a direct URL. With local network access enabled in setup,
choose **Open on another device** in the picker for the network address and
QR code. Use the same address for the dashboard and its WebSocket. The server
accepts loopback and its own IP addresses, and browser WebSockets must come
from the dashboard's origin. Different devices can use different dashboards for
the same session.
The dashboards follow the game's units where available.
`/dashboard.html` redirects to the Telemetry overview for existing bookmarks.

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
