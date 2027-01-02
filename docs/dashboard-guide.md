# Build a dashboard for SCS Telemetry Hub

The Hub serves your dashboard and telemetry from the same address. You can
start with a single HTML file and test it using a simulated ETS2 drive.
Demo mode and live telemetry use the same REST and WebSocket endpoints.

For installation instructions, see the [user guide](user-guide.md).

## Start with a working example

The [speed example](../dashboard/examples/speed.html) is a standalone HTML
page that displays speed, the left turn signal and the connection status.
It waits briefly after each REST request before sending the next one, so a
slow response does not cause requests to overlap.

Run these commands in PowerShell from the repository root. They start a
development server on port 5181, so you can keep a tray-managed server running
on port 5180.

```powershell
New-Item -ItemType Directory -Force src/SCSTelemetryHub.Server/wwwroot/custom | Out-Null
Copy-Item dashboard/examples/speed.html src/SCSTelemetryHub.Server/wwwroot/custom/speed.html
dotnet run --project src/SCSTelemetryHub.Server -- --Telemetry:Demo=true --urls http://127.0.0.1:5181
```

Open the [speed example](http://127.0.0.1:5181/custom/speed.html). The status
shows **Demo mode** and the speed changes as the simulation runs. Edit the
heading, styling or readouts in `wwwroot/custom/speed.html`, then reload the
page. Use the server's HTTP address to give the page access to the Hub API.

To test live data, stop the development server with **Ctrl+C** and run the
same command with `--Telemetry:Demo=false`. Start ETS2 or ATS with the Hub
plugin installed and load a vehicle.

## Choose an endpoint

| Endpoint | Use |
| --- | --- |
| `GET /api/v1/telemetry` | Read the current snapshot. You can also open this URL in the browser to inspect the JSON. |
| `WS /api/v1/stream` | Receive complete snapshots as telemetry changes. Each text message contains one JSON object. |
| `GET /api/v1/ui-language` | Read the selected language as `{"language":"en"}` or `{"language":"nl"}`. |
| `GET /api/v1/dashboard-addresses` | Find network addresses for the dashboard picker when the server listens on the LAN. |
| `GET /api/health` | Check whether the server is reachable. Check the telemetry snapshot for game connection status. |

Use relative paths such as `/api/v1/telemetry` and construct the WebSocket URL
from the page address. The same page then works on a phone using the PC's
LAN address. The browser WebSocket must use the page's origin, including host,
port and protocol.

## Read a snapshot

| Field | Meaning |
| --- | --- |
| `connected`, `paused`, `simulated` | Whether the game is providing telemetry, the game is paused or the data comes from demo mode. Handle transport errors separately. |
| `game` | `0` for unknown, `1` for ETS2 and `2` for ATS. |
| `sequence`, `timestamp` | The snapshot's sequence number and timestamp. The server can send the same snapshot in multiple WebSocket messages. |
| `vehicle` | Basic telemetry for a loaded vehicle. May be `null`. |
| `gameVersion`, `units` | The game patch version and unit preferences, when available. |
| `sdk.channels`, `sdk.configurations` | Extended channels and configuration groups. Availability depends on the game, vehicle, job and SDK. |
| `sdk.events`, `sdk.eventSequence` | Recent game events and the latest reported event number. These fields are optional. |

Within `vehicle`, `speedKph` is in km/h, `engineRpm` is in rpm and
`fuelPercent` ranges from 0 to 100. `gear` is 0 for neutral and negative for
reverse. `steering` ranges from −1 to +1, while `throttle` and `brake` range
from 0 to 1. `leftIndicator` and `rightIndicator` are booleans.

SDK channels use their own units. For example, `truck.navigation.distance`
is in metres, `truck.navigation.time` is in seconds and
`truck.navigation.speed.limit` is in m/s. Names with dots are literal keys.
Indexed channels use objects keyed by index, such as
`snapshot.sdk?.channels?.["trailer.0.wheel.on_ground"]?.["0"]`.

Convert units when displaying values. The bundled dashboards use the game's
preferences when available and fall back to defaults for each game. Use
`??` for unit preferences so an explicit `false` is preserved.

```js
const miles = snapshot.units?.miles ?? (snapshot.game === 2);
const kph = snapshot.vehicle?.speedKph;
const displaySpeed = Number.isFinite(kph)
    ? Math.abs(kph) * (miles ? 0.6213711922 : 1)
    : null;
```

Use `Number.isFinite()` before converting numeric values. Show a dash for
`null` or a missing field. For booleans, check whether the game reported
`true` or `false`. Avoid `|| 0` and `Boolean(value)` for missing telemetry
because they can present an unknown value as zero or off. Display text from
the game with `textContent`.

## Stream updates over WebSocket

In the speed example, replace the polling function and its call with this
snippet. Keep the existing `render` function.

```js
const url = new URL('/api/v1/stream', location.href);
url.protocol = location.protocol === 'https:' ? 'wss:' : 'ws:';
const socket = new WebSocket(url);

socket.addEventListener('message', ({ data }) => render(JSON.parse(data)));
socket.addEventListener('close', () => render(null));
```

For a dashboard that stays open throughout a drive, reconnect when the socket
closes and fall back to REST if messages stop arriving. The bundled
`subscribe` function implements this in [dashboard-ui.js](../src/SCSTelemetryHub.Server/wwwroot/assets/dashboard-ui.js).
Use the documented `/api/v1` endpoints for external integrations. The
JavaScript helper is part of the bundled dashboards.

## Read jobs and game events

The SDK can report a job under `sdk.configurations.job`, `car_job` or
`bus_job`. Read the attributes of the group the game actually reports. An
empty group means the game cleared that configuration. Older game versions
and other game modes can omit groups and fields.

Each event contains a `sequence`, an `id` and `attributes`. `sdk.events`
holds up to 128 recent events, so the same event can appear in several
snapshots. Deduplicate using the combination of `game`,
`sdk.sessionStartedUnixMicroseconds` and the event sequence number. Treat a
gap in the sequence as a sign that you may have missed events. The live API
keeps a rolling window. For troubleshooting, you can temporarily enable local
diagnostic logging.

Within `sdk`, `gameVersion` is the telemetry API revision reported by the
game and `apiVersion` is the negotiated plugin API version. Each encodes the
major version in the upper 16 bits and the minor version in the lower 16
bits. The top-level `gameVersion` is the game patch version. The Hub API
uses `/api/v1`.

## Test and serve your dashboard

- Test a genuine zero, a turn signal that is off, a missing value and a lost
  connection.
- Check a narrow screen and a tablet in landscape orientation. Make sure
  the main readouts remain legible with longer translations or miles as the
  display unit.
- Keep your source files outside the installation folder. To serve your
  dashboard from an installed Hub, copy the files to your own subfolder
  under `server/wwwroot` in the Hub installation directory. Open the page
  through the Hub, for example `http://127.0.0.1:5180/custom/speed.html`.
  On a phone, use the same path on the PC's LAN address.
- Open a custom dashboard by its direct URL. The built-in dashboard picker
  only lists its bundled views.
