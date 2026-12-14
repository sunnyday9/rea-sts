$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$runtimePath = Join-Path $workspace 'runtime/Slay the Spire 2'
$exePath = Join-Path $runtimePath 'SlayTheSpire2.exe'
Copy-Item -LiteralPath (Join-Path $workspace 'runtime-config/override.cfg') -Destination $runtimePath
$evidenceDir = Join-Path $workspace 'evidence/raw'
New-Item -ItemType Directory -Path $evidenceDir -Force | Out-Null
$logPath = Join-Path $evidenceDir ('startup-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
$launchArgs = @('--headless', '--max-fps', '60', '--quit-after', '900', '--force-steam', 'off', '--log-file', ('"' + $logPath + '"'))
$process = Start-Process -FilePath $exePath -ArgumentList $launchArgs -WorkingDirectory $runtimePath -WindowStyle Hidden -PassThru
if (!$process.WaitForExit(45000)) {
    Stop-Process -Id $process.Id
    throw "Startup validation timed out. Log: $logPath"
}
if (!(Test-Path -LiteralPath $logPath)) { throw "Startup produced no log: $logPath" }
$log = Get-Content -Raw -LiteralPath $logPath
if ($log -match 'KeyNotFoundException|TypeInitializationException|Encountered error on game startup') {
    throw "Startup initialization regression reproduced. Log: $logPath"
}
if ($log -notmatch '\[Startup\] Time to main menu:') {
    throw "The main-menu startup marker was not observed. Log: $logPath"
}
if ($log -match '(?m)^(?:ERROR:|\[ERROR\])') { throw "Startup logged an error. Log: $logPath" }
Write-Output "Startup passed: main-menu marker observed with no logged errors. Log: $logPath"
