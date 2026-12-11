# Weapons

Numerical defaults.

## Weapons and hit rolls

| Weapon | Cooldown |
| --- | --- |
| Machine gun | 2 seconds |
| Small Laser | 3 seconds |
| Medium Laser | 5 seconds |
| Flamer | 5 seconds |
| SRM-2 / SRM-4 / SRM-6 | 6⅔ seconds (`WeaponDefinitions.SrmCooldown`, 10 / 1.5) |
| Large / ER Large Laser | 7 seconds |
| Other weapons | 10 seconds |

Cooldowns live with each weapon kind's stock mass, critical slots, ammunition and mounting in `Scripts/WeaponDefinitions.cs`, the single table of weapon kinds.

Weapons start ready; cooldowns progress only during unpaused simulation time, including thermal shutdown. Armor, structure and weapon damage are counted in tenths of a stock point, so the catalog holds stock values × 10: a medium laser deals 50, a Firestarter's center torso has 130 armor, 60 rear armor and 110 structure, and every head has 30 structure. The machine gun is cut to half a stock point, 5 per burst. The catalog holds each weapon's stock minimum and longest range, and combat converts both at 90 metres per stock point; weapon inspection shows effective ranges in metres. Maximum ranges are then reduced (`CombatRules.MaximumRangeMetres`) by a share that grows linearly from 0% at 3 stock points (machine gun) to 40% at 21 (LRMs), capped at 40%, rounded to the nearest metre, and each minimum range shrinks by its weapon's share too. Maximum ranges are 270 metres (small laser, flamer, machine gun), 702 (medium laser, AC/20, SRMs), 990 (large laser, AC/10), 1080 (PPC, AC/5), 1102 (ER large laser), 1134 (LRMs) and 1296 (AC/2). Minimum ranges are 180 metres (PPC, AC/5), 216 (AC/2) and 324 (LRMs). Both sides use the same multiplier for targeting, firing, hit chance and terrain firing-position searches. Each missile of an LRM or SRM salvo rolls its own hit and location and deals its per-missile damage, 10 for LRMs and 20 for SRMs. Each successful flamer hit deals its ordinary damage and adds 2 target heat, including through armor. Misses add no target heat. Each discharge of an ammunition-fed weapon spends one shot from the emptiest intact compatible bin; stock bins hold 200 (machine gun), 45 (AC/2), 20 (AC/5), 10 (AC/10) and 5 (AC/20) shots per ton.

Laser damage falls off with range (`CombatRules.LaserRangeDamage`): `damage × (1 − 0.5 × distance / maximum)`, rounded to whole tenths with halves up, so a medium laser deals 50 at no distance, 38 at 351 m and 25 at its 702 m maximum. `CombatWeapon.DamageAt` gives every other weapon its full damage. Lasers split that damage across a one-second burn: half (rounded up) at discharge, the remainder 0.5 seconds later. At point-blank range, small 15 + 15, medium 25 + 25, large and ER large 40 + 40. If the target moved, turned or twisted its torso during the step it was struck, the second location is rolled at discharge, weighted by the hit-location table below among these neighbors; otherwise the remainder lands on the struck location:

| Struck location | Adjacent locations |
| --- | --- |
| Head | Center torso |
| Center torso | Head, left torso, right torso, left leg, right leg |
| Left / right torso | Center torso, same-side arm, same-side leg |
| Left / right arm | Same-side torso |
| Left / right leg | Center torso, same-side torso |

A shot's target number is the sum:

`Gunnery + 3 (real-time aim modifier) + range + minimum-range penalty + attacker movement + target evasiveness + vegetation + attacker heat (+ 1 indirect) (+ 2 electro-interference)`

Values are exact, with no rounding before the hit chance; readouts round to one decimal. The chance of target number *t* follows the bell curve of 2d6 (`CombatRules.RollChance`): `(13 − t)(14 − t) / 72` from 7 up and `1 − (t − 1)(t − 2) / 72` below, 100% at 2 or less and 0 at 13 or more. At whole numbers these are the odds of rolling *t* or more on 2d6: 8 is 41.7%, 8.4 is 35.8%, 9 is 27.8%, 12 is 2.8% and 12.9 is 0.2%.

- Range: `share × 4 × (distance − clear) / (maximum − clear)`, where clear is the scaled minimum range, or 50 m without one; 0 at or inside it, and no shots beyond maximum range. The share (`CombatRules.RangeModifierShare`) is 0.5 for lasers, 0 for LRMs and 1 for every other weapon, PPCs and SRMs included.

- Minimum range: `3 × (scaled minimum − distance) / scaled minimum` when inside minimum.

- Attacker heat: `4 × (heat − 20) / 40` between 20 and 60; see [Heat](heat-stress.md#heat).

- Vegetation contributes 0.25 for each standing tree within 5 m of the line of fire, between shooter and target: in full within 30 m of the target, falling linearly to a quarter at the shooter; fractional, capped at +2 (`BattlefieldTerrain.VegetationModifier`). Fallen trees count for nothing. Indirect LRM fire counts the spotter's line to the target instead. It does not block detection or reduce damage.

- A stationary attacker contributes −1, where stationary means not having moved in the current step. A moving one contributes `speed / walk` up to its walk, then `1 + (speed − walk) / (run − walk)` up to +2 at its run and above. In reverse it contributes `2 × speed / walk`, up to +2. Speed is actual; walk and run are its limits after damage, heat and the terrain's speed factor where it stands (`CombatUnit.ShooterMovementModifier`). Movement heat and the gauge's gait keep judging by the walk before heat and terrain.

- A target contributes its [evasiveness](../evasiveness.md), 0 to +6: its speed averaged over the last 5 seconds, +1 per 50 km/h up to +3, plus its jank, +1 per 69.4 m it strays from where its speed and heading 5 seconds earlier predicted, up to +3, with an airborne target's +1 inside that cap (`CombatUnit.Evasiveness`). Heat, damage, water and roads count through the speed they leave.

- Ammo economy: everything after `Gunnery + 3` is the shot's penalty (`CombatSimulation.TerrainPenalty`). An ammo-fed weapon fires only while its penalty is at most `10 − economy` (`CombatRules.AmmoAllowance`); a held weapon is left out of the heat-ordered volley, spending neither ammunition nor heat. Energy weapons are never held.

- There is no artificial minimum/maximum chance clamp. Closing range and stopping can improve accuracy.

- Target preference does not wait for cooldowns. Valid current targets persist until invalid or superseded by Attack / priority.

Hit locations use a separate 2d6 roll:

| Roll | Location | Weight |
| --- | --- | --- |
| 2, 7 | Center torso | 7/36 |
| 3, 4 | Right arm | 5/36 |
| 5 | Right leg | 4/36 |
| 6 | Right torso | 5/36 |
| 8 | Left torso | 5/36 |
| 9 | Left leg | 4/36 |
| 10, 11 | Left arm | 5/36 |
| 12 | Head | 1/36 |

Each step moves units, integrates movement heat and cooling, refreshes detection, updates every torso, and checks each unit's ready weapons one at a time against its heat limit. All discharges and hit rolls are captured before applying directional damage, firing heat and flamer heat. Shots in the same exchange use the starting heat penalties; received flamer heat cannot cancel simultaneous return fire. Outcomes follow the entire batch, permitting simultaneous lethal return fire and draws. Visual effects illustrate already-resolved results.
