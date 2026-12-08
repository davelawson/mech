# Test runner and isolation

## Acceptance scenarios

1. Draft a force, accept a contract, pay for travel, deploy, and apply an authored costly victory.
2. Receive payment, queue repairs, sell or replace a lost asset, and accept another contract.
3. Save and resume the campaign with its commitments and consequences intact.
4. Miss a quarterly payment, then demonstrate recovery or bankruptcy at the next due date.

1. Open **Simulated Deployment** from the hangar, choose randomized opposition or a mirror match, select one to four eligible mechs, and start paused. Randomized opposition matches count and weight categories using fresh legal drafts; a mirror matches types and pilot skills with both sides pristine. Ineligible roster entries explain their unavailable state.
2. Issue and replace movement/attack orders while paused; resume to execute them. Group movement uses separate destinations, and walking/running modes persist.
3. Demonstrate that Maintain Range causes preferred-distance positioning on the priority target, while a priority target without Maintain Range never causes movement. A moving mech fires opportunistically without diverting from its destination.
4. Verify automatic target precedence, weapon enable/disable controls, independent cooldowns, and Hold fire's suppression of every player shot.
5. Share a detected target across friendlies; allow a friendly outside its own detection radius to shoot within weapon range. Lose all detection, retain a stationary last-known marker, and pursue that position without tracking hidden movement.
6. Damage front/rear torso armor according to torso facing and ordinary head/limb armor. Transfer excess and subsequent damage along the specified paths, including legs directly to center torso, preserving the incoming bearing and consuming the receiving armor face before structure.
7. Demonstrate destroyed-location weapon loss, side-torso/arm dependency, one-leg movement reduction, and the distinct destruction/disablement conditions. Weapon toggles alone must not disable a mech as a battle casualty.
8. Keep mechs inside the arena, avoid overlap, and continue valid fire when an engagement-distance goal cannot be reached. Enemy orders obey the same visibility and combat rules.
9. Resolve victory, defeat, and simultaneous elimination as the specified outcomes. End Simulation remains available before completion.
10. Return to the same hangar selection with a damage/outcome summary and no changes to roster condition, equipment, assignments, MechWarriors, campaign date, or campaign finances.

## Validation

`scripts/mech test combat-sim` covers deterministic simulation/terrain rules, including simultaneous damage/heat, arcs/targeting and heat-volley order (generated loadouts verify the longest permitted prefix). `combat-ui` covers actual controls/rendering contracts; its `combat-layout` subset covers group heat editing, shutdown and enemy masking at both window sizes. `capture` adds rendered screenshots to `TestResults/`. [Testing](groups.md) owns group selection/full-suite policy. Linux checks do not establish native Windows/macOS verification.

## Verification

Run `scripts/mech test mech-visuals`; [testing](groups.md) owns group policy. Coverage:

| Checks | Contract |
| --- | --- |
| `LocomotionChecks`, `ChassisVisualChecks` | Shared movement scale (including future IDs), weapon counts/ownership, damage hiding, proportions, walk/run/reverse/pivot/support/settling/pause, blueprint framing and shared factory |
| `ImportedChassisVisualChecks`, `CatapultVisualChecks`, `WolverineVisualChecks`, `MechVisualChecks` | Geometry/mesh budgets, heights/canopies, texture imports/shipped size (`TestMechTextures`), firing markers inside weapons, shared meshes/independent outlines, forward Wolverine cannon/free fist, Awesome framing |
| `WeaponMountChecks` | Every library/table, stock resolution, swaps/markers/shoulder carriage/hiding, covers/unmounted weapons, Atlas/Crusader exceptions |
| `JumpVisualChecks` | Every jumping chassis's poses/location ownership/exhaust; torso nozzles behind body, leg nozzles at soles, plumes below and disabled after jet loss |
| Visual suites / `RunningGaitChecks` | Fine-step support/foot excursion, damage/colour/enemy parity, Locust cadence/spacing/dip/walk and untuned Jenner support regression |

