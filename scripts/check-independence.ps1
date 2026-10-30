param([string]$DistributionPath, [string]$DotnetPath)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
if (!$DistributionPath) { $DistributionPath = Join-Path $workspace 'game' }
$distribution = (Resolve-Path -LiteralPath $DistributionPath).Path
$required = @('ReaSpire.exe', 'ReaSpire.dll', 'Spire.Core.dll', 'ReaSpire.runtimeconfig.json', 'ReaSpire.deps.json', 'coreclr.dll', 'hostfxr.dll', 'hostpolicy.dll', 'System.Private.CoreLib.dll', 'System.Windows.Forms.dll')
foreach ($name in $required) {
    if (!(Test-Path -LiteralPath (Join-Path $distribution $name))) { throw "Missing standalone distribution file: $name" }
}
$files = @(Get-ChildItem -LiteralPath $distribution -Recurse -File)
$forbidden = @($files | Where-Object { $_.Name -match '(?i)(^sts2\.|SlayTheSpire2|Godot|Steamworks|steam_api|^fmod|^libspine|^Sentry|^0Harmony|^Vortice|^SmartFormat|\.pck$)' })
if ($forbidden.Count) { throw ('Original-game component found in standalone distribution: ' + ($forbidden.Name -join ', ')) }
$links = @($files | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint })
if ($links.Count) { throw 'Standalone distribution contains filesystem links instead of owned files.' }
$runtimeConfig = Get-Content -Raw -LiteralPath (Join-Path $distribution 'ReaSpire.runtimeconfig.json') | ConvertFrom-Json
if ($runtimeConfig.runtimeOptions.framework -or $runtimeConfig.runtimeOptions.frameworks) { throw 'Distribution requires an external .NET framework installation.' }
$dotnet = Join-Path $workspace '.tools/dotnet-9.0.320/dotnet.exe'
if ($DotnetPath) { $dotnet = (Get-Command $DotnetPath -ErrorAction Stop).Source }
$project = Join-Path $workspace 'standalone/Spire.Checks/Spire.Checks.csproj'
& $dotnet build $project --configuration Release --nologo --verbosity minimal
if ($LASTEXITCODE -ne 0) { throw 'Independent checks did not compile.' }
$checks = Join-Path $workspace 'standalone/Spire.Checks/bin/Release/net9.0/Spire.Checks.dll'
$verification = Join-Path $workspace '.verification'
New-Item -ItemType Directory -Path $verification -Force | Out-Null
$runId = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$referenceReport = Join-Path $verification ('references-' + $runId + '.json')
& $dotnet $checks --audit-assemblies $distribution --report $referenceReport
if ($LASTEXITCODE -ne 0) { throw 'Standalone managed dependency audit failed.' }
$isolated = Join-Path $verification ('isolated-game-' + $runId)
if (Test-Path -LiteralPath $isolated) { throw 'Isolation destination already exists.' }
New-Item -ItemType Directory -Path $isolated | Out-Null
& robocopy $distribution $isolated /E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS /XD (Join-Path $distribution 'userdata')
if ($LASTEXITCODE -ge 8) { throw 'Copying the isolated standalone distribution failed.' }
foreach ($name in @('ReaSpire.exe', 'ReaSpire.dll', 'Spire.Core.dll')) {
    $publishedHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes((Join-Path $distribution $name))))
    $isolatedHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([IO.File]::ReadAllBytes((Join-Path $isolated $name))))
    if ($publishedHash -cne $isolatedHash) { throw "Isolation copy differs: $name" }
}
$selfCheck = Join-Path $isolated 'self-check.json'
$start = [Diagnostics.ProcessStartInfo]::new()
$start.FileName = Join-Path $isolated 'ReaSpire.exe'
$start.WorkingDirectory = $isolated
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.RedirectStandardOutput = $true
$start.RedirectStandardError = $true
$start.ArgumentList.Add('--self-check')
$start.ArgumentList.Add('--self-check-output')
$start.ArgumentList.Add($selfCheck)
$absentRuntime = Join-Path $verification ('absent-dotnet-' + $runId)
$start.Environment['DOTNET_ROOT'] = $absentRuntime
$start.Environment['DOTNET_ROOT_X64'] = $absentRuntime
$start.Environment['DOTNET_MULTILEVEL_LOOKUP'] = '0'
$start.Environment['PATH'] = (Join-Path $env:SystemRoot 'System32')
$null = $start.Environment.Remove('SteamAppId')
$null = $start.Environment.Remove('SteamGameId')
$process = [Diagnostics.Process]::Start($start)
$stdout = $process.StandardOutput.ReadToEndAsync()
$stderr = $process.StandardError.ReadToEndAsync()
if (!$process.WaitForExit(45000)) { Stop-Process -Id $process.Id; throw 'Isolated application self-check timed out.' }
$stdoutText = $stdout.GetAwaiter().GetResult()
$stderrText = $stderr.GetAwaiter().GetResult()
if ($process.ExitCode -ne 0) { throw "Isolated application failed (exit $($process.ExitCode)): $stderrText $stdoutText" }
if (!(Test-Path -LiteralPath $selfCheck)) { throw 'Application did not produce its self-check report.' }
$result = Get-Content -Raw -LiteralPath $selfCheck | ConvertFrom-Json
if (!$result.Success) { throw 'Application self-check reported failure.' }
$isolatedRoot = [IO.Path]::GetFullPath($isolated).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
foreach ($property in @('AppBaseDirectory', 'RuntimeDirectory', 'RuntimeCoreLocation', 'GameCoreLocation')) {
    $reported = [string]$result.$property
    if (!$reported -or ![IO.Path]::GetFullPath($reported).StartsWith($isolatedRoot, [StringComparison]::OrdinalIgnoreCase)) { throw "Application $property resolved outside its isolated distribution: $reported" }
}
$report = [pscustomobject]@{
    Success = $true
    Distribution = $distribution
    PublishedFiles = $files.Count
    ForbiddenOriginalComponents = $forbidden.Count
    ManagedReferences = (Get-Content -Raw -LiteralPath $referenceReport | ConvertFrom-Json).Assemblies
    IsolatedDistribution = $isolated
    InvalidExternalDotnetRoot = $absentRuntime
    SelfCheck = $result
    Scope = 'Static dependency inspection plus fresh-process self-check using only copied distribution and Windows system facilities.'
}
$evidence = Join-Path $workspace 'evidence'
New-Item -ItemType Directory -Path $evidence -Force | Out-Null
$reportPath = Join-Path $evidence 'standalone-independence.json'
$report | ConvertTo-Json -Depth 12 | Set-Content -Encoding utf8 -LiteralPath $reportPath
Write-Output "Standalone independence passed. Report: $reportPath"
exit 0
