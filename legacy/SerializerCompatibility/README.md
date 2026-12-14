# Serializer compatibility

This console exercises the real serializer contexts in a caller-selected sts2.dll.
It checks typed values before and after JSON roundtrips, then can compare those
values and serialized JSON against an original-assembly baseline.

The harness targets .NET 9 and has no package dependencies. It loads game types in a
separate AssemblyLoadContext, shares the host BCL, resolves managed dependencies
from the selected directory, and rejects native-library loads. It does not invoke
the game entry point, native Godot functions, saves, profiles, or network code.

From the repository root, in PowerShell:

    $dotnet = Join-Path (Get-Location) '.tools\dotnet-9.0.320\dotnet.exe'
    & $dotnet build tests/SerializerCompatibility -c Release
    $harness = 'tests/SerializerCompatibility/bin/Release/net9.0/SerializerCompatibility.dll'
    $game = 'D:\SteamLibrary\steamapps\common\Slay the Spire 2'
    $dependencies = "$game\data_sts2_windows_x86_64"
    & $dotnet $harness --assembly "$dependencies\sts2.dll" --dependencies $dependencies --release-info "$game\release_info.json" --output .tools/serializer-compatibility/original.json
    & $dotnet $harness --assembly '<path to rebuilt sts2.dll>' --dependencies $dependencies --release-info "$game\release_info.json" --baseline-report .tools/serializer-compatibility/original.json --output .tools/serializer-compatibility/rebuilt.json

An exit code of zero means the selected fixture checks passed. For a comparison,
both typed values and JSON structure must match. ExactSerializedOutput separately
reports text equality, including property order and formatting, but formatting
differences alone do not fail semantic compatibility.

Coverage:

- Release info from the supplied release_info.json: required properties, custom
  date conversion, integer value, and roundtrip.
- Dynamic variable dictionary: high-precision and negative decimals, true/false,
  Unicode, escaping, empty string, null/default fields, dynamic string, and base dynamic.
- Save metadata context: a large Int64.
- Metrics context: an achievement metric with all five properties.
- Game info context: a keyword record with init-only string properties.

These checks cover all five regenerated contexts with bounded fixtures. They do
not validate all nested save/metrics types, polymorphic game-info lists, original
runtime-version behavior, native integration, or gameplay.