`capture mech-visuals` checks rendered Compatibility materials and writes idle/walk/run/mixed-combat, Awesome front/rear at 1440×900 and 900×500, stand-up sheets, Jenner/Panther rear takeoff jets, and stock/AC10 Wolverine, Jenner PPC/covered SRM mount captures to `TestResults/`.

## Testing

Tests are split into **test groups**, mostly one per screen. A group is a part of the headless Godot test scene (`Tests/SmokeTests.tscn`), the xUnit classes in `Tests.Unit/` that check its models, or both. Run only the groups covering the code you changed:

```sh
scripts/mech test hangar            # one group
scripts/mech test roster hangar     # several groups
scripts/mech test --list            # group names
scripts/mech test                   # full suite, about 40 s
scripts/mech capture combat-ui      # rendered run with screenshots in TestResults/
scripts/mech capture buildings      # contact sheets of the 50 premade buildings and views of settlements
```

`scripts/mech test` builds once, then runs each named Godot group as its own headless process, at most eight at a time (`MECH_TEST_JOBS` overrides the limit). The slowest groups start first. The group's unit classes run alongside as one more job. Each job prints one line, with its check count and seconds. Its full output is in `TestResults/test-logs/<job>.log`, and a failure prints the first error lines and the log path. An unknown group name fails and lists the valid ones.

For headless runs, `combat-ui` expands into six independent jobs: `combat-core`, `combat-missions`, `combat-layout`, `shot-effects`, `shoulder-view` and `rocks`. They cover the composite's checks once each, with separate logs, and can run alongside the model suites. The original `combat-ui` group remains available to direct Godot runs and `capture`, with its original check order and complete screenshot set.

To run Godot groups in a single process, without their unit classes, use `godot --headless --path . --scene res://Tests/SmokeTests.tscn -- --groups=roster,hangar`. `capture` runs its groups this way, one after another, because a windowed run needs focus.

## Unit tests

The engine-free check suites run only as xUnit tests in `Tests.Unit/`, without starting Godot:

```sh
scripts/mech unit                   # same as dotnet test --project Tests.Unit
```

Each test class runs one suite from `Tests/` (`CatalogChecks`, `CampaignChecks`, `MissionChecks`, `SalvageChecks`, `ReputationChecks`, `RosterChecks`, `ServiceRecordChecks`, `TravelChecks`, `HangarChecks`, `UpdateChecks`, `NetworkChecks`, `CombatChecks`, `PatrolChecks`, `TakeAndHoldChecks`, `TacticsChecks`, `TerrainChecks`) and reports every failed check, not only the first. xUnit runs classes in parallel. The longest suites are split into parts, each with its own class (`TerrainGeneration`, `TerrainSeed7`, `TerrainFeatures`, `TerrainEngagements`, `TerrainTrees`, `NetworkSessions`, `NetworkReplica`), and the suite's `Run` still calls every part. Split any part that grows past about 20 s the same way. A warm unit run takes about 20 s including the incremental build on the development machine, led by terrain generation. `TerrainGeneration` covers all ten biomes at seed 183; `TerrainSeed7` covers Valley, Arctic, Archipelago and Volcanic. `TerrainEngagements` is a bounded 25 s simulated skirmish on generated Valley ground, checking movement, passability and firing. Full battles to destruction and the additional seed −41 sweep are no longer part of the default suite. GitHub Actions (`.github/workflows/unit-tests.yml`) runs it on every push and pull request.

Combat regressions force hit, location, laser second location, critical-slot, critical-roll and ammunition-explosion outcomes through internal hooks instead of searching seeds. Other model and widget checks use flat/custom terrain; generated terrain is reserved for generation, layout and terrain integration coverage. `TestTerrains` caches immutable generated maps by seed, biome and drop edge with thread-safe lazy initialization. Replica tests run a short close-range scripted battle while still comparing every replicated field, history entry, event, highlight and weapon tally.

