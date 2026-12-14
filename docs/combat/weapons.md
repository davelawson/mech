# Weapons

Behavior owner for this topic. Related: [Weapon defaults](../tuning/weapons.md) · [Effects](../ui/battlefield-effects.md).

## Weapons specialists

The [specialist list](../../specialists.md#weapons-officer) gives the effects and values. Bonuses apply only to deployed company mechs. Laser falloff, LRM reach, indirect fire and SRM evasion use the same rules for previews and live shots. Walking Fire tracks misses per gun. Incendiary afterburn refreshes on each hit.

- **Fire for Effect** grants +1 to hit with LRMs per ally whose most recent attack was an LRM salvo against the same target, up to +3. Each weapon discharge replaces that ally’s previous attack, even on a miss. Projectile impacts and follow-up laser burns do not count as new attacks.
- **Capacitor Banks** increases a PPC’s next attack damage by 25% after five seconds at full charge. Cooldown time is excluded. Calculate splash from the boosted damage. Firing spends the charge even on a miss.
- **EMP Blast** halves the target’s remaining [sensor range](targeting.md#sensors-and-pilot-budgets) during the five seconds of PPC interference. Further hits refresh the duration. Normal indirect fire rules still apply.
- **Explosive Rounds** doubles machine-gun damage to structure at impact. Pay for armor at the usual rate, including after damage transfers to another location.
- **Ammo Conservation** gives each ammo-fed weapon discharge a 50% chance to keep its round, hit or miss. A salvo rolls once. Empty bins still prevent firing.
- **Concentrated Fire** applies when any surviving location has exposed structure on the facing struck. Reroll an armored location once on a hit and always use the second result. Each missile that hits qualifies independently.
- **Snap Shot** ignores shooter movement penalties on the next shot at a newly assigned target. Switching back counts, repeating the same order does not. Opportunistic fire at other targets leaves the bonus available.

## Lasers

Lasers trade high DPS and faster/smaller-class cycles for heat and split-location damage. Small/medium/large/ER large burns last one second. Damage falls linearly from full at zero range to half at maximum, rounded to 0.1 stock point; lasers take half the ordinary range penalty (PPCs do not).

One hit roll covers both halves: apply half rounded up at discharge, remainder 0.5 s later. If the target was moving/turning/twisting when hit, roll an adjacent continuation location at discharge, weighted by the hit-location table; otherwise retain the location. Destroyed locations remain eligible and transfer normally. Continuation uses current facing/positions; loss of shooter function, weapon location, range or sight does not cancel it, but target destruction does. Shooter destruction cancels it unless continuation is due in that same step. Heat/cooldown begin at discharge; volley value uses total expected damage at current range. Log discharge/pending burn and a separate continuation only when it lands.

## Autocannons

AC/2, /5, /10, /20 fire one shell. Roll hit/location and apply heat/cooldown at discharge; damage arrives after planar distance ÷ shell speed (1 s/1,800 m, every caliber). Volley value uses full expected damage.

For shells, machine-gun bursts, missiles and PPC bolts, impact uses current torso facing against the original firing bearing. Pending impacts survive shooter loss and target range/sight changes, land during wind-down and can produce a draw; destroyed targets receive effects without damage. Log discharge/flight time, then actual impact losses for hits (none for misses).

## Machine guns

One-second burst every two seconds: one hit roll, one half-stock-point packet, one ammo shot and heat at discharge. Damage arrives with the first round (planar distance ÷ bullet speed), under the shared [projectile impact rules](#autocannons); log discharge and hit impact separately.

## Flamers

Hit, damage and target heat resolve at discharge; the approximately one-second stream illustrates them. For 0.6 s a glowing/flickering nozzle emits 40 unevenly spaced puffs, each flying 0.3 s from its live muzzle position. Puffs decelerate, swell, overlap lengthwise, drift mostly upward, flicker laterally and bow like a hose stream. Soft ragged edges blend white-hot→yellow→orange→dark red, with dark smoke in each puff's second half.

Hit puffs scatter around the moving struck location and splash out over 0.1 s; misses fan beside/beyond and splash on terrain or burn out at 1.3× maximum range. Destruction, shutdown or flamer loss stops emission, leaving airborne puffs to finish.

## Missile racks

LRM-5/10/15/20 and SRM-2/4/6 fire one missile/tube for one ammo shot. Each independently rolls hit/location at discharge and deals stock per-missile damage with normal transfer; any missile hit makes the salvo a hit. Heat/cooldown begin at discharge; volley value is chance × full-rack damage. LRMs have no ordinary range penalty, only minimum range; SRM cooldown is ⅔ LRM (1.5× ammo/heat rate).

All missiles land in one step under the [projectile impact rules](#autocannons). LRM flight time = planar distance ÷ missile speed; accelerating SRMs take the same time over maximum SRM range but relatively longer over short shots.

**Indirect fire:** LRMs only, at a priority/AI Attack target, never opportunistically. Require a detected target and active friendly spotter with own clear sight; choose lowest vegetation penalty, then nearest. Add the flat indirect penalty, use spotter vegetation and shooter range/minimum range/movement/heat. Arcs and fire permissions still apply; blocked attackers still seek clear firing positions. Target readout substitutes spotter/penalty for blocked fire.

Log missile hits/rack size, locations, flight time and spotter (enemy identity only at Detailed tier); Debug lists each missile roll. A separate impact records combined losses only when any missile hit.

## PPCs

One constant-speed bolt, hit/location rolled and heat/cooldown applied at discharge; damage at impact under [projectile rules](#autocannons). Full primary damage plus half weapon damage rounded down as splash, allocated at discharge in one-stock-point chunks (10 damage), remainder last, equally among laser-table adjacent locations. Never splash the head: a head hit splashes the center torso. Apply all chunks together with original bearing and normal transfer.

A hit imposes nonstacking electro-interference on every target attack for a few seconds; further hits restart it. Misses/wreck impacts impose none. Selected readout shows penalty/time remaining. Log discharge/flight time/nominal damage and, for Detailed targets, splash destinations; impact logs actual losses and interference, none for misses.

## Ammunition

Without Ammo Conservation, each autocannon shot, machine-gun burst or missile salvo spends one round hit or miss, using stock shots/ton. Compatible intact bins pool by ammo kind; consume from the least-filled bin first, ties in catalog order. Lost/destroyed bins leave the pool.

Empty pools prevent firing (Out of ammunition). Volley selection ignores shot counts, but weapons later in a volley whose shared pool empties are withheld, staying ready. Depletion is not physical weapon loss; losing every compatible bin is.

Friendly readouts show shots. Enemy ammunition is never known: show lost/destroyed bins without counts, and intact dry weapons as available. Logs never disclose ammunition.

## Ammo economy

Per-mech integer 0–10, starts 0 each battle, not saved; AI adapts it in [tactics](tactics.md#enemy-tactics). Ammo weapons only: accept shots whose exact target-number additions beyond Gunnery/base aim total at most 10 − setting, including stationary bonus and condition/movement/heat/range/cover/indirect/interference/damage. Step 0 allows any hittable shot; 10 requires no net penalty. Heat limits still apply. Held weapons stay ready, spend no heat/ammo and are excluded from volley choice; continue with the next weapon. Status Saving ammo (+4.3 over +2) rounds penalty upward to one decimal.
