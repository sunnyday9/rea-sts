$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$dotnet = Join-Path $workspace '.tools/dotnet-9.0.320/dotnet.exe'
$project = Join-Path $workspace 'tests/SerializerCompatibility/SerializerCompatibility.csproj'
& $dotnet build $project --configuration Release --nologo --verbosity minimal
if ($LASTEXITCODE -ne 0) { throw 'The compatibility harness did not compile.' }
$harness = Join-Path $workspace 'tests/SerializerCompatibility/bin/Release/net9.0/SerializerCompatibility.dll'
$runtime = Join-Path $workspace 'runtime/Slay the Spire 2'
$dependencies = Join-Path $runtime 'data_sts2_windows_x86_64'
$reports = Join-Path $workspace '.tools/serializer-compatibility'
New-Item -ItemType Directory -Path $reports -Force | Out-Null
$baseline = Join-Path $reports 'original.json'
$result = Join-Path $reports 'rebuilt.json'
& $dotnet $harness --assembly (Join-Path $workspace '.tools/original/sts2.dll') --dependencies $dependencies --release-info (Join-Path $runtime 'release_info.json') --output $baseline
if ($LASTEXITCODE -ne 0) { throw 'Original serializer fixture validation failed.' }
& $dotnet $harness --assembly (Join-Path $workspace 'src/sts2/bin/Release/net9.0/sts2.dll') --dependencies $dependencies --release-info (Join-Path $runtime 'release_info.json') --baseline-report $baseline --output $result
if ($LASTEXITCODE -ne 0) { throw 'Rebuilt serializers differ from the original fixture results.' }
Write-Output "Serializer compatibility passed. Report: $result"
