# Heat stress

Numerical defaults.

## Heat

All units begin at zero heat with a heat limit of 20. Heat is continuous, never negative, and not capped at shutdown. Pausing freezes both generation and dissipation. Stock per-shot heat is added even on misses. Single sinks remove 1 heat per sink per 10 seconds; double sinks remove 2. Actual walking-speed travel adds 1 heat per 10 seconds, actual speed above the unheated walking limit adds 2, reversing counts as walking, and turning in place adds none. The desired speed alone does not generate heat.

| Value | Default |
| --- | --- |
| Attacker hit difficulty | `4 × (heat − 20) / 40`, from 0 at heat 20 to +4 at 60 |
| Speed limit | 100% − `80% × (heat − 16) / 44`, from 100% at heat 16 to 20% at 60 |
| Thermal shutdown | Heat 60 or more; cannot fire |

| Heat | Speed limit | Attacker hit difficulty |
| --- | --- | --- |
| 16 | 100% | +0 |
| 20 | 93% | +0 |
| 30 | 75% | +1 |
| 40 | 56% | +2 |
| 50 | 38% | +3 |

Clamp heat penalties at their heat-60 values; only airborne mechs operate there. Cool/Warm≥20/Hot≥40 are display bands. Speed limits change without retuning acceleration/braking/turn rates. Shutdown latches until <20, or <30 with Cold Start (airborne latches on landing), stops travel/turn/fire/spotting but retains solidity, targetability, survival, orders/Follow/settings and editability. Flamer hits stack and may prolong cooling.

Heat limit is integer 0–60 (`DefaultHeatLimit` 20, `MaxHeatLimit` 60). `HeatOrderedCandidates` orders valid, ready, enabled, hittable, economy-permitted weapons by expected range-adjusted damage/chance per heat; zero-heat first, ties by expected damage then mount order, rear included. Fire zero-heat weapons regardless of limit unless shut down; others require running heat ≤limit, then add their heat before the next check. A depleted shared bin withholds without adding heat. Held weapons stay ready. Roll in check order, using exchange-start heat for aim, applying heat after all discharges. Friendly held status Too Hot!, enemy Ready. AI adjusts limits under [tactics](tactics.md#enemy-tactics).

Stock totals include internal sinks. Explicit components publish `HeatSinkCount` independent of slots (legacy single groups equal slot count). Lost/destroyed components remove contribution once, including dependent arms; damaged output halves/floors (double→single). Unlisted engine remainder survives with mech; Mauler's 11 doubles shed 2.2 heat/s. Engine damage adds [critical heat](damage.md#critical-hits).

**Thermodynamics.** Multiply sink output by 1.10 at zero heat, rising linearly to 1.20 at 40 heat and staying there above 40.

**Climate.** Every second, heat moves toward the biome's ambient temperature by (ambient − heat) ÷ 10 per 10-second heat clock, that is 0.01 × (ambient − heat) per second. Cooling efficiency multiplies sink output only. Hand-built test terrain has no climate: no exchange and 100% efficiency.

| Biome | Ambient | Cooling efficiency | At heat 0 | At heat 40 |
| --- | --- | --- | --- | --- |
| Valley | 20 | 100% | +0.2 heat/s | −0.2 heat/s |
| Arctic | −40 | 150% | heat stays 0 | −0.8 heat/s |
| Lunar | −100 | 25% | heat stays 0 | −1.4 heat/s |
| Highlands | 0 | 75% | heat stays 0 | −0.4 heat/s |
| Desert | 40 | 85% | +0.4 heat/s | 0 |
| Tropical | 30 | 80% | +0.3 heat/s | −0.1 heat/s |
| Grassland | 20 | 110% | +0.2 heat/s | −0.2 heat/s |
| Archipelago | 10 | 120% | +0.1 heat/s | −0.3 heat/s |
| Volcanic | 60 | 80% | +0.6 heat/s | +0.2 heat/s |
| Toxic | 30 | 60% | +0.3 heat/s | −0.1 heat/s |

At-heat columns exclude sinks. Ten singles shed 1 heat/s at 100%, Arctic 1.5, Lunar .25, Volcanic .8 vs .6 ambient at heat zero. Valley idle equilibrium with 0/1/≥2 sinks is heat 20/10/0. Values remain provisional.

Friendly ground heat bars are 30 px, full at shutdown; paperdolls share scale, 20/40 ticks and band colours. [HUD behavior](../ui/unit-details.md#heat-and-jump-fuel-bars) owns tooltips, selection editing and Detailed-only enemy information; [paperdolls](../ui/paperdolls.md#shared-paperdoll) own rendering. Water cooling, internal heat damage, heat ammo explosions and manual venting remain deferred.

Repeatable seeded pacing comparisons (not battle guarantees): flat mixed lance 451 s; Jenner/Griffin/Awesome duels 157/305/307 s; Valley mixed lance with AI jumping 474 s. Before heat capacity doubled: 328/167/258/304 s and Valley 604 s. Target remains 5–10 minutes; light duels may be shorter.

## Stress and nerve checks

The rules are in [combat design](../combat/heat-stress.md#stress-surrender-and-ejection); the values live in `CombatRules` (`Scripts/Stress.cs`). Nerve rolls and clock offsets draw from their own random stream, seeded from the battle's seed.

| Value | Default |
| --- | --- |
| Check interval | 5 s per MechWarrior, first check at a random 0–5 s; none while its patrol group is passive |
| Roll | 2d6 + Grit + modifiers |
| Calmer / unchanged / more stressed | 11 or less / 12–14 / 15 or more |
| Break (Panicked) | 15 or more again: 50% chance to eject, otherwise hold on |
| Damage thresholds | Stressed needs armor or structure lost this battle; breaking needs structure lost this battle |
| Heat | +1 per full 20 |
| Destroyed location | +1 each |
| Injury | +1 each, +1 more on the first check after it |
| Damage since last check | +1 per full 200 (tenths of a stock point) |
| Knocked down / head damaged since last check | +1 each |
| Shot at since last check | +1; not shot at −1 |
| Own side defeated (not extracted) | +1 if any, +1 more for each that fell since the last check |
| Outnumbered by seen enemies | +1 |
| Stressed / Panicked skill penalty | +1 / +2 to Gunnery, Piloting and Sensors ratings (detection radius extends its formula past 6) |
| Enemy surrender or ejection | center torso at or below half its stock structure, judged on each nerve check |
| Side strength | Σ tonnage × structure left ÷ stock structure, over fighting mechs (own) and detected fighting enemies |
| Fleeing | clear of each known enemy's longest weapon range + 60 m, then to the arena edge; fled within 30 m of it; picks another exit 2 rad round after 10 s within 5 m |
| Ejection injury | 1 injury (10–20 days) |
| Ransom (`SalvageTuning.Ransom`) | Private 5,000 · Private First Class 10,000 · Corporal 20,000 · Sergeant 40,000 · Lieutenant 80,000 · Captain 150,000 C-bills |

A Regular-Grit (5) pilot with nothing happening rolls 2d6 + 4 and calms on 10 or less; under fire at heat 24 (+2) they hold on 8–10 and grow stressed on 11 or more, about one check in twelve.
