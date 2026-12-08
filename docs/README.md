# Task-to-document index

Choose the row for the task, then the columns it needs. Rules own behavior; tuning owns numerical defaults; UI owns controls, layout and presentation. A UI-only task usually starts with its UI file. Follow cross-links only when needed. Consult [CONTEXT.md](../CONTEXT.md) for specific terms, [test groups](testing/groups.md) for verification and the relevant [backlog topic](../IDEAS.md) at task end.

| Task | Rules / implementation contract | Defaults / presentation |
| --- | --- | --- |
| New company, starting scenario | [Company](campaign/company.md) | [Draft/lobby](ui/draft-lobby.md) |
| Calendar, bills, debt, saves | [Calendar/finances/persistence](campaign/calendar.md) | [Strategy shell](ui/strategy-shell.md) |
| Pilot generation, hiring, skills, history | [Personnel](campaign/personnel.md) | [Personnel UI](ui/personnel.md), [growth weights](tuning/skill-growth.md) |
| Loadouts, tonnage, repairs, refits | [Hangar rules](campaign/hangar.md) | [Hangar UI](ui/hangar.md) |
| Equipment/mech markets and sales | [Markets](campaign/markets.md) | [Hangar UI](ui/hangar.md) |
| Travel, star chart | [Travel](campaign/travel.md) | [Strategy shell](ui/strategy-shell.md) |
| Offers, opposition, contracts | [Missions](campaign/missions.md), [negotiation](negotiation.md) | [Mission UI](ui/missions.md) |
| Faction standing and conduct | [Reputation](campaign/reputation.md) | [Mission UI](ui/missions.md) |
| Launch, salvage, insurance | [Settlement](campaign/settlement.md) | [Mission UI](ui/missions.md), [results](ui/results.md) |
| Co-op campaign / battle | [Campaign](campaign/co-op.md) / [combat](combat/co-op.md) | [Draft/lobby](ui/draft-lobby.md) |
| Practice, timing, combat scope | [Combat overview](combat/overview.md) | [Controls](ui/combat-controls.md) |
| Move, Follow, Jump, drop phase | [Movement](combat/movement.md) | [Space/jump values](tuning/space.md), [drop values](tuning/objectives.md) |
| Sensors, targeting, arcs, accuracy | [Targeting](combat/targeting.md), [evasiveness](evasiveness.md) | [Hit defaults](tuning/weapons.md), [camera/ranges](ui/camera-ranges.md) |
| Weapons, ammo, projectile mechanics | [Weapons](combat/weapons.md) | [Weapon defaults](tuning/weapons.md), [shot effects](tuning/shot-effects.md) |
| Damage, criticals, knockdowns | [Damage](combat/damage.md) | [Damage defaults](tuning/damage.md), [feedback](ui/battle-feedback.md) |
| Heat, stress, ejection, surrender | [Heat/stress](combat/heat-stress.md) | [Defaults](tuning/heat-stress.md), [unit details](ui/unit-details.md) |
| Enemy AI | [Tactics](combat/tactics.md) | [AI defaults](tuning/tactics.md), [navigation](tuning/navigation.md) |
| Patrol, control zones, Take and Hold | [Objectives](combat/objectives.md) | [Objective values](tuning/objectives.md) |
| Terrain, biomes, trees, liquids | [Terrain rules](combat/terrain.md) | [Generation](tuning/terrain.md), [features](tuning/terrain-features.md) |
| Buildings, streets, roads, bridges | [Terrain rules](combat/terrain.md) | [Generation](tuning/settlements-roads.md) |
| Tactical interface | [HUD](ui/tactical-hud.md), [controls](ui/combat-controls.md), [unit details](ui/unit-details.md) | [Camera/ranges](ui/camera-ranges.md), [input values](tuning/interaction.md) |
| Battlefield appearance/audio | [Effects](ui/battlefield-effects.md), [feedback](ui/battle-feedback.md) | [Audio](audio/runtime.md) |
| Runtime mech models, mounts, animation | [Model contract](models/runtime.md), [locomotion](models/locomotion.md) | [Presentation](ui/mech-presentation.md), [paperdolls](ui/paperdolls.md) |
| Prepare models, art or voice clips | [Models](assets/mech-preparation.md), [office](assets/office-art.md), [map](assets/map-art.md), [roster](assets/roster-art.md), [voices](assets/voice-tools.md) | [Attribution](assets/sources.md), [stock data](../Data/README.md) |
| Test runner / coverage | [Runner](testing/runner.md) | [File-to-group map](testing/groups.md) |

[Maintenance rules](documentation.md) · [Worktree workflow](workflows/worktrees.md) (worktrees only) · [Architectural decisions](adr/0001-strategy-and-combat-boundary.md), [timing](adr/0002-continuous-combat-timing.md), [co-op](adr/0003-cooperative-multiplayer.md) · [Historical decisions](history/decisions.md).

Former large files remain link-compatible navigation pages: [campaign](design.md), [combat](combat-design.md), [tuning](combat-tuning.md), [models](mech-models.md), [artwork](artwork.md), [audio](audio.md), [testing](testing.md).
