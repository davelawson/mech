# Testing

Tests are split into **test groups**, mostly one per screen. A group is a part of the headless Godot test scene (`Tests/SmokeTests.tscn`), the xUnit classes in `Tests.Unit/` that check its models, or both. Run only the groups covering the code you changed:

```sh
scripts/mech test hangar            # one group
scripts/mech test roster hangar     # several groups
scripts/mech test --list            # group names
scripts/mech test                   # full suite, about 2.5 min
scripts/mech capture combat-ui      # rendered run with screenshots in TestResults/
```

`scripts/mech test` builds once, then runs each named Godot group as its own headless process, at most four at a time (`MECH_TEST_JOBS=8` allows more). The slowest groups start first. The group's unit classes run alongside as one more job. Each job prints one line, with its check count and seconds. Its full output is in `TestResults/test-logs/<job>.log`, and a failure prints the first error lines and the log path. An unknown group name fails and lists the valid ones.

To run Godot groups in a single process, without their unit classes, use `godot --headless --path . --scene res://Tests/SmokeTests.tscn -- --groups=roster,hangar`. `capture` runs its groups this way, one after another, because a windowed run needs focus.

## Unit tests

The engine-free check suites run only as xUnit tests in `Tests.Unit/`, without starting Godot:

```sh
scripts/mech unit                   # same as dotnet test --project Tests.Unit
```

Each test class runs one suite from `Tests/` (`CatalogChecks`, `CampaignChecks`, `MissionChecks`, `SalvageChecks`, `ReputationChecks`, `RosterChecks`, `ServiceRecordChecks`, `TravelChecks`, `HangarChecks`, `NetworkChecks`, `CombatChecks`, `PatrolChecks`, `TakeAndHoldChecks`, `TacticsChecks`, `TerrainChecks`) and reports every failed check, not only the first. xUnit runs classes in parallel. The longest suites are split into parts, each with its own class (`TerrainGeneration`, `TerrainSeed7`, `TerrainSeedMinus41`, `TerrainFeatures`, `TerrainEngagements`, `TerrainLanceEngagement`, `NetworkSessions`, `NetworkReplica`), and the suite's `Run` still calls every part. Split any part that grows past about 20 s the same way. A whole run takes about 1.5 min, led by terrain generation (each map takes 1–2 s on the 15 m grid) and the terrain engagements; under that parallel load several combat suites run past 20 s too. GitHub Actions (`.github/workflows/unit-tests.yml`) runs it on every push and pull request.

These suites must stay engine-free: they may use Godot math structs (`Vector2`, `Vector3`, `Mathf`) but nothing that calls into the engine, such as `GD.Print`, nodes, resources, or static members of node classes that build meshes or materials. Write diagnostic output with `Console.WriteLine`. An engine call crashes the unit run with exit code 139 rather than failing a check. Hardpoint data therefore lives in `PreparedMechModels`, not on `MechModel`.

`scripts/mech test <group>` runs a group's unit classes for you. `unit_classes` in `scripts/mech` maps each group to its classes: `map` → `Travel`, `roster` → `Roster`, `ServiceHistory`, `hangar` → `Hangar`, `missions` → `Missions`, `Reputation`, `SalvageAndInsurance`, `finance` → `Campaign`, `multiplayer` → `Network*`. `catalog` → `Catalog` and `combat-sim` → `Combat`, `Patrol`, `TakeAndHold`, `Tactics`, `Terrain*` are unit classes only. When you add a suite or a class, add it there and here. Run `scripts/mech unit` for the whole unit suite. `SkillUseRates` is explicit, so neither runs it: it measures the [skill gain lottery](combat-tuning.md#skill-gain-lottery)'s rates over simulated battles in about ten minutes, when run on its own with `--explicit only`.

Generating a battlefield takes about 1–2 s on the 15 m grid (0.25–0.65 s on the old 30 m grid). It once took longer still, before navigation edges were evaluated once per pair and in parallel rows. Check how long a new test spends building terrain before adding many maps.

## Groups

