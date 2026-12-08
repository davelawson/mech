# Combat design

Confirmed tactical behavior for pausable real-time BattleTech combat. [Tuning](combat-tuning.md) owns numerical defaults; [models/paperdolls](mech-models.md) own model construction and shared damage visuals. Dated headings retain decision anchors; later decisions supersede first-slice history.

## Established direction

- Players command BattleMechs with Move/Follow, priority targets, [Maintain Range](#maintain-range-and-priority-targets-confirmed-november-17-2026), Hold fire and weapon toggles. Players have no Attack order; AI's internal Attack paths to and attacks a specified enemy.
- Continuous positions, geometry-based movement/sight and independent weapon cooldowns replace tabletop rounds. BattleTech-inspired hit/location/damage rules may evolve for real time.
- Both sides obey identical detection, movement, heat and firing rules; information is shared within a side. [Sensors](#sensors-and-pilot-budgets-confirmed-october-27-2026) determine Identified/Detailed tiers.
- Battles open with a [drop phase](#drop-phase-confirmed-november-23-2026). Practice is campaign-isolated; [Quick Launch](design.md#quick-launch-confirmed-november-9-2026) uses current selected mechs against the offer's stock, supplied opposition on the mission biome. Forces may differ in size. Objectives include defeating opposition, [patrols](#patrols-confirmed-november-13-2026) and [Take and Hold](#take-and-hold-confirmed-november-26-2026).

## Orders, firing, and pacing

- Each mech has one active order, a [queue](#queued-orders-confirmed-november-30-2026), persistent priority target and loadout-based preferred distance. Move/Follow override Maintain Range without erasing it; opportunistic firing never diverts a route.
- Follow tracks an active friendly through normal navigation, waiting about 90 m away. Keep each follower's speed, fire setting and priority target; a selected leader's orders are unchanged. Follow lasts until replaced or the leader is defeated, then advance the queue or Hold.
- Weapon selection, heat limits and simultaneous firing follow [heat rules](#heat-buildup-and-dissipation-confirmed-october-29-2026). Weapons start ready; cooldown begins on firing and advances only with simulation time, including shutdown. Hold fire suppresses every player shot; AI Attack permits its ordered target only, while suppressing opportunistic shots. Weapon toggles always apply.
- Paused play allows inspection and orders, executed on resuming. Start paused at 1x; 4x runs identical fixed steps four times as often, including animation. Target pacing is 5–10 minutes excluding pauses, with roughly ten-second major-weapon cycles; actual per-weapon values are [tuning](combat-tuning.md#weapons-and-hit-rolls).
- **Time panel:** translucent, top-centre elapsed `mm:ss` (`h:mm:ss` after an hour), above Pause/Play/Fast-forward cassette icons with Space/`,`/`.` tooltips. Play/4x pick speed and release the player's pause; retain speed while paused. Gold marks the player's pick. Hotkeys work globally except under modals.
- **Co-op speed:** each player chooses Pause/1x/4x; use the slowest pick, so 4x requires unanimity and any pause stops everyone. Commands and battle snapshots carry picks; replicas run at the resulting speed. Tooltips name other players under Selected by … (paused players only under Pause); omit in solo or when no others match.
- **Flashing:** Pause alternates its background with bright yellow/dark icon every 0.4 s while paused for any reason. Fast-forward flashes likewise while running at 1x if anyone picked 4x. Neither flashes in drop phase, after outcome, or under a modal.
- Idle player mechs hold position unless both Maintain Range and a priority target apply. AI losing detection pursues only the frozen last-known position, fires opportunistically at other contacts, resumes pursuit if reacquired and ends Attack on arrival otherwise.

## Movement and damage in the first slice

- Walk is the initial default; orders retain the chosen speed/mode. Running is faster but less accurate; [jets](#jumping-confirmed-november-2-2026) permit jumping. Group Move uses separate non-overlapping destinations. Mechs avoid occupied space without pushing/collision damage; destroyed wrecks cease obstructing movement, disabled mechs remain solid. Both stay inspectable.
- If preferred distance is unreachable, use the nearest achievable position within bounds. Distance is a movement goal, never a firing prerequisite.
- Hits roll Head, Center/Left/Right Torso, Left/Right Arm or Left/Right Leg, consuming incoming-facing armor then structure. Only torsos have rear armor. [Transfer](#damage-transfer), [criticals](#critical-hits-confirmed-november-14-2026), [knockdown](#knockdowns-confirmed-november-15-2026) and [defeat](#location-loss-and-defeat) have separate rules.
- Armor, structure and damage are integer tenths of stock points (machine-gun half point = 5). Roll at discharge; damage is immediate except delayed laser continuation and shell/burst/missile/PPC impacts below. No physical interception or friendly fire; effects illustrate resolved shots. Lasers split damage, missiles roll individually and PPCs splash; no cluster table.
- Effects start at the mounted weapon's firing marker, cycling launcher tubes. Missing markers use an unclaimed same-kind marker elsewhere (e.g. Crusader torso racks for leg SRMs), else location centre. Hits track struck animated locations; misses pass beside/beyond them. All effects age in simulation time and freeze on pause. Weapon-specific visuals/timing follow below.
- **To-hit tooltip:** live itemized target number from the same calculation as the roll. Title names weapon, target and range; rear weapons use their own target, untargeted ones may use Aim preview. Always show Gunnery, base aim, range/max and stationary shooter; show applicable stress, minimum range, vegetation/spotter, indirect fire, heat, interference, weapon/sensor/actuator damage, moving/reversing/jumping shooter and target evasiveness. Show speed for movement, at most one decimal, suppress optional rounded-zero modifiers; exact totals may differ slightly from rounded lines. Finish with Needs 8.9 = 29% (per missile for racks), <1%, or cannot hit. Impossible shots show only the reason (range, blocked, arc, ammo, unavailable), no contact the usual status. Cooldown, heat limit and orders do not hide valid calculations.

### Lasers

Lasers trade high DPS and faster/smaller-class cycles for heat and split-location damage. Small/medium/large/ER large burns last one second. Damage falls linearly from full at zero range to half at maximum, rounded to 0.1 stock point; lasers take half the ordinary range penalty (PPCs do not).

One hit roll covers both halves: apply half rounded up at discharge, remainder 0.5 s later. If the target was moving/turning/twisting when hit, roll an adjacent continuation location at discharge, weighted by the hit-location table; otherwise retain the location. Destroyed locations remain eligible and transfer normally. Continuation uses current facing/positions; loss of shooter function, weapon location, range or sight does not cancel it, but target destruction does. Shooter destruction cancels it unless continuation is due in that same step. Heat/cooldown begin at discharge; volley value uses total expected damage at current range. Log discharge/pending burn and a separate continuation only when it lands.

Visuals: glowing cylinders with lighter same-colour cores (small red, medium green, large/ER blue), wider with class. Extend to full length over 0.1 s; sweep between locations over the burn, midway when continuation lands, then fade. Stationary hits hold one location, with impact rings as reached. Misses aim beside the initial location, solid to maximum range then fading by 1.5×; ground/hill/rock stops them and receives a dark scorch that follows the burn then fades over 5 s. Shooter destruction removes its beam immediately.

### Autocannons

AC/2, /5, /10, /20 fire one shell. Roll hit/location and apply heat/cooldown at discharge; damage arrives after planar distance ÷ shell speed (1 s/1,800 m, every caliber). Volley value uses full expected damage.

For shells, machine-gun bursts, missiles and PPC bolts, impact uses current torso facing against the original firing bearing. Pending impacts survive shooter loss and target range/sight changes, land during wind-down and can produce a draw; destroyed targets receive effects without damage. Log discharge/flight time, then actual impact losses for hits (none for misses).

Visual: short muzzle flash, trail-free glowing yellow bullet sized by caliber, flying nose-first to the moving location. Misses pass beside/beyond and explode on ground/terrain or fade 300 m beyond maximum range. Impact is a fireball with brief white-hot core, size/duration increasing by caliber.

### Machine guns

One-second burst every two seconds: one hit roll, one half-stock-point packet, one ammo shot and heat at discharge. Damage arrives with the first round (planar distance ÷ bullet speed), under the shared [projectile impact rules](#autocannons); log discharge and hit impact separately.

Visual: continuous tiny yellow/orange tracer streaks, much smaller than AC/2 shells, each with a muzzle flash and its own live muzzle/target positions. Hits scatter near the location and spark without fireballs; misses spray beyond it, vanish on terrain or fade 300 m beyond maximum, without sparks. Destruction, shutdown or gun loss stops new visual rounds; those airborne continue.

### Flamers

Hit, damage and target heat resolve at discharge; the approximately one-second stream illustrates them. For 0.6 s a glowing/flickering nozzle emits 40 unevenly spaced puffs, each flying 0.3 s from its live muzzle position. Puffs decelerate, swell, overlap lengthwise, drift mostly upward, flicker laterally and bow like a hose stream. Soft ragged edges blend white-hot→yellow→orange→dark red, with dark smoke in each puff's second half.

Hit puffs scatter around the moving struck location and splash out over 0.1 s; misses fan beside/beyond and splash on terrain or burn out at 1.3× maximum range. Destruction, shutdown or flamer loss stops emission, leaving airborne puffs to finish.

### Missile racks

LRM-5/10/15/20 and SRM-2/4/6 fire one missile/tube for one ammo shot. Each independently rolls hit/location at discharge and deals stock per-missile damage with normal transfer; any missile hit makes the salvo a hit. Heat/cooldown begin at discharge; volley value is chance × full-rack damage. LRMs have no ordinary range penalty, only minimum range; SRM cooldown is ⅔ LRM (1.5× ammo/heat rate).

All missiles land in one step under the [projectile impact rules](#autocannons). LRM flight time = planar distance ÷ missile speed; accelerating SRMs take the same time over maximum SRM range but relatively longer over short shots.

**Indirect fire:** LRMs only, at a priority/AI Attack target, never opportunistically. Require a detected target and active friendly spotter with own clear sight; choose lowest vegetation penalty, then nearest. Add the flat indirect penalty, use spotter vegetation and shooter range/minimum range/movement/heat. Arcs and fire permissions still apply; blocked attackers still seek clear firing positions. Target readout substitutes spotter/penalty for blocked fire.

Log missile hits/rack size, locations, flight time and spotter (enemy identity only at Detailed tier); Debug lists each missile roll. A separate impact records combined losses only when any missile hit.

Visual: ripple through tubes with individual flashes, exhaust glow/flame white→yellow→orange. LRMs climb slowly then accelerate into a moderate direct or high terrain-clearing indirect arc; SRMs accelerate flat. Each missile follows a smooth random skitter, strongest mid-flight, converging on its moving location for a small explosion. Misses burst on ground beside/beyond. Visual randomness never consumes simulation draws.

### PPCs

One constant-speed bolt, hit/location rolled and heat/cooldown applied at discharge; damage at impact under [projectile rules](#autocannons). Full primary damage plus half weapon damage rounded down as splash, allocated at discharge in one-stock-point chunks (10 damage), remainder last, equally among laser-table adjacent locations. Never splash the head: a head hit splashes the center torso. Apply all chunks together with original bearing and normal transfer.

A hit imposes nonstacking electro-interference on every target attack for a few seconds; further hits restart it. Misses/wreck impacts impose none. Selected readout shows penalty/time remaining. Log discharge/flight time/nominal damage and, for Detailed targets, splash destinations; impact logs actual losses and interference, none for misses.

Visual: full-length thin bluish-violet beam holds while a violet bolt races to the moving location, fading just after arrival. Impact flashes violet-white within swelling violet glow, with flickering lightning to splashed location centres. Misses burst on terrain or fade 300 m beyond maximum range. Flicker uses only visual randomness.

### Ammunition

Each autocannon, machine-gun burst or missile salvo spends one shot hit or miss, using stock shots/ton. Compatible intact bins pool by ammo kind; consume from the least-filled bin first, ties in catalog order. Lost/destroyed bins leave the pool.

Empty pools prevent firing (Out of ammunition). Volley selection ignores shot counts, but weapons later in a volley whose shared pool empties are withheld, staying ready. Depletion is not physical weapon loss; losing every compatible bin is.

Friendly readouts show shots. Enemy ammunition is never known: show lost/destroyed bins without counts, and intact dry weapons as available. Logs never disclose ammunition.

### Damage transfer

Further damage to a destroyed location transfers according to these paths:

| Destroyed location | Transfer destination |
| --- | --- |
| Left or right leg | Center torso |
| Left arm | Left torso |
| Right arm | Right torso |
| Left or right torso | Center torso |
| Center torso | Head |

Excess damage from the blow that destroys a location transfers immediately. Transferred damage uses the original incoming attack bearing against torso facing to select front or rear armor whenever it reaches a torso, before reducing internal structure. Continue along the path if the receiving location is already destroyed. A leg transfers directly to the center torso, without passing through a side torso.

### Location loss and defeat

- A location is destroyed when its internal structure reaches zero; its mounted weapons cease functioning.
- Destroying a side torso also destroys its attached arm.
- One destroyed leg halves movement speed; both destroyed legs immobilize the mech.
- Only center-torso destruction destroys the mech. Head destruction disables it and kills its MechWarrior, so it can still be salvaged whole or rebuilt (changed November 20, 2026; it used to destroy the mech).
- **MechWarrior death** (confirmed November 5, 2026; ejection added November 20, 2026). A MechWarrior dies when the head is destroyed or when a [critical hit](#critical-hits-confirmed-november-14-2026) strikes the cockpit. A destroyed center torso always ejects its MechWarrior first, injured, so overkill carried up to the head no longer kills them; an ejected pilot is safe from anything that happens to the mech afterwards. The rule is the same for both sides; the results show the pilot as *Killed*. Enemy MechWarriors who survive count toward [reputation](design.md#reputation-confirmed-november-5-2026).
- Loss of both legs, loss of the head, a critical hit on the cockpit, or an ejected MechWarrior disables the mech. Losing every weapon no longer disables it (changed November 20, 2026): an **unarmed** mech can still move, extract, flee or surrender. Player weapon enable/disable settings do not themselves constitute physical weapon loss.
- Destroyed, disabled, surrendered, fled and extracted mechs count as defeated and no longer participate in combat. Thermal shutdown is not defeat.
- **Losing focus (confirmed November 30, 2026).** Once a mech is defeated, every opposing mech drops it as its priority target, attack target, and current front and rear target, and an enemy lance drops it as its focus, whether or not it was in sight. An Eject order or an accepted surrender has this effect at once, even while paused. Move and Follow orders carry on, shots already in flight still resolve, and a mech maintaining range from it stays where it is.
- **The end of a battle.** A side is beaten when none of its mechs is still fighting: every one is defeated, unarmed or fleeing. A beaten enemy's fleeing mechs hold the battle open until each has left the map or been defeated (changed November 29, 2026); an unarmed last enemy waiting for its surrender to be answered holds it open the same way. The company can go on firing at them meanwhile. If the company itself is beaten first, the battle is a draw. An unarmed enemy left on the field can be salvaged whole and its pilot counts as spared; your unarmed mechs come home as usual.
- **Kills** (confirmed November 11, 2026). The hit that leaves an enemy mech defeated, disabled or destroyed, credits its shooter with one kill; the mission report carries each friendly mech's kills to its MechWarrior's record.
- When one side is beaten and no enemy is still fleeing, a three-second wind-down begins and cannot be undone. The simulation continues without new discharges so pending effects can conclude and the player can see the final shots. The outcome is decided when the wind-down ends, so a pending burn that defeats the other side produces a draw. Pause, camera and inspection remain available, and ending the simulation manually remains immediate.
- Component damage and MechWarrior injury follow [critical hits](#critical-hits-confirmed-november-14-2026).

## Automatic targeting

Prefer engageable AI Attack target, then priority target, retained current target and nearest detected enemy reachable by an enabled weapon. Higher-priority availability or invalidity changes the target. Targeting never redirects a Move destination; [torso/rear targeting](#torso-twisting-confirmed-october-29-2026) supplies arc details.

## Simulation entry and battlefield setup

Hangar Simulated Deployment offers Randomized enemy, Mirror match, Patrol or Take and Hold, then force selection, biome and reproducible terrain seed independent of combat rolls. Cancel returns to the hangar. Select 1–4 operational own-lance mechs with healthy assigned pilots; unavailable entries explain why. Battles start paused after the drop phase on a bounded, connected procedural arena; [tuning](combat-tuning.md#space-and-time) owns dimensions.

- **Mirror:** copy selected types/pilot skills; both sides pristine and supplied.
- **Randomized:** on Launch, draw fresh legal initial-draft pools and uniform choices matching selected count/weight categories, retaining drafted pilots. Refill with a fresh draft when a category runs out, retaining unused pairs for later slots. Enemies pristine; players retain current damage/ammo. Terrain seeds do not determine opposition.
- **Patrol/Take and Hold:** roll opposition from company reputation and deployed lance as for offers.

Practice consumes copied definitions/condition, changes no campaign state/date/finances and saves no battle. AI uses [enemy tactics](#enemy-tactics-confirmed-november-27-2026), without privileged hidden positions or coordinated flanking.

## Simulation completion and exit

Resolve simultaneous shots before outcome, following [defeat/wind-down rules](#location-loss-and-defeat); show the [post-battle summary](#post-battle-summary-confirmed-november-21-2026), then return to the same hangar selection.

The combat menu permits immediate End Simulation (Withdraw in missions). When only fleeing enemies remain, display The remaining enemies are fleeing.; ending yields victory and the mission button reads End Battle. Take and Hold additionally needs all waves arrived and company control; patrols never win this way. Company retreat is limited to patrol extraction.

## Battlefield controls

- Left-click selects, drag selection selects multiple friendly mechs, right-click ground issues Move, right-click an enemy sets the priority target, and right-click a friendly issues Follow. Shift+right-click [queues](#queued-orders-confirmed-november-30-2026) a Move or Follow.
- **Order answers (December 4, 2026).** One MechWarrior of the selection answers an order over the radio in their [voice](design.md#voices-confirmed-december-4-2026): *On the way.* to a Move, Follow or Jump, queued or not, and *Target acquired.* to a priority target. The first selected mech still in the fight that takes the order answers: for a Jump, the first that can jump, and for a queued order, the first whose queue has room, so an order every queue refuses goes unanswered. Clearing the priority target, Stop, Walk, Run and the other settings are not answered. A Stressed or Panicked MechWarrior answers stressed, otherwise calm. Only the player who gave the order hears it. An answer plays only while the radio is quiet: with a [contact call](#alerts-confirmed-december-1-2026) or another answer playing, or a call waiting, it is dropped rather than waiting, so a burst of orders brings one answer.
- Every direct mech click uses the same padded envelope of the mech's visible model geometry, including gaps between limbs, scaled with the model and zoom. Overlaps resolve to the frontmost envelope regardless of allegiance; hills and rocks block hidden portions. Drag selection retains its center-point rule.
- Hover previews that same mech with a thicker, lighter [silhouette outline](mech-models.md): 4 pixels instead of 2, its team colour mixed 50% toward white, still at half opacity where terrain hides it. It preserves the selected unit's gold ground ring and never changes selection, inspection, or orders. UI overlays, menus, camera gestures and loss of enemy detection suppress hover. A mech out of the fight shows no outline, even when hovered.
- Right-clicking an enemy sets the priority target and issues no order, so an active Move or Follow carries on. The **✕** beside the priority target in the sidebar removes it.
- Escape opens the combat menu: **Resume**, **Mission Details**, **Audio** (the audio settings, `docs/audio.md`), and **End Simulation** or **Withdraw**, in a box sized to what it holds. It also has the [auto-pause](#alerts-confirmed-december-1-2026) boxes.
- **Mission Details** replaces the menu over the still-paused battle. Its MISSION section gives a mission's briefing, objective and contract terms (employer, opponent, contract kind, patrol, posting date, payment, salvage, insurance, location, biome and expected opposition, whose [relative strength](design.md#relative-strength-confirmed-december-1-2026) stays as it was at launch), worded as on the mission board but without reputation, travel or deadline. A practice battle names its opponent type instead and notes that it has no campaign consequences. Its BATTLEFIELD section gives the biome and description, ambient temperature and cooling efficiency, counts of hills, terrain patches, lakes, rivers and buildings, whether there is a sea, the length of road and the number of bridges, patrol points visited (on a patrol) and combat time, and offers the terrain seed in a read-only box for copying; the seed is no longer shown on the menu itself. **Back**, Escape or right-click return to the Combat menu without resuming. Every co-op player can open it.
- Combat explicitly overrides the existing office/subscreen right-click-back behavior: right-click remains a battlefield command while in combat.
- Use an angled overhead camera with pan, zoom, and rotation. [Shoulder view](#shoulder-view-confirmed-november-30-2026) is the alternative.
- Panning (WASD, arrows or a middle-drag) moves the camera across a level plane, so the view keeps a steady pace over hills and slopes. Rotation pivots on the ground at the centre of the view. The wheel zooms about the cursor: the ground under it stays where it is.
- Provide a friendly-unit selection bar and selected-unit panel showing orders, movement mode, firing setting, preferred engagement distance, weapon readiness, and armor/internal structure by location.
- Enemy inspection retains the friendly selection. Model-only contacts show the chassis name; detailed contacts add the shared paperdoll and its location tooltips. Inspection draws the union of identification ranges (blue) and, separately, half-range status ranges (gold) of all selected active friendlies for that target. Without an inspected enemy, draw the union of their 100-ton identification ranges and label the 20–100-ton detection span. Draw only exposed boundary arcs, preserving separate regions and uncovered holes, with no fill or internal overlap arcs. Disabled and destroyed selections contribute nothing. With multiple active contributors, label the readout “Selected mechs” and show minimum–maximum contributor ranges for each displayed tier; retain the single-mech readout when only one active contributor remains. These are distance boundaries; terrain may still block observation, and side-wide detection continues to use all active observers regardless of selection.
- **Range overlay modes.** R, or the range button in the [command strip](#hud-upgrades-confirmed-december-1-2026), cycles the battlefield's range overlay: Sensor range → Weapon range → Firing arcs → Sensor range. The button's label names the current mode (for example "Weapon range [R]"). The mode is a view setting for the whole battlefield, not a per-mech order; each battle starts on Sensor range and nothing is saved. Sensor range draws the detection rings above. The two weapon modes have no readout, ignore enemy inspection, and draw nothing for disabled or destroyed mechs or before the drop.
  - **Weapon range** draws, around each selected active friendly separately, an outline circle at the maximum range of its weapons that are switched on, intact and have ammunition. Weapons sharing a maximum range share one circle. A circle is drawn in the hangar colour of its weapon class (ballistic, energy, missile or AMS, as on the hangar's critical slots); when weapons of several classes share it, the circle alternates their colours in dashes. Rear mounts get full circles too.
  - **Firing arcs** draws the same weapons as outline wedges: two radial edges and an arc at maximum range, covering each weapon's [firing arc](#torso-twisting-confirmed-october-29-2026) and following the live leg and torso facing. Weapons share a wedge when they share both arc (forward, left arm, right arm, leg or rear) and maximum range, with the same colours and dashes as circles. Where the outlines of several wedges run along the same line (arcs sharing an edge angle, such as the right arm's and the legs' with the torso straight, nested wedges' radial edges, or arcs at one range), that line is drawn once in the colours of every class along it, alternating in dashes when there are several, so an edge piece's colours change where a wedge along it ends. Each wedge's area is also hatched in a pattern for each weapon class it holds: thin lines in the class's colour, at 45° (rising to the right) for ballistic, 135° for energy, horizontal for missile and vertical for AMS. Each class runs its own way, so where several classes' wedges overlap every one stays distinguishable. A class is hatched once wherever any of its wedges reaches, without building up where they overlap. The lines are fixed to the screen, 11 interface pixels apart, so they keep their size at any zoom. The hatch covers only ground the mech can see: ground where a mech standing there would be in [clear sight](#confirmed-terrain-design) of it, eye to eye, as the simulation checks sight, through hills, rocks and buildings but not vegetation. A jumping mech sees from its raised eye. Ground out of sight, and beyond the arena, is left unhatched, so the hatch shows where each weapon could fire with a line of its own; the outline still marks the whole arc. The hatch lies on the ground under everything else and shows through models, as the outlines do. Sight is worked out off the main thread every 10 m out along 360 rays, again whenever the mech moves or rises 5 m; the hatch follows the live facing at once, and appears a moment after the mode is chosen.

## Shoulder view (confirmed November 30, 2026)

T looks over a selected mech's shoulder, to show the lines of fire from and to it.

- **Cycling.** With one mech selected, T enters the view and T again leaves it. With several, each press moves to the next in lance order (the unit cards' order, whatever order they were selected in), and a press on the last returns to the overhead camera exactly as it was: position, angle and zoom. Mechs out of the fight, off the field or still waiting to drop are skipped. With no such mech selected T does nothing.
- **The view** is in perspective, from behind, above and to the right of the mech, at a distance scaled to its height. It faces where the torso points, since firing arcs follow the torso, turning smoothly after it, and follows the mech as it walks and jumps. Ground, rocks and buildings behind the mech pull the camera in, and up over the mech's head.
- **Looking around.** Right-drag, Q/E and Shift+middle-drag turn the view away from the torso's direction until T is next pressed or the view moves to another mech. The wheel moves the camera nearer or farther. Distance resets on entering the view.
- **Leaving.** Panning (WASD, arrows, middle-drag), Home, backtick, and a unit or contact card's focus all restore the overhead camera first and then act on it as usual. The view also ends when its mech is out of the fight or leaves the field, and when a new battle opens.
- **Selection.** Changing the selection keeps the view on its mech while it stays selected; otherwise the view moves to the first mech of the new selection, or ends if there is none.
- **Sight lines.** While the view is on, a line runs from the followed mech to every detected enemy still in the fight, from eye to eye as the simulation checks sight: green when clear, red and stopped with a cross at the first ground, rock or building in the way. The lines show terrain only, not range or firing arcs, and sight is the same in both directions. They matter because the camera stands above and beside the mech's eye, so it can see over cover that blocks the mech.
- Selection, orders, hover, pause and speed work as they do overhead. A right-click on the sky, or past the arena's edge, orders nothing unless a mech stands there. Sounds are heard from the camera. In co-op each player has their own view, of their own lance.

## Battlefield sound (added November 16, 2026)

- Every weapon fires with a sound by kind at its muzzle, and each shell, PPC bolt, missile and machine-gun round sounds where it lands, timed with its effect. Laser hits, destroyed locations, destroyed mechs, critical hits and ammunition explosions sound at the struck location.
- Mechs plant each foot audibly, heavier chassis lower and louder. Jump jets roar for the whole flight and land with a thud. A knockdown crashes when the mech hits the ground, and servos whine as it rises.
- Sounds are positional around the camera's focus and quieter when zoomed out. Undetected enemies make no sound. An alarm repeats every 2 s while any of the player's own active mechs has heat at or above 40 and the battle is running; that mech's card flashes with it. Other players' mechs never sound it.
- Cue files, voice caps and sources are in [audio](audio.md).

## Existing campaign constraints

[Campaign design](design.md#deployment-and-settlement) and [ADR 0001](adr/0001-strategy-and-combat-boundary.md) own deployment snapshots and settlement. Keep objective outcome, recovered/unrecoverable mechs and pilot casualties distinct. A mission consumes its declared campaign duration (initially one full day, including retreat), independent of tactical time.

## Numerical authoring and tuning

Use stock armor, structure, damage and ranges, with explicit authored defaults in [combat tuning](combat-tuning.md). Tune toward the pacing targets above; changing numbers must not silently add deferred mechanics. These simplified rules take precedence over tabletop fidelity.

## Deferred beyond the first slice

- Destructible buildings/bridges/terrain, flowing-water animation, rivers originating inside the map, advanced cover-seeking.
- Infantry, vehicles, aircraft and other combatants.
- Internal heat damage, heat-triggered ammo explosions, water cooling bonuses, Death from Above and casualties beyond specified death/injury rules.
- Physical projectile collision, friendly fire, melee, called shots, ammo dumping and other special actions.
- Separate sensor/visual contacts, additional stances, formations, speeds beyond 1x/4x.
- Opponent editor, tactical retreat/recovery beyond specified withdrawal/extraction, mid-battle saves and objectives beyond defeat/patrol/Take and Hold.

Heat, ammo consumption, criticals, knockdowns, automatic pause, mission launch and persistent results are implemented in the sections below or campaign design; they are no longer first-slice exclusions.

## Acceptance scenarios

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

## Design review status

Initial interview confirmed October 25, 2026; subsequent dated sections record later decisions. Explicit deferred scope remains above.

## Confirmed terrain design

Reproducible asymmetric heightfields, rocks, trees, hills, liquids, settlements and roads share a seed independent of combat rolls. Clear spawn areas and guarantee traversable paths between sides. Rocks/buildings block movement, detection and fire; elevation governs hills without a separate height bonus. [Trees](#trees-confirmed-december-7-2026) provide capped cover and impact slowdown; liquid rules follow below.

Both sides path around solids and seek clear firing positions for blocked Attack orders. Inaccessible Move destinations resolve/display the nearest reachable point. Shared detection does not authorize blocked fire except specified indirect LRMs. Explain blocked fire and vegetation in combat information. [Tuning](combat-tuning.md#natural-terrain) owns generation dimensions and checks.

## Biomes (confirmed November 4, 2026)

A biome sets climate, heightfield/features and appearance, without changing gravity, Sensors or jumping. [System classification and numerical defaults](combat-tuning.md#system-biomes) own the climate mapping.

| Biome | Climate | Terrain and settlement character |
| --- | --- | --- |
| Valley | Moderate; ten single sinks hold idle heat at zero | Hills/ridges, forests, rocks, lakes, 1–2 rivers; farms and towns (cottages, barns, silos, chapel/hall, apartment/office cores) |
| Arctic | Cold/windy, efficient sinks | Snow ridges, sparse conifers, rocks, frozen lakes, 0–1 frozen rivers; prefab huts, Quonsets, depots, tanks, radomes, research station |
| Lunar | Very cold vacuum; weak sinks, strong ambient cooling of hot mechs | Craters/rims, boulder fields, no vegetation/water; domes, habitat modules/hub, solar arrays, control tower; black starfield |
| Highlands | Cool thin air, weaker sinks | Massifs, ridges/passes, tors/crags, conifers, tarns, 0–1 rivers; stone longhouses, crofts, towers, radomes/relay masts |
| Desert | Hot/dry, slightly weak sinks | Dunes, mesas/buttes/hoodoos, sparse scrub/oases; adobe/courtyards, cisterns, moisture domes, wind towers |
| Tropical | Hot/humid, sink output reduced one fifth | Broken hills, densest jungle, deep-centred lakes, 1–2 deep rivers, few rocks; stilts, thatched longhouses, plantation sheds, town blocks |
| Grassland | Valley ambient, wind-enhanced cooling | Flat/open, few boulders/erratics, copses, ponds, 0–1 rivers; ranches, barns, silos/bins |
| Archipelago | Cool sea winds, efficient sinks | Islands, shallow shores/deep sea, palms/rocks; fishing huts, boat sheds, lighthouse, tanks, town blocks |
| Volcanic | Hottest; ten single sinks barely hold idle at zero | Jagged basalt, five caldera cones, lava pools/1–2 rivers, columns/crags, no vegetation/water; geothermal halls, cooling stacks, refineries/pumps |
| Toxic | Warm, badly fouled sinks | Eroded hills/ridges, shallow toxic-water pools, fungal thickets/rocks; sealed habitats, domes, filtration/refinery towers, tanks |

**Climate:** every second heat moves proportionally toward ambient, 1 heat/heat clock per 10 points of difference. Sink efficiency affects sinks only, not ambient exchange or heat sources. Heat starts at zero and never falls below it. Arctic ice supports full-speed movement without cover, using its level/graded top for height/sight rather than the bed; roads detour or bridge it. Lava and deep water block full-width movement and jump landing, never sight/fire.

<a id="settlements-confirmed-december-7-2026"></a>
**Settlements (confirmed December 7, 2026):** 1–6 per map, 15–50 buildings total, including a Take and Hold objective. Choose from 50 premade designs, at least eight appropriate to each biome. Buildings are solid/indestructible without cover modifiers, treated like rocks for movement, jumps and firing positions.

Grow streets along contours from a two-way main street with sharply branching side streets, rather than a grid. Maximum planning grade 15% along/30% across; towns of ten or more buildings must face more than one/two grid directions. Streets have 12 m unmarked paving. Buildings face both sides with varied yards/gaps/lots, at least 15 m from centreline and 2.5 m apart; leave 35 m clear at street ends. Place only on ground varying at most 3 m under the footprint, floor at the highest point and foundation down to the lowest, without levelling. Favour core/landmark buildings centrally and sheds at edges; landmarks appear once, and repeated designs lose weight.

River cuts remove severed streets/descendants and buildings no longer facing a street; surviving crossings use bridges. Validate every finished street as traversable from drop zones and no steeper than a road; retry failed maps. Each building part blocks separately, leaving module/wing gaps open. Raised tanks/canopies/stilt houses permit sight/fire below but no mech passage; their supports remain solid. Visuals extend at most 1 m beyond/above solids.

**Selection/campaign:** practice has Random/named biome above terrain seed; named choices show ambient, efficiency and description. Same seed+biome reproduces terrain. Header, pause menu and results retain both; selected cooling separates sinks×efficiency from ambient exchange. Missions use the host system's biome. Each system has one biome; Urban (population ≥4 billion) is a future settlement-density overlay, not another biome. Weather is a deferred independent layer affecting sensors/visibility; snow/dust particles are deferred.

**Visuals:** code-built noise-textured ground, biome palette/sky/sun, [rocks](#rock-formations-confirmed-december-7-2026), [trees](#trees-confirmed-december-7-2026), liquids and premade building parts/foundations. Lava glows; deeper water darkens/becomes opaque.

**Cliffs (confirmed December 7, 2026):** Valley, Highlands, Arctic, Tropical, Toxic and Archipelago terrace steep hills into near-level grassy ledges and impassable scarps; other biomes stay smooth. Break all steep and about half moderate slopes, retaining ramps; step levels drift with the terrain. Preserve planned drop zones/rendezvous, settlements, liquid/banks and roads (passes through cliffs). Draw steep ground as dark layered/weathered rock with grass at the lip, visual-only talus off roads/liquid, and dark minimap pixels wherever any sampled ground is cliff. Submerged cliffs retain bed colours.

## Trees (confirmed December 7, 2026)

Individual seeded simulation trees have positions/sizes; co-op replicas rebuild the same forest. Trees never block movement, detection, sight, fire or jumps. Most gather in density-field woods with dense cores/thinning edges; others scatter or form copses, without circular boundaries. Tropical is densest, then Valley; Grassland mostly lone/copse trees, Desert sparse, Lunar/Volcanic none. Keep off roads/streets, solids, liquid/trenches, cliffs and arena edges, but allow settlement yards, drop zones and rendezvous. Test terrain may fill legacy circles evenly at core density.

**Felling:** ground movement in any direction knocks down intersecting trunks and immediately loses a mass-dependent share of current speed (light mechs stop, assaults barely slow), regaining it by normal acceleration. Woods have no speed-zone modifier. Landings fell trees underfoot without speed loss; prone/wreck bodies flatten trees along their facing; airborne mechs and weapons touch none. Trees topple away with crashes/leaves/needles, remain inert logs and give no cover/slowdown. Limit concurrent crashes.

**Cover/vegetation:** count standing trunks within 5 m of the shooter-target line; full weight within 30 m of target, linearly falling to ¼ near shooter, fractional total capped +2. Indirect fire uses the best spotter's line. Vegetation never hides detection. Live nearby standing-tree counts give none/light/heavy vegetation level within 30 m; show only light/heavy in friendly/Detailed-enemy sidebar. This level currently affects nothing else. Navigation cost uses initial tree density, favouring clear detours but keeping clear straight routes through woods; never steer around individual trunks.

**Appearance:** exact simulation sites/sizes with visual-only shape/orientation/height/tint variation; stands about 150 m across favour one shape, blurred at edges. Standard shapes range from shrubs to ~20 m. Arctic: spruce/fir/snow-fir/tall pine/young fir; Highlands: snowless conifers, occasional birch; Valley: oak/round broadleaf/poplar/birch/fir; Grassland: oak/acacia/poplar/shrub; Desert: palms/saguaro/acacia/scrub; Tropical: jungle giants/palms/broadleaf/undergrowth; Archipelago: palms/broadleaf/shrub; Toxic: fungi/pustules/dead snags. All share trunk/cover/felling rules. Ground/minimap woodland tint uses initial density and does not update on felling; summary counts trees. Leader snapshots send newly felled tree IDs/directions.

<a id="rock-formations-confirmed-december-7-2026"></a>
**Rock formations (confirmed December 7, 2026):** 14 seeded forms, weighted/sized per biome in [tuning](combat-tuning.md#rock-formations):

| Kind | Shape |
| --- | --- |
| Boulder / split boulder / pile | Faceted lump / upward-opening crack / 3–4 stones with 1–2 atop |
| Tor / slab / crag | Rounded slab piles / tilted plate with foot stones / 3–5 peaks over apron |
| Mesa / butte | Broad layered cap, cliffs/talus / narrower taller mesa |
| Hoodoo / spires | Pinched capped column, optional neighbours / 3–6 needles |
| Basalt columns / fin / ledge / erratic | Stepped hexagonal columns / jagged blade / rising terraces / perched boulder |

Most are no taller than wide; tall hoodoos/spires are uncommon. Each rock's seed varies outline/lean/parts/facets; stratify mesas, buttes, hoodoos, fins and ledges. Darken bases, lighten sky-facing tops (Arctic snow-white), extend bases into sloping ground. Simulation remains one solid cylinder reaching the formation top: visible cracks/gaps stay solid.

## Lakes, rivers and the sea (confirmed November 26, 2026)

Water, ice and lava conform to the heightfield. **Lakes** flood connected low ground until intended area or spill level, with flat surfaces and unchanged beds unless an irregular bowl is needed. Keep away from drop zones, clear areas and settlements; volcanic pools start in calderas. Only Tropical/Archipelago water deeper than 8 m is impassable; other biomes remain wadeable at any depth.

**Sea:** Archipelago uses one level over ~40% of the map, shallow at shores/deep offshore; settlements stay dry. Raise sand bars where needed to connect spawns, rendezvous, clearings and objective settlement.

**Rivers:** biome counts are in [Biomes](#biomes-confirmed-november-4-2026). Flow from higher to lower edges (possibly the same edge), preferring winding low ground/lakes, carving climbable-bank trenches. Bed/surface only fall downstream, cutting gorges through rises; passed lakes take the river's level (lowering if necessary), adjacent hollows fill. Rivers neither cross nor share lakes. Lava rivers breach a caldera flank and end at an edge/pool.

Deep/lava rivers have 2–3 ~120 m fords, shallow water/cooled crust; also ford across spawns/rendezvous/clearings. Shallow/frozen rivers may cross spawn bands unchanged. Rivers may cut settlements, removing trench buildings and lost streets, bridging surviving ones, but never cross a Take and Hold objective. Mission Details counts lakes/rivers and notes sea.

## Roads and bridges (confirmed November 26, 2026)

Every biome links settlements by a nearest-neighbour minimum spanning tree plus one loop link, and 1–2 through roads from an edge to the nearest road/settlement. No drop-zone connection is required. Routes favour gentle ground, avoid lakes/edges and cut/fill the bed to passable grades. Roads, streets and decks give 1.25× open-ground speed; pathfinding benefits naturally. Keep solids/trees off paving; adjacent trees still give cover/vegetation. [Tuning](combat-tuning.md#natural-terrain) owns widths, grading and span dimensions.

Bridge water/ice/lava rivers and settlement-street crossings, detouring short distances or sharing nearby spans where possible. Decks permit travel only lengthwise: no climbing from sides or passing beneath; use a ford/bank instead. They are indestructible and transparent to sight/fire; lava spans use basalt piers. Archipelago sea spans reach 1.2 km by shortest crossings; omit links needing longer spans, then add sand bars only for essential areas still disconnected.

**Junctions:** split new roads where they enter/leave existing paving; only open-ground stretches become roads, ending exactly on the receiving centreline. Preserve existing beds and fade cut/fill near streets/buildings. Dark fine-grained asphalt is shared across biomes; roads have dashed yellow centres/solid yellow edges, streets/decks unmarked. Joining paving sinks below the receiving surface; joining lines stop at its edge, through-road near edge breaks at the mouth, far edge/centre continue. Draw roads/streets 1 m above ground. Mission Details shows road length and bridge count.

## Sensors and pilot budgets (confirmed October 27, 2026)

Current pilot generation/skill budgets are specified in [Generated MechWarriors](design.md#generated-mechwarriors-confirmed-november-24-2026); they supersede the original fixed three-skill catalog allocations.

`identification radius = 1500 m × (1 + (6 − Sensors) / 4) × (0.5 + (target tonnage − 20) / 160)`; Detailed radius is half. Clamp signature mass to 20–100 t; effective Sensors extends from 2 through Untrained 7 plus stress penalties. Use continuous planar distance, boundaries included. Sensors 6 identifies 20/100 t targets at 750/1,500 m; Sensors 2 at 1,500/3,000 m. Require clear terrain sight and share each side's best active observation; disabled/destroyed observers contribute none but remain observable.

Identified exposes chassis model and physical clues (lost limbs, wrecks, movement); Detailed exposes live armor/rear armor/structure and effective equipment state, including lost bins/locations, but never ammo depletion. Leaving Detailed hides live condition immediately; losing all detection leaves a stationary last-known marker. Shared identification permits in-range shots with the shooter's own sight (or legal indirect fire). Post-battle reports remain fully detailed. Piloting sets knockdown target numbers and stand-up duration.

## Torso twisting (confirmed October 29, 2026)

Player and AI mechs share independent leg facing and an upper-body waist angle bounded to ±90°. Waist rotation is measured relative to the legs: Light 90°/s, Medium 75°/s, Heavy 60°/s, Assault 45°/s. Leg turns carry the torso in world space; tracking compensates within the waist speed and angle limits. Moving mechs preserve their route even when their target cannot be reached by forward weapons. Stopped mechs turn their legs toward the target while their torso tracks independently. With no aim target, the torso recenters at its class rate. Pause freezes simulation facing exactly.

Track a detected (enemy AI) Attack target first, then a detected priority target, including outside range, behind cover and under Hold Fire. Otherwise retain the existing ordinary acquisition rules: an enabled usable forward or leg weapon must reach a detected target through clear sight; Attack, priority, retained current target and nearest target establish precedence. Firing alignment is not an acquisition condition, so turning never causes target-selection deadlock. An unreachable main target is retained while the torso clamps; movement orders are not diverted. Lost detection never supplies a live aiming position.

Every weapon fires through a 120° arc, boundaries included. Forward head and torso weapons fire within ±60° of torso facing. Arm weapons use the same arc extended 60° further toward their own arm's side: a right-arm weapon covers 60° left to 120° right of torso facing, a left-arm weapon the mirror. Leg-mounted weapons use ±60° of leg facing, unaffected by torso twist, and the main target. Rear-mounted weapons, found only in torsos, use ±60° directly behind torso facing and select a separate rear target: eligible Attack target, priority, retained rear target, then nearest enemy. Rear eligibility requires detection, own clear sight, range and rear arc. Rear targeting never steers the torso. Individual weapons still require enabled/usable state and readiness. Hold Fire suppresses opportunistic shots; an enemy's Attack permits shots only at its ordered target.

The rear armor arc is 120° centered directly behind torso facing, including its boundaries; all other incoming bearings use front armor. Hit-location probabilities remain unchanged. Head, arms and legs use ordinary armor. Transfers into any torso reevaluate the original incoming bearing against torso facing, including transfers from limbs. Depleted rear armor exposes structure without consuming front armor. All torsos update before shots are captured, and all shots resolve before casualties, retaining simultaneous return fire.

The existing team-colored ground line indicates legs; a longer gold line and tip dot indicate torso direction. Weapon readouts label rear mounts, explain turning or outside-arc restrictions, and identify independently selected rear targets. Existing rear armor paperdolls update live, and damage totals include front plus rear armor loss.

## Heat buildup and dissipation (confirmed October 29, 2026)

Both sides start at zero heat and limit 20; continuous heat never drops below zero or caps above shutdown. Single/double sinks remove 1/2 heat per ten-second clock. Shots add stock heat hit/miss; actual walk/reverse adds 1/clock, run 2, stationary turning none. [Climate](combat-tuning.md#heat) applies ambient exchange and sink efficiency, without water bonuses.

**Capacity/penalties:** shutdown at 60; aim rises linearly from heat 20 to +4 at 60, speed loss from heat 16 to −80% at 60. Cool/Warm≥20/Hot≥40 are labels only. Shutdown stops movement/turn/fire/spotting but remains solid/targetable/alive and editable, preserving orders/Follow/settings; restart automatically below 20. Airborne units defer shutdown until landing. Extra flamer heat prolongs it; no internal heat damage or heat ammo explosions.

**Limit/volley:** integer 0–60, reset each battle/not campaign-saved; AI adapts it. Use [tuning's heat-ordered candidates](combat-tuning.md#heat), expected damage per heat first, zero-heat before others; main/rear share a running budget. A heat-generating weapon may fire at/below the limit and overshoot, later ones wait ready; zero-heat weapons ignore the limit short of shutdown. Limit zero requires cooling fully before another heated shot. No vent command.

Capture every same-step shot/roll using exchange-start heat penalties, then apply generated/received heat, preserving simultaneous return fire. Successful flamers add 2 target heat through armor, stacking; misses none. Lost sinks remove their contribution once; damage/engine effects follow [criticals](#critical-hits-confirmed-november-14-2026), internal remainder survives with the mech.

**UI:** friendly callsign/stress over condition and thinner heat bars; dolls/cards follow [heat gauges](#heat-and-jump-fuel-bars-confirmed-november-17-2026). Card tooltip retains exact heat/band/limit, speed/aim effects, cooling/ambient. Sidebar handle edits the whole selection including shutdown, Mixed for differing limits. Friendly weapons held by heat say Too Hot!; enemies never disclose their limit/heat-based hold reason, and exact heat requires Detailed contact.

## Smooth accuracy (confirmed November 29, 2026)

Accuracy has no whole-number steps for range, minimum range, heat, the shooter's movement or the target's evasiveness: each is a continuous modifier on the [target number](combat-tuning.md#weapons-and-hit-rolls), and a fractional target number has its own chance on the bell curve of 2d6. Vegetation, indirect fire, stress, interference and damage keep whole modifiers, and Gunnery whole levels. Other rolls (nerve checks, Piloting checks, critical hits and hit locations) still use whole 2d6.

- **Range.** A weapon has only a minimum and a maximum range. It has no range penalty at its minimum range, or within 50 m without one, and the penalty grows evenly to +4 at maximum range. Lasers (not PPCs) take half of it, up to +2, and LRMs none. No weapon can fire beyond its maximum range.
- **Minimum range.** Inside it the penalty grows evenly, to +3 at no distance.
- **Shooter.** A stationary mech gains a point of accuracy (−1), as soon as it stops, even while turning in place or twisting. A moving one has a penalty that grows evenly from 0 to +1 at its full walk and +2 at its full run. Reversing costs 0 to +2 at its full walk. The walk and run are the mech's own at that moment, after damage, heat and the ground, so a full walk or run always costs the same. Jumping costs a flat +3.
- **Target.** Since December 2, 2026 a target adds its [evasiveness](evasiveness.md): up to +3 for its average speed over the last 5 seconds and up to +3 for jank, how far it is from where its speed and heading 5 seconds ago predicted, with a jumping target's +1 inside the jank part. It replaced 1 per 30 km/h of instantaneous ground speed, up to +5, plus 1 when jumping.
- **Heat.** See [heat buildup](#heat-buildup-and-dissipation-confirmed-october-29-2026).
- **Slim chances.** A weapon may fire at any chance above zero.
- **Preferred distance.** A mech's default distance weighs a third of each weapon's maximum range, but no less than its minimum range.

## Engagement spacing (confirmed October 29, 2026)

Combat/readouts multiply imported stock minimum/maximum weapon ranges and preferred engagement distances by three; source data stays stock. Detection doubled and arena/starting spacing expanded with this decision. Current dimensions, movement/camera scales and terrain density are recorded in [Space and time](combat-tuning.md#space-and-time) and [Natural terrain](combat-tuning.md#natural-terrain).

## Tactical shortcuts and battle history (confirmed October 29, 2026)

Number keys 1–4 replace the friendly selection with the corresponding deployment slot. Shift+number toggles that slot in the selection, including removing its last member. Slots remain fixed after losses; disabled and destroyed mechs remain selectable for inspection, matching card clicks, but mechs that [left the battlefield](#leaving-the-battlefield-confirmed-november-30-2026) do not. These shortcuts clear enemy inspection and respect combat modals.

Backtick resets yaw, pitch and zoom to the starting combat view, centers the selected group's bounds in the part of the battlefield no panel covers, and widens zoom only as needed to fit its full models there with a margin. If nothing is selected, use all friendly units without changing the actual selection. Home retains the existing arena overview, centred in the same uncovered part. Hovering a detected enemy shows the [shot preview](#hud-upgrades-confirmed-december-1-2026): a dashed line from every selected friendly, blue with a shot and red without, and a box of ranges and best shots. It follows the existing hover, terrain and UI-occlusion guards.

Shift+backtick toggles an initially hidden left panel floating over the battlefield, below the contact cards and objective; the battlefield keeps its size. It contains Combat and Debug tabs. Roughly twelve ordinary entries fit at the default window size; long entries wrap and smaller windows show fewer. Both tabs retain the entire current battle with newest events at the bottom. Wheel input over the log scrolls history without zooming the camera. Each tab retains its own scroll position and follows new events only while at the bottom. Hiding the log preserves both tabs and their history. A new battle begins hidden, with empty history and Combat selected.

Record one immutable event per weapon discharge, including misses and whole missile salvos. Entries contain time, side/slot identity, shooter and target names, weapon and mount, firing heat contribution and shooter exchange-end total, range, percentage chance and actual random draw, HIT/MISS, nominal delivered damage, actual front/rear armor and internal-structure losses per location, lost components/systems, and newly disabled/destroyed targets. Place heat between weapon and range. Successful flamers also report added target heat and target exchange-end heat. Keep the existing probability comparison and random-number sequence; lower draws hit. Damage attribution is captured during application, including transfers and attached-arm losses, before subsequent shots can alter condition. Exchange-end heat includes simultaneous incoming flamer heat. Individual component criticals remain deferred.

Debug exposes every event and all recorded fields. Combat captures sensor visibility when the shot happens: friendly information is always detailed; Identified enemies expose chassis and slot, while exact weapon identity, variant, condition, system losses, heat and enemy attack percentages require Detailed contact. Friendly shots and detected enemy shots appear. Hits on friendly units from hidden enemies appear as Unknown attacker, without enemy identity, source range or hidden details; hidden misses are omitted. Later detection never reveals old hidden information. Stable F1–F4 and E1–E4 labels distinguish mirrored names.


## Maintain Range and priority targets (confirmed November 17, 2026)

- **HUD:** full-window battlefield with 68%-black translucent floating panels, no title/status/bottom bars or Combat menu button (Escape opens it). Command strip sits above unit cards. No terrain legend/seed/range text in corners: seed/biome live in Mission Details, Sensors use rings.
- **Focus:** panels never take keyboard focus; all tactical hotkeys survive clicks. Modals (opponent/force selection, Combat menu/Audio, results) suppress them. Clicking an already sole-selected card without inspection/Shift focuses it over 0.4 s, easing to uncovered field centre without changing angle/zoom; manual camera actions cancel.
- **Contacts:** first-detection order, top-left, wrapping before the time panel. Card shows front silhouette (grey until Detailed, then front armor condition), size by weight, chassis, range from primary/nearest own mech, tonnage and ◎ if any own priority target. Lost contacts stay dim with age; defeated ones show status/glyph. Tooltip gives identified model. Click focuses/inspects without changing friendly selection; lost cards focus last-known position without inspection.
- **Objective/notices:** outlined gold below contacts, showing patrol progress or mission/practice objective. Red notices below time panel last 2.5 s then fade 0.5 s.
- **Controls reference:** ? toggles a nonmodal panel beside the right sidebar, below time panel, without resizing battle or blocking input. Escape cancels armed jump first, then closes help before opening the menu; ×, modals and new battle close it. Group all selection/order/fire/heat/speed/time/camera/panel controls, adding co-op V and individual pause/speed rules.
- **Sidebar:** right-edge overlay above cards, hidden without friendly selection/enemy inspection. Pin centred callsign/chassis/count and paperdoll; scroll remainder with 10 px padding. Friendly details: 40 px pilot portrait/name/stress (skills tooltip), Eject away from orders; model/tonnage/status/stance; order/distance/queue or mixed; priority with clear ✕ only when set; target/aim preview/range and sight/vegetation/spotter; firing controls; Maintain Range; weapons. Defeated units omit target lines, drop phase omits orders. Eight weapons fit at 1440 × 900. Omit cooling/ambient/interference/terrain lines, armor tables and marker legend. Enemy details omit pilot/orders, show tonnage/status/distance, each selection's best shot and Detailed weapons/range/losses. Buttons share widths/wrap even in a 280 px sidebar.
- **Weapon rows:** on/off, name/location, chance or short reason (Blocked/Out of arc/Too hot/No ammo), shots, reload bar green when ready; tooltip expands the reason. Co-op toggles reach the leader.
- **Maintain Range controls:** checkbox+label+distance over a full-width 0–1800 m slider, 100 m steps, mouse wheel ignored. Slider sets all selected ranges once on release and enables the checkbox; tick only if all maintain range. Mixed distances show Mixed with primary handle; unticked slider stays usable/dim. Start off; default loadout distance rounds/clamps to 200–1800 m. At 0 m close as far as collision allows.
- **Movement:** with priority+Maintain Range and no Move/Follow, close/reverse along the target line or seek clear fire if blocked. On detection loss go to frozen last-known position and wait, retaining priority until defeat. Move/Follow override; arrival/Stop resumes range keeping. Unticking holds position.
- **Fire:** Hold fire stops all player shots, priority included. Checkbox applies to all, ticked only if all hold; mixed F/ticking makes all hold. AI retains internal [Attack tactics](#enemy-tactics-confirmed-november-27-2026).

## Leaving the battlefield (confirmed November 30, 2026)

A mech that leaves the battlefield, extracted or fled, is deselected at once; the rest of the selection stays. No key, card, click or drag selects it again, though its card keeps showing its status. Nothing of it is drawn on the battlefield: no model, name, heat bar, stress face, rings or facing lines. Disabled and destroyed mechs stay selectable.

## Queued orders (confirmed November 30, 2026)

- **Queuing.** Shift+right-click on ground queues a Move, and on a friendly a Follow, behind each selected mech's other orders. A mech with no Move or Follow starts it at once, as does one under a plain Follow, which it replaces. Alt or Ctrl with Shift also sets Walk or Run, at once. Shift changes nothing for an enemy, which becomes the priority target, nor while a jump is armed, and a Shift+right-drag still orbits. Queuing works while paused.
- **Limit.** Each mech's queue holds 20 waiting orders, besides the one it is carrying out. A mech with a full queue ignores more, and a notice names it.
- **Carrying out.** A mech within 16.5 m of a point with orders queued behind it goes straight on to the next, as at a bend in its route; Maintain Range resumes only once the queue is done. A queued Follow with orders behind it ends once the mech is within 135 m of its leader; with none behind it, it carries on like any Follow. Each mech of a group gets its own spot at each point and moves at its own pace.
- **Clearing.** A plain Move or Follow, Stop (Z), a jump, defeat and leaving the field clear the queue; a priority target, a knockdown or a shutdown does not. A queued Follow of a mech that is defeated is dropped, and the rest of the queue stays.
- **Display.** A selected mech's queue is drawn as a faint line on from its current order, with a ring at each point; a queued Follow leads to where its leader stands.
- **Co-op.** Each player queues only for their own lance, and the queue reaches every replica.

## Order shortcuts and condition displays (confirmed November 1, 2026)

Z stops the selected mechs, clearing Move, Follow and queued orders while keeping priority targets; a mech maintaining range then resumes it. X and C set the desired speed to the current walking and running speed, and F turns Hold fire on or off. They work while paused, skip defeated units, and do nothing while a modal is open. The Hold fire checkbox, the command strip and the controls panel show the keys. 5 selects every mech of the player's lance still in the fight, and M shows or hides the minimap.

Alt+right-click and Ctrl+right-click issue the ordinary right-click action (Move, priority target or Follow) after setting the selected mechs' desired speed to their walking or running speed respectively. The setting persists, just as after X or C, so a mech maintaining range closes on a Ctrl+right-clicked enemy at a run. A modified right-drag still orbits. Some Linux window managers reserve Alt+click for themselves, in which case Alt+right-click never reaches the game.

Holding Shift pans the camera with WASD or the arrows at five times the normal speed. Rotation, zoom and mouse panning are unchanged.

Hovering a location of the sidebar paperdoll lists every weapon, component and ammunition bin installed there. Front and rear torso regions list the same location. Identical systems in the same condition are grouped as a count, such as "3 x Medium Laser", and rear-mounted weapons are grouped separately. Each line is coloured by condition only: green when operational, yellow when damaged and red when destroyed. Everything in a lost location is red. Empty ammunition and weapons that are intact but cannot fire stay green. An inspected enemy shows the tooltip only at Detailed contact tier, when its paperdoll is visible.

Each friendly unit card carries a compact paperdoll of its mech's current armor and structure, with no labels or tooltip, beneath a single line naming the pilot's callsign and the mech's chassis without its model ("Kestrel · Locust"). Destroyed and disabled mechs keep theirs.

- **Card layout (confirmed November 26, 2026).** Unit cards sit a fixed gap apart: 2% of the window width, rounded to whole pixels. The row is left-justified, with the same gap between the window's left edge and the first card. Cards grow only up to 260 pixels wide, and the row ends at least one gap short of the details panel's column, whether or not the panel is shown, so selecting never resizes the cards. A narrow window shrinks them below 260 pixels, keeping the same gap.
- **Details panel height.** The details panel runs from 8 pixels below the window's top edge down to the minimap, or to the window's bottom edge where there is no minimap (changed December 1, 2026).
- **Card readouts (December 1, 2026).** Each card shows its hotkey in the top left corner. Beside the doll, cards at least 200 pixels wide show the mech's order (with the distance to go and the orders waiting), its priority target (◎) or current target, and its heat and condition in percent. A card flashes red for three seconds when an alert concerns its mech.
- **Status glyph (confirmed November 24, 2026).** Beside the hotkey at the card's top left, a tinted glyph shows the mech's most pressing state, mirroring the stress face in the top right corner: Destroyed, then Disabled, Surrendered, Fled, Extracted, Fleeing, Shutdown and Prone. An active mech on its feet shows none. The card's tooltip keeps the full model, status, prone countdown and Fleeing text, with stress and heat.

### HUD upgrades (confirmed December 1, 2026)

- **Casing.** Every ring, line, marker and label on the battlefield has a dark edge beneath it, so it reads on snow and sand as on grass. Range rings, orders and base rings are drawn firmer than before. Shot effects are not cased.
- **Framing.** Backtick, Home, card and alert focus, the end of the drop phase and the minimap bring their subject to the middle of the part of the battlefield the details panel, unit cards and command strip leave uncovered, as it stands at that moment. Opening or closing the panel never moves the camera.
- **Condition bars.** Over every friendly mech still in the fight, and every such enemy at Detailed contact, a bar shows its condition. Its length is the armour and structure left, over stock. Its colour is the worse of the head's and center torso's front armour and structure: green above three quarters, yellow above half, orange above a quarter, then red. A friendly's heat bar lies beneath it, half as tall. An enemy's condition is never shown before Detailed contact.
- **Labels.** Labels that would overlap are lifted clear of those nearer the bottom of the screen, with a thin line down to their mech once lifted far.
- **Evasiveness icons (confirmed December 2, 2026).** Beneath the bars, or the name where there are none, every mech still in the fight, friendly or enemy, shows a row of small cased icons for its [evasiveness](evasiveness.md#display): a pale-blue sprinting figure per point of speed evasiveness, then an orange zigzag arrow per point of jank evasiveness, each rounded to the nearest whole point. A mech with less than half a point of both shows no row. The icons have no tooltip.
- **Icons.** When a pixel covers more than 2.6 m, an icon stands over each mech: an arrowhead along a friendly's heading, a diamond for an enemy, a grey cross for a defeated mech. A click within 11 pixels of an icon picks its mech when no model is under the cursor.
- **Edge markers.** An arrow at the edge of the uncovered battlefield points to each friendly and detected enemy still in the fight but off screen, outlined in gold when selected. None show in the shoulder view or the drop phase.
- **Shot preview.** While a detected enemy is under the cursor, a box beside it lists, for each selected mech, the distance and its best shot: the weapon with the highest [hit chance](combat-tuning.md#weapons-and-hit-rolls) now, the chance, and how many of its working, switched-on weapons have a shot ("PPC 62% · 2 of 3 weapons"). Cooldown, heat limit, ammo economy and firing orders don't count. With no shot it gives the obstacle nearest to being overcome: turning to the target, outside the firing arc, line of fire blocked, out of range. It reads the same calculation as the to-hit tooltip.
- **Minimap.** A north-up map of the whole arena sits in the bottom right corner, under the details panel: terrain, every mech the player can see, last known positions, the mission's zones and points, drop zones and sites, pings, and an outline of what is on screen. Clicking or dragging on it carries the camera there. M shows or hides it. In windows under 680 pixels tall it gives its place to the details panel while that is open.
- **Command strip.** A row of small buttons above the unit cards, each showing its hotkey: Stop, Walk, Run, Jump, the range overlay, View (the shoulder view), Log and Help (the controls). Walk or Run is gold while the whole selection has it, and Jump, View, Log and Help while they are on. Stop, Walk, Run and Jump are disabled with nothing to order.

### Alerts (confirmed December 1, 2026)

- **Feed:** between time/details panels, newest first, max six lines (three in short windows). Lifetime 9 real seconds, urgent 14, fade final second; click focuses mech/last-known position. Warning/urgent flashes its card red 3 s.
- **Own-lance urgent:** location loss, CT ≤½ structure, shutdown, panic, defeat. Warnings: weapon loss, ammo-kind empty, heat ≥40 (rearm after <35), knockdown, Stressed. Defeat emits one loss alert suppressing preceding losses; other lances report defeat only.
- **Enemy/objective:** first contact once/battle, surrender, fleeing and destroyed/disabled/taken; never undetected activity. Objective progress has no mech.
- **Radio:** use the speaker's saved voice, stressed only at Stressed/Panicked, heard only by that mech's player. Nonminor calls queue up to three, later ones drop; minor chatter plays only on an idle radio. No call from defeated units except death/ejection on their loss event, nothing afterwards. Reports without feed alerts are audio-only. See [audio routing](audio.md#pilot-voices).
- **Contact call:** first company detection, closest observer on ties, by weight class (Light/Medium/Heavy/Assault mech spotted). No repeat on reacquisition or for contacts already present on rejoin; other players get feed only.
- **Pilot reports:** at most one/mech per 0.1 s alert scan, priority: death (No! No! NOOO! AAAAAHHHH!), ejection (Punching out!), ammo explosion (My ammo's been hit!), location loss (Component lost!), shutdown (Shutting down!), panic (We need to pull back!), system critical (Systems damaged!), weapon empty (Weapon's dry!). Last two are minor. Ammo/system reports are audio-only; surviving destruction/disablement says nothing.
- **Target reports:** last company hitter, else nearest fighting/on-field company mech. Death: I don't think they'll be walking away from that!; destruction/disablement: Target down! (no separate automatic CT ejection); intact ejection: They're ejecting!; no acceptance call. Short of defeat, once/scan: Their ammo is cooking off! by triggering shooter, else Component destroyed! (minor).
- **Battle reports:** nearest own-lance survivor says Lancemate down!; nearest company mech reports enemy starting/leaving flight (They're making a run for it! / They got away!), surrender (Sir, are we taking prisoners?), company capture start/complete (We're claiming an objective. / The objective is ours.), enemy capture (They're taking the objective! / They've claimed it!), patrol visit (Objective reached.). Hidden enemies raise none.
- **Auto-pause:** three Combat-menu boxes, default off, machine-saved beside audio: first battle contact; own mech's first location loss/defeat; own pilot panic. Co-op sets only the local pause toggle, which pauses everyone.

### Heat and jump-fuel bars (confirmed November 17, 2026)

Paperdolls use bottom-filling outlined vertical tracks with icons: jump charge left (pale-blue drop), heat right (thermometer). Charge empties at takeoff, refills after landing, full when ready; it is not a fuel resource or an indication of other refusal causes. No jets leaves a blank aligned slot. Heat fills at shutdown 60, with ticks at 20/40 and yellow/orange/red bands. Even shut-down/disabled/destroyed mechs show actual values; Detailed enemies show heat only.

On active friendly sidebar dolls, a white line/right pointer controls the whole selection's heat limit by click/drag, integer 0–60, also paused. Hover shows Heat limit N, drag shows N; cards/enemies have no limit control. Sidebar numbers below rear view show armor/structure %, heat/limit, speed/desired, shots and jet charge; enemies omit limit/desired/shots/jets. Cards print whole heat with exact tooltip values. [Paperdoll sizes/colours](mech-models.md#shared-paperdoll) are shared.

### Speed gauge and desired speed (confirmed November 18, 2026)

Pinned below the sidebar doll, a horizontal gauge/sprinting icon fills by absolute actual speed to 150 km/h: green forward, dark green reverse. Small ticks every 20 km/h; tall white walk/run notches reflect heat/leg/critical damage, not shutdown/fall.

Active-friendly click/drag sets whole-selection desired speed in integer km/h, including paused, snapping to walk/run, clamped 10 to current run speed; show value during drag. Actual speed caps at desired/current run, reverse at desired/current walk. Start at walk, never save; X/C and Alt/Ctrl+right-click select current walk/run. Running heat/aim uses actual speed above unheated walk, target difficulty uses actual speed/evasiveness. Tooltip gives gait, actual/desired, negative reverse; inspected enemies omit desired/pointer. Group readout is Speed: N or Mixed. No sidebar Move buttons: use shortcuts/command strip.

Unit cards show speed then ammo under the compact doll at under half sidebar size, same styling but display-only/no tooltip; clicks select. Desired/economy pointers remain except on defeated mechs. Show even for other lances/drop phase; no ammo leaves an aligned blank row. Omit both rows when too short to preserve the doll schematic.

### Ammo economy (confirmed November 18, 2026)

Per-mech integer 0–10, starts 0 each battle, not saved; AI adapts it in [tactics](#enemy-tactics-confirmed-november-27-2026). Ammo weapons only: accept shots whose exact target-number additions beyond Gunnery/base aim total at most 10 − setting, including stationary bonus and condition/movement/heat/range/cover/indirect/interference/damage. Step 0 allows any hittable shot; 10 requires no net penalty. Heat limits still apply. Held weapons stay ready, spend no heat/ammo and are excluded from volley choice; continue with the next weapon. Status Saving ammo (+4.3 over +2) rounds penalty upward to one decimal.

A pinned yellow gauge/three-shell icon below speed shows intact-bin remaining shots over stock (lost bins reduce fill). Ticks/pointer set whole-selection economy by click/drag, including paused, for selected ammo users only; left unrestricted, right optimal shots. Use primary mech's fill/tooltip/pointer, or first ammo user if primary has none; hide if none. Enemy gauge has no pointer; enemy information restrictions are specified under [Ammunition](#ammunition).

Tooltips: No restriction · 140/150 shots; Economy 4 · fires at +6 or better · 140/150 shots; Optimal shots only · 140/150 shots. Group readout gives economy or Mixed across ammo users, omitted if none. Full-walk reversing has +2 shooter penalty, proportionally less when slower; target modifier uses speed, reversing heat stays walking.

## Stress, surrender and ejection (confirmed November 20, 2026)

Grit is a lower-is-better skill bought like the other [generated skills](design.md#generated-mechwarriors-confirmed-november-24-2026). Both sides start Calm, then Steady/Excited/Stressed/Panicked. First three have no effects; Stressed worsens Gunnery/Piloting/Sensors by one, Panicked by two, never Grit (effective skills may exceed Green).

**Nerve:** each fighting pilot rolls every 5 simulation seconds, initial clocks randomly staggered; passive patrol groups wait until activated. Roll 2d6 + Grit + modifiers: ≤11 calms one step, 12–14 unchanged, ≥15 worsens one. Modifiers:

- +1 per 20 current heat, destroyed location and injury; +1 extra on first check after each new injury.
- +1 per 200 damage since last check (game tenths), and +1 each for knockdown, head damage and being shot at hit/miss; no incoming fire instead gives −1.
- +1 if any own-side mech has been defeated (including surrender/ejection/flight, excluding extraction), plus +1 per new loss since last check.
- +1 if own fighting mechs are outnumbered by visible enemies.

Damage brought into battle does not unlock stress thresholds: without battle armor/structure loss cap at Excited; without battle structure loss a Panicked pilot cannot break. Otherwise an already Panicked pilot rolling ≥15 has 50% chance to eject, else holds on (logged). Enemy crippled-CT decisions below ignore these thresholds. Pulling pilots back helps them calm.

**Ejection:** survives injured for 10–20 days, mech disabled/cockpit needing repair; enemy abandoned mech may be salvaged and pilot counts spared. Trigger by sidebar Eject twice (armed 4 s, all selected active mechs), panic break, enemy crippled-CT decision, or always before CT destruction overkill can reach head. Direct head loss/cockpit critical still kills. No hit-caused kill for voluntary ejection; CT-destroying shooter still earns a kill.

**Enemy surrender:** once/battle, immediately on last weapon loss, or at a nerve check with ≤½ stock CT structure if the opposing side is stronger. Compare own fighting force vs visible opponents by tonnage×remaining stock-structure share; if not weaker, eject instead. Each offer pauses everyone until leader Accept/Refuse; show mech/reason, others Waiting for leader. Answer sequentially and restore existing personal pause toggles; headless/no-screen battles refuse immediately.

- Accept powers down, lowers arms, marks ⚑, defeats/untargets the mech without a kill/salvage; pilot becomes a [ransomable hostage](design.md#quick-launch-confirmed-november-9-2026).
- Refuse armed: fights on, may eject. Refuse unarmed: flee.
- Flee first to the nearest point beyond all known enemies' longest weapon range+60 m, then away to a reachable arena edge. Retain safe refuge and chosen exit; after 10 s without progress choose another exit. Never jump. Can be shot/eject en route; last fleeing enemy holds battle open until gone. Departed or still fleeing at battle end counts Fled, unsalvageable, pilot spared and flight reputation counted.

**Display:** friendly-only stress face on card (top-right), after overhead callsign and above sidebar doll (tooltip gives effect/Grit); sidebar also shows penalty. Calm cigarette/pale green, Steady normal/green, Excited wide eyes/open mouth/yellow, Stressed clenched/orange, Panicked scream/red; no face when defeated. Never expose enemy stress outside Debug. Combat logs friendly changes/roll/modifiers and all surrender/refusal/ejection/flight/departure; Debug logs every nerve roll, unchanged included. Ejection fires a smoky seat/sound; surrender powers down. Labels append Fleeing or Ejected on intact abandoned mechs, ordinary wreck label after CT destruction; results say Ejected/Taken hostage. Co-op snapshots carry state, waiting offers and new events. [Tuning](combat-tuning.md#stress-and-nerve-checks) owns numbers.

## Enemy tactics (confirmed November 27, 2026)

Enemy MechWarriors fight as groups: they concentrate their fire, hold together, keep moving, pull back when badly hurt and run when the fight is lost. A mission's AI only decides what each group is about (advancing, holding a post, hunting, heading for an objective) and which of its mechs engage, and the group tactics decide how they fight. The tactics are written for any AI-controlled side, so supporting forces may use them later; for now only the opposition does. Player mechs keep their orders. The numbers are in [combat tuning](combat-tuning.md#enemy-tactics).

- **Groups.** A standard battle's opposition is dealt into **enemy lances**: as few lances of up to four as hold it, its mechs dealt out heaviest first so each lance gets a mix of weights. A Take and Hold's garrison and each of its waves are dealt the same way, and a patrol's enemy groups are its groups. Each lance lands together on its own drop site, and a wave's lances each on their own site around its arrival point. Lances are the AI's own: a standard battle's results still list the opposition as one table.
- **Objectives.** A standard battle's lances engage every company mech their side detects. Out of contact, each lance advances on the centre line in its anchor's lane, fixed as the advance begins, its mechs 100 m apart side by side; a mech still chasing a lost contact's last known position carries on. In that advance a scout heads for a place 600 m beyond the lane at its own walking speed, slowing to a crawl while it is 600 m or more ahead of its anchor, and fire support heads for a place 100 m short of the lane, crawling until it is 100 m behind the anchor. Every goal stays fixed, so each route is planned once. A patrol group engages what its side detects once awake, and otherwise hunts and searches as before. A garrison mech engages company mechs within the leash and returns to its post beyond it; a wave mech heads for the objective and engages once inside the zone. While a garrison or wave engages, its movement goals stay inside the leash.
- **What the AI knows.** Only what its side detects, by the ordinary rules. A target's damage, a fall or a shutdown count only at Detailed contact; at Identified contact the AI goes by chassis, tonnage and distance. It never knows a player mech's ammunition or its pilot's stress.
- **Anchor.** A group's anchor is the healthiest, heaviest mech of its line, the mechs engaging and not pulled back: greatest tonnage × structure share, then tonnage. The anchor fights as line whatever its role.
- **Roles.** At the battle's start each AI mech takes a role from its own loadout and chassis. **Fire support** is a mech whose LRMs give at least half the damage of a full volley from its forward weapons. Otherwise a **scout** is a mech of 35 t or less whose run is at least 97 km/h. Every other mech is **line**, and leads the push at its preferred distance. Roles are noted in the debug log at the first step. In contact, fire support keeps each movement goal, or its own position when it has none, at least 100 m farther from the group's focus target than the anchor stands. When a mate sees its target and its LRMs reach it, fire support does not seek its own sight: it stands still, or strafes while under fire, and fires its LRMs indirectly. Otherwise it closes or seeks a firing position as any mech does. A scout's lead applies only in a standard battle's advance; once its group makes contact, the cohesion rules pull it back. Patrols and Take and Hold keep their mission movement for every role.
- **Focus fire.** A group in contact decides every half second, and at once on first contact; between decisions its mechs head for the goals of the last one. Each mech scores every target its side detects. A target scores for being in its reach (a forward weapon in range with the mech's own sight, or an LRM in range guided by a mate's sight), for being the group's **focus** (more for higher ranks), for each mate who can reach it, for its visible damage and for being down or shut down, and a little for its tonnage; distance counts against it. The focus is the target most of the line would engage, ties going to the anchor's choice. A mech counts the focus bonus only when it can engage the focus now, or when closing on it keeps it near its group, so nobody leaves the group to join it.
- **Switching.** A mech keeps a target for at least 8 s, and after that until another scores a quarter more. A target that leaves its reach while another is in reach, or is defeated, is dropped at once.
- **Covering a mate.** A mech remembers who last damaged it. While a mate is pulling back, whoever hit it in the last 5 s, if the side detects it, scores extra for every other member that can engage it. A switch onto that attacker waits out neither the 8 s hold nor the quarter margin: it need only score higher than the current target. The switch is noted in the debug log.
- **Movement.** A mech more than 150 m beyond its preferred distance from its target closes at a run, as it does seeking a firing position when its sight is blocked; one more than 150 m too close backs off. Within 150 m of its preferred distance it **strafes**, walking along the circle at that distance around its target, and reverses direction after a random 10–20 s or as soon as terrain blocks it. A Corporal holds its range instead. A mech farther than every enemy its side detects can reach with its chassis's longest stock weapon (plus 60 m) stands still to fire. A mech shot at in the last 5 s, hit or miss, runs. Any of these walks instead of running while its heat is at or above its heat limit, or 20 when its limit is lower, so a mech pulling back to cool still runs. Mates' movement goals stay 60 m apart, except a firing position, which keeps the spot chosen for its sight.
- **Cohesion.** Out of contact, a group's mechs on the move keep to its slowest member's walking speed, so it advances together, and run while under fire. In contact, a mech more than 300 m from the anchor with no mate within 300 m is **separated**: it starts no fight of its own but runs back toward the anchor, firing only at what it comes across, until it is within 150 m of the anchor or a mate. The last fighting mech of a group of several joins the nearest other group of its side whose anchor stands within 1,000 m; otherwise it fights on alone.
- **Pulling back.** A mech pulls back when its pilot is Stressed or worse (a Corporal only once Panicked), when the damage it took in the last 15 s reaches its rank's share of the armor and structure it had at the start of those 15 s, or when a torso or leg is newly stripped of armor on the side facing its attacker (its last shooter's, or else the nearest target's). It runs to a spot 200 m farther from the visible enemies than its group's front, behind its mates and inside any leash, and keeps firing from there, preferring the focus; it takes no part in choosing the focus. It returns to the line once its pilot is Excited or calmer and it has spent 20 s back without a hit. The last of a group never pulls back.
- **Routing.** At each nerve check, an enemy whose center torso is not crippled (a crippled one is settled by surrender or ejection) and which has lost a location, or half its armor and structure, judges the fight as surrender does: its side's fighting mechs against the enemy mechs its side sees, each counted as tonnage × the share of its stock structure left. If the enemy is at least its rank's ratio stronger (1.5 times when its pilot is Panicked), it **routs**: it flees by the fleeing route below, never rallies, and fires at whatever it passes without turning toward it. A fleeing mech no longer fights, so a side whose last fighting mechs rout is beaten, once they have left the map or been defeated.
- **Heat limit.** Each step an AI mech's MechWarrior sets its heat limit: 12 while it pulls back or flees; otherwise 28 while it is the last fighting mech of a group of several, or while its group is in contact and its focus target, seen in detail, shows a location with no armor left on some face; otherwise 20. A patrol group not yet awake keeps its settings. Changes are noted in the debug log.
- **Ammo economy.** Each step an AI mech's MechWarrior sets its [ammo economy](#ammo-economy-confirmed-november-18-2026) from the ammunition kind, among those feeding a usable weapon, with the smallest share of its full load left. Shots in a destroyed bin count as gone. The economy is 0 with half or more left, 4 below half and 8 below a fifth. A kind with no shots left feeds no usable weapon, so it no longer counts. Changes are noted in the debug log.
- **Rank.** The pilot's rank sets the focus bonus, the pull-back damage share and the rout ratio, Corporal through Captain; a pilot below Corporal fights as one.
- **Display.** Nothing new is shown. Roles, pull-backs, returns to the line, regrouping, joining another group, focus changes, covering a mate, heat limit and ammo economy changes and routs are noted only in the debug log; a rout's flight appears in the combat log as "flees", with the usual *· Fleeing* ground label and status glyph.
- **Co-op.** Only the leader runs the enemy AI. Players' replicas take on the orders, speeds, heat limits, ammo economies, fleeing and flight it causes, as before.

## Jumping (confirmed November 2, 2026)

Jump is an explicit order, not a movement mode. J arms jump targeting; the next right-click on the ground sends every selected mech able to jump on one ballistic jump toward that point, and disarms it. Right-clicking a mech keeps targeting armed. Escape or selecting other mechs cancels it, and it lapses once no selected mech can jump. When J is refused, or armed targeting lapses, the notice strip shows why for three seconds (for example "Cannot jump: Hawk: Recharging") and the error cue sounds. The fuel bar shows only the recharge, so a prone or shut-down mech or lost jets can refuse a jump while it reads full. Heat never refuses one. While armed, the battlefield draws each able mech's range circle and its landing point under the pointer.

- A jump's range follows the mech's effective jump MP: its loadout's jump MP less every jet that is destroyed or in a lost location, halved with a lost leg. A click beyond range lands at maximum range along the line. Each mech lands on free, passable ground from which a route can start: the clicked point if it can, otherwise the nearest free point in range, never on another mech or another jump's landing point. A group spreads its landings as a group Move does.
- Flight is a ballistic arc over rocks, slopes, water, vegetation and other mechs, rising high enough to clear every rock and ridge beneath it. The mech faces its landing point and cannot steer or turn its legs in flight; its torso still twists and its weapons still fire. Disablement or destruction in the air never stops the landing, and a wreck lands as a wreck. Heat never shuts a mech down in the air: one at or above shutdown heat in flight stays active and shuts down as it lands. An airborne mech blocks no one; its landing point is treated as occupied.
- A jump costs heat at takeoff and the jets must recharge after landing before the next jump. Unlike a weapon, a jump starts whatever the mech's heat and heat limit; it may carry heat past the limit, and a mech it takes to shutdown heat finishes the jump and shuts down on landing. It generates no walking or running heat in the air.
- Jumping is a manoeuvre: Attack and Follow orders and Maintain Range resume on landing, while a Move order ends with the jump and the mech holds at its landing point. A new Move given in flight is carried out after landing.
- An airborne attacker takes a jumping penalty to hit instead of its walking or running penalty; an airborne target adds 1 to its jank evasiveness, and its jump's speed counts toward its [evasiveness](evasiveness.md). Jumping counts as motion for laser burns.
- A jumping mech's eyes rise with it, so it can see, detect, fire and spot over rocks and hills mid-flight.
- Enemy AI jumps toward its movement goal when its jets are ready, its heat is within its heat limit, and walking there means a long detour, no route leads on toward it, or a rock or hill hides its attack target.
- The model springs from a crouch, tucks its legs through the apex, reaches for the ground and absorbs the landing, with dust where it takes off and lands. Rocket exhaust fires from every location holding jump jets: torso jets from low on the back, angled slightly rearward, and leg jets from the soles. Each plume leaves its nozzle white-hot with shock diamonds, flares and fades through yellow and orange to a dull red tail. Its length follows the thrust (full at takeoff, idling through the apex, braking before touchdown), its width follows the location's working jets, and it flickers out of step with the other plumes. Destroyed jets narrow their plume, and a location whose jets are all destroyed or lost goes dark. Selected details report jump range and whether the jets are ready or recharging.

## Metric distances and mech scale (confirmed October 31, 2026)

Every combat distance, range, speed and size is expressed in metres, and one world unit is one metre. Earlier values convert at 30 metres per former distance unit, so ranges, speeds, sensors, the arena, terrain features and follow spacing play exactly as before. Each stock catalog range point becomes 90 metres in combat: the existing threefold [engagement spacing](#engagement-spacing-confirmed-october-29-2026) at a nominal 30 metres per point. Weapon readouts, the preferred-distance control, sensor and range overlays and the battle log all show metres.

Mech models are half their former size relative to the battlefield, at 15 metres per authored model unit, so they stand roughly 36–55 metres tall instead of 72–108 (superseded by [true BattleTech mech heights](#true-battletech-mech-heights-confirmed-november-26-2026)). Everything tied to a mech's body shrinks with it: occupied radius (9.75 metres), the detection and firing height (22.5 metres), rock clearance, group-move spacing, battlefield markers and every weapon and destruction effect. Mechs therefore pack closer together, and hills and rocks block sight more often than before. Legs cycle twice as fast at the same ground speed, so feet stay planted. The hangar preview frames the model as before. See [current tuning values](combat-tuning.md).

## True BattleTech mech heights (confirmed November 26, 2026)

Mechs stand at their canonical BattleTech heights, 8–14 metres, instead of 36–60 metres. One authored model unit is now 3.5 metres (`CombatRules.MetresPerModelUnit`), so the Atlas stands 14 metres tall and the Locust and Flea 7.8 metres, and every chassis keeps its size relative to the others. Ranges, speeds, sensors, the arena and terrain relief are unchanged, so battles play out over the same canonical distances.

- **Bodies.** Everything tied to a mech's body shrinks by the same 7/30 (`CombatRules.BodyScale`): its occupied radius (2.275 metres), detection and firing height (5.25 metres), group-move and landing spacing, the rock clearance a jump arcs over, battlefield markers (facing lines, selection rings, labels), and every weapon, destruction, critical-hit, ejection and dust effect. Hills and rocks hide mechs far more often, because sight now runs only 5.25 metres above the ground.
- **Props.** Rocks and buildings shrink by the same factor: rocks stand 7–47 metres tall and buildings 3.5–14 metres. Settlement layouts, roads and bridges halve, to 25-metre lots, 30-metre streets, 20-metre roads and 30-metre bridge decks. Trees keep their size, about as tall as a mech, and forests keep their density.
- **Navigation.** The heightfield and navigation grid is 15 metres instead of 30, so the narrower streets stay walkable. Steep ground blocks movement in whole heightfield triangles, so a mech never wedges against a thin sliver of slope. A mech boxed in by steep ground slides along whatever opens within a few metres, backing out if it must. A mech following a route goes on to its next waypoint once within 16.5 m of the current one only when the way there is clear, so it never cuts round the end of a cliff and presses against it; within 6 m of a waypoint it always goes on. Where a mech's footprint still meets a sliver of steep footing narrower than 10 cm, a slow step that would land in it steps 10 cm across it instead, when the footing there is clear. Mechs keep 1 m of clearance from steep footing, and a ledge in a cliff or a notch along a ridge that no route reaches counts as cliff, so a walk or a jump never strands a mech there; a jump never lands where no route can start. Route searches are budgeted, so a mech that is stranded or wedged anyway cannot slow the game. Map generation and long routes cost about three to four times as much as before.
- **Camera.** The closest zoom is 42 metres of view height instead of 180, so a mech fills the screen as before. The starting and overview zooms are unchanged.
- **Gait.** Legs are shorter while ground speeds stay canonical, so every chassis now steps at its full leg reach and quickens its steps with speed. A running Locust lands about 6.8 footfalls a second, 4.9 metres apart.

See [current tuning values](combat-tuning.md).

## Lances, commands and pause toggles (confirmed November 9, 2026)

The first step of [co-op multiplayer](adr/0003-cooperative-multiplayer.md):

- **Lances in battle.** Each friendly mech fights for the lance it deployed from. That lance's player slot commands it, and each lance deploys at most four mechs.
- **Commands.** Orders and settings (move, follow, jump, hold, priority target, movement mode, firing, heat limit, preferred distance, Maintain Range and weapon toggles) are commands sent from the local player's slot. A command acts only on that slot's own lance and ignores other ids.
- **Pausing.** Each player in the battle has a pause toggle, and every toggle starts on. The battle runs only while every toggle is off. The pause button shows the local player's own toggle, and opening the combat menu turns it on until **Resume** restores it.

## Co-op battles (confirmed November 9, 2026)

The third step of [co-op multiplayer](adr/0003-cooperative-multiplayer.md); deployment and settlement are in the [design](design.md#co-op-missions-confirmed-november-9-2026).

- **One battle.** Only the leader's machine steps the battle. Every other player holds a replica: the same deployment, recreated from the leader's mechs and seeds, which never steps itself. Fifteen times a second the leader sends the battle's state: every mech's position, headings, orders, settings, heat, damage, ammunition, weapon cooldowns and jump arc, every contact, the pause toggles, and the log entries since the last state. A replica fires each new entry's shot effects and logs it once, in order. Between states its mechs glide toward their latest pose, so movement stays smooth. Pathing and enemy AI stay on the leader's machine.
- **Orders.** A player's orders, settings and pause toggle go to the leader's battle, and their effect shows when the next state arrives. Each player selects and orders only their own lance: the unit cards and 1–4 keys cover it, and other players' mechs cannot be selected. Each lance's mechs are outlined, and ringed at their base, in that lance's own [colour](mech-models.md), distinct from every other lance and from the opposition. Every player shares the company's vision and has their own camera and selection.
- **Pausing.** The Pause button's tooltip names whoever else holds the battle paused. A player who disconnects holds it paused.
- **Pings.** V marks the ground under the cursor for every player with pulsing rings and the player's name, fading after five seconds. Your own pings are gold, other players' blue.
- **Leader controls.** Only the leader withdraws or ends the battle: the other players' **Withdraw** or **End Battle** is disabled. Until the settlement arrives, their results show *Waiting for the leader to settle the mission…*, or, on a won mission with something to salvage, the salvage list, read-only. Their return button reads *Waiting for leader*.
- **The whole company** is listed on the results' Outcome tab under *THE COMPANY*, and each lance's table on the Mechs tab names its player.

## Patrols (confirmed November 13, 2026)

A [patrol](design.md#patrols-confirmed-november-13-2026) is fought on its own layout. The numbers are in [combat tuning](combat-tuning.md#patrols).

- **Layout.** The company's [drop zone](#drop-phase-confirmed-november-23-2026) lies on a random start edge; lances without a chosen site drop around a random point along it. The extraction zone touches a different edge. The patrol points and the extraction zone lie wholly outside the drop zone, and a group's post moved into it is moved back out. The patrol points lie at least 400 m from every edge and, where they fit, 800 m from each other, the start and the extraction zone. They are then visited in the order that walks least from the start, through every point, to extraction, measured along the battlefield's paths. Terrain generation keeps the start, every point and the extraction zone clear and connected. Everything follows from the terrain seed, so co-op replicas rebuild the same layout.
- **Enemy groups.** One group guards each leg between consecutive locations, posted around the leg's midpoint, moved sideways by up to 300 m, each mech facing a random way. There is no group between the deployment and the first point.
- **Passive.** A group starts passive: powered and ready, but unaware of the company. It stands still and neither turns, twists its torso nor fires, and it ignores what the rest of its side has detected.
- **Waking.** A group becomes active, and stays active, when one of its own mechs detects a company mech, or one second after an attack on one of its mechs resolves, hit or miss, even from beyond its sensors. An attack resolves when the shot or salvo lands or reaches its miss point, at once for a laser. Only that group wakes.
- **Hunting.** An active group engages the company mechs its side detects, under the [enemy tactics](#enemy-tactics-confirmed-november-27-2026). With none detected, the group heads for its freshest unsearched lead: a company mech's last known position, or where fire on it came from. Once there it searches, each mech moving between random points within 500 m. If nothing is found within 30 seconds of arriving, the group returns to its posts, still active and ready to react to its side's contacts. Any new detection ends the search.
- **Visiting.** A company mech within 100 m of the current patrol point visits it; points count only in order. The point turns from gold to green, and the log notes it.
- **Extraction.** A company mech entering the extraction zone, at any time, leaves the battle for good with its current damage, as *Extracted*. It can no longer be seen, targeted, selected or ordered (see [leaving the battlefield](#leaving-the-battlefield-confirmed-november-30-2026)), and an attack already on its way to it does no damage.
- **Outcome.** The patrol is decided once no company mech remains on the field, after the usual three-second wind-down. It succeeds if every patrol point was visited and at least one mech extracted; it fails if the field emptied first through extraction (*Extracted before the patrol was complete*), and is a defeat if nobody extracted. Destroying every enemy does not end a patrol.
- **Display.** Each patrol point is a numbered ring on the ground: gold for the current one, dim for later ones, green once visited. The extraction zone is a blue ring, dim until every point is visited. The objective text reads *Patrol point 2 of 3*, then *Extract: 1 out · 2 still on the field*, and the battle log records each visited point and each extraction. The camera opens over the drop zone for the drop phase.
- **Co-op.** The points are shared by the whole company, each mech extracts on its own, and visited points, extractions, awake groups and the patrol log reach every player's replica.

## Control zones (confirmed November 26, 2026)

A **control zone** is a circle of ground the two sides fight to control. It is generic: a mission sets up its zones and reads their owners, and the zone knows nothing of the mission. Take and Hold uses one; later missions may use several. The numbers are in [combat tuning](combat-tuning.md#control-zones).

- **Control** runs from 0, the opposition's, to 1, the company's.
- **Counting.** Only Fighting units inside the zone count: not defeated, fled, extracted, surrendered or unarmed, and not reinforcements yet to arrive. They are sorted by distance to the centre, and the unbroken run of one side's units at the front **leads**. With N leading units, control moves toward that side at N ÷ 30 per second: a lone unit takes 30 s from one end to the other, two take 15 s, four 7.5 s, with no cap. A unit of the other side nearer the centre ends the run, so the units behind it add nothing.
- **An empty zone** keeps its control.
- **Ownership** changes only at the ends: the company takes the zone when control reaches 1, the opposition when it reaches 0. Between the ends the previous owner keeps it and the zone is **contested**.
- **Display.** Each zone is a ring on the ground, in the company's blue or the opposition's salmon, gold while contested, labelled with its name and the company's share ("OBJECTIVE 45%"). The combat HUD stacks one bar per zone at the top left, directly under the objective text: the zone's name and share ("OBJECTIVE · 45% · CONTESTED") over a bar that fills from the left in the company's colour against the opposition's.
- **Co-op.** The leader steps the zones; each player's replica takes on every zone's control and owner.

## Take and Hold (confirmed November 26, 2026)

A [Take and Hold](design.md#take-and-hold-confirmed-november-26-2026) sends the company to take an objective settlement from its garrison, then hold it against reinforcement waves. The numbers are in [combat tuning](combat-tuning.md#take-and-hold).

- **Layout.** The objective is a settlement of 15–25 buildings, its main street running through a point within 800 m of the arena centre so a wave has room to arrive on every side. Its [control zone](#control-zones-confirmed-november-26-2026) has a 500 m radius around it, every building inside, and starts held by the opposition. The company drops in its usual edge [drop zone](#drop-phase-confirmed-november-23-2026), which the zone never reaches; there is no enemy drop zone. The drop phase shows the objective's ring. Terrain generation builds the objective settlement in place of the central rendezvous and keeps its streets connected to the company's ground. Everything follows from the terrain seed, so co-op replicas rebuild the same layout.
- **Garrison.** The garrison stands at posts at random inside the zone, at least 40 m apart, on ground connected to the company's, each mech facing a random way. It is alert from the start. A garrison mech engages the company mechs its side detects within 250 m of the zone's edge, under the [enemy tactics](#enemy-tactics-confirmed-november-27-2026), its movement kept inside that leash; beyond the leash, or with nothing to engage, it returns to its post.
- **Waves.** The waves exist from the start but are **inbound**: off the field, unseen, not solid and out of the fight. They start only once the company first takes the objective. Each wave arrives at whichever comes first: 3 minutes after the previous wave arrived (for the first, after the capture), or 5 seconds after no enemy on the field is fighting. Destroying the garrison before the capture brings no wave until the capture happens.
- **Arrival.** A wave arrives 1,500 m beyond the zone's edge, on a fresh random bearing that keeps it 200 m inside the arena's edges, preferring passable ground. It lands in its lances (dealt as the [enemy tactics](#enemy-tactics-confirmed-november-27-2026) describe), each at a 100 m site within 200 m of the arrival point, its mechs at least 40 m from every mech already standing there, on ground connected to the company's, facing the objective. A wave may land in the company's drop zone, on top of company mechs, spaced out among them. Its mechs then need detecting as usual.
- **Wave AI.** A wave mech heads for the objective's centre, firing at whatever it can engage on the way. Inside the zone it engages the company mechs its side detects within the garrison's leash, under the [enemy tactics](#enemy-tactics-confirmed-november-27-2026), and otherwise keeps heading in until it is within 250 m of the centre.
- **Victory** comes once every wave has arrived, no enemy is fighting or still fleeing on the map and the company owns the objective, after the usual three-second wind-down.
- **Defeat.** The enemy retaking the objective (control back to 0) at any time after the company first took it fails the mission at once, after the wind-down; so does the company being beaten. There is no time limit, and Withdraw still fails the mission unless only fleeing enemies keep it from being won. If the company is beaten as the last enemy falls with the objective held, it is a draw.
- **Leading the advance.** The first company mech to come into the zone while fighting is first in; when several come in on the same step, the one nearest the centre. If it stays in the zone until the capture completes, its MechWarrior **led the advance**: a highlight, a line in the battle log, an entry in their [service history](design.md#service-history-confirmed-november-25-2026) and one extra Piloting [skill gain check](design.md#skill-growth-confirmed-november-24-2026). It loses the chance by leaving the zone, by being defeated (destroyed, disabled, ejected, fled or surrendered), or when the enemy drives control back to 0 after it had risen; then nobody earns it that battle, and it never passes to the next mech in. Becoming unarmed in the zone does not lose it. Recaptures earn nothing.
- **Display.** The objective text reads *Take the objective*, then *Hold the objective*, then *Destroy the remaining enemies* once every wave has arrived. Under the control bar a line reads *Reinforcements: 2 waves once the objective is taken*, then *Reinforcements: wave 1 of 3 in 2:14*, then *Reinforcements: all 3 waves have arrived*. The battle log records the objective contested (each time control leaves its owner's end), taken, retaken by the enemy, each wave's arrival and bearing ("Reinforcement wave 1 of 3 arriving from the north-east"), and who led the advance.
- **Results.** The Outcome tab says *The objective was held.* on a victory or *The objective was retaken.* after a retake. The highlights note the capture ("Wolverine WVR-6R (Ace) took the objective.") and each wave's arrival ("Reinforcement wave 2 of 3 arrived from the west."). A wave that never arrived is listed with the pilot status *Not engaged*, cannot be salvaged, and its MechWarriors do not count as spared.
- **Co-op.** The leader steps the battle; every replica takes on the zone, the capture, the arrived waves and their positions, the clocks behind the countdown, the retake, the log, and who led the advance.

## Drop phase (confirmed November 23, 2026)

Every battle opens with a drop phase: each player chooses where in the shared drop zone their lance lands. Simulated Deployment, Quick Launch, missions, patrols, solo play and co-op all go through it. The numbers are in [combat tuning](combat-tuning.md#drop-phase).

- **Drop zones.** The company's zone runs along one arena edge: the whole edge less 200 m of padding at each end, from 200 m to 1,152 m (a fifth of the arena) in from the edge. A standard battle picks the edge at random from the terrain seed, so every co-op replica agrees; the opposition drops in the mirrored zone on the opposite edge, so the sides start at least three fifths of the arena apart. A patrol's zone lies on its start edge, and it has no enemy zone: each enemy group stands at its post as before.
- **Terrain.** Generation keeps lakes, ice, deep water and lava out of both zones, keeps a clear band across the middle of each, and makes sure that band connects to the other zone. Objectives, such as patrol points and the extraction zone, lie outside the company's zone.
- **Drop sites.** A drop site is a circle of 100 m radius. Its centre must lie inside the zone; the circle may reach into the edge padding. Sites may not overlap, so centres are at least 200 m apart. A site must hold enough passable ground, on the battlefield's main connected region, to land the whole lance.
- **Landing.** The lances land when the drop phase ends, not when their sites are chosen. Each mech lands at a random passable point inside its lance's site, at least 40 m apart, facing into the arena and holding. Where each mech lands is unknown and unpredictable until then: the points are drawn afresh as the phase ends, so the same site lands differently from battle to battle, and nothing shows them beforehand. (Whether a site can hold the lance at all is checked against a fixed trial scatter, the same on every machine; if the random draw ever fails to fit, that trial scatter is used.)
- **Choosing.** All players choose at once. A left-click inside the zone places or moves the player's site; other players see it straight away. The cursor previews the site, in red with the reason when it cannot be used. **Ready** locks the site; **Not Ready** reopens it. The leader settles conflicting choices in the order they arrive: a site that overlaps one chosen first is turned away, and that player is told.
- **Starting.** There is no timer. Once every player is ready, the drop phase ends and the battle begins paused, as before. In co-op the leader also has **Force Start**: every lance without a site, including a disconnected player's, drops at a random valid site, chosen sites stand, and the battle begins.
- **Enemies.** Each enemy lance (dealt heaviest first; see [enemy tactics](#enemy-tactics-confirmed-november-27-2026)) drops at a random valid site in the enemy zone, with the same landing rules.
- **What players see.** The map, its terrain and objectives; the company's zone tinted gold and, in a standard battle, the enemy zone tinted red, without the enemy's sites. Every chosen site is a ring in its lance's colour, labelled with its player's name and a tick once ready. Only the site rings are shown: no friendly mech appears until the drop phase ends and the lances land. Nothing is detected, and the battle cannot be unpaused, until every lance has landed. The camera opens over the drop zone with north up, whichever edge the zone is on, and moves to the player's own lance when the battle begins.
- **Tests and simulations without a drop phase.** A battle created without one lands every lance at once on its default site: evenly 300 m apart along the middle of the zone, centred on it.

## Critical hits (confirmed November 14, 2026)

Structure damage can hit mounted systems, equally for both sides. Armor-only hits and locations destroyed by that damage never roll. Each missile rolls separately; other shots roll per structure-damaged location, transfers included, PPC splash separately from bolt. 2d6 yields 1/2/3 potential criticals on 7–9/10–11/12.

Choose a random slot (head/legs 6, torso/arms 12), including empties; reroll slots already struck this battle, stop if exhausted. Empty/destroyed/critically-damaged slots waste the hit. Cross-location items are one item. Forget struck-slot history after battle, retain item hits/levels.

One-slot weapons/sinks/bins/jets are destroyed. Multi-slot items take damage first, destruction second: damaged weapons +2 to hit, double sinks cool as single, legacy jet groups retain half jets floored. Destroyed items lose function. Critical systems gain levels to maximum, never critical-hit destruction (Damaged below max, Critically damaged at max); location loss still destroys them.

| System (maximum levels) | Effect per level |
| --- | --- |
| Engine (3) | +5 heat per heat clock while the mech runs |
| Gyro (2) | −25% top speed, acceleration and turn rate |
| Sensors (2) | +1 on every weapon's target number, −25% sensor range |
| Cockpit (1) | The mech is disabled and its MechWarrior killed; the hit's shooter earns the kill. The mech comes home repairable. |
| Life Support (1) | The MechWarrior is injured the first time the mech's heat reaches 30 while it is damaged |
| Shoulder (1) | +2 on that arm's weapons' target numbers |
| Upper or lower arm actuator (1) | +1 each on that arm's weapons' target numbers |
| Hand actuator (1) | None |
| Hip (1) | −50% top speed and acceleration, as a lost leg, and not on top of one |
| Upper or lower leg or foot actuator (1) | −10% top speed and acceleration each |

Aim penalties add; gyro/hip/actuators never shorten jumps.

**Ammo explosion:** a struck bin is destroyed; with remaining shots it explodes 50%, dealing half remaining shots×stock damage/shot×10 (missile shot = full salvo), directly to structure then ordinary transfer. Each structure-damaged location rolls further criticals, permitting chains. Each explosion injures; causal shot earns resulting kills. Damaged Life Support at heat 30 injures once/battle. Surviving pilots recover 10–20 days/injury, summed from settlement day.

**Reporting:** shot log lists location/item/damaged-or-destroyed, system levels/max and explosion damage. Tooltip colours: damaged yellow, critical orange, destroyed red. Co-op carries condition/hits; lost-location items return destroyed, other hits persist for repairs. Visible/friendly result effects follow location centre: damage flash/sparks; destruction/critical max adds fireball/sparks/grey puff; ammo explosion adds damage-sized white/cook-off flashes, red bloom, fragments/embers/trailing smoke. Freeze all with simulation pause. [Tuning](combat-tuning.md#critical-hits) owns numbers/effect sizes.

## Knockdowns (confirmed November 15, 2026)

Heavy damage in a short time can knock a mech off its feet. The same rules apply to both sides; the numbers are in [combat tuning](combat-tuning.md#knockdowns).

**What counts.** Autocannon shells, PPC bolts, LRM and SRM missiles, and ammunition explosions, whatever set them off. Lasers, machine guns, flamers and a PPC's splash never count. A shot counts its full damage, armor or structure alike.

**When to check.** Each mech totals its counted damage from the last second. The hit that takes that total past 20% of its tonnage (in stock points: 10 for a 50-ton mech) makes a Piloting check at once, and the total starts again from zero. A destroyed mech makes no check, and neither does one already prone.

**The check.** Roll 2d6; the mech keeps its footing on a roll of at least its MechWarrior's Piloting plus:

- +1 for each further 10% of tonnage in the total, rounded down
- +3 per gyro damage level
- +2 for a damaged hip
- +1 per damaged upper leg, lower leg or foot actuator
- +5 per lost leg

**Prone.** A mech that fails falls prone. It cannot fire, twist its torso, turn, move or jump; it still spots, stays solid and can be targeted as a stationary mech. Its orders, follows, weapon toggles and heat limit are kept. It stands up by itself after as many seconds as its MechWarrior's Piloting; that time does not run while the mech is shut down, and a disabled mech never stands. A mech that fails in the air finishes its jump and lands prone. Falling does no damage.

**Display.** The hit's log entry ends with the check: "Piloting check · 7+ (dmg +2, gyro +3) · rolled 5 · KNOCKED DOWN" or "… keeps footing". Weapon statuses read Prone, the reason a jump is refused reads Prone, the readouts and the unit card's tooltip add "Prone · stands in 3s" and the card shows the Prone [status glyph](#order-shortcuts-and-condition-displays-confirmed-november-1-2026). The model topples forward about its feet, raises a dust cloud as it lands and lies face down. Over the last moments of its stand-up time it gets up through its joints: it braces its arms against the ground, pushes up onto its knees with its toes dug in, plants its feet in a crouch with its arms out, and straightens. Its feet stay where it fell, so it stands on its own position, and whatever part of it is lowest rests on the ground throughout. Chassis without a joint rig tip back upright in one piece. A mech destroyed while down stays face down. The animation follows simulation time, so it freezes on pause. Co-op states carry who is prone and for how long.
## Post-battle summary (confirmed November 21, 2026)

Results occupy 90% of the screen with Outcome (initial), Mechs, Highlights tabs for every mode/player. Keep actions under all tabs (salvage, Return to hangar, Waiting for leader), preserving tab/expanded weapon tables on rebuild. Practice has no salvage/settlement.

**Outcome:** title/time, salvage/settlement text/picker, seed/biome, then YOUR FORCE (THE COMPANY in co-op), company mechs grouped by lance, one condition-coloured line each with pilot, mech status and injury/recovery; no enemy list.

**Mechs:** deployment-order table/lance (player name in co-op), opposition table or patrol group tables, full enemy details. Columns: Mech, Pilot, Pilot Status, Mech Status, Damage Taken/Dealt (each Total/Armour/Internal), Systems, Comps, Kills; heading tooltips explain. Pilot hover gives name, company rank and skills; injury hover gives recovery. Clicking toggles each mech's weapon table independently: mounted weapons (destroyed label if lost), Shots/Hits/Accuracy and same damage/system/component/kill columns, No shots fired when applicable. Mech totals sum weapons, values use game tenths.

- End-state mech condition includes pre-battle damage, worst first: Destroyed (head/CT gone), Crippled (any location lost), Damaged (missing structure/system damage or loss), Scratched (armor below installed), Undamaged. Compare full installed loadout, never deployment condition.
- Pilot status priority: Killed, Taken hostage, Ejected (injured), Fled, Injured, Extracted, Healthy.
- Taken damage includes front/rear/structure, dependent arm loss and ammo explosions. Dealt damage counts actual removed armor/structure, no overkill/wreck hits. Explosions are victim damage, uncredited as dealt, but causal weapons receive destroyed locations/kills.
- Each missile/other discharge counts once as shot/hit; laser continuation is no extra shot. Systems counts critically damaged/destroyed items or each critical-system level, excluding items merely lost with locations. Comps counts locations destroyed (head/CT included); Kills counts hit-caused disablement/destruction.

**Highlights:** timed chronological sentences naming mech/callsign, company blue/enemy salmon, full information. Include each shutdown; knockdown (weapon/mid-jump); explosion (bin/location/damage/triggering weapon); nonhead/nonCT location loss with weapon; destruction from final hit only (direct location or ammo cause); pilot death by head/cockpit; disablement; ejection cause (panic/cripple/order/CT); first panic; surrender offer/accept-hostage/refuse; flight departure/extraction. Omit restart, standing and lesser stress changes. Co-op sends per-weapon tallies and new highlights so all see leader totals.

## Skill use (confirmed November 24, 2026)

A mission battle counts how each friendly MechWarrior uses their skills, for the [skill gain checks](design.md#skill-growth-confirmed-november-24-2026) made once it is over. Counting changes nothing in the battle itself, and enemies count nothing.

- **Gunnery:** the unit's hits (an LRM salvo once) and kills, as its results already tally them.
- **Piloting:** each [Piloting check](#knockdowns-confirmed-november-15-2026) made and each one passed, and the metres moved while the side identifies a fighting enemy.
- **Sensors:** for each enemy, the first friendly pilot to identify it (the nearest, when several do so at once), and the seconds a pilot spends as the only friendly identifying an enemy that a friendly is aiming at. Both use the pilot's own detection radius and sight, not the side's shared contacts.
- **Grit:** each [nerve check](#stress-surrender-and-ejection-confirmed-november-20-2026) with a result of 12 or more, each time a Panicked pilot holds on, and whether the pilot was ever Stressed or worse.

The checks are drawn from the battle's seed, the unit and these counts, so asking again gives the same results. The mission report carries the successful skills to the campaign. Co-op states carry each pilot's counts, so a joined player's summary rolls the same checks.
