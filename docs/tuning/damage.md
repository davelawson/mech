# Damage

Numerical defaults.

## Critical hits

The rules are in [combat design](../combat/damage.md#critical-hits); the values live in `CombatRules` (`Scripts/CriticalHits.cs`). Critical rolls draw from their own random stream, seeded from the battle's seed, so hit and location rolls are unchanged by them.

| Value | Default |
| --- | --- |
| Potential critical hits on 2d6 | 7–9: 1, 10–11: 2, 12: 3 (21 in 36 rolls find at least one) |
| Damaged weapon | +2 target number |
| Sensors, per level | +1 target number on every weapon, −25% sensor range |
| Shoulder / upper or lower arm actuator | +2 / +1 target number on that arm's weapons |
| Engine, per level | +5 heat per 10-second heat clock while active |
| Gyro, per level | −25% top speed, acceleration and turn rate |
| Hip | ×0.5 top speed and acceleration, not with a lost leg |
| Upper or lower leg or foot actuator | −10% top speed and acceleration each |
| Life Support injury | at 30 heat |
| Ammunition explosion | 50% chance; 50% × remaining shots × stock damage per shot × 10 |
| Injury | 10–20 days each, drawn from the battle's seed and the unit |

Stock damage per shot: machine gun and AC/2 2, AC/5 5, AC/10 10, AC/20 20, LRM *n* (the rack size), SRM 2*n*. A full LRM 20 bin (6 shots) explodes for 600 damage; a full machine-gun bin (200 shots) for 2,000, enough to destroy any mech from a torso.

## Knockdowns

The rules are in [combat design](../combat/damage.md#knockdowns); the values live in `CombatRules` (`Scripts/Knockdowns.cs`). Piloting rolls draw from their own random stream, seeded from the battle's seed, so hit, location and critical rolls are unchanged by them.

| Value | Default |
| --- | --- |
| Window | 2 seconds, rolling; a check keeps the total, a fall or Jump Braking clears it |
| Jump Braking | 3 heat and the usual 10-second jump recharge |
| Check | every counted hit leaving the window above 20% of tonnage (2 × tonnage in tenths) |
| Damage penalty | +1 per further 10% of tonnage, rounded down |
| Gyro, per level | +3 |
| Hip | +2 |
| Upper or lower leg or foot actuator | +1 each |
| Lost leg | +5 each |
| Stand-up time | MechWarrior's Piloting, in seconds |
| Fall animation | 0.6 s, easing in, forward about the feet |
| Rise animation | last 2 s of the stand-up time (all of it if shorter) |
| Rise keys (share of the rise) | arms braced 14%, kneeling 38% (torso 48° forward), crouching 68% (torso 18° forward), standing 100% |

A Griffin (55 t) checks above 110 damage: an AC/20 hit (200) makes the check at +1, so a Piloting 4 MechWarrior needs 5+ and falls 1 time in 6. A Spider (30 t) hit by two PPC bolts at once checks at +1 on the first (100) and +4 on the second (200), so a Piloting 4 MechWarrior needs 5+ then 8+ and stays up only 35% of the time.
