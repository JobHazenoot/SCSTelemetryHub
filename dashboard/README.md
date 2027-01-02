# Dashboard

The bundled dashboards are in [the server's web root](../src/SCSTelemetryHub.Server/wwwroot).
Open `/dashboards.html` to choose a view or `/dashboards/overview.html` for the
default Telemetry Overview. The views share styles, translations and stream
handling in `wwwroot/assets`.

The [demo mode guide](../README.md#dashboard-development-with-demo-telemetry)
describes how to develop dashboards without running ETS2 or ATS. The demo
uses the same REST snapshot and WebSocket stream as live telemetry.

The browser tests in [tests/dashboard](../tests/dashboard) start a temporary
demo server and use Chromium. With .NET 10 and Node.js 24 available, run:

```powershell
dotnet build src/SCSTelemetryHub.Server --configuration Release
cd tests/dashboard
npm ci
npx playwright-core install chromium
npm test
```
