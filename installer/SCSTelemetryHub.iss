#ifndef AppVersion
  #define AppVersion "0.1.0"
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
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog commandline
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0
AppMutex=Local\SCSTelemetryHub.Tray
CloseApplications=yes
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

[Tasks]
Name: "gameplugins"; Description: "{cm:PluginTask}"

[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\SCS Telemetry Hub"; Filename: "{app}\SCSTelemetryHub.Tray.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\SCSTelemetryHub.Tray.exe"; Description: "{cm:LaunchHub}"; WorkingDir: "{app}"; Flags: postinstall nowait skipifsilent runasoriginaluser

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var
  ReportFile, Summary: String;
  Lines: TArrayOfString;
  I, ResultCode: Integer;
begin
  if (CurStep <> ssPostInstall) or not WizardIsTaskSelected('gameplugins') then
    Exit;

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

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if (CurUninstallStep <> usUninstall) or
      not FileExists(ExpandConstant('{app}\setup-plugins.json')) then
    Exit;

  if not Exec(ExpandConstant('{app}\SCSTelemetryHub.Tray.exe'), '--remove-setup-plugins',
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode)
      or (ResultCode <> 0) then
    SuppressibleMsgBox(CustomMessage('CleanupWarning'), mbInformation, MB_OK, IDOK);
end;
