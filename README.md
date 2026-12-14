# REA Spire

An independent Windows deckbuilding game with authored gameplay, interface and
procedural artwork. Offline, single-player, English and Simplified Chinese.

**v0.1.0 is the first playable release.**
[Download the Windows ZIP](https://github.com/sunnyday9/rea-sts/releases/latest)
or read the [简体中文说明](README.zh-CN.md).
Choose Ironclad, Silent, Regent, Necrobinder or Defect. The four added character
catalogues follow the retained v0.111.0 research snapshot. There are 484 catalogue
entries, 51 relics and 18 potions. Multiplayer-only cards are reference entries;
exact original-game fidelity remains partial. Balance testing and full native
campaigns are not requirements for this playable release, per the owner's decision.

Download `ReaSpire-v0.1.0-windows-x64.zip`, extract the whole archive, open its
game folder and run `Play.cmd`. No Steam or separate .NET installation is needed.
The campaign has three randomized acts, combat, elites, bosses, shops, events,
rewards, camps and upgrade previews. Libraries preview cards, enemies by act,
relics and potions. Right-click cards for full rules; combat terms are highlighted.

## Build and check

On Windows x64, install PowerShell 7 and the .NET SDK pinned in `global.json`:

```powershell
./scripts/build.ps1 -DotnetPath dotnet
./Play.cmd
./scripts/ci.ps1 -DotnetPath dotnet
./scripts/package-candidate.ps1 -DotnetPath dotnet
```

The source and build do not require Steam, original game files or REA. Research
specifications contain provenance paths and hashes; referenced original sources
are intentionally absent. CI explicitly skips auditing those absent source files
while still comparing authored runtime metadata with the reviewed specifications.

Packages bundle the Microsoft runtime. Players extract the whole ZIP
and run Play.cmd. Saves/settings live in game/userdata/ and are excluded from
source exports and packages. This independent project is unaffiliated with the
original game's creators. See [player guide](docs/release/PLAYER_GUIDE.md),
[release process](docs/release/RELEASE_PROCESS.md), and
[readiness status](docs/release-readiness.json).

Branch pushes and pull requests run Windows CI. Version tags run the same checks
and publish the tested ZIP, SHA-256 checksums, player guide and validation report
as a GitHub Release. Failed checks block publication. See the
[build guide](docs/release/BUILDING.md) and [remaining work](docs/fidelity-remediation.md).

Checks cover 73 engine regressions, 28 UI/checkpoint checks, 176 renderer fixtures
and package isolation. Of 962 source-derived scenarios, 596 are fully asserted
and 366 remain partial, with no covered assertion failures. These are verification
gaps, not 366 missing cards. Advanced combinations may still differ from the
researched game; a green build does not establish complete fidelity or balance.

简体中文：本项目为独立编写的离线卡牌游戏，支持五名角色与简体中文。v0.1.0 为首个
可玩发布版本，仍有复杂组合的部分验证工作。完整解压后运行 Play.cmd 即可游玩。
