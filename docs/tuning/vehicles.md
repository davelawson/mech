# Vehicles

Numerical defaults for [combat vehicles](../combat/vehicles.md). The values live in `CombatRules` (`Scripts/Vehicles.cs`) and `MissionTuning` (`Scripts/Missions.cs`); the catalog figures in `Data/vehicle-catalog.json`.

| Value | Default |
| --- | --- |
| Vehicle among drawn enemies | 50% (`VehicleChance`) |
| Tons counted toward challenge rating, relative strength and reward | 50% of tonnage (`VehicleTonnageShare`) |
| Internal structure per location | Tonnage ÷ 10, rounded up, stock points |
| Running speed | Cruising speed × 1.5 |
| Ford depth (tracked and wheeled) | 2.5 m (`VehicleFordDepth`) |
| Motive roll per damaging hit | 25% (`MotiveHitChance`) |
| Motive roll modifiers | Side +2, rear +1; wheeled +2, hover +3 |
| Motive losses | 8–9: 10%, 10–11: 25%, 12–13: 50% of top speed; 14+: immobilized |
| Lucky critical per damaging hit | 1 in 18 (`LuckyCriticalChance`) |
| Crew stunned | 10 s |
| Driver hit | 25% of top speed |
| Stabilizer hit | +1 per hit to the location's weapons |
| Turret turn rate | The torso-twist rate of the vehicle's weight class |

## Chassis

Armour in stock points, front / left / right / rear / turret; a variant shares its chassis' figures.

| Chassis | Tons | Motive | Cruise km/h | Armour |
| --- | --- | --- | --- | --- |
| Behemoth | 100 | Tracked | 20 | 70 / 60 / 60 / 45 / 65 |
| Bulldog | 60 | Tracked | 40 | 40 / 28 / 28 / 20 / 28 |
| Condor | 50 | Hover | 80 | 30 / 22 / 22 / 16 / 22 |
| Demolisher | 80 | Tracked | 30 | 48 / 34 / 34 / 24 / 36 |
| Drillson | 50 | Hover | 70 | 36 / 26 / 26 / 18 / 30 |
| Harasser | 25 | Hover | 90 | 14 / 10 / 10 / 6 / 8 |
| Hetzer | 40 | Wheeled | 40 | 48 / 30 / 30 / 20 / — |
| J. Edgar | 25 | Hover | 80 | 18 / 13 / 13 / 8 / 12 |
| LRM Carrier | 60 | Tracked | 30 | 14 / 10 / 10 / 6 / 8 |
| Manticore | 60 | Tracked | 40 | 44 / 34 / 34 / 24 / 40 |
| Ontos | 95 | Tracked | 30 | 64 / 50 / 50 / 40 / 52 |
| Partisan | 80 | Tracked | 30 | 42 / 32 / 32 / 22 / 32 |
| Patton | 65 | Tracked | 40 | 44 / 32 / 32 / 24 / 36 |
| Po | 60 | Tracked | 40 | 44 / 32 / 32 / 20 / 32 |
| Riverjack | 10 | Wheeled | 100 | 10 / 7 / 7 / 4 / 4 |
| Schrek | 30 | Tracked | 30 | 14 / 10 / 10 / 6 / 8 |
| Scorpion | 25 | Tracked | 40 | 18 / 13 / 13 / 8 / 12 |
| Von Luckner | 75 | Tracked | 40 | 56 / 44 / 44 / 34 / 46 |

The Harasser LRM has no turret: its armour has no turret figure.
