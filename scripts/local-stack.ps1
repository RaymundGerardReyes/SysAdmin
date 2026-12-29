param(
    [ValidateSet('Start', 'Restart', 'Check', 'Stop', 'Logs', 'Follow')]
    [string]$Action = 'Start',
    [ValidateSet('all', 'api', 'web', 'nginx')]
    [string]$Service = 'all',
    [int]$Tail = 25,
    [switch]$Follow,
    [switch]$NoFollow,
    [switch]$Raw
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$root = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $root 'bin\eduquest-local'
$nginxLogDir = Join-Path $root 'bin\eduquest-nginx\nginx-1.31.11\logs'
$nginxScript = Join-Path $PSScriptRoot 'local-nginx.ps1'

$logSources = @{
    api   = @(@{ Tag = 'API'; Path = (Join-Path $logDir 'api.log') }, @{ Tag = 'API-ERR'; Path = (Join-Path $logDir 'api.err.log') })
    web   = @(@{ Tag = 'WEB'; Path = (Join-Path $logDir 'web.log') }, @{ Tag = 'WEB-ERR'; Path = (Join-Path $logDir 'web.err.log') })
    nginx = @(@{ Tag = 'NGINX'; Path = (Join-Path $nginxLogDir 'access.log') }, @{ Tag = 'NGINX-ERR'; Path = (Join-Path $nginxLogDir 'error.log') })
}

function Get-ListeningPids([int[]]$Ports) {
    $conns = Get-NetTCPConnection -LocalPort $Ports -State Listen -ErrorAction SilentlyContinue
    if (!$conns) { return @() }
    return @($conns | Select-Object -ExpandProperty OwningProcess -Unique)
}

$script:RxBearer  = [regex]::new('(?i)(Bearer\s+)[A-Za-z0-9._~+/=-]{8,}', 'Compiled')
$script:RxSecret  = [regex]::new('(?i)\b(client_secret|access_token|refresh_token|password|cookie|authorization)\s*[:=]\s*[^\s,;''"]+', 'Compiled')
$script:RxJwt     = [regex]::new('\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\b', 'Compiled')
$script:RxClient  = [regex]::new('\b(\d{6,})-([A-Za-z0-9_-]{6,})\.apps\.googleusercontent\.com\b', 'Compiled')
$script:RxEmail   = [regex]::new('\b([A-Za-z0-9._%+-]{2,})@([A-Za-z0-9.-]+)\.([A-Za-z]{2,})\b', 'Compiled')
$script:RxSpace   = [regex]::new('\b(spaces|users)/([A-Za-z0-9._-]{4,})\b', 'Compiled')
$script:RxGuid    = [regex]::new('\b[0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}\b', 'Compiled')

function Protect-MaskedSegment([string]$Segment) {
    $len = $Segment.Length
    if ($len -le 2) { return ('*' * $len) }
    if ($len -le 5) { return ($Segment[0] + ('*' * ($len - 2)) + $Segment[$len - 1]) }
    $maskCount = [Math]::Max(1, [int][Math]::Ceiling($len * 0.70))
    $visible = [Math]::Max(2, $len - $maskCount)
    $head = [Math]::Max(1, [int][Math]::Floor(($visible + 1) / 2))
    $tail = [Math]::Max(1, $visible - $head)
    if (($head + $tail) -ge $len) { $head = 1; $tail = 1 }
    return ($Segment.Substring(0, $head) + '***' + $Segment.Substring($len - $tail))
}

function Invoke-MaskMatches([string]$Text, [regex]$Regex, [string]$Kind) {
    $matches = $Regex.Matches($Text)
    if ($matches.Count -eq 0) { return $Text }
    $sb = [System.Text.StringBuilder]::new($Text.Length)
    $cursor = 0
    foreach ($m in $matches) {
        [void]$sb.Append($Text, $cursor, $m.Index - $cursor)
        switch ($Kind) {
            'client' { [void]$sb.Append("$(Protect-MaskedSegment $m.Groups[1].Value)-$(Protect-MaskedSegment $m.Groups[2].Value).apps.googleusercontent.com") }
            'email'  { [void]$sb.Append("$(Protect-MaskedSegment $m.Groups[1].Value)@$(Protect-MaskedSegment $m.Groups[2].Value).$($m.Groups[3].Value)") }
            'space'  { [void]$sb.Append("$($m.Groups[1].Value)/$(Protect-MaskedSegment $m.Groups[2].Value)") }
            default  { [void]$sb.Append((Protect-MaskedSegment $m.Value)) }
        }
        $cursor = $m.Index + $m.Length
    }
    [void]$sb.Append($Text, $cursor, $Text.Length - $cursor)
    return $sb.ToString()
}

function Format-MaskedLogLine([string]$Line) {
    if ($Raw -or [string]::IsNullOrEmpty($Line)) { return $Line }
    $out = $script:RxBearer.Replace($Line, '$1***[REDACTED]***')
    $out = $script:RxSecret.Replace($out, '$1=***[REDACTED]***')
    $out = $script:RxJwt.Replace($out, '***[JWT]***')
    if ($out.IndexOf('googleusercontent.com', [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
        $out = Invoke-MaskMatches $out $script:RxClient 'client'
    }
    if ($out.IndexOf('@') -ge 0) { $out = Invoke-MaskMatches $out $script:RxEmail 'email' }
    if ($out.IndexOf('/') -ge 0) { $out = Invoke-MaskMatches $out $script:RxSpace 'space' }
    if ($out.IndexOf('-') -ge 0) { $out = Invoke-MaskMatches $out $script:RxGuid 'guid' }
    return $out
}

function Test-ShouldSkipNoiseLine([string]$Line) {
    if ($Raw) { return $false }
    if ([string]::IsNullOrWhiteSpace($Line)) { return $true }
    if ($Line -match '\.well-known/appspecific/com\.chrome\.devtools\.json|\[notice\] .*signal process started|/_next/static/|/_next/webpack-hmr|/__nextjs_source-map|/health/(live|ready)') {
        return $true
    }
    if ($Line -match '(?i)\b(warn|fail|error|exception|NOT_FOUND|4\d\d|5\d\d)\b|Now listening|Ready in|injected env|Google Chat|EduQuest\.') {
        return $false
    }
    return ($Line -match '(?i)Microsoft\.EntityFrameworkCore\.Database\.Command|Executed DbCommand|CommandType=''Text''|^\s*(SELECT|FROM|INNER JOIN|LEFT JOIN|WHERE|ORDER BY|LIMIT\b)|Request starting|Executing endpoint|Executed endpoint|Setting HTTP status code 200|Writing value of type|Start processing HTTP request GET|Sending HTTP request GET|Received HTTP response headers after .* - 200|End processing HTTP request after .* - 200|GET /api/v1/notifications\?unreadOnly=true 200|GET /api/v1/notifications 200 200')
}

# Other projects on this PC can share the API's process name or these ports, so match on this repository's folder too.
function Get-EduQuestPids {
    $folder = (Join-Path $root 'apps') + '\'
    $listening = Get-ListeningPids @(8085, 3000)
    return @(Get-CimInstance -ClassName Win32_Process |
        Where-Object { $_.Name -eq 'EduQuest.Api.exe' -or $listening -contains $_.ProcessId } |
        Where-Object {
            "$($_.ExecutablePath) $($_.CommandLine)".Replace('/', '\').IndexOf($folder, [StringComparison]::OrdinalIgnoreCase) -ge 0
        } |
        Select-Object -ExpandProperty ProcessId)
}

function Stop-EduQuestStack {
    & $nginxScript Stop
    foreach ($procId in (Get-EduQuestPids)) {
        Stop-Process -Id $procId -Force -ErrorAction SilentlyContinue
    }
    Start-Sleep -Seconds 1
    foreach ($procId in (Get-ListeningPids @(8085, 3000))) {
        Write-Warning "Port 8085 or 3000 is still used by $((Get-Process -Id $procId -ErrorAction SilentlyContinue).ProcessName) (PID $procId), which was left running because it is not part of this project."
    }
    Write-Output 'Stopped EduQuest API (8085), Next.js Web (3000), and Nginx (80).'
}

function Wait-HttpOk([string]$Url, [string]$Label, [int]$TimeoutSeconds, [string]$ErrLog) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $resp = Invoke-WebRequest -UseBasicParsing -Uri $Url -TimeoutSec 5
            if ($resp.StatusCode -ge 200 -and $resp.StatusCode -lt 400) {
                Write-Output "$Label ready at $Url"
                return
            }
        } catch {
            Start-Sleep -Seconds 1
        }
    }
    Write-Warning "$Label did not respond within ${TimeoutSeconds}s. Recent error log:"
    if (Test-Path -LiteralPath $ErrLog) {
        Get-Content -LiteralPath $ErrLog -Encoding UTF8 -Tail 30 | ForEach-Object { Format-MaskedLogLine $_ } | Write-Output
    }
    throw "$Label failed to start. Check $ErrLog"
}

function Start-EduQuestStack {
    New-Item -ItemType Directory -Path $logDir -Force | Out-Null
    $apiOut = $logSources.api[0].Path; $apiErr = $logSources.api[1].Path
    $webOut = $logSources.web[0].Path; $webErr = $logSources.web[1].Path

    if ((Get-ListeningPids @(8085)).Count -eq 0) {
        Write-Output 'Starting EduQuest API (http://127.0.0.1:8085) with dotenvx .env...'
        Start-Process -FilePath 'cmd.exe' -WorkingDirectory $root -WindowStyle Hidden `
            -ArgumentList '/c', 'dotenvx run -f .env -- dotnet run --project apps/api/src/EduQuest.Api/EduQuest.Api.csproj' `
            -RedirectStandardOutput $apiOut -RedirectStandardError $apiErr | Out-Null
        Wait-HttpOk -Url 'http://127.0.0.1:8085/health/live' -Label 'EduQuest API' -TimeoutSeconds 90 -ErrLog $apiErr
    } else {
        Write-Output 'EduQuest API is already listening on port 8085.'
    }

    if ((Get-ListeningPids @(3000)).Count -eq 0) {
        Write-Output 'Starting EduQuest Web (http://127.0.0.1:3000) with dotenvx .env...'
        Start-Process -FilePath 'cmd.exe' -WorkingDirectory $root -WindowStyle Hidden `
            -ArgumentList '/c', 'dotenvx run -f .env -- pnpm --dir apps/web dev' `
            -RedirectStandardOutput $webOut -RedirectStandardError $webErr | Out-Null
        Wait-HttpOk -Url 'http://127.0.0.1:3000/login' -Label 'EduQuest Web' -TimeoutSeconds 90 -ErrLog $webErr
    } else {
        Write-Output 'EduQuest Web is already listening on port 3000.'
    }

    & $nginxScript Start
}

function Show-StackStatus {
    Get-NetTCPConnection -LocalPort 80, 3000, 8085 -State Listen -ErrorAction SilentlyContinue |
        Select-Object LocalAddress, LocalPort, OwningProcess, @{N = 'Process'; E = { (Get-Process -Id $_.OwningProcess -ErrorAction SilentlyContinue).ProcessName } } |
        Sort-Object LocalPort | Format-Table -AutoSize
    $down = @(@{ Port = 8085; Name = 'API' }, @{ Port = 3000; Name = 'Web' }, @{ Port = 80; Name = 'Nginx' }) |
        Where-Object { (Get-ListeningPids @($_.Port)).Count -eq 0 } |
        ForEach-Object { "$($_.Name) ($($_.Port))" }
    if ($down) {
        Write-Output "EduQuest is not fully running. Stopped: $($down -join ', '). Use the Start action to start it."
        exit 1
    }
    & $nginxScript Check
}

function Get-SelectedLogTargets([string]$Svc) {
    if ($Svc -eq 'all') { return @($logSources.api + $logSources.web + $logSources.nginx) }
    return @($logSources[$Svc])
}

function Show-RuntimeLogs([string]$Svc, [int]$TailLines, [bool]$LiveFollow) {
    $targets = Get-SelectedLogTargets $Svc
    $modeLabel = if ($Raw) { 'raw/unmasked' } else { '70% masked & noise-filtered' }
    Write-Output "=== Runtime Logs (service=$Svc, mode=$modeLabel) ==="
    foreach ($t in $targets) {
        if (Test-Path -LiteralPath $t.Path) {
            $lines = @(Get-Content -LiteralPath $t.Path -Encoding UTF8 -Tail ($TailLines * 3) -ErrorAction SilentlyContinue)
            $kept = @($lines | Where-Object { !(Test-ShouldSkipNoiseLine $_) } | Select-Object -Last $TailLines)
            foreach ($line in $kept) { Write-Output "[$($t.Tag)] $(Format-MaskedLogLine $line)" }
        }
    }
    if (!$LiveFollow) { return }

    Write-Output "`n--- Streaming live logs ($Svc, $modeLabel). Press Ctrl+C to exit viewer (API/Web/Nginx keep running) ---"
    $offsets = @{}
    foreach ($t in $targets) {
        $offsets[$t.Path] = if (Test-Path -LiteralPath $t.Path) { (Get-Item -LiteralPath $t.Path).Length } else { 0L }
    }
    while ($true) {
        foreach ($t in $targets) {
            if (!(Test-Path -LiteralPath $t.Path)) { continue }
            $len = (Get-Item -LiteralPath $t.Path).Length
            $pos = $offsets[$t.Path]
            if ($len -lt $pos) { $pos = 0L }
            if ($len -gt $pos) {
                $fs = [System.IO.File]::Open($t.Path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
                try {
                    $fs.Seek($pos, [System.IO.SeekOrigin]::Begin) | Out-Null
                    $sr = New-Object System.IO.StreamReader($fs, [System.Text.Encoding]::UTF8)
                    while (!$sr.EndOfStream) {
                        $line = $sr.ReadLine()
                        if ($null -ne $line -and !(Test-ShouldSkipNoiseLine $line)) {
                            Write-Output "[$($t.Tag)] $(Format-MaskedLogLine $line)"
                        }
                    }
                    $offsets[$t.Path] = $fs.Position
                } finally { $fs.Dispose() }
            }
        }
        Start-Sleep -Milliseconds 350
    }
}

switch ($Action) {
    'Stop'    { Stop-EduQuestStack }
    'Start'   { Start-EduQuestStack; if (!$NoFollow) { Show-RuntimeLogs -Svc $Service -TailLines $Tail -LiveFollow:$true } }
    'Restart' { Stop-EduQuestStack; Start-EduQuestStack; if (!$NoFollow) { Show-RuntimeLogs -Svc $Service -TailLines $Tail -LiveFollow:$true } }
    'Check'   { Show-StackStatus }
    'Logs'    { Show-RuntimeLogs -Svc $Service -TailLines $Tail -LiveFollow:$Follow.IsPresent }
    'Follow'  { Show-RuntimeLogs -Svc $Service -TailLines $Tail -LiveFollow:$true }
}
