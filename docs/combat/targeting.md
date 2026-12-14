# Targeting

Behavior owner for this topic. Related: [Hit defaults](../tuning/weapons.md) · [Camera/ranges](../ui/camera-ranges.md).

## Automatic targeting

Prefer engageable AI Attack target, then priority target, retained current target and nearest detected enemy reachable by an enabled weapon. Higher-priority availability or invalidity changes the target. Targeting never redirects a Move destination; [torso/rear targeting](#torso-twisting) supplies arc details.

## Sensors and pilot budgets

Current pilot generation/skill budgets are specified in [Generated MechWarriors](../campaign/personnel.md#generated-mechwarriors); they supersede the original fixed three-skill catalog allocations.

`identification radius = 1500 m × (1 + (6 − Sensors) / 4) × (0.5 + (target tonnage − 20) / 160) × signature`, reduced by the observer's [sensor damage](damage.md#critical-hits). [EMP Blast](weapons.md#weapons-specialists) halves this range during PPC interference. Detailed radius is half the resulting identification radius. Clamp target mass to 20–100 t; effective Sensors extends from 2 through Untrained 7 plus stress penalties. Use continuous planar distance, boundaries included. At signature ×1, Sensors 6 identifies 20/100 t targets at 750/1,500 m; Sensors 2 at 1,500/3,000 m. Require clear terrain sight and share each side's best active observation; disabled/destroyed observers contribute none but remain observable.

**Signature** is the product of three factors of the target as it stands now ([values](../tuning/space.md#space-and-time)):

- **Vegetation:** its [vegetation level](terrain.md#trees): light ×⅔, heavy ×⅓; ×1 while airborne.
- **Movement:** its instantaneous ground speed, measured as [evasiveness](../evasiveness.md) measures speed (reverse counts; airborne, the jump's distance over flight time): ×⅔ standing still, rising evenly to ×1.5 at 100 km/h or more; doubled while airborne.
- **Heat:** `1 + heat / 30`, from ×1 at no heat to ×3 at 60, capped there.

A standing, cold mech in the open is seen at ⅔ of its range; the extremes are ×²⁄₉ (still, cold, heavy vegetation) and ×9 (jumping at 100 km/h or more at heat 60).

**Detection delay.** An observer identifies a target only after keeping it within its radius, with clear sight, for one second per level by which the target's effective Sensors beats its own (lower is better), both including stress; none otherwise. A wreck (destroyed or disabled) has no Sensors skill at all and is never delayed. Each observer times each target separately, even while its side already holds the contact, so another observer takes over without a gap. Leaving range or sight restarts that observer's delay; once passed, it stays passed while observation lasts, even if stress later lengthens it. When the side loses all detection, the full delay applies again. Detailed status needs no separate delay. The spotter of a first contact is the nearest observer whose delay has passed.

**Sensor Fusion** grants Detailed contact while at least two active company mechs independently identify the target, including their own detection delays. The ordinary range rule resumes immediately when fewer than two see it. Shared contacts never count as extra observers.

Identified exposes chassis model and physical clues (lost limbs, wrecks, movement); Detailed exposes live armor/rear armor/structure and effective equipment state, including lost bins/locations, but never ammo depletion. Leaving Detailed hides live condition immediately; losing all detection leaves a stationary last-known marker. Shared identification permits in-range shots with the shooter's own sight (or legal indirect fire). Post-battle reports remain fully detailed. Piloting sets knockdown target numbers and stand-up duration.

## Torso twisting

Player and AI mechs share independent leg facing and an upper-body waist angle bounded to ±90°. Waist rotation is measured relative to the legs: Light 90°/s, Medium 75°/s, Heavy 60°/s, Assault 45°/s. Leg turns carry the torso in world space; tracking compensates within the waist speed and angle limits. Moving mechs preserve their route even when their target cannot be reached by forward weapons. Stopped mechs turn their legs toward the target while their torso tracks independently. With no aim target, the torso recenters at its class rate. Pause freezes simulation facing exactly.

Track a detected (enemy AI) Attack target first, then a detected priority target, including outside range, behind cover and under Hold Fire. Otherwise retain the existing ordinary acquisition rules: an enabled usable forward or leg weapon must reach a detected target through clear sight; Attack, priority, retained current target and nearest target establish precedence. Firing alignment is not an acquisition condition, so turning never causes target-selection deadlock. An unreachable main target is retained while the torso clamps; movement orders are not diverted. Lost detection never supplies a live aiming position.

Every weapon fires through a 120° arc, boundaries included. Forward head and torso weapons fire within ±60° of torso facing. Arm weapons use the same arc extended 60° further toward their own arm's side: a right-arm weapon covers 60° left to 120° right of torso facing, a left-arm weapon the mirror. Leg-mounted weapons use ±60° of leg facing, unaffected by torso twist, and the main target. Rear-mounted weapons, found only in torsos, use ±60° directly behind torso facing and select a separate rear target: eligible Attack target, priority, retained rear target, then nearest enemy. Rear eligibility requires detection, own clear sight, range and rear arc. Rear targeting never steers the torso. Individual weapons still require enabled/usable state and readiness. Hold Fire suppresses opportunistic shots; an enemy's Attack permits shots only at its ordered target.

The rear armor arc is 120° centered directly behind torso facing, including its boundaries; all other incoming bearings use front armor. Hit-location probabilities remain unchanged. Head, arms and legs use ordinary armor. Transfers into any torso reevaluate the original incoming bearing against torso facing, including transfers from limbs. Depleted rear armor exposes structure without consuming front armor. All torsos update before shots are captured, and all shots resolve before casualties, retaining simultaneous return fire.

The existing team-colored ground line indicates legs; a longer gold line and tip dot indicate torso direction. Weapon readouts label rear mounts, explain turning or outside-arc restrictions, and identify independently selected rear targets. Existing rear armor paperdolls update live, and damage totals include front plus rear armor loss.

## Smooth accuracy

Accuracy has no whole-number steps for range, minimum range, heat, the shooter's movement or the target's evasiveness: each is a continuous modifier on the [target number](../tuning/weapons.md#weapons-and-hit-rolls), and a fractional target number has its own chance on the bell curve of 2d6. Vegetation is also fractional; indirect fire, stress, interference and damage use their specified modifiers, and Gunnery whole levels. Other rolls (nerve checks, Piloting checks, critical hits and hit locations) still use whole 2d6.

- **Range.** A weapon has only a minimum and a maximum range. It has no range penalty at its minimum range, or within 50 m without one, and the penalty grows evenly to +4 at maximum range. Lasers (not PPCs) take half of it, up to +2, and LRMs none. No weapon can fire beyond its maximum range.

- **Minimum range.** Inside it the penalty grows evenly, to +3 at no distance.

- **Shooter.** A stationary mech gains a point of accuracy (−1), as soon as it stops, even while turning in place or twisting. A moving one has a penalty that grows evenly from 0 to +1 at its full walk and +2 at its full run. Reversing costs 0 to +2 at its full walk. The walk and run are the mech's own at that moment, after damage, heat and the ground, so a full walk or run always costs the same. Jumping costs a flat +3.

- **Target.** Since December 2, 2026 a target adds its [evasiveness](../evasiveness.md): up to +3 for its average speed over the last 5 seconds and up to +3 for jank, how far it is from where its speed and heading 5 seconds ago predicted, with a jumping target's +1 inside the jank part. It replaced 1 per 30 km/h of instantaneous ground speed, up to +5, plus 1 when jumping.

- **Heat.** See [heat buildup](heat-stress.md#heat-buildup-and-dissipation).

- **Slim chances.** A weapon may fire at any chance above zero.

- **Preferred distance.** A mech's default distance weighs a third of each weapon's maximum range, but no less than its minimum range.
