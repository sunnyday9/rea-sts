# Standalone reconstruction: mechanics and evidence

The active implementation under `standalone/` is newly written code. Its
renderer draws its own shapes and interface; its campaign, card rules, enemy
state machines, persistence, and RNG are independent implementations. The
published `game/` directory must contain only these application assemblies and
the Microsoft platform runtime needed to run them. Original executable files,
Godot libraries, resource packs, art, audio, and Steam libraries are outside
the active build and launch path.

## Pre-release research candidate, 2026-10-30

The hashes below identify the private research candidate before version metadata
was set for v0.1.0. Published release hashes and hosted checks are recorded in
the release's `validation.json`; they must not be inferred from these older hashes.

Application SHA256:
`83c5a6b304f1dc1d4a8c9142feade23573d5d598fd30a3fc902cb4f0d6f98514`.
Core SHA256:
`abcceaa530c1bfbcd65248244bd8dc3ae7475eceec7cd5a7c86cbd49c6ee7650`.
The checked and published cores match. Local CI passes 73 engine checks,
28 UI/checkpoint checks and 176 renderer fixtures. Five source-derived suites
run 962 scenarios: 596 fully asserted, 366 partial, zero assertion failures.
The extracted candidate passes distribution isolation. Save and settings hashes
remain unchanged. See [the remediation checklist](fidelity-remediation.md) for
fixed defects, precise remaining work and limits on these claims.

Current REA records are under
`evidence/raw/independent-20261030-210337-f63ada/` and match these assemblies.
The build manifest links the exact reports and candidate ZIP. Native campaign
acceptance of this corrected build is pending; earlier native records below
belong to their earlier hashes. `evidence/continuation-native-encounter.json`
records a five-turn Necrobinder victory, rewards and Chinese save/resume on the
preceding package. After a starter-relic wording update, the current extracted
package resumed that isolated checkpoint through its normal Chinese interface;
`evidence/continuation-native-resume.json` records that narrower current check.
Neither record establishes full native campaigns. Final release approval remains false.

## Historical initial character expansion, 2026-10-30

That historical application SHA256 is
`a0623315cddb6835a91cfe07e5891395ecff2f191a7fc51b150cfe66eaebeb69`;
the core is
`4e54d05ea4bd5e06bc764117c9881bcf07c4c7323972085c617e38993ccee7e3`.
The checked core matches the published core byte-for-byte. The build adds Silent,
Regent, Necrobinder and Defect, with 484 catalogue cards, 51 relics and 18 potions
across the independent game. All 364 declared entries in those four character
pools match the reviewed metadata. Multiplayer entries remain reference-only.
See [character expansion](character-expansion.md) for exact scope and remaining
behavioral fidelity gaps.

The current evidence records 46 passing core checks, 27 UI/checkpoint checks and
176 bilingual offscreen fixtures. Targeted native Windows acceptance verified
Silent selection, a pending Survivor choice through Save & Quit/Continue,
selection confirmation, targeting, a turn transition, full Chinese rules and a
Defect library filter. It did not complete an encounter or campaign, or play all
characters natively. The original player save and settings remain byte-identical
to their pre-update backup. The distribution audit found zero original-game
components and started the copied package without Steam or external .NET.

Current REA evidence is under `evidence/raw/independent-20261030-004513-21048a/`.
Application artifact evidence is
`ev_d484fafc1fa48a5582fc7fee45666e96a6fa480fa28f84b36c14dd41c1f0f6d5`;
core artifact evidence is
`ev_19d5549bc840cf96648293c8558adda4bf25cabb3e2f5a612ee15b5eed38d6ac`.
Member summary evidence
`ev_fa01668d7c775c8e0ac96fbb501a8c76a4141db5eb5a930a27f648f4f0f91ba2`
reports complete coverage within its static view, with 91 TypeDef and 1,034
MethodDef metadata rows. Static inspection is separate from behavior validation.
`evidence/standalone-build-manifest.json` links the current reports, hashes and
isolated distribution. The following sections retain historical evidence.

## Historical libraries build, 2026-10-29

