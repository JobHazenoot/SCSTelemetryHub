[CmdletBinding()]
param([Parameter(Mandatory)][string] $Installer)

$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or !$env:RUNNER_TEMP) {
    throw 'Run this upgrade test on a disposable GitHub-hosted Windows runner.'
}
if ((Get-Process 'SCSTelemetryHub.Tray', 'SCSTelemetryHub.Server' -ErrorAction SilentlyContinue) -or
    (Get-NetTCPConnection -LocalPort 5180 -State Listen -ErrorAction SilentlyContinue)) {
    throw 'An existing Hub process or listener on port 5180 would interfere with the test.'
}

$installerPath = (Resolve-Path -LiteralPath $Installer).Path
$fixture = Join-Path $env:RUNNER_TEMP ('hub-upgrade-' + [guid]::NewGuid().ToString('N'))
$destination = Join-Path $fixture 'Hub'
$trayPath = Join-Path $destination 'SCSTelemetryHub.Tray.exe'
$serverPath = Join-Path $destination 'server\SCSTelemetryHub.Server.exe'
New-Item -ItemType Directory -Path $fixture | Out-Null

function Install-Hub([string] $Stage) {
    $log = Join-Path $fixture "$Stage.log"
    $process = Start-Process -FilePath $installerPath -ArgumentList @('/CURRENTUSER', '/VERYSILENT',
        '/SUPPRESSMSGBOXES', '/NORESTART', '/TASKS=', ('/DIR="{0}"' -f $destination), ('/LOG="{0}"' -f $log)) -PassThru
    if (!$process.WaitForExit(90000)) { throw "$Stage setup did not finish in time." }
    if ($process.ExitCode -ne 0) { throw "$Stage setup exited with $($process.ExitCode)." }
}

function Wait-Demo([int] $PreviousServerId = 0) {
    $deadline = (Get-Date).AddSeconds(30)
    do {
        $listener = Get-NetTCPConnection -LocalAddress 127.0.0.1 -LocalPort 5180 -State Listen -ErrorAction SilentlyContinue
        if ($listener -and $listener.OwningProcess -ne $PreviousServerId) {
            $process = Get-Process -Id $listener.OwningProcess -ErrorAction SilentlyContinue
            if ($process.Path -eq $serverPath) {
                try {
                    $frame = Invoke-RestMethod 'http://127.0.0.1:5180/api/v1/telemetry' -TimeoutSec 2
                    if ($frame.simulated -eq $true) { return $process.Id }
                } catch {
                    Write-Verbose $_.Exception.Message
                }
            }
        }
        Start-Sleep -Milliseconds 300
    } while ((Get-Date) -lt $deadline)
    throw 'The demo server did not start or did not resume after setup.'
}

try {
    Install-Hub 'initial'
    $dashboardPath = Join-Path $destination 'server\wwwroot\dashboards\overview.html'
    $originalDashboardHash = (Get-FileHash -LiteralPath $dashboardPath).Hash
    Start-Process -FilePath $trayPath -ArgumentList '--resume-demo'
    $firstServerId = Wait-Demo
    Add-Content -LiteralPath $dashboardPath '<!-- upgrade test: this file must be replaced -->'
    Install-Hub 'upgrade'
    $null = Wait-Demo -PreviousServerId $firstServerId
    if ((Get-FileHash -LiteralPath $dashboardPath).Hash -ne $originalDashboardHash) {
        throw 'Setup did not replace the old dashboard file during the upgrade.'
    }
    $dashboard = Invoke-WebRequest 'http://127.0.0.1:5180/dashboards/overview.html' -TimeoutSec 5
    if ($dashboard.StatusCode -ne 200) { throw 'The upgraded setup did not serve the packaged dashboard.' }
    Write-Output 'Fresh install and in-place upgrade passed; the demo server restarted and served the dashboard.'
} catch {
    Get-ChildItem -LiteralPath $fixture -Filter '*.log' -File | ForEach-Object {
        Write-Output $_.Name
        Get-Content -LiteralPath $_.FullName -Tail 100
    }
    throw
}