| Group | Covers | Run it when changing |
|---|---|---|
| `menu` | Main menu start, back navigation (right-click/Escape), nested navigation routes, Resume, unsaved-change prompts, loading from the save grid and failed saves and loads | `MainMenuScreen`, `CommandNavigator`, `CampaignDialog`, `CampaignStore`, `SaveBrowser` |
| `draft` | Starting scenario dialog, the Just Starting Out draft, initial draft, legacy-save draft, every portrait in `Data/pilots.json` and the missing-texture fallback | `DraftScreen` |
| `office` | Office artwork, wall chart, missing artwork | `OfficeScreen`, `ArtworkHotspot` |
| `map` | Map transform, star map zoom/pan/mouse, DropShip locator, travel UI and model, system owners | `MapScreen`, `MapViewport`, `MapTransform`, `StarChart`, `Travel`, `Data/system-factions.json` |
| `roster` | Roster model, service histories (what each event records and when, wording, order, deployment changes, saving and older saves; the rolodex Record and History tabs), MechWarrior generation (skill costs, ranks and their names, point rolls, rank distribution, draft-pool brackets, portraits, names and callsigns, salaries), skill growth (thresholds, the 1d6 check, one success per skill, the lottery, banking and saving progress), rolodex (with skill progress bars), injured and memorial records, the Just Starting Out draft model, the For hire section (Recruit, Dismiss and its confirmation) | `RolodexPanel`, `RosterUi`, `Roster`, `ServiceRecord`, `PilotGenerator`, `SkillGrowth`, `Data/pilots.json` |
| `hangar` | Hangar model, free and weighted heat sinks and the engine's internal sinks, assignments and swaps, the pilot's skill progress bars, moves to and from the reserves, the lance drop list and roster strip filter, hangar board and location panels, the funds panel (colour against the next quarterly payment, tooltip), loadout removal and installation (drag and drop), weapon mount slots, over- and undertonnage (limit, speed, warning), Apply/Reset and pending changes, Inventory/Market tabs, market stock and pending purchases, right-click buying into Inventory, Repair Armor / Repair All buttons and Cancel Repair | `HangarScreen`, `HangarLocationPanel`, `HangarStorageLine`, `HangarDragItem`, `HangarConditionBar`, `MechPreview`, `Equipment` |
| `missions` | Mission board model, reputation, salvage and insurance settlement, skill gains banked on settlement, enemy ranks saved under their former names, and phone overlay | `MissionsPanel`, `Missions`, `Reputation`, `Factions`, `Salvage` |
| `finance` | Campaign model, calendar (Snooze, the upcoming-events panel and its model, Next Day, jumping to an event, held notices), quarterly payments, save slots (`SaveLibrary`) and the save grid (empty slot, name prompt, overwrite, paging), bankruptcy, repair orders (estimates, parts, bays, queue, cancelling, completion), system ratings and equipment markets (stocking, rollover, buying), salaries on the bill, hiring lists (slots, generated recruits, turnover, hiring costs, dismissal) | `Campaign` (time and money), `CalendarPanel`, `SaveLibrary`, `SaveBrowser`, `Repairs`, `Market`, `Recruitment` |
| `catalog` | Mech and weapon definitions (unit tests only) | `CatalogLoader`, `GameDefinitions`, `WeaponDefinitions`, `DefinitionText`, `Data/` |
| `combat-sim` | Combat simulation (time scale, weapons, the itemized target number and its to-hit tooltip text, desired speed, ammo economy, heat and climate, twisting, sensors, following, jumping, critical hits and ammunition explosions, knockdowns, Grit, stress and nerve checks, ejection, enemy surrender and fleeing, hostages and ransom, skill use counting and skill gain checks, log, the post-battle summary's conditions, weapon tallies and highlights), the drop phase (zones, choosing and confirming sites, Force Start, landing), patrols (layout, passive and hunting groups, visiting, extraction, replication), control zones and Take and Hold (control, the objective's layout, garrison posts, inbound waves and their arrival and timing, leading the advance, outcomes, AI, replication), the enemy tactics (enemy lances and their landing, route-search throttling, what the AI knows, focus fire and target switching, strafing, running and standing still, cohesion and joining, pulling back, routing and rank, roles, fire support and scouts, adaptive heat limit and ammo economy, covering a mate) and terrain, biomes, buildings, lakes, rivers, the sea, roads and bridges (unit tests only) | `Combat`, `ToHit`, `CombatSkillUse`, `ControlZone`, `TakeAndHold`, `EnemyTactics`, `Drop`, `CriticalHits`, `Knockdowns`, `Stress`, `Patrol`, `Heat`, `BattleSummary`, `Highlights`, `Biome`, `Jumping`, `TorsoTwisting`, `BattlefieldTerrain`, `BattlefieldTerrainLiquids`, `BattlefieldTerrainRoads`, `CircleUnion`, `CombatLog`, `MechLocomotion` |
| `combat-ui` | Combat layouts, the time panel (pause, 1x and 4x buttons and hotkeys), the controls panel (`?`), the speed gauge and desired speed, the ammo economy gauge, the details panel's to-hit tooltip, the unit cards' display-only gauges, global tactical focus, the Maintain Range row, priority targeting by right-click, picking, battle silhouette outlines (mask wiring headless; ring width, hover width, overlap, hidden-edge opacity and defeated mechs only in `capture` runs, `combat-outline*` screenshots), detection overlay, shot effects, critical-hit and ammunition-explosion effects, knockdown falls, stress faces on cards, the unit cards' one-line names, width cap, gap and left justification, and status glyphs, the details panel's height, the tactical HUD (full-window battlefield, translucent overlays, unit card focus glide, contact cards, the details panel hidden with nothing selected, the objective text and fading notices), the paperdoll and the battlefield label (friendlies only), the two-press Eject button, the surrender notice, tactical screen, the drop phase banner (choosing a site by click, refused sites, Ready), Quick Launch and mission settlement with the salvage picker, the results' Outcome (with skill growth lines after a mission), Mechs and Highlights tabs and opening weapon tables, Audio from the Combat menu, jump targeting, simulated patrols, simulated Take and Hold (the control bar under the objective, the reinforcements line, the contested readout and log) | `CombatScreen`, `CombatResults`, `CombatControlsPanel`, `TimeControlIcon`, `CombatViewport`, `BattlefieldOutline`, `MechSilhouette`, `CriticalEffects`, `CombatPaperdoll`, `WeaponToggle`, `CombatLogPanel`, `BattlefieldTerrainView`, `ControlZoneBar` |
| `combat-layout` | Combat layout subset of `combat-ui` (freeze regression); not in the full run | as `combat-ui`, for a quick check |
| `shot-effects` | Shot, critical-hit and knockdown effect subset of `combat-ui`; not in the full run. Use `scripts/mech capture shot-effects` for effect screenshots without the pointer-sensitive picking checks | as `combat-ui`, for a quick check |
| `mech-visuals` | Imported models, gaits, jump poses and jets, knockdown stand-up poses, damage hiding, blueprint framing, weapon hardpoints | `MechModel`, `MechLocomotion`, `JumpJets`, `PreparedMechModels`, `PreparedModelLoader`, `WeaponMounts`, `Assets/` models and weapon libraries, `Data/mech-models.json` |
| `multiplayer` | Co-op protocol and sessions (engine-free), battle replicas matched field by field against a fought battle and following the leader's speed, then the app as leader and as a joined player over ENet loopback in one process: lobby, drafts, commands, sync, leader-only controls, per-player battle speed picks and their flashing time buttons, disconnects, offers withdrawn from the phone while a joined player reads them, co-op force selection, the co-op drop phase (seeing other players' sites, Ready, Force Start), battles, pings and results (the salvage list, read-only, for a joined player), waiting for a dropped player, Stop Waiting, Rejoin and the leader leaving, co-op save slots (resuming a chosen save, the cabinet in co-op, loading mid-game back to the lobby) | `CoopSession`, `NetProtocol`, `ENetTransport`, `LobbyScreen`, `HostAddress`, `RouterPort`, `CombatState`, co-op paths in `CommandApp`, `CombatScreen` and `MissionsPanel` |
| `layout` | Window scaling and office hotspots at several window sizes | `Ui`, `NativeViewportContainer` |
| `audio` | Packaged cue and music files, button hover and press sounds, the Audio panel (open, sliders to buses, mute, saving, right-click/Escape/Back), voice caps, music contexts and crossfade, footfalls, battlefield fire and impact sounds and the battlefield listener | `Sound`, `AudioSettings`, `AudioPanel` (also `combat-ui` for Audio in battle), `CombatAudio`, `Assets/Audio/`, sound hooks in `CombatViewport`, `CriticalEffects` and `MechLocomotion` |

