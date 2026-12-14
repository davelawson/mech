# Heat stress

Behavior owner for this topic. Related: [Defaults](../tuning/heat-stress.md) · [Unit details](../ui/unit-details.md).

## Heat buildup and dissipation

Both sides start at zero heat and limit 20; continuous heat never drops below zero or caps above shutdown. Single/double sinks remove 1/2 heat per ten-second clock. Shots add stock heat hit/miss; actual walk/reverse adds 1/clock, run 2, stationary turning none. [Climate](../tuning/heat-stress.md#heat) applies ambient exchange and sink efficiency, without water bonuses.

**Thermodynamics** increases working sink output after climate and damage adjustments. The bonus grows with current heat and stops growing at Hot. It leaves ambient exchange unchanged. [Heat defaults](../tuning/heat-stress.md#heat) give the multiplier and restart thresholds.

**Capacity/penalties:** shutdown at 60; aim rises linearly from heat 20 to +4 at 60, speed loss from heat 16 to −80% at 60. Cool/Warm≥20/Hot≥40 are labels only. Shutdown stops movement/turn/fire/spotting but remains solid/targetable/alive and editable, preserving orders/Follow/settings; restart automatically below 20, or below 30 with **Hot Start**. Restarting leaves all remaining heat and its penalties in place. Airborne units defer shutdown until landing. Extra flamer heat prolongs it; no internal heat damage or heat ammo explosions.

**Limit/volley:** integer 0–60, reset each battle/not campaign-saved; AI adapts it. Use [tuning's heat-ordered candidates](../tuning/heat-stress.md#heat), expected damage per heat first, zero-heat before others; main/rear share a running budget. A heat-generating weapon may fire at/below the limit and overshoot, later ones wait ready; zero-heat weapons ignore the limit short of shutdown. Limit zero requires cooling fully before another heated shot. No vent command.

Capture every same-step shot/roll using exchange-start heat penalties, then apply generated/received heat, preserving simultaneous return fire. Successful flamers add 2 target heat through armor, stacking; misses none. Lost sinks remove their contribution once; damage/engine effects follow [criticals](damage.md#critical-hits), internal remainder survives with the mech.

## Stress, surrender and ejection

[Medical specialists](../../specialists.md#medical-officer) can suppress both nerve modifiers from the first wound, calm a pilot who holds on during panic and improve nerve near returning lancemates. Ordered ejections alone qualify for Ejection Specialist. Trauma Surgery can save a pilot with a struck cockpit while the head remains intact. An active friendly mech reaching an ejected pilot can trigger Rescue Coordinator once. See [recovery exceptions](../campaign/settlement.md#specialist-exceptions).

Grit is a lower-is-better skill bought like the other [generated skills](../campaign/personnel.md#generated-mechwarriors). Both sides start Calm, then Steady/Excited/Stressed/Panicked. First three have no effects; Stressed worsens Gunnery/Piloting/Sensors by one, Panicked by two, never Grit (effective skills may exceed Green).

**Nerve:** each fighting pilot rolls every 5 simulation seconds, initial clocks randomly staggered; passive patrol groups wait until activated. Roll 2d6 + Grit + modifiers: ≤11 calms one step, 12–14 unchanged, ≥15 worsens one. Modifiers:

- +1 per 20 current heat, destroyed location and injury; +1 extra on first check after each new injury.

- +1 per 200 damage since last check (game tenths), and +1 each for knockdown, head damage and being shot at hit/miss; no incoming fire instead gives −1.

- +1 if any own-side mech has been defeated (including surrender/ejection/flight, excluding extraction), plus +1 per new loss since last check.

- +1 if own fighting mechs are outnumbered by visible enemies.

Damage brought into battle does not unlock stress thresholds: without battle armor/structure loss cap at Excited; without battle structure loss a Panicked pilot cannot break. Otherwise an already Panicked pilot rolling ≥15 has 50% chance to eject, else holds on (logged). Enemy crippled-CT decisions below ignore these thresholds. Pulling pilots back helps them calm.

**Ejection:** survives injured for 10–20 days, mech disabled/cockpit needing repair; enemy abandoned mech may be salvaged and pilot counts spared. Trigger by sidebar Eject twice (armed 4 s, all selected active mechs), panic break, enemy crippled-CT decision, or always before CT destruction overkill can reach head. Direct head loss/cockpit critical still kills. No hit-caused kill for voluntary ejection; CT-destroying shooter still earns a kill.

**Enemy surrender:** once/battle, immediately on last weapon loss, or at a nerve check with ≤½ stock CT structure if the opposing side is stronger. Compare own fighting force vs visible opponents by tonnage×remaining stock-structure share; if not weaker, eject instead. Each offer pauses everyone until leader Accept/Refuse; show mech/reason, others Waiting for leader. Answer sequentially and restore existing personal pause toggles; headless/no-screen battles refuse immediately.

- Accept powers down, lowers arms, marks ⚑, defeats/untargets the mech without a kill/salvage; pilot becomes a [ransomable hostage](../campaign/settlement.md#quick-launch).

- Refuse armed: fights on, may eject. Refuse unarmed: flee.

- Flee first to the nearest point beyond all known enemies' longest weapon range+60 m, then away to a reachable arena edge. Retain safe refuge and chosen exit; after 10 s without progress choose another exit. Never jump. Can be shot/eject en route; last fleeing enemy holds battle open until gone. Departed or still fleeing at battle end counts Fled, unsalvageable, pilot spared and flight reputation counted.
