# Evasiveness

## Status

Confirmed and implemented December 2, 2026 (`Scripts/Evasiveness.cs`). It replaced the target-movement modifier: the target's instantaneous ground speed in km/h ÷ 30, up to +5 at 150 km/h, plus 1 while airborne.

## Definition and scope

**Evasiveness (EV)** is the part of a shot's [target number](combat-tuning.md#weapons-and-hit-rolls) that comes from the target alone: how hard its recent movement makes it to hit. It is added to every shot at the target, direct or indirect, from any weapon.

EV does not include:

- the shooter's modifiers: Gunnery, stress, heat, its own movement or jumping, electro-interference, weapon damage, sensors and actuators;
- terrain modifiers: vegetation and indirect fire;
- range and minimum-range modifiers.

EV belongs to the target, so every shooter sees the same value. It does not matter whether the target moves across a shooter's line of fire or straight toward it.

## Terms

| Term | Meaning | Range |
| --- | --- | --- |
| EV | Evasiveness: EVS + EVJ, added to the target number of every shot at the target | 0–6 |
| EVS | Speed evasiveness: from the target's average speed over the last 5 seconds | 0–3 |
| Jank | How far the target is from where it was predicted to be 5 seconds ago, in metres | 0 or more |
| EVJ | Jank evasiveness: from the target's jank, plus 1 while airborne, clamped | 0–3 |

## Sampling

Every 0.1 seconds of simulated time (every second 0.05-second simulation step), each mech on the battlefield records a sample:

- **Position**: its 2D ground position (`CombatUnit.Position`). Terrain height and altitude are ignored, so climbing, descending and a jump's arc count only by their horizontal motion.
- **Speed**: its ground speed, |`CurrentSpeed`|, forward or reverse. While airborne, it is the jump's distance ÷ flight time instead, the same for the whole flight.
- **Velocity**: its speed along its heading: `CurrentSpeed` × the legs' `Facing` direction, so in reverse it points backward. While airborne, it is the jump's speed toward the landing point.
- **Prediction**: where it will be in 5 seconds if it keeps that velocity: position + velocity × 5 s. This is a straight-line extrapolation of the current speed and heading. It ignores the mech's orders, route, acceleration and turning.
- **Airborne**: whether it is in flight.

A mech keeps its last 50 samples (5 seconds). When a mech first appears on the battlefield, its missing history counts as samples of it standing still at its starting position: speed 0, velocity 0 and a prediction of that same position.

EVS and EVJ are recalculated at each sample and hold their values until the next one, so every shot in the same 0.1 seconds sees the same EV. Samples are taken after the step's movement and before its firing, on the first step of a battle and every second step after it. A mech off the field (inbound, extracted or fled) keeps no history, so a reinforcement starts its history where it arrives. In co-op only the leader's machine steps the battle and keeps the samples; the battle state carries each mech's EVS and EVJ to the other players.

## EVS: speed evasiveness

```
EVS = min(3, 3 × average speed ÷ 150 km/h)
```

The average speed is the mean of the speeds in the last 50 samples, the current one included. EVS is the mech's reported speed, not the distance it actually covered. A mech running in a tight circle scores the same EVS as one running in a straight line at the same speed. EVS rises 1 per 50 km/h of average speed and reaches its maximum of 3 at 150 km/h. Heat, damage, water and roads count through the speed they leave.

## EVJ: jank evasiveness

```
jank = 2D distance between the current position and the prediction made 50 samples (5 seconds) ago
EVJ  = clamp(3 × jank ÷ 208.3 m + (1 if airborne), 0, 3)
```

208.3 metres is the distance covered in 5 seconds at 150 km/h, so jank of 0 gives 0 and jank of 208.3 metres gives 3, scaling evenly between them (1 per 69.4 m). The airborne point is added before the clamp: a jumping mech that already has 3 from jank gains nothing more from jumping. Airborne status is read at the same sample as the jank.

Jank measures how much the mech's velocity has changed. It comes from the actual position, so every cause of movement counts. Only steady straight-line motion at constant speed has no jank. Each of these creates it:

- starting to move, because a stationary mech is predicted to stay where it is;
- stopping, because a moving mech is predicted to keep going;
- speeding up or slowing down, such as switching between walk and run;
- turning, steering around obstacles and following a winding route;
- jumping, landing, and being moved by anything else.

A manoeuvre's jank lasts until the predictions made after it come due, 5 seconds later. An instant change of velocity raises EVJ for 5 seconds and then drops it at once. A gradual one, like a slow turn, rises and falls more smoothly.

## EV and the target number

```
EV = EVS + EVJ
```

EV ranges from 0 to 6. It is added unrounded to the target number (`ToHitSource.Evasiveness`, `CombatUnit.Evasiveness`) in place of the old target-movement modifier. Like every other part, it has no rounding before the hit chance; readouts round it to one decimal. EV is part of the shot's penalty for the [ammo economy](combat-design.md#ammo-economy-confirmed-november-18-2026), as target movement is today.

## Display

