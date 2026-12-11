# Space

Numerical defaults.

## Engagement spacing

Combat/readouts multiply imported stock minimum/maximum weapon ranges and preferred engagement distances by three, then shorten longer-ranged weapons' maximum and minimum ranges by up to 40% ([weapon defaults](weapons.md)); source data stays stock. Detection doubled and arena/starting spacing expanded with this decision. Current dimensions, movement/camera scales and terrain density are recorded in [Space and time](#space-and-time) and [Natural terrain](terrain.md#natural-terrain).

## Space and time

| Value | Default |
| --- | --- |
| Distance unit | Metre; one world unit is one metre |
| Arena | 5,760 × 5,760 metres, centered on the origin |
| Starts | Drop sites in the [drop zones](objectives.md#drop-phase) on opposite edges |
| Occupied radius | 2.275 metres (0.65 model units), with swept-disc collision checks |
| Identification range | `1500 × (1 + (6 − Sensors) / 4) × (0.5 + (target tons − 20) / 160)` metres × signature × (1 − 0.25 per sensor damage level) |
| Detailed status range | Half identification range; same terrain sight requirement |
| Signature: vegetation | None ×1, light ×⅔, heavy ×⅓ at the target; ×1 while airborne |
| Signature: movement | ⅔ + ⅚ × min(ground speed, 100 km/h) / 100 km/h, ×⅔–×1.5; ×2 while airborne (`StillSignature`, `FullSpeedSignature`, `SignatureReferenceKmh`, `JumpingSignature`) |
| Signature: heat | 1 + min(heat, 60) / 30, ×1–×3 (`MaxHeatSignature`) |
| Detection delay | max(0, observer Sensors − target Sensors) seconds, effective ratings with stress; 0 for a destroyed or disabled target (`CombatRules.DetectionDelay`) |
| Movement limits | Walk MP × 25/9 metres per second (exactly 10 km/h per MP) for every chassis, and 1.5 × that running |
| Walk MP | Stock walk MP × rated tons / (tons + tons over the rating), no more than +25%; see below |
| Acceleration | Running speed × Walk MP / 9 metres per second² |
| Braking | Twice acceleration |
| Stationary turn rate | Walk MP × 15 degrees per second |
| Moving turn rate | Stationary rate × (1 − 0.55 × actual speed / running speed) |
| Torso twist limit | ±90° relative to legs |
| Torso twist speed | Light 90°/s; Medium 75°/s; Heavy 60°/s; Assault 45°/s, relative to legs |
| Weapon arc | 120° (±60°) about mount facing; arm mounts reach 60° further toward their arm (right arm −60° to +120° of torso facing); leg mounts use legs; rear mounts point backward |
| Rear armor arc | Rear 120° about torso facing, including boundaries |
| Reverse limit | Walking speed, including when Run is selected |
| One leg lost | Half movement speed |
| Simulation step | 0.05 seconds, independent of rendering rate |
| Preferred distance | Damage-weighted average, over usable weapons, of a third of the maximum range but at least the minimum range, clamped to 90–1,350 metres, then rounded to the nearest 100 metres within 200–1,200 (the Maintain Range slider's steps, which also reach down to 0 m) |
| Distance control | Slider 0–1,200 m in 100 m steps, the longest weapon reach (the AC/2's 1,296 m) rounded down to a step; loadout defaults round/clamp to 200–1,200 m (`PreferredDistanceStep`, `RoundPreferredDistance`) |
| Follow spacing | About 90 metres, with normal terrain and occupied-space clearance |
| Queued orders | 20 waiting per mech; the next starts within 16.5 m of a point, or within 135 m (1.5× Follow spacing) of a followed leader |
| Position tolerances | 12 metres engagement distance; 6 metres arrival |

**Walk MP:** engine rating ÷ (current tons + overtonnage), or ÷ current tons below rating, with mass floored at 80% rated; engine rating = stock walk MP × rated tons. `CombatRules.WalkPoints` drives speed, acceleration, braking and turn rate, not jumping. Locust 160-rated/8 MP: 6.67 at 22 t, 5.71 at 24 t, 8.89 at 18 t, 10 at ≤16 t. [Refit limits](../campaign/hangar.md#tonnage-and-speed) are campaign rules.

**Run speed:** exactly 1.5× walk, never catalog's rounded-up run MP: 3/5, 5/8, 7/11 chassis run at 45/75/105 km/h.

`CombatRules.MovementSpeed` shares 25/9 m/s per MP (10 km/h) across combat/previews, every chassis. Wolverine 5 MP: 13.9/20.8 m/s (50/75 km/h). Leg loss halves limits. Desired speed caps forward at current run and reverse at current walk; X/C set current walk/run without snapping actual speed, bounded 10 km/h to unheated run. Acceleration/braking timing scales with run: Awesome reaches run/stops/turns 180° in 3/1.5/4 s; Jenner 1.29/.64/1.71 s.

Travel follows legs; turning widens with speed, heading changes ≥60° brake, and arrival uses braking distance. Stop clears orders/brakes momentum. AI Attack reverses up to walk to open range, braking to zero before direction changes. Stationary facing shares turn limits; torso compensates independently. Collisions/bounds may stop travel immediately.

AI advances centrally before contact. Steering checks stopping-distance look-ahead, direct then ±30°/60°/90° headings, turning before travel. Destroyed wrecks cease blocking (including Follow goals), disabled mechs stay solid; both remain inspectable. Both forces use bounds/nonoverlapping group destinations. Preferred distance never gates legal shots.

## Jumping

| Value | Default |
| --- | --- |
| Range | Effective jump MP × 45 m (half a weapon-range hex), × 0.5 with a lost leg; a Jenner jumps 225 m |
| Minimum jump | 15 m |
| Flight time | 1.5 s + distance / 60 m/s (5.25 s for 225 m) |
| Arc | Parabola peaking max(20 m, 0.2 × distance) above the line between takeoff and landing ground, raised to clear every rock, roof and ridge beneath it by 1.4 m (6 m at the old model unit, scaled with the mechs), sampled at most a mech radius apart |
| Heat | max(3, ⌈distance / 45 m⌉) at takeoff; never refused for heat. Enemy AI jumps only at or below its heat limit (default 20) |
| Recharge | 10 s from landing |
| Attacker's hit difficulty | +3 for an airborne attacker, replacing its movement modifier on the ground |
| Target's hit difficulty | An airborne target adds 1 to its jank evasiveness, before the cap of 3, and its speed for [evasiveness](../evasiveness.md) is distance / flight time toward the landing point, the same throughout the flight: 31 km/h for a 15 m jump, 72 km/h for 45 m, 108 km/h for 90 m and 154 km/h for 225 m |

Landing points are searched from the clamped click outward along a golden-angle spiral in 4.5 m rings, up to 160 candidates within range; a candidate must be passable and reach a navigation point. Enemy AI jumps toward its movement goal, capped at range, when the goal is at least 60 m away and either its waypoint route is at least 1.5 times the straight distance, its last route search found no route leading on, or it has detected but cannot see its Attack target. A fleeing mech does not jump.