A test file under `Tests/` belongs to the group that calls it, or whose unit classes run it. When you change a test, run that group.

## Full suite

Run the full suite (`scripts/mech test` with no groups) when you change shared code:

- `CommandApp.cs`, `Ui.cs`, `Campaign.cs` / `CampaignStore.cs` / `SaveLibrary.cs` save formats
- `WeaponDefinitions.cs`: catalog validation, hangar, combat and mounts all read it
- `project.godot`, `Mech.csproj`, `global.json`, `Scenes/`, `Tests.Unit/`, `scripts/mech`
- the harness in `Tests/SmokeTests.cs` (the group registry, `StartApp`, input helpers)
- any script not listed in the table above

Also run it when the user asks.

## Rules

- **Fixed company.** Every test app drafts from seed 3025, so a drafted group sees the same company on every run and any failure reproduces. The failure message names the seed. Pass `--draft-seed=N` after `--` to try another company, for example `-- --groups=hangar --draft-seed=53`. A test that needs a particular kind of mech should check that one exists rather than index blindly; the game itself still drafts at random.
- **Isolation.** Each group passes alone. A UI group gets a fresh `CommandApp` with its own temporary save: at the main menu (`Setup.Menu`) or in the office after a default draft (`Setup.Drafted`). A group must never rely on state left behind by another group. Set up what it needs inside the group. Groups run at the same time in separate processes. They must not share a fixed file, port or other machine-wide resource. Only `multiplayer` opens a real ENet port.
- **New tests** go in the group for the screen they exercise. Add the call to that group in `SmokeTests.Groups()`. Engine-free checks go in a suite under `Tests/` with a class in `Tests.Unit/ModelChecks.cs`, not in a Godot group.
- **New screens** get a new group, a row in this table, and an entry in `Groups()`.
- **Exit checks** (`--discard-quit`, `--clean-window-quit`, `--menu-quit`) end the process, so they run alone after the `menu` group: `-- --groups=menu --menu-quit`, under an external `timeout 90s` in case the exit fails.