Each mech still in the fight shows its evasiveness on the battlefield as a row of icons beneath its label's bars: a pale-blue sprinting figure per point of EVS, then an orange zigzag arrow per point of EVJ, each rounded to the nearest whole point (`CombatRules.EvasivenessIcons`), so a mech with less than half a point of either shows none of that kind. Enemies show theirs too, even before their details are known, since their movement is in plain sight. The to-hit tooltip lists EV as one line, *Evasiveness*. See [HUD upgrades](combat-design.md#hud-upgrades-confirmed-december-1-2026).

## Special cases

- **Jumping.** The jump's horizontal motion feeds the samples like any other movement, at the jump's speed and toward its landing point, and EVJ adds 1 while airborne. See the jump example below.
- **Forced movement, knockdowns, shutdown and prone mechs.** There are no special rules. A mech that is knocked down or shuts down stops, so its speed and velocity become 0. The stop registers as jank, and its EVS decays as the moving samples age out. Any change of position counts toward jank, whatever caused it.
- **The shooter's viewpoint.** There is none: see [Definition and scope](#definition-and-scope).

## Worked examples

The examples use a Jenner: 110 km/h (30.6 m/s) at full run, reaching it from a standstill in 1.29 seconds. Times are seconds after the manoeuvre starts, and each example assumes at least 5 seconds of steady state beforehand.

**Steady straight run.** Running straight at 110 km/h: EVS = 3 × 110 ÷ 150 = 2.2, jank 0, EVJ 0, **EV 2.2**. The current rule gives +3.7.

**Starting from a standstill.** The Jenner runs off in a straight line from standing still.

| Time | EVS | Jank | EVJ | EV |
| --- | --- | --- | --- | --- |
| 1 | 0.19 | 11.9 m | 0.17 | 0.36 |
| 2.5 | 0.84 | 56.7 m | 0.82 | 1.66 |
| 5 | 1.94 | 133.1 m | 1.92 | 3.86 |
| 6 | 2.19 | 33.0 m | 0.47 | 2.67 |
| 7 and later | 2.2 | 0 | 0 | 2.2 |

The prediction made while it stood still is the starting point, so the whole distance run counts as jank until predictions made at full speed come due.

**Sharp turn at speed.** Running at 110 km/h, it turns 90° (treated as instant for simplicity) and runs on. EVS stays 2.2.

| Time | Jank | EVJ | EV |
| --- | --- | --- | --- |
| 1 | 43.2 m | 0.62 | 2.82 |
| 2.5 | 108.0 m | 1.56 | 3.76 |
| 4 | 172.8 m | 2.49 | 4.69 |
| 4.9 | 211.7 m | 3 | 5.2 |
| 5 and later | 0 | 0 | 2.2 |

**Jump.** From standing still, it jumps 225 m: a flight of 5.25 seconds at 154 km/h, landing at 5.25.

| Time | EVS | Jank | EVJ | EV |
| --- | --- | --- | --- | --- |
| 1 | 0.68 | 42.9 m | 1.62 | 2.30 |
| 2 | 1.30 | 85.7 m | 2.23 | 3.53 |
| 3 | 1.91 | 128.6 m | 2.85 | 4.76 |
| 4 | 2.53 | 171.4 m | 3 | 5.53 |
| 5 (in flight) | 3 | 0 | 1 | 4.0 |
| 6 (landed) | 2.59 | 32.1 m | 0.46 | 3.05 |
| 8 | 1.36 | 117.9 m | 1.70 | 3.05 |
| 10.2 | 0 | 212.1 m | 3 | 3.0 |
| 10.3 and later | 0 | 0 | 0 | 0 |

Until 5 seconds into the flight, jank is measured against predictions made while it stood still. Predictions made in flight are exact for the rest of the flight, leaving only the airborne point. After landing, the in-flight predictions that carried on past the landing point come due, so EVJ climbs again as EVS falls.

## Constants

In `CombatRules` (`Scripts/Evasiveness.cs`):

| Value | Default | Name |
| --- | --- | --- |
| Sample interval | 0.1 s (every 2 simulation steps) | `EvasivenessSampleSteps`, `EvasivenessSampleSeconds` |
| History window | 5 s (50 samples) | `EvasivenessSamples`, `EvasivenessWindowSeconds` |
| Prediction horizon | 5 s | `EvasivenessWindowSeconds` |
| Reference speed | 150 km/h (41.7 m/s) | `EvasivenessReferenceKmh` |
| EVS maximum | 3, at the reference speed | `MaxSpeedEvasiveness` |
| Reference jank | 208.3 m (reference speed × 5 s) | `ReferenceJank` |
| EVJ maximum | 3, at the reference jank | `MaxJankEvasiveness` |
| Airborne bonus | +1, inside EVJ before the clamp | `AirborneEvasiveness` |
| EV maximum | 6 | |

## Changes from the old rule

- **Averaged, not instantaneous.** Speed counts over the last 5 seconds instead of the moment of the shot, so slowing down or stopping does not shed evasiveness at once.
- **Speed is worth less.** It is 1 per 50 km/h up to 3, instead of 1 per 30 km/h up to 5. A mech running straight is easier to hit than before: a Jenner at full run drops from +3.7 to +2.2.
- **Manoeuvring is rewarded.** Jank adds up to 3 for changing speed or direction, which the current rule ignores.
- **Jumping folds into EVJ.** The airborne +1 now sits inside EVJ's clamp instead of being added on top. Jump speed still counts toward EVS, now through the average. The maximum is 6 either way.
