# Dashboard

The bundled dashboards are in [the server's web root](../src/SCSTelemetryHub.Server/wwwroot).
Open `/dashboards.html` to choose a view or `/dashboards/overview.html` for the
default Telemetry Overview. The views share styles, translations and stream
handling in `wwwroot/assets`.

The [dashboard development guide](../docs/dashboard-guide.md) starts with the
[standalone speed example](examples/speed.html) and covers demo mode, the
telemetry API and how to show missing values. The demo uses the same REST
snapshot and WebSocket stream as live telemetry.

The browser tests in [tests/dashboard](../tests/dashboard) start a temporary
demo server and use Chromium. With the .NET 11 SDK, .NET 10 runtime and Node.js 24 available, run:

```powershell
dotnet build src/SCSTelemetryHub.Server --configuration Release
cd tests/dashboard
npm ci
npx playwright-core install chromium
npm test
```
