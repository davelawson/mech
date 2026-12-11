# Combat direction

Behavior owner for this topic. Related: [Combat controls](../ui/combat-controls.md).

## Initial combat design

Practice battle entry, enemy generation and isolation are specified in [combat design](#simulation-entry-and-battlefield-setup); [Quick Launch](../campaign/settlement.md#quick-launch) applies mission consequences.

## Combat design

Confirmed tactical behavior for pausable real-time BattleTech combat. [Tuning](../tuning/weapons.md#weapons-and-hit-rolls) owns numerical defaults; [models](../models/runtime.md#model-contract) and [paperdolls](../ui/paperdolls.md#shared-paperdoll) own construction and damage visuals. [Historical confirmations](../history/decisions.md) retain decision dates; the topic files own current behavior.

## Established direction

- Players command BattleMechs with Move/Follow, priority targets, [Maintain Range](movement.md#maintain-range-and-priority-targets), Hold fire and weapon toggles. Players have no Attack order; AI's internal Attack paths to and attacks a specified enemy.

- Continuous positions, geometry-based movement/sight and independent weapon cooldowns replace tabletop rounds. BattleTech-inspired hit/location/damage rules may evolve for real time.

- Both sides obey identical detection, movement, heat and firing rules; information is shared within a side. [Sensors](targeting.md#sensors-and-pilot-budgets) determine Identified/Detailed tiers.

- Battles open with a [drop phase](movement.md#drop-phase). Practice is campaign-isolated; [Quick Launch](../campaign/settlement.md#quick-launch) uses current selected mechs against the offer's stock, supplied opposition on the mission biome. Forces may differ in size. Objectives include defeating opposition, [patrols](objectives.md#patrols) and [Take and Hold](objectives.md#take-and-hold).

## Existing campaign constraints

[Campaign design](../campaign/settlement.md#deployment-and-settlement) and [ADR 0001](../adr/0001-strategy-and-combat-boundary.md) own deployment snapshots and settlement. Keep objective outcome, recovered/unrecoverable mechs and pilot casualties distinct. A mission consumes its declared campaign duration (initially one full day, including retreat), independent of tactical time.

## Numerical authoring and tuning

Use stock armor, structure, damage and ranges, with explicit authored defaults in [combat tuning](../tuning/weapons.md#weapons-and-hit-rolls). Tune toward the pacing targets above; changing numbers must not silently add deferred mechanics. These simplified rules take precedence over tabletop fidelity.

## Orders, firing, and pacing

- Each mech has one active order, a [queue](movement.md#queued-orders), persistent priority target and loadout-based preferred distance. Move/Follow override Maintain Range without erasing it; opportunistic firing never diverts a route.

- Follow tracks an active friendly through normal navigation, waiting about 90 m away. Keep each follower's speed, fire setting and priority target; a selected leader's orders are unchanged. Follow lasts until replaced or the leader is defeated, then advance the queue or Hold.

- Weapon selection, heat limits and simultaneous firing follow [heat rules](heat-stress.md#heat-buildup-and-dissipation). Weapons start ready; cooldown begins on firing and advances only with simulation time, including shutdown. Hold fire suppresses every player shot; AI Attack permits its ordered target only, while suppressing opportunistic shots. Weapon toggles always apply.

- Paused play allows inspection and orders, executed on resuming. Start paused at 1x; 4x runs identical fixed steps four times as often, including animation. Target pacing is 5–10 minutes excluding pauses, with roughly ten-second major-weapon cycles; actual per-weapon values are [tuning](../tuning/weapons.md#weapons-and-hit-rolls).

- **Co-op speed:** each player chooses Pause/1x/4x; use the slowest pick, so 4x requires unanimity and any pause stops everyone. Commands and battle snapshots carry picks; replicas run at the resulting speed. Tooltips name other players under Selected by … (paused players only under Pause); omit in solo or when no others match.

- Idle player mechs hold position unless both Maintain Range and a priority target apply. AI losing detection pursues only the frozen last-known position, fires opportunistically at other contacts, resumes pursuit if reacquired and ends Attack on arrival otherwise.

## Simulation entry and battlefield setup

Hangar Simulated Deployment offers Randomized enemy, Mirror match, Patrol or Take and Hold, then force selection, biome and reproducible terrain seed independent of combat rolls. Cancel returns to the hangar. Select 1–4 operational own-lance mechs with healthy assigned pilots; unavailable entries explain why. Battles start paused after the drop phase on a bounded, connected procedural arena; [tuning](../tuning/space.md#space-and-time) owns dimensions.

- **Mirror:** copy selected types/pilot skills; both sides pristine and supplied.

- **Randomized:** on Launch, draw fresh legal initial-draft pools and uniform choices matching selected count/weight categories, retaining drafted pilots. Refill with a fresh draft when a category runs out, retaining unused pairs for later slots. Enemies pristine; players retain current damage/ammo. Terrain seeds do not determine opposition.

- **Patrol/Take and Hold:** roll opposition from company reputation and deployed lance as for offers.

Practice consumes copied definitions/condition, changes no campaign state/date/finances and saves no battle. AI uses [enemy tactics](tactics.md#enemy-tactics), without privileged hidden positions or coordinated flanking.

## Simulation completion and exit

Resolve simultaneous shots before outcome, following [defeat/wind-down rules](damage.md#location-loss-and-defeat); show the [post-battle summary](../ui/results.md#post-battle-summary), then return to the same hangar selection.

The combat menu permits immediate End Simulation (Withdraw in missions). When only fleeing enemies remain, display The remaining enemies are fleeing.; ending yields victory and the mission button reads End Battle. Take and Hold additionally needs all waves arrived and company control; patrols never win this way. Company retreat is limited to patrol extraction.

## Deferred beyond the first slice

- Destructible buildings/bridges/terrain, flowing-water animation, rivers originating inside the map, advanced cover-seeking.

- Infantry, VTOLs, aircraft and other combatants; the company fielding [combat vehicles](vehicles.md).

- Internal heat damage, heat-triggered ammo explosions, water cooling bonuses, Death from Above and casualties beyond specified death/injury rules.

- Physical projectile collision, friendly fire, melee, called shots, ammo dumping and other special actions.

- Separate sensor/visual contacts, additional stances, formations, speeds beyond 1x/4x.

- Opponent editor, tactical retreat/recovery beyond specified withdrawal/extraction, mid-battle saves and objectives beyond defeat/patrol/Take and Hold.

Heat, ammo consumption, criticals, knockdowns, automatic pause, mission launch and persistent results are implemented in the linked combat and campaign topics; they are no longer first-slice exclusions.

## Tactical simulation defaults

The first tactical slice implements [the confirmed combat design](#established-direction). `CombatSimulation` owns copied condition, equipment, ammunition availability and MechWarrior skills. It has no campaign reference or save operation. Rendering and input live separately in `CombatViewport` and `CombatScreen`.