That historical application SHA256 is
`9b523fb646f1c038c40af4c8acbb71be4d0d89495a68367912a5d57fdbc77987`;
the core is
`ee0d3b4ff9ecf072b0050b9fabade740a3f2e31c5d5dc0f388e4eabc586f9a81`.
The core now shares immutable encounter definitions between gameplay and the
enemy library. All 23 rules checks were rerun and pass; the tested core matches
the published core byte-for-byte. Twenty UI/checkpoint/catalog checks,
64 bilingual renderer fixtures and native saved-expedition library acceptance
pass. Existing card/campfire previews remain covered. See `reference-libraries.md`
and the current `standalone-build-manifest.json` under `evidence/` for exact
paths and limits. The native check navigated libraries on a copied Act 2 save;
both that copy and the main save retain the pre-update bytes. It did not play
new combat or a full campaign.

REA application artifact evidence for that build is
`ev_16acce63af907d85500b15b5545fada50b51241a6bf6954f0b6cf33a0e8c0fcd`;
core artifact evidence is
`ev_fcd71f2cd590a12f0a7dc0689eed1361bc933382bdde1c8b13c8ee4a2f5c3184`.
Its core member evidence
`ev_80e36ce0a9483359422d8ce0ba08c70548ca9d00cde9c0b18736507a44fe4bef`
reports complete coverage of 35 types and 394 methods. Raw records are under
`evidence/raw/independent-20261029-173631-d92a0c/`. The latest independence
check used `.verification/isolated-game-20261029-173634-304/`.

The sections below retain earlier investigation and acceptance history; their
older hashes and copy paths identify those earlier builds, not the current one.

## What REA established

Earlier REA analysis identified the selected source artifact by SHA256
`0861bfa1df347538d932f22d580e75420f08082792eb914e53b4882764acdbe9`
and module MVID `73b63ee0-6c0a-47bb-b0d1-b21f6d94222e`.
Managed artifact evidence
`ev_e404a49c43c8c6cdade054256faf2976195e0f59e47621114d7012513bf41169`
established PE/CLI, CIL, x64 and .NET 9 identity. A focused member inspection,
`ev_03c117a82828d35a65ca06f604d373a818ab3fea0424e44196fccfce3ba3d2b2`,
hit REA's 64 MiB metadata representation limit. Its unexamined methods do not
establish numeric mechanics or method equivalence.

The old PCK inventory evidence
`ev_3da8c94bbae961f0bf33bff92f0ce5b55ec6468fc15302285922e3bf58fc0b98`
describes the source package. That package is not an application resource for
the independently written game. Recovered source was investigation material;
it is not linked into, copied into, or loaded by the active application.

## Observed starting rules

The prior interactive observations recorded in `reconstruction-evidence.md`
provide the following narrow mechanics anchors. Those observations were made
on the earlier recovered-assembly runtime, so they are not evidence of the new
implementation's correctness until independently tested.

| Rule | Observation used as a reconstruction anchor |
| --- | --- |
| Starting character | 80 HP, 99 gold, five Strikes, four Defends, one Bash |
| Turn | Three energy; five-card opening hand |
| Strike | One energy; six damage |
| Defend | One energy; five block |
| Bash | Two energy; eight damage and two Vulnerable |
| Vulnerable | A subsequent six-damage Strike dealt nine |
| Block | Five block reduced a twelve-damage attack to seven HP loss |
| Starting relic | Combat victory healed six HP, from 67 to 73 in the observed encounter |

The new campaign layout, encounter distribution, balance, additional content,
presentation, and some detailed interactions are authored design choices.
Their inclusion is not a claim that all original cards, bosses, random seeds,
ordering details or campaign content have been reconstructed exactly.

## Verification boundaries

`Spire.Checks` exercises the real new engine with deterministic fixtures and
save/load continuations. It includes direct damage/block/status, invalid-action
resource preservation, map progression, shop/reward single-claim behavior,
upgrades, exhaust/draw, and three-act progression checks. Controlled fixtures
separate rule correctness from the question of whether a campaign is balanced.
Test results must be read from the latest generated report; this document does
not assert that an unrun or failing check passed.

The completed regression run passed 23 checks with no build warnings or
errors. Its twelve-seed ordinary-action policy sweep completed seven full
three-act victories and five defeats without stalls. Exact results and seeds
are in `evidence/standalone-core-checks.json`. Controlled boss fixtures and the
ordinary-action sweep are reported separately in that file.

