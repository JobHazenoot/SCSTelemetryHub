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
en.PluginInstalled=%1: plugin installed.
nl.PluginInstalled=%1: plugin geïnstalleerd.
en.PluginUpToDate=%1: plugin already up to date.
nl.PluginUpToDate=%1: plugin is al bijgewerkt.
en.PluginNotFound=%1: game not found. If installed elsewhere, choose its folder in the tray app.
nl.PluginNotFound=%1: spel niet gevonden. Kies bij een afwijkende installatie de spelmap in de tray-app.
en.PluginSkipped=%1: plugin not installed. Close the game and check that your Windows account can write to its folder. You can try again in the tray app.
nl.PluginSkipped=%1: plugin niet geïnstalleerd. Sluit het spel en controleer of je Windows-account schrijfrechten heeft op de spelmap. Je kunt het opnieuw proberen in de tray-app.
en.PluginElevated=%1: automatic plugin installation skipped.
nl.PluginElevated=%1: automatische plugininstallatie overgeslagen.
en.PluginManualAction=Finish setup, then open SCS Telemetry Hub from the Start menu. In the tray app, choose Install plugin or Update plugin for the games listed above.
nl.PluginManualAction=Rond de setup af en open SCS Telemetry Hub via het Startmenu. Kies in de tray-app bij de genoemde spellen voor Plugin installeren of Plugin bijwerken.
en.PluginConflict=%1: an existing plugin is managed outside this installation. Use the tray app to review and replace it.
nl.PluginConflict=%1: een bestaande plugin wordt buiten deze installatie beheerd. Gebruik de tray-app om de vervanging te beoordelen en te bevestigen.
en.CleanupWarning=One or more managed plugins could not be removed. Close ETS2 and ATS before removing managed plugins.
nl.CleanupWarning=Een of meer beheerde plugins konden niet worden verwijderd. Sluit ETS2 en ATS voordat je de beheerde plugins verwijdert.
en.AdminCleanup=For an all-users installation, use Help > Remove managed plugins in the tray app before uninstalling.
nl.AdminCleanup=Gebruik bij een installatie voor alle gebruikers vóór het verwijderen de optie Help > Beheerde plugins verwijderen in de tray-app.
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
Name: "startup"; Description: "{cm:StartupTask}"; Flags: unchecked
Name: "firewall"; Description: "{cm:FirewallTask}"; Check: IsAdminInstallMode; Flags: unchecked

