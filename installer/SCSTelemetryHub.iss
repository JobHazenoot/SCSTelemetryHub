#ifndef AppVersion
  #error Specify AppVersion by running Build-Setup.ps1.
#endif
#ifndef PayloadDir
  #error Specify PayloadDir by running Build-Setup.ps1.
#endif
#ifndef OutputFolder
  #define OutputFolder "..\out\setup"
#endif

[Setup]
AppId={{2013D396-615A-4E99-8599-20478484D2F5}
AppName=SCS Telemetry Hub
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
AppPublisher=SCS Telemetry Hub contributors
AppPublisherURL=https://github.com/JobHazenoot/SCSTelemetryHub
AppSupportURL=https://github.com/JobHazenoot/SCSTelemetryHub/issues
DefaultDirName={autopf}\SCS Telemetry Hub
DefaultGroupName=SCS Telemetry Hub
DisableProgramGroupPage=yes
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog commandline
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0
CloseApplications=force
CloseApplicationsFilter=SCSTelemetryHub.Tray.exe,SCSTelemetryHub.Server.exe
RestartApplications=no
WizardStyle=modern
SetupIconFile=..\assets\scs-telemetry-hub.ico
UninstallDisplayIcon={app}\SCSTelemetryHub.Tray.exe
OutputDir={#OutputFolder}
OutputBaseFilename=SCSTelemetryHub-Setup-{#AppVersion}-win-x64
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "nl"; MessagesFile: "compiler:Languages\Dutch.isl"

[CustomMessages]
en.PluginTask=Install the telemetry plugin for detected ETS2 and ATS installations
nl.PluginTask=Installeer de telemetrieplugin voor gevonden ETS2- en ATS-installaties
en.LaunchHub=Open SCS Telemetry Hub
nl.LaunchHub=SCS Telemetry Hub openen
en.PluginSummary=Telemetry plugin status
nl.PluginSummary=Status van de telemetrieplugin
en.PluginFailure=The plugin check could not finish. Use the tray app to install plugins.
nl.PluginFailure=De plugincontrole kon niet worden afgerond. Gebruik de tray-app om de plugins te installeren.
en.CleanupWarning=One or more plugins could not be removed. Close ETS2 and ATS; if needed, remove scs-telemetry-hub.dll from the game's bin\win_x64\plugins folder.
nl.CleanupWarning=Een of meer plugins konden niet worden verwijderd. Sluit ETS2 en ATS. Verwijder zo nodig scs-telemetry-hub.dll uit de map bin\win_x64\plugins van het spel.
en.StartupTask=Start the tray app and telemetry server when I sign in to Windows
nl.StartupTask=Start de tray-app en telemetrieserver wanneer ik me aanmeld bij Windows
en.CloseBeforeUninstall=Exit SCS Telemetry Hub from the system tray before uninstalling.
nl.CloseBeforeUninstall=Sluit SCS Telemetry Hub af vanuit het systeemvak voordat je het programma verwijdert.
en.StartupWarning=Windows startup could not be configured. You can try again in the tray app.
nl.StartupWarning=Automatisch opstarten kon niet worden ingesteld. Je kunt het opnieuw proberen in de tray-app.
en.FirewallTask=Allow dashboards from other devices on my private local network
nl.FirewallTask=Sta dashboards toe vanaf andere apparaten op mijn lokale privénetwerk
en.FirewallWarning=Setup could not configure access from your local network. See the setup log for details.
nl.FirewallWarning=De setup kon toegang vanaf je lokale netwerk niet instellen. Zie het installatielogboek voor details.

[Tasks]
Name: "gameplugins"; Description: "{cm:PluginTask}"
Name: "startup"; Description: "{cm:StartupTask}"; Flags: unchecked checkedonce
Name: "firewall"; Description: "{cm:FirewallTask}"; Check: IsAdminInstallMode; Flags: unchecked

[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\SCS Telemetry Hub"; Filename: "{app}\SCSTelemetryHub.Tray.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\SCSTelemetryHub.Tray.exe"; Description: "{cm:LaunchHub}"; WorkingDir: "{app}"; Flags: postinstall nowait skipifsilent runasoriginaluser

[Code]
const
  FirewallRuleName = 'SCS Telemetry Hub (Private LAN)';

function InitializeUninstall: Boolean;
begin
  Result := not CheckForMutexes('Local\SCSTelemetryHub.Tray');
  if not Result then
    SuppressibleMsgBox(CustomMessage('CloseBeforeUninstall'), mbError, MB_OK, IDOK);
end;

procedure ReportSetupWarning(const MessageName: String);
begin
  Log(CustomMessage(MessageName));
  if not WizardSilent then
    SuppressibleMsgBox(CustomMessage(MessageName), mbInformation, MB_OK, IDOK);
end;

function RunFirewallCommand(const Arguments: String): Boolean;
var
  ResultCode: Integer;
begin
  Result := Exec(ExpandConstant('{sys}\netsh.exe'), 'advfirewall firewall ' + Arguments,
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
  if not Result then
    Log('Firewall command failed (code ' + IntToStr(ResultCode) + '): ' + Arguments);
end;

procedure RemoveLanAccess;
var
  Marker: String;
begin
  Marker := ExpandConstant('{app}\lan-enabled');
  if not IsAdminInstallMode or not FileExists(Marker) then
    Exit;

  if not DeleteFile(Marker) then
    Log('Could not remove the LAN configuration file.');
  RunFirewallCommand('delete rule name="' + FirewallRuleName + '" dir=in');
end;

procedure EnableLanAccess;
var
  Server, Marker: String;
begin
  Server := ExpandConstant('{app}\server\SCSTelemetryHub.Server.exe');
  Marker := ExpandConstant('{app}\lan-enabled');
  RunFirewallCommand('delete rule name="' + FirewallRuleName + '" dir=in');
  if FileExists(Marker) and not DeleteFile(Marker) then
  begin
    ReportSetupWarning('FirewallWarning');
    Exit;
  end;
  if not RunFirewallCommand('add rule name="' + FirewallRuleName + '" dir=in action=allow' +
      ' program="' + Server + '" protocol=TCP localport=5180 remoteip=LocalSubnet' +
      ' profile=private edge=no') then
  begin
    ReportSetupWarning('FirewallWarning');
    Exit;
  end;
  if not SaveStringToFile(Marker, 'enabled', False) then
  begin
    RunFirewallCommand('delete rule name="' + FirewallRuleName + '" dir=in');
    ReportSetupWarning('FirewallWarning');
  end;
end;

procedure InstallGamePlugins;
var
  ReportFile, Summary: String;
  Lines: TArrayOfString;
  I, ResultCode: Integer;
begin
  ReportFile := ExpandConstant('{tmp}\plugins.txt');
  if Exec(ExpandConstant('{app}\SCSTelemetryHub.Tray.exe'),
      '--setup-plugins "' + ReportFile + '" ' + ActiveLanguage,
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode)
      and (ResultCode = 0) and LoadStringsFromFile(ReportFile, Lines) then
  begin
    Summary := CustomMessage('PluginSummary') + #13#10#13#10;
    for I := 0 to GetArrayLength(Lines) - 1 do
    begin
      Summary := Summary + Lines[I] + #13#10;
      Log(Lines[I]);
    end;
  end
  else
    Summary := CustomMessage('PluginFailure');

  if not WizardSilent then
    SuppressibleMsgBox(Summary, mbInformation, MB_OK, IDOK);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if CurStep <> ssPostInstall then
    Exit;
  if IsAdminInstallMode and WizardIsTaskSelected('firewall') then
    EnableLanAccess
  else
    RemoveLanAccess;

  if WizardIsTaskSelected('startup') then
    if not ExecAsOriginalUser(ExpandConstant('{app}\SCSTelemetryHub.Tray.exe'), '--enable-startup',
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) or (ResultCode <> 0) then
      ReportSetupWarning('StartupWarning');

  if WizardIsTaskSelected('gameplugins') then
    InstallGamePlugins;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep <> usUninstall then
    Exit;

  RemoveLanAccess;
  if not Exec(ExpandConstant('{app}\SCSTelemetryHub.Tray.exe'), '--disable-startup',
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) or (ResultCode <> 0) then
    Log('Could not remove the Windows startup entry for the current account.');

  if not FileExists(ExpandConstant('{app}\setup-plugins.json')) then
    Exit;

  if not Exec(ExpandConstant('{app}\SCSTelemetryHub.Tray.exe'), '--remove-setup-plugins',
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode)
      or (ResultCode <> 0) then
    SuppressibleMsgBox(CustomMessage('CleanupWarning'), mbInformation, MB_OK, IDOK);
end;