UI checks advance the simulation, screen, viewport and feed clocks directly, then await frames for layout and signals. Keep wall-clock waits only where actual asynchronous behavior is under test, such as networking and download cancellation. A normal `combat-ui` run samples Valley, Arctic and Volcanic scenery; `--screenshots` and `scripts/mech capture` retain all ten biomes. The full firing-marker audit runs in `mech-visuals`, reusing the stand-up models. Gait tests retain their simulated duration at 150 Hz, and stand-up contact uses mesh boxes to cull exact vertex checks. Texture dimensions come from PNG headers plus the import size limit, without decoding every texture.

These suites must stay engine-free: they may use Godot math structs (`Vector2`, `Vector3`, `Mathf`) but nothing that calls into the engine, such as `GD.Print`, nodes, resources, or static members of node classes that build meshes or materials. Write diagnostic output with `Console.WriteLine`. An engine call crashes the unit run with exit code 139 rather than failing a check. Hardpoint data therefore lives in `PreparedMechModels`, not on `MechModel`.

`scripts/mech test <group>` runs a group's unit classes for you. `unit_classes` in `scripts/mech` maps each group to its classes: `map` → `Travel`, `roster` → `Roster`, `ServiceHistory`, `hangar` → `Hangar`, `missions` → `Missions`, `Reputation`, `SalvageAndInsurance`, `finance` → `Campaign`, `multiplayer` → `Network*`, `update` → `Updates`. `catalog` → `Catalog` and `combat-sim` → `Combat`, `Patrol`, `TakeAndHold`, `Tactics`, `Terrain*` are unit classes only. When you add a suite or a class, add it there and here. Run `scripts/mech unit` for the whole unit suite. `SkillUseRates` is explicit, so neither runs it: it measures the [skill gain lottery](../tuning/skill-growth.md#skill-gain-lottery)'s rates over simulated battles in about ten minutes, when run on its own with `--explicit only`.

Generating a battlefield takes about 1–2 s on the 15 m grid (0.25–0.65 s on the old 30 m grid). It once took longer still, before navigation edges were evaluated once per pair and in parallel rows. Check how long a new test spends building terrain before adding many maps.

## Rules

- **Fixed company.** Every test app drafts from seed 3025, so a drafted group sees the same company on every run and any failure reproduces. The failure message names the seed. Pass `--draft-seed=N` after `--` to try another company, for example `-- --groups=hangar --draft-seed=53`. A test that needs a particular kind of mech should check that one exists rather than index blindly; the game itself still drafts at random.

- **Isolation.** Each group passes alone. A UI group gets a fresh `CommandApp` with its own temporary save: at the main menu (`Setup.Menu`) or in the office after a default draft (`Setup.Drafted`). A group must never rely on state left behind by another group. Set up what it needs inside the group. Groups run at the same time in separate processes. They must not share a fixed file, port or other machine-wide resource. Only `multiplayer` opens a real ENet port; `update` serves HTTP on a free loopback port.

- **New tests** go in the group for the screen they exercise. Add the call to that group in `SmokeTests.Groups()`. Engine-free checks go in a suite under `Tests/` with a class in `Tests.Unit/ModelChecks.cs`, not in a Godot group.

- **New screens** get a new group, a row in this table, and an entry in `Groups()`.

- **Exit checks** (`--discard-quit`, `--clean-window-quit`, `--menu-quit`) end the process, so they run alone after the `menu` group: `-- --groups=menu --menu-quit`, under an external `timeout 90s` in case the exit fails.

## Selecting checks

Covering test groups must pass before work counts as done. Fix failures; if some persist after a few attempts, report the failed checks and causes instead of declaring completion. New UI tests belong to the screen group, new screens get a group, and groups cannot depend on one another.

For Markdown changes, run `python3 docs/tools/check-context.py`. When documentation tooling changes, also run `python3 -m unittest discover -s docs/tools -p 'test_*.py'` (CI runs both). Runtime files were not changed by the documentation split; moving text does not require Godot or .NET tests. The full-suite triggers remain in [groups](groups.md#full-suite).