[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\SCS Telemetry Hub"; Filename: "{app}\SCSTelemetryHub.Tray.exe"; WorkingDir: "{app}"

[UninstallDelete]
Type: files; Name: "{app}\setup-plugins.user"

[Run]
Filename: "{app}\SCSTelemetryHub.Tray.exe"; Description: "{cm:LaunchHub}"; WorkingDir: "{app}"; Flags: postinstall nowait skipifsilent runasoriginaluser; Check: OfferManualLaunch

[Code]
const
  FirewallRuleName = 'SCS Telemetry Hub (Private LAN)';

var
  TrayWasRunning, ServerWasRunning, ServerWasDemo: Boolean;

function GetCurrentProcessId: LongWord;
  external 'GetCurrentProcessId@kernel32.dll stdcall';
function ProcessIdToSessionId(ProcessId: LongWord; var SessionId: LongWord): LongBool;
  external 'ProcessIdToSessionId@kernel32.dll stdcall';

function StartupTaskSpecified: Boolean;
var
  I: Integer;
  Argument, Tasks: String;
begin
  Result := True;
  for I := 1 to ParamCount do
  begin
    Argument := Lowercase(ParamStr(I));
    if Pos('/tasks=', Argument) = 1 then
      Exit;
    if Pos('/mergetasks=', Argument) = 1 then
    begin
      Tasks := ',' + Copy(Argument, Length('/mergetasks=') + 1, MaxInt) + ',';
      if (Pos(',startup,', Tasks) > 0) or (Pos(',!startup,', Tasks) > 0) then
        Exit;
    end;
  end;
  Result := False;
end;

procedure InitializeWizard;
var
  ResultCode: Integer;
begin
  if StartupTaskSpecified then
    Exit;
  if not ExecAsOriginalUser(ExpandConstant('{sys}\reg.exe'),
      'query "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v "SCS Telemetry Hub"',
      '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    Log('Could not read the Windows startup setting for the original user.')
  else if ResultCode = 0 then
  begin
    WizardSelectTasks('startup');
    Log('Preselected Windows startup from the original user setting.');
  end
  else
    WizardSelectTasks('!startup');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Locator, Services, Processes, Process, Path, CommandLine: Variant;
  ServerArguments: String;
  SessionId: LongWord;
  I: Integer;
begin
  Result := '';
  if not ProcessIdToSessionId(GetCurrentProcessId, SessionId) then
    Exit;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Services := Locator.ConnectServer('.', 'root\cimv2');
    Processes := Services.ExecQuery('SELECT ExecutablePath, CommandLine FROM Win32_Process WHERE SessionId=' +
      IntToStr(SessionId) + ' AND (Name="SCSTelemetryHub.Tray.exe" OR Name="SCSTelemetryHub.Server.exe")');
    for I := 0 to Processes.Count - 1 do
    begin
      Process := Processes.ItemIndex(I);
      Path := Process.ExecutablePath;
      if not VarIsNull(Path) and not VarIsEmpty(Path) then
      begin
        TrayWasRunning := TrayWasRunning or
          (CompareText(Path, ExpandConstant('{app}\SCSTelemetryHub.Tray.exe')) = 0);
        if CompareText(Path, ExpandConstant('{app}\server\SCSTelemetryHub.Server.exe')) = 0 then
        begin
          ServerWasRunning := True;
          CommandLine := Process.CommandLine;
          if not VarIsNull(CommandLine) and not VarIsEmpty(CommandLine) then
          begin
            ServerArguments := CommandLine;
            ServerWasDemo := ServerWasDemo or
              (Pos(' --telemetry:demo=true ', Lowercase(ServerArguments) + ' ') > 0);
          end;
        end;
      end;
    end;
  except
    Log('Could not detect running Hub processes: ' + GetExceptionMessage);
  end;
  Log('Processes before installation: tray=' + IntToStr(Ord(TrayWasRunning)) +
    ', server=' + IntToStr(Ord(ServerWasRunning)) + ', demo=' + IntToStr(Ord(ServerWasDemo)));
end;

function StartServerAfterSetup: Boolean;
begin
  Result := ServerWasRunning or WizardIsTaskSelected('startup');
end;

function OfferManualLaunch: Boolean;
begin
  Result := not (TrayWasRunning or StartServerAfterSetup);
end;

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

function InstallGamePlugin(const GameName: String; var ManualActionNeeded: Boolean): String;
var
  ResultCode: Integer;
begin
  Result := CustomMessage('PluginFailure');
  try
    if ExecAsOriginalUser(ExpandConstant('{app}\SCSTelemetryHub.Tray.exe'),
        '--setup-plugin ' + GameName, ExpandConstant('{app}'), SW_HIDE,
        ewWaitUntilTerminated, ResultCode) then
    begin
      case ResultCode of
        0: Result := FmtMessage(CustomMessage('PluginInstalled'), [GameName]);
        1: Result := FmtMessage(CustomMessage('PluginUpToDate'), [GameName]);
        2: Result := FmtMessage(CustomMessage('PluginNotFound'), [GameName]);
        3: Result := FmtMessage(CustomMessage('PluginSkipped'), [GameName]);
        4:
          begin
            ManualActionNeeded := True;
            Result := FmtMessage(CustomMessage('PluginElevated'), [GameName]);
          end;
        5: Result := FmtMessage(CustomMessage('PluginConflict'), [GameName]);
      end;
    end;
  except
    Log(GetExceptionMessage);
  end;
  Log(Result);
end;

procedure InstallGamePlugins;
var
  Summary: String;
  ManualActionNeeded: Boolean;
begin
  ManualActionNeeded := False;
  Summary := CustomMessage('PluginSummary') + #13#10#13#10;
  Summary := Summary + InstallGamePlugin('ETS2', ManualActionNeeded) + #13#10;
  Summary := Summary + InstallGamePlugin('ATS', ManualActionNeeded);
  if ManualActionNeeded then
    Summary := Summary + #13#10#13#10 + CustomMessage('PluginManualAction');

  if not WizardSilent then
    SuppressibleMsgBox(Summary, mbInformation, MB_OK, IDOK);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  Arguments: String;
begin
  if (CurStep = ssDone) and not OfferManualLaunch then
  begin
    if StartServerAfterSetup then
    begin
      if ServerWasDemo then
        Arguments := '--resume-demo'
      else
        Arguments := '--start-with-windows';
    end
    else
      Arguments := '--resume-tray';
    if not ExecAsOriginalUser(ExpandConstant('{app}\SCSTelemetryHub.Tray.exe'), Arguments,
      ExpandConstant('{app}'), SW_HIDE, ewNoWait, ResultCode) then
      Log('Could not restart SCS Telemetry Hub (code ' + IntToStr(ResultCode) + ').');
  end;
  if CurStep <> ssPostInstall then
    Exit;
  if IsAdminInstallMode and WizardIsTaskSelected('firewall') then
    EnableLanAccess
  else
    RemoveLanAccess;

  if WizardIsTaskSelected('startup') then
    Arguments := '--enable-startup'
  else
    Arguments := '--disable-startup';
  if not ExecAsOriginalUser(ExpandConstant('{app}\SCSTelemetryHub.Tray.exe'), Arguments,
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

  { Inno Setup cannot run as the original user during an elevated uninstall. }
  if IsAdminInstallMode then
    ReportSetupWarning('AdminCleanup')
  else if not Exec(ExpandConstant('{app}\SCSTelemetryHub.Tray.exe'), '--remove-setup-plugins',
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode)
      or (ResultCode <> 0) then
    ReportSetupWarning('CleanupWarning');
end;
