# SCS Telemetry Hub user guide

Use SCS Telemetry Hub to view telemetry from Euro Truck Simulator 2 (ETS2) and
American Truck Simulator (ATS) on a second monitor, phone or tablet. Demo mode
lets you try the dashboards without running a game.

## Install

1. Close ETS2 and ATS. Download and run the Windows x64 installer. It includes
   the .NET runtime. [GitHub Releases](https://github.com/JobHazenoot/SCSTelemetryHub/releases/latest)
2. Choose **Install for all users** to install under Program Files or enable
   access from a phone or tablet. Choose **Install for me only** to install in
   your user folder.
3. Keep the plugin option selected if you want setup to install the plugins
   now. Setup reports the result for each game.
4. Choose whether to start the tray app and server when you sign in to Windows.
   To use a phone or tablet, select **Allow dashboards from other devices on my
   private local network** in the all-users installation.

If setup skips automatic plugin installation, such as when User Account
Control (UAC) is disabled, finish setup and open **SCS Telemetry Hub** from the
Start menu. Under **Games**, select **Install plugin** or **Update plugin**.
Keep the game closed while you do this.

Use **Choose folder…** if you need to select the game's installation folder
manually, for example
`C:\Program Files (x86)\Steam\steamapps\common\Euro Truck Simulator 2`.
This folder contains `bin\win_x64\eurotrucks2.exe` or
`bin\win_x64\amtrucks.exe`. With UAC disabled, use a local game folder
without directory links or junctions. If a different copy of the plugin
already exists and the Hub does not manage it, the tray app asks before
replacing it.

## Open your first dashboard

1. Double-click the SCS Telemetry Hub icon in the Windows system tray. You can
   also choose **Show status** from the tray menu.
2. Clear **Start in demo mode** and select **Start server**. If the server is
   already running in live mode, continue to the next step.
3. Select **Open dashboard**. The **Telemetry overview** opens in your browser.
   Move the browser window to your second monitor if you use one.
4. Select **Start ETS2** or **Start ATS** in the tray app. Accept the SDK prompt
   if the game shows one, then load a profile with a vehicle.
5. The dashboard shows **Live** once it receives telemetry from the game.
   In the game menus it may show **Paused** or **Load a vehicle in the game**.

Closing the status window leaves the app in the system tray. Choose **Exit**
to close the tray app and stop the server it started. If you enable Windows
startup, the server starts in live mode when you sign in. You can also change
this preference under **Settings**.

## Choose a dashboard

Select **Dashboards** at the top of a view to return to the
[dashboard picker](http://127.0.0.1:5180/dashboards.html).

| View | Use |
| --- | --- |
| Telemetry overview | Vehicle, route, job and events on one screen. The default view for a second monitor. |
| Driving dashboard | Speed, RPM, indicators, fuel and route at a glance. You can expand this view. |
| Compact driving view | Large speed and gear readouts for a phone. |
| Trip and job overview | Route and job details side by side for a tablet. Coach services show available timetable and passenger data. |
| Vehicle overview | Vehicle details, tanks, axles, systems, wear and damage. |
| Game events | The ten most recent available events. Select a row for details. |
| Telemetry monitor | Individual values and connection information for testing. |

A dash marks an unknown value. An icon may be hidden for the same reason.
The dashboard still shows a zero or an off state when the game reports it.
For World of Trucks contracts, enter the time remaining shown in the game to
start a real-time countdown. After restarting the game, you can resume a saved
countdown if the same contract is still active.

## Connect a phone or tablet

1. Select **Allow dashboards from other devices on my private local network**
   in setup. If you already have an all-users installation with this option
   disabled, run setup again to enable it.
2. Connect your device to the same local network as your PC.
3. Open the dashboard picker on the PC and expand **Open on another device**.
4. Scan the QR code or open the displayed network address on the device.
   Choose a dashboard. Each device can show a different view of the same drive.

**Copy URL** in the tray app copies the address for the PC itself. An address
containing `127.0.0.1` or `localhost` points to the device on which you open
it. For a phone or tablet, use the network address from the dashboard picker.

## Use demo mode and change the language

- Stop the server, select **Start in demo mode**, then choose **Start server**.
  The dashboard displays simulated ETS2 driving data, a sample job and game
  events. To return to live data, stop the server and restart it with demo mode
  disabled.
- Choose **Language** in the tray menu and select English, Dutch or
  **Windows default**. Exit and reopen the tray app, start the server if needed,
  and refresh the browser page.

## Troubleshoot

| What you see | What to check |
| --- | --- |
| **Game folder not found** | Use **Choose folder…** to select the game's installation folder. |
| **Game running · no active telemetry** | Check that the plugin is installed, load a vehicle and make sure the server is in live mode. Close the game before updating the plugin, then start the game again. |
| The page opens on the PC but not on the phone | Check the setup option for local network access, the Windows **Private** network profile and the address in the dashboard picker. A guest network can block connections between devices. |
| **Port 5180 is already in use** | Check whether a Hub server is already running, for example one you started manually. Stop it if you want the tray app to manage the server. |
| A dashboard looks the same after an update | Reload the page on the PC with **Ctrl+F5**. |

To investigate a reproducible problem, temporarily enable **Record game
telemetry locally** under **Diagnostics** in the tray app. Reproduce the
problem, then choose **Open log folder** to find `ets2-telemetry.jsonl` or
`ats-telemetry.jsonl`. Turn recording off when you are done. The Hub keeps up
to three files of 4 MiB per game. Review the files before sharing them because
they may contain locations, license plates and job details.

The Telemetry overview shows the **Game version** and the **Game telemetry
API**. Hover over the telemetry API to see the SDK release and the API used by
the game and plugin. **Diagnostics** in the tray app also shows the versions
the app was built for.

## Update or uninstall

Choose **Check for updates…** in the tray menu or open **Help → GitHub
Releases**. Close both games before running the new installer. After upgrading,
check the plugin status for each game.

For an all-users installation, you can select **Help → Remove managed
plugins…** before uninstalling. Close both games first. For a per-user
installation, the uninstaller attempts to remove managed plugins automatically.
Choose **Exit** in the tray menu, then uninstall SCS Telemetry Hub from Windows
Settings.

To create your own view, see the [dashboard development guide](dashboard-guide.md).
