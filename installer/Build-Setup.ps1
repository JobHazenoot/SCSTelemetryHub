[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string] $Version = ([xml](Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '../Directory.Build.props'))).Project.PropertyGroup.VersionPrefix,
    [string] $CMake,
    [string] $InnoCompiler,
    [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$output = if ($OutputDirectory) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory) }
    else { Join-Path $repository 'out/setup' }

function Invoke-Checked {
    param([string] $Executable, [string[]] $Arguments)
    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Executable exited with code $LASTEXITCODE."
    }
}

function Copy-RuntimeNotices {
    param([string] $Payload, [string] $ProjectName, [string] $Notices)

    $deps = Get-Content -Raw -LiteralPath (Join-Path $Payload "$ProjectName.deps.json") | ConvertFrom-Json
    $restore = Get-Content -Raw -LiteralPath "src/$ProjectName/obj/project.assets.json" | ConvertFrom-Json
    foreach ($library in $deps.libraries.PSObject.Properties.Name) {
        if ($library -notmatch '^runtimepack\.(?<pack>[^/]+)/(?<version>[^/]+)$') { continue }
        $pack = $Matches.pack.ToLowerInvariant()
        $version = $Matches.version
        $source = foreach ($folder in $restore.packageFolders.PSObject.Properties.Name) {
            $candidate = Join-Path $folder "$pack/$version"
            if (Test-Path -LiteralPath $candidate -PathType Container) { $candidate; break }
        }
        if (!$source) { throw "Cannot find runtime pack notices for $pack/$version." }
        $files = @(Get-ChildItem -LiteralPath $source -File | Where-Object Name -Match '^(license|third-party-notices)(\.txt)?$')
        if (!$files) { throw "Runtime pack $pack/$version has no license or notice files." }
        $destination = Join-Path $Notices "$pack/$version"
        New-Item -ItemType Directory -Force $destination | Out-Null
        $files | Copy-Item -Destination $destination -Force
    }
}

if (!$CMake) {
    $CMake = (Get-Command cmake -ErrorAction SilentlyContinue).Source
    if (!$CMake) {
        $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
        if (Test-Path -LiteralPath $vswhere) {
            $visualStudio = & $vswhere -latest -products '*' -version '[18.0,19.0)' -requires Microsoft.VisualStudio.Component.VC.CMake.Project -property installationPath
            if ($visualStudio) {
                $CMake = Join-Path $visualStudio 'Common7/IDE/CommonExtensions/Microsoft/CMake/CMake/bin/cmake.exe'
            }
        }
    }
}
if (!$CMake -or !(Test-Path -LiteralPath $CMake -PathType Leaf)) {
    throw 'Install CMake or pass its executable path with -CMake.'
}

if (!$InnoCompiler) {
    $InnoCompiler = (Get-Command ISCC -ErrorAction SilentlyContinue).Source
    if (!$InnoCompiler) {
        $InnoCompiler = @(
            (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe')
            (Join-Path $env:LOCALAPPDATA 'Programs/Inno Setup 6/ISCC.exe')
        ) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    }
}
if (!$InnoCompiler -or !(Test-Path -LiteralPath $InnoCompiler -PathType Leaf)) {
    throw 'Install Inno Setup 6 or pass the ISCC.exe path with -InnoCompiler.'
}

Push-Location -LiteralPath $repository
try {
    Invoke-Checked $CMake @('--preset', 'windows-x64')
    Invoke-Checked $CMake @('--build', '--preset', 'windows-x64-release')

    # Separate staging directories keep stale or framework-dependent files out of the setup.
    $payload = Join-Path $output ('payload-' + [guid]::NewGuid().ToString('N'))
    $serverPayload = Join-Path $payload 'server'
    $publish = @('-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', "-p:Version=$Version")
    Invoke-Checked 'dotnet' (@('publish', 'src/SCSTelemetryHub.Tray') + $publish +
        @('-p:BundleServerBuild=false', '-o', $payload))
    Invoke-Checked 'dotnet' (@('publish', 'src/SCSTelemetryHub.Server') + $publish + @('-o', $serverPayload))

    foreach ($required in @(
        'SCSTelemetryHub.Tray.exe', 'hostfxr.dll', 'coreclr.dll',
        'server/SCSTelemetryHub.Server.exe', 'server/hostfxr.dll', 'server/coreclr.dll',
        'server/wwwroot/dashboards.html', 'nl/SCSTelemetryHub.Tray.resources.dll',
        'plugin/scs-telemetry-hub.dll', 'plugin/scs-sdk-license.txt'
    )) {
        if (!(Test-Path -LiteralPath (Join-Path $payload $required) -PathType Leaf)) {
            throw "Setup payload is missing $required"
        }
    }
    Copy-Item -LiteralPath 'LICENSE' -Destination (Join-Path $payload 'LICENSE.txt')
    $notices = Join-Path $payload 'licenses'
    Copy-RuntimeNotices $payload 'SCSTelemetryHub.Tray' $notices
    Copy-RuntimeNotices $serverPayload 'SCSTelemetryHub.Server' $notices
    Invoke-Checked $InnoCompiler @('/Q', "/DAppVersion=$Version", "/DPayloadDir=$payload",
        "/DOutputFolder=$output", (Join-Path $PSScriptRoot 'SCSTelemetryHub.iss'))
}
finally {
    Pop-Location
}
