# Building REA Spire

Use Windows x64, PowerShell 7 and the exact .NET SDK in `global.json` (9.0.320).
The source checkout needs no original game installation, Steam, REA or Godot.
NuGet restores Microsoft build/runtime dependencies from nuget.org.

```powershell
git clone https://github.com/sunnyday9/rea-sts.git
cd rea-sts
./scripts/build.ps1 -DotnetPath dotnet
./Play.cmd
```

The build publishes independent projects to `game/` with the runtime included.
Saves/settings stay in `game/userdata/`; builds preserve them and refuse to
replace a running deployment. Do not publish or commit that folder.

```powershell
./scripts/ci.ps1 -DotnetPath dotnet
./scripts/package-candidate.ps1 -DotnetPath dotnet
```

Reports are under `.verification/ci/`. CI checks a copied deployment with an
unavailable external .NET runtime and restricted PATH. It does not open or modify
your expedition. ZIPs are written under `.verification/packages/` without userdata.

`--character-vectors <file> --report <path>` on `Spire.Checks.dll` returns 0 for
complete assertions, 1 for failures, and 3 for partial coverage. CI permits the
documented partial scenarios within the coverage baseline; failures block release.
Original research paths/hashes are provenance, not repository dependencies.

For a named, locally checked package:

```powershell
./scripts/package-candidate.ps1 -DotnetPath dotnet -PackageName ReaSpire-v0.1.0-windows-x64
```

The version-tag workflow rebuilds on GitHub and publishes its own tested artifact.
See [release automation](RELEASE_PROCESS.md).
