param([ValidateSet('Start','Check','Reload','Stop')] [string]$Action = 'Start')
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Split-Path -Parent $PSScriptRoot
$version = '1.31.11'
$folder = Join-Path $root 'bin\eduquest-nginx'
$prefix = Join-Path $folder "nginx-$version"
$exe = Join-Path $prefix 'nginx.exe'
$config = (Join-Path $root 'infrastructure\nginx\local.windows.conf').Replace('\','/')
$pidFile = Join-Path $prefix 'logs\nginx.pid'

if ($Action -eq 'Start' -and !(Test-Path -LiteralPath $exe)) {
    New-Item -ItemType Directory -Path $folder -Force | Out-Null
    $archive = Join-Path $folder "nginx-$version.zip"
    Invoke-WebRequest -UseBasicParsing "https://nginx.org/download/nginx-$version.zip" -OutFile $archive
    # Digest of the Windows package verified against the nginx.org release signature.
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne
        '1913C83D49159B2624106DA6337095D34D835056CE585B91DD3AA76178F16538') {
        throw 'Unexpected Nginx archive digest. Installation stopped.'
    }
    Expand-Archive -LiteralPath $archive -DestinationPath $folder
}

function Test-EduQuestGateway {
    $base = 'http://localhost'
    $live = Invoke-RestMethod "$base/health/live" -TimeoutSec 10
    $ready = Invoke-RestMethod "$base/health/ready" -TimeoutSec 10
    if ($live.status -ne 'Healthy' -or $ready.status -ne 'Ready') {
        throw 'Check the API on port 8085 and its PostgreSQL connection.'
    }
    $login = Invoke-WebRequest -UseBasicParsing "$base/login" -TimeoutSec 60
    if (!$login.Content.Contains('Sign in to EduQuest') -or
        !$login.Content.Contains('.apps.googleusercontent.com')) {
        throw 'Check Next.js on port 3000 and the Google client ID.'
    }
    Write-Output "http://localhost/login - frontend available, API Healthy, PostgreSQL Ready"
}

if ($Action -eq 'Check') { Test-EduQuestGateway; return }
if (!(Test-Path -LiteralPath $exe)) { throw 'Run Start first.' }
Push-Location -LiteralPath $prefix
try {
    $master = if (Test-Path -LiteralPath $pidFile) {
        Get-Process -Id ([int](Get-Content -LiteralPath $pidFile -Raw)) -ErrorAction SilentlyContinue
    }
    if ($master -and $master.Path -ne $exe) { throw 'Nginx PID belongs to another process.' }
    if ($Action -eq 'Stop') {
        if ($master) {
            & $exe -c $config -s quit
            if ($LASTEXITCODE -ne 0) { throw 'Nginx shutdown failed.' }
        }
        return
    }
    & $exe -t -c $config
    if ($LASTEXITCODE -ne 0) { throw 'Invalid Nginx configuration.' }
    if (!$master) {
        $process = Start-Process -FilePath $exe -WorkingDirectory $prefix -WindowStyle Hidden -PassThru -ArgumentList "-c `"$config`""
        Start-Sleep -Seconds 2
        if ($process.HasExited) { throw "Check port 80 and $prefix\logs\error.log" }
    } elseif ($Action -eq 'Reload') {
        & $exe -c $config -s reload
        if ($LASTEXITCODE -ne 0) { throw 'Nginx reload failed.' }
        Start-Sleep -Seconds 1
    }
    Test-EduQuestGateway
} finally {
    Pop-Location
}
