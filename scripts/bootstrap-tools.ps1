$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$toolRoot = Join-Path $workspace '.tools/rea'
& npm install --prefix $toolRoot --save-exact --no-audit --no-fund --omit=optional node@24.22.1 rea-agents@6.8.0
if ($LASTEXITCODE -ne 0) { throw 'Local toolchain installation failed.' }
& (Join-Path $PSScriptRoot 'rea.ps1') --version

$sdkRoot = Join-Path $workspace '.tools/dotnet-9.0.320'
if (!(Test-Path -LiteralPath (Join-Path $sdkRoot 'sdk/9.0.320/dotnet.dll'))) {
    $sdkArchive = Join-Path $workspace '.tools/dotnet-sdk-9.0.320.zip'
    $sdkUrl = 'https://builds.dotnet.microsoft.com/dotnet/Sdk/9.0.320/dotnet-sdk-9.0.320-win-x64.zip'
    $sdkSha512 = '78b8dde4e75e1f0d084f5d80210772fd824c7b197387bcdbbac070767368e433e42e0a57c2c95e8f3b980ca1d1bba8c38b110b6d59bfec7ca60d562f88cc4091'
    if (!(Test-Path -LiteralPath $sdkArchive)) {
        Invoke-WebRequest -Uri $sdkUrl -OutFile $sdkArchive
    }
    if ((Get-FileHash -Algorithm SHA512 -LiteralPath $sdkArchive).Hash -ne $sdkSha512) {
        throw "SDK archive checksum failed: $sdkArchive"
    }
    New-Item -ItemType Directory -Path $sdkRoot -Force | Out-Null
    & tar -xf $sdkArchive -C $sdkRoot
    if ($LASTEXITCODE -ne 0) { throw 'Extracting the isolated SDK failed.' }
}
& (Join-Path $sdkRoot 'dotnet.exe') --version
if ($LASTEXITCODE -ne 0) { throw 'The local .NET SDK did not start.' }