One actual logic defect was reproduced during validation: the final turn of
player Vulnerable expired before the enemy attack, so an intent showing 18
damage with 5 Block caused only 7 HP loss. The red check expected 13 HP loss
(80 to 67) and observed 80 to 73. The engine now expires that status after the
enemy phase; the retained regression passes with the displayed damage.

`scripts/check-independence.ps1` audits managed references and published file
names, copies the distribution into a separate workspace folder, and starts its
no-GUI self-check with an invalid external .NET root and minimal PATH. It checks
that the application and loaded core runtime resolve within that copied folder.
This demonstrates independence from the Steam library and installed .NET for
that exercised startup path. Normal Windows system DLLs and fonts remain
platform dependencies. This is separate from live UI/gameplay validation.

## REA inspection of the earlier language-support implementation

REA also inspected the newly authored published assemblies, rather than using
the original game as the running application. Core artifact evidence
`ev_2bff0299bec72b3ad46d679ea78a453624c611be152a75d3857d5d2b04b986a8`
has complete identity coverage. Member evidence
`ev_d3d42bc318c6c4450995cf050a201485db25a8b6a03d188dae4c5c4aea5895ac`
has complete coverage of 31 types, 158 fields, 351 methods, 180 member references,
2,059 call edges, 406 field accesses and 498 user strings. Application artifact
evidence for the interface with visual identities and language support is
`ev_5baf45d11ec8f534a79cb6aaadfae36e831811f3cc7c4a8c6327f68403ea9b9f`.

The raw records are under
`evidence/raw/independent-20261028-200228-f56d50/` (core) and
`evidence/raw/ui-language-app-20261029-133051/` (current application).
Regenerate new records with
`scripts/inspect-independent.ps1`. These observations establish the inspected
artifact facts and remain separate from runtime/gameplay claims.

The earlier published-distribution audit passed with 270 files, zero forbidden
original-game components, and no unexpected managed assembly references.
The copied application exited successfully with `DOTNET_ROOT` and
`DOTNET_ROOT_X64` set to a nonexistent directory, multilevel lookup disabled,
only Windows System32 on PATH, and Steam application IDs removed from the
child environment. The application directory, core runtime directory,
`System.Private.CoreLib.dll`, and `Spire.Core.dll` all resolved inside
`.verification/isolated-game-20261029-132805-868/`. Seed 4242's fresh state and
save/load roundtrip passed there. The copy is retained for subsequent live
UI verification; the audit itself did not drive the desktop.

That earlier published core SHA256
`83e6b13467188ce98734da4a53f0f988fd0c14184946f248e25794d12d2bfcc8`
matched the core exercised by the original 23-check suite. The latest paths,
managed references and self-check results are now in
`evidence/standalone-independence.json` for the current build described above.

## Native gameplay acceptance, 2026-10-29

Windows Computer Use operated the earlier isolated distribution
`.verification/isolated-game-20261029-130338-157/` through its real
window. A new seed-12764593 expedition entered the first Mossjaw encounter.
Keyboard card selection, mouse targeting and end-turn input worked. Three
Strikes reduced enemy HP from 46 to 28; Bash then reduced it to 20 and the next
Strike to 11. Enemy attacks reduced player HP from 80 to 68 to 62. Victory
restored six HP. The reward controls added 21 gold and Shrug It Off: 68 HP,
120 gold and 11 cards on returning to the map.

Save & Quit closed the application. Relaunching that executable and choosing
Continue restored the same map, HP, gold and deck count. The saved JSON remains
under the isolated copy's `userdata/`; the main deployment's save slot is fresh.
This verifies one native encounter and save/resume, not every screen, encounter,
or a complete human-played campaign. See `evidence/standalone-live-acceptance.json`.

The published application also exported four offscreen fixtures (menu, map,
combat and rewards) using its actual drawing routines. Those images were
inspected for readability. They are renderer tests, not desktop screenshots or
additional interactive play evidence. Their paths and hashes are recorded in
`.verification/renderer-fixtures-final/render-manifest.json`.

The later interface/language update retains that same core hash. Its own
published-package isolation check, bilingual renderer fixtures and native
language-switch/combat checks are documented in `interface-and-languages.md`
and `evidence/ui-language-live-acceptance.json`. The earlier native encounter
record belongs to the earlier interface hash; it is not a claim of replaying
the full encounter on every subsequent interface build.
