# Tactical simulation defaults

The first tactical slice implements [the confirmed combat design](combat-design.md). `CombatSimulation` owns copied condition, equipment, ammunition availability and MechWarrior skills. It has no campaign reference or save operation. Rendering and input live separately in `CombatViewport` and `CombatScreen`.

## Space and time

| Value | Default |
| --- | --- |
| Distance unit | Metre; one world unit is one metre |
| Arena | 5,760 × 5,760 metres, centered on the origin |
| Starts | Drop sites in the [drop zones](#drop-phase) on opposite edges |
| Occupied radius | 2.275 metres (0.65 model units), with swept-disc collision checks |
| Identification range | `1500 × (1 + (6 − Sensors) / 4) × (0.5 + (target tons − 20) / 160)` metres |
| Detailed status range | Half identification range; same terrain sight requirement |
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
| Preferred distance | Damage-weighted average, over usable weapons, of a third of the maximum range but at least the minimum range, clamped to 90–1,350 metres, then rounded to the nearest 100 metres within 200–1,800 (the Maintain Range slider's steps, which also reach down to 0 m) |
| Distance control | 135–1,890 metres; 15-metre increments |
| Follow spacing | About 90 metres, with normal terrain and occupied-space clearance |
| Queued orders | 20 waiting per mech; the next starts within 16.5 m of a point, or within 135 m (1.5× Follow spacing) of a followed leader |
| Position tolerances | 12 metres engagement distance; 6 metres arrival |

**Walk MP (confirmed November 29, 2026)** are a chassis's stock walk MP, changed by a refitted mech's mass: engine rating / (tons + tons over the rating) when over its rated tonnage, and engine rating / tons when under it, taking tons as at least 80% of the rating. The engine rating is stock walk MP × rated tonnage for every catalog chassis. `CombatRules.WalkPoints` gives them, and they set walk and run speed, acceleration, braking and turn rate, but not jumping. A Locust (160-rated, 8 MP) has 6.67 at 22 t, 5.71 at 24 t, 8.89 at 18 t and 10 at 16 t or less. Which loadouts a refit allows is in [Tonnage and speed](design.md#tonnage-and-speed-confirmed-november-29-2026).

**Run speed (confirmed November 29, 2026)** is 1.5 × walk for every mech, with no rounding. The catalog's run MP, rounded up, are kept as imported but not used, so 3/5, 5/8 and 7/11 chassis run at 45, 75 and 105 km/h.

All chassis, including future imports, move at 25/9 metres per second per MP, exactly 10 km/h, so a 4/6 mech walks at 40 and runs at 60 km/h. (It was 2.7 m/s, 9.72 km/h, before November 11, 2026, and 5.4 before that.) `CombatRules.MovementSpeed` supplies the shared scale to combat and hangar previews without chassis exceptions. The Wolverine (5 walk MP) walks at about 13.9 and runs at about 20.8 metres per second (50 and 75 km/h). Acceleration and braking scale with running speed, preserving their timing; leg damage still halves both limits. The player's [desired speed](combat-design.md#speed-gauge-and-desired-speed-confirmed-november-18-2026) caps travel: forward at the lower of it and the current running speed, in reverse at the lower of it and the walking speed. The Awesome (3 walk MP) reaches full run in three seconds, stops from it in 1.5 seconds, and turns 180° in place in four seconds. The Jenner (7 walk MP) takes approximately 1.29, 0.64 and 1.71 seconds respectively. Walk/Run (X/C) set the desired speed to the current walking or running speed; changing it does not snap actual speed. It is held between 10 km/h and the unheated running speed.

Mechs travel along their leg facing. Moving turns become wider as speed rises; direction changes of 60° or more command braking while the chassis turns. Destination approach uses braking distance to stop within the arrival tolerance. Stop clears the order immediately and brakes existing momentum. Attack orders reverse at up to walking speed to open engagement distance, maintaining facing toward the target; forward/reverse transitions brake to zero first. Stationary target-facing uses the same turn rate. Torso tracking and firing arcs follow the confirmed torso-twisting extension; stopped legs turn toward the aim target while the torso compensates independently. Collisions and arena boundaries can halt travel immediately.

Move toward the center to make contact. Enemy AI advances there until it detects a target. Steering looks ahead by stopping distance and tries direct movement then ±30°, ±60° and ±90° alternatives around occupied space. Each candidate supplies a desired heading; the mech must turn toward it before traveling. Destroyed mechs immediately stop occupying movement space, including Follow destinations, while disabled mechs remain solid. Wrecks remain visible and selectable/inspectable. Arena bounds and separate group destinations apply to both forces. Preferred distance never prevents an otherwise valid shot.

## Natural terrain

Terrain is an immutable, seeded heightfield shared by combat, navigation, rendering and mouse picking. Ground positions remain continuous X/Z; elevation comes from the same triangulated heightfield, sampled every 30 metres, used by the mesh. Combat randomness has a separate seed. Deployment shows an editable signed 32-bit terrain seed, a New terrain button and a Biome picker; the battlefield, pause menu and results retain the seed and biome.

| Value | Default |
| --- | --- |
| Valley relief | Fractal value noise (3 octaves, 1,400 m base wavelength) through a smoothstep, up to 230 m, plus 8 m of detail |
| Arctic relief | Ridged noise (3 octaves, 1,200 m) raised to the 2.4th power, up to 270 m, plus 10 m of detail |
| Lunar relief | 45 m of gentle noise and 40 craters, radius 60–480 m (mostly small), depth 15–30% of radius, rim 6% |
| Highlands relief | Fractal noise (3 octaves, 1,600 m) through a smoothstep, up to 300 m, plus cubed ridged noise (800 m) up to 90 m, plus 10 m of detail |
| Desert relief | 70 m of broad noise (2,200 m) plus dunes: squared ridged noise stretched 650 m along X and 260 m along Z, up to 22 m, plus 4 m of detail |
| Tropical relief | Fractal noise (1,000 m) through a smoothstep, up to 170 m, plus 12 m of detail |
| Grassland relief | 60 m of broad noise (2,400 m) plus 4 m of detail |
| Archipelago relief | Fractal noise (1,100 m) through a narrow smoothstep, up to 150 m, falling up to 45 m below the shore where the noise is low; plus 6 m of detail. The whole relief is shifted so 40% of it lies below the sea level of −1 m |
| Volcanic relief | 60 m of ridged noise (900 m), 8 m of detail, and 5 cones, radius 350–650 m, height 35% of radius, with a caldera at the inner 22% sunk by a quarter of the cone's height |
| Toxic relief | Fractal noise (1,200 m) through a smoothstep, up to 140 m, plus 40 m of ridged noise (500 m) and 6 m of detail |
| Escarpments | Valley 50 m steps, Highlands 60 m, Arctic 55 m, Tropical 45 m, Toxic 40 m, Archipelago 30 m. Hillsides break where their slope over 60 m rises from 0.2 to 0.28 (0.18 to 0.26 in Highlands and Arctic); a broad noise mask (900 m) breaks about half of the moderate ones, while slopes steeper than 0.5 break more and more regardless, and all slopes steeper than 0.7 do. Each step's scarp takes a quarter of its run and 80% of its height; the ledge rises the other 20%. Step levels drift by up to one step over a 1,800 m noise field. Terracing fades in from 30 m to 120 m beyond the clear areas and liquid, from 20 m to 80 m beyond roads, and from 30 m to 120 m beyond buildings and settlement streets |
| Valley features | 40 rocks, 10,000 trees, 16 lakes (radius 90–180 m), 1–2 rivers |
| Arctic features | 56 rocks, 1,800 conifers, 14 frozen lakes (radius 120–240 m), 0–1 frozen rivers |
| Lunar features | 84 rocks in 12 fields |
| Highlands features | 64 rocks, 2,100 conifers, 8 tarns (radius 60–120 m), 0–1 rivers |
| Desert features | 48 rocks, 550 trees, 4 oases (radius 60–90 m) |
| Tropical features | 18 lakes (radius 90–180 m), 1–2 deep rivers, 18,000 trees, 24 rocks |
| Grassland features | 16 rocks, 1,300 trees, 6 ponds (radius 90–150 m), 0–1 rivers |
| Archipelago features | Sea, 2,300 trees, 20 rocks; settlements on ground at least 5 m above the sea |
| Volcanic features | 12 lava pools (radius 90–200 m), the first in the calderas; 1–2 lava rivers; 64 rocks |
| Toxic features | 18 toxic pools (water, radius 90–180 m), 1,900 trees, 40 rocks |
| Lake size | A lake's radius range sets its intended area, π·r²; it floods to that area or until its surface is 0.3 m below the hollow's spill point. Lakes start in the lowest 30% of the ground where possible, keep 150 m from clear areas and settlements' streets and buildings, out of the drop zones, and two cells from other liquids |
| Lake bowls | A hollow holding less than 40% of its lake is first sunk into a bowl 1.1 × the lake's radius, its edge varied by 75–130%, 4–8 m deep (11–16 m in the Tropical biome) |
| Water / ice | Water 50% speed; mechs walk on the ice's top at full speed, with no cover. Lake ice is level and river ice falls only at the river's grade |
| Deep water | Water deeper than 8 m in the Tropical and Archipelago biomes; elsewhere water is wadeable at any depth |
| Lava / deep water | Impassable wherever the mech's footprint (centre and eight points at mech radius) reaches them; open to sight and fire |
| Sea | Surface at −1 m over the lowest 40% of the Archipelago's relief; sand bars, 60 m across at 3 m deep with 0.3 slopes, join spawn areas, the rendezvous, clearings and the objective settlement where needed |
| River course | Between two edge points at least 2,400 m apart, in at the higher; grid search costing height above the map's lowest ground (up to 3.5 ×), meander noise (0.3–1.9 ×, 500 m), ×4 near the map edge, ×0.35 through lakes, ×4 within 60 m of a settlement's extent, +6 per metre climbed. Corners cut, then winding up to ±130 m (520 m wavelength), tapered over the first and last 250 m. Courses that wind back within a river's width + 90 m of themselves are rejected |
| River trench | 60–120 m wide at the water (deep rivers 110–150 m, lava 90–130 m), 6–12 m deep (deep 12–14 m, lava 6–10 m) with 2.5–4.5 m of water (deep 9.5–11 m, lava 3 m); banks at a 0.45 gradient; the surface falls at least 1.5 m per km and at most 1.5 m per 100 m (lava 6 m), cutting a gorge rather than falling faster |
| Fords | 2–3 per deep or lava river, 120 m long with 30 m ramps; the bed rises to 2 m under the surface (water) or 1.5 m above it (lava crust). A deep or lava river also fords within its half-width + 90 m of any clear area |
| Lava rivers | From a cone's caldera to the map edge or a lava pool more than 800 m (or the cone's radius) away; +10 per metre climbed |
| Spills | A hollow below a river's surface joins the river (under 9 cells) or becomes a lake at its level; one that would reach lower liquid, a clear area or more than 220 cells gets a bank 0.5 m above the surface instead |
| Trees per biome | About the feature tables' number of trees (1.5 times the trees the old vegetation patches held), of which a share stands alone, spread evenly over open ground: Valley, Tropical, Archipelago and Toxic 15%, Arctic 10%, Highlands 12%, Desert 30%, Grassland 40%. The rest gather in woods where fractal noise (3 octaves) of the biome's wavelength is highest: Valley 900 m, Tropical 800 m, Arctic and Highlands 700 m, Archipelago and Toxic 600 m, Desert 320 m, Grassland 260 m |
| Tree sites | A 12 m grid, each site jittered up to 3 m on each axis, so trunks stand at least 6 m apart. A wood's core fills 45% of its sites (about one tree per 320 m²), thinning to none over 0.14 of noise below its core; the woods' threshold is found so they hold their trees. Tree size 0.8–1.35 of the standard tree |
| Tree clearance | Off roads and decks; off settlement streets to 5 m beyond their paving; 3 m beyond rocks and buildings; 5 m from liquid and river trenches (measured on the 15 m grid); off cliffs and within 10 m of the arena's edge |
| Tree trunks | Radius 0.7 m × the tree's size. A mech on the ground knocks a tree down when its trunk comes within mech radius (2.275 m) of the mech's path |
| Tree impacts | Each tree knocked down takes 30 / tons of the mech's current speed, all of it at 30 tons or less (Locust, Jenner stopped short), 30% at 100 tons (Atlas). A landing knocks down the trees under the mech's feet; a fall or wreck those along its body, 3 model units (10.5 m) ahead of it, mech radius either side |
| Tree fall | A felled tree topples over 1.1 s, about its base, along the mech's direction of travel and away from its path; it rests 85° from upright |
| Vegetation level | Standing trees within 30 m: light from 3, heavy from 8 |
| Route cost | Reaching a navigation point costs 1 + 0.5 per tree standing within 10.65 m of it at the battle's start |
| Settlements | 1–6 settlements, 15–50 buildings in total, a Take and Hold's objective settlement among them, from 50 premade designs 3.5–14 m tall and 5–24 m across, authored in metres. A settlement's centre is the gentlest of eight clear spots at least 300 m from the other settlements' streets and buildings; everything it builds keeps 220 m from theirs and within 110 m + 9 m per building of its centre (440 m at most; the objective's streets within 440 m and buildings within 490 m). Its main street runs 3–6.5 m per building (at least 60 m), split 40–60% each way from the centre, along the slope's contour ±0.25 rad. Larger settlements (6 buildings or more) have 1 + 0–(n ÷ 6) side streets, others 0–1; side streets leave from 35 m or more from another junction, at 90° ± 31°, 60–170 m long, and streets grow (70% a side street, 30% an end extended by 30–75 m) until they total 14 m per building, with up to four more rounds of four if the buildings do not fit |
| Streets | Grown in 15 m steps, each turning up to 0.5 rad toward the lowest cost: 6 × grade + 1.5 × cross slope over 24 m + 0.6 × the turn's distance from the street's own bend (±0.25 rad) + up to 0.15 at random; no step steeper than 0.15 along or 0.3 across, measured over the whole step and over each 5 m of it (across over 12 m), within 120 m of the arena's edge, 40 m of a clear area, or (in the Archipelago) 2 m of the sea's level. Streets keep 60 m apart, except that a street may come within 0.8 × its distance from the junction or end it grows from. Corners cut three times, and a settlement is tried again if its smoothed streets anywhere climb more than 0.2 over 2.5 m; 12 m paved, drawn 1 m above the highest ground within 4 m |
| Settlement buildings | Along each side of each street from 30 m in (18 m on a side street) to 30 m before its end: an empty lot of 8–20 m 8% of the time; otherwise a design set back 15–18.5 m from the centreline, turned to face the street ±0.08 rad, then a gap of 3–9 m (plus 8–20 m 10% of the time). A building must keep 15 m from every street's centreline, 2.5 m from other buildings and its footprint's ground within 3 m (and 0.35 × twice its reach) of level. Design weights: 1; core designs 0.15 + 2 × (1 − distance ÷ limit)² in a settlement of 10 or more, else 0.15; outskirts designs 0.4 + 1.2 × distance ÷ limit; landmarks × 0.6 and once only; × 0.25 just after the same design; ÷ (1 + 0.6 × uses). The nearest buildings to the centre are kept, and each street is cut back to 35 m past its last building or junction. A settlement of 10 or more buildings that faces fewer than three ways more than 10° apart, ignoring quarter turns, is tried again |
| Building foundations | Floor at the highest ground under the footprint (its exact extremes over the heightfield's triangles: the footprint's corners, grid nodes inside it and where its edges cross the triangles' edges; a round block as a 24-sided polygon), foundation from 1 m below the lowest to 0.2 m above the floor, 0.15 m wider than each block. Buildings whose ground is later reshaped by more than 3 m are removed (the objective's never are: generation retries instead) |
| Road network | Minimum spanning tree between settlements by the centre of their streets, plus the shortest remaining link; 1–2 through roads from a map edge point to the nearest road or street. A link that would need a bridge longer than its limit anywhere is not built at all |
| Road course | Grid search between settlements' streets costing grade (+10 × grade, +20 above 0.3), up to ×3 nearing the map edge (within 300 m), ×4 across a river or trench, ×3 across sea, plus 1,000 m for each new bridge begun, so a road detours up to a kilometre to avoid one; ×0.5 along an existing road, ×8 along a street; never through lakes (and one cell beyond), within 15 m of a building or along the map edge. A street counts within 11.25 m of its centreline on the grid. The route is split wherever it runs over an existing road (within 17.5 m of its centreline on the grid) or a street; only the stretches between become roads, and a stretch of fewer than five nodes leaving and rejoining the same road or settlement is dropped. Each stretch's ends snap to the nearest point on the road's centreline (within 32.5 m) or the street's. Every other node kept, corners cut four times; a cut corner that clips liquid more than 22.5 m (1.5 cells) from any of the route's own crossings returns to the route |
| Road bed | 20 m wide; ground smoothed three times, then half cut and half filled to a 0.2 grade; banks at a 0.5 gradient up to 60 m beyond the road; never lowered below 0.5 m over liquid within two cells; the ground within 22.5 m of a street's centreline or a building, liquid, river trenches and the beds of roads already laid left alone, and the cut and fill fading in over 60 m beyond that ground |
| Road speed | 125% of open ground, on roads, decks and settlement streets' paving |
| Bridges | Wherever a road course crosses river, sea or liquid in a trench (a dry stretch of trench keeps the road on its bed), landing on dry ground 10 m beyond; deck 30 m wide and straight between its ends, at least 4 m above the liquid beneath, with approaches ramped at 0.2. Longest 400 m over a river, 1.2 km over the sea. Street bridges wherever a street's middle crosses a river or its trench, at the ground's height at each end; a street running into liquid instead ends on dry ground a sample (10 m) short of it, and a street left shorter than 40 m is dropped. A side street whose junction is lost, or left more than 15 m from what remains of its parent, goes with the side streets branching from it, and buildings no longer facing a street of their settlement (front within 27 m of its centreline) are removed. Generation retries the battlefield unless every street, checked every 2.5 m off its bridges and out of liquid, is passable ground joined to the drop zones and within a 0.2 grade. A road whose span ends lie within 120 m in all of an existing bridge's uses that bridge |
| Deck footing | A mech on a deck keeps its centre within 11.225 m of the deck's axis (half the width less mech radius + 1.5 m); within 18.775 m of the axis beside a deck is impassable. Navigation joins each bridge's two approaches, 25 m beyond its ends, by an edge along the deck |
| Road drawing | Ribbons with vertices every 5 m along, and across at the edges, the edge lines, the quarter lines and the middle, each 1 m above the highest ground within 7 m; streets, 12 m wide with vertices across at the edges, the quarter lines and the middle, 1 m above the highest ground within 4 m. A road's end on another road or a street sinks 0.5 m over its last 20 m, easing back over the next 10 m |
| Road markings | Yellow paint on asphalt: 0.5 m lines; edge lines centred 0.6 m (3% of the width) in from each edge; centreline dashes 8 m long with 8 m gaps. Lines show only outside every other road's paving and every street's paving, where another road's paving stops 1 m short of an end where it joins (where it joins the marked road, 1 m short of that road's centreline, at any angle) |
| Road clearance | Rocks keep 15 m beyond their radius from roads, decks and streets; trees keep off them |
| Steepness limit | Gradient 0.65 (about 33°), tested on the whole heightfield triangle under the mech's centre and under four points at mech radius, so steep ground blocks in triangles, never in slivers |
| Slope speed factor | Divide terrain speed by 1 + local gradient, from height differences a quarter cell (3.75 m) either side |
| Solid clearance | Rock radius, or each building block's footprint, + mech radius + 1.5 metres. A raised block (a canopy, a tank on legs, a stilt house) blocks sight and fire only from its base up, but movement all the way down |
| Steep clearance | Mech radius + 1 metres from any heightfield triangle steeper than 0.65; gentle ground that steep ground encloses away from every navigation point counts as steep |
| Detection / firing height | 5.25 metres (1.5 model units) above the ground at each endpoint |
| Vegetation hit modifier | 0.25 per standing tree whose trunk lies within 5 m of the line of fire, between shooter and target, at full weight within 30 m of the target and falling linearly to a quarter at the shooter; fractional, capped at +2 |
| Navigation | Eight-neighbor 15-metre grid (also the heightfield's), continuous segment clearance checks every 3.75 metres (a quarter cell) |
| Sight checks | Every 6 metres along the elevated sight ray; rocks use ray/cylinder and buildings ray/box intersection |

Generation permits unrestricted asymmetry while reserving clear spawn bands and a clear central rendezvous: relief fades to flat within 400 metres of them, though a river trench may cross them. Lakes keep 150 metres from spawns and settlements, and other features 60 metres from spawns and 60 metres from buildings and settlement streets; rocks also keep 30 metres from liquid and river trenches. Trees follow their own clearance and may stand in the spawn bands. Buildings whose footprint reaches liquid or a river trench are left out. Generation validates paths between all possible spawn slots and the center, retries disconnected candidates, and requires every rock kind, trees in a forested biome and a lake of its biome's kind. It also retries, rarely, a battlefield with a river whose surface rises downstream, a lake not level or not held by its hollow, or a road across deep water or lava off a bridge. Patch placement avoids overlapping patches. A point's liquid surface interpolates over the same triangles as the ground, so shorelines follow the ground's contour. Hand-built test terrain may still use cosine hills. The 15-metre navigation and heightfield grid is 385 × 385.

Move orders resolve inaccessible destinations to the nearest reachable navigation point in the unit's connected component. A unit held up by an obstacle for 1.5 seconds replans its route from where it stands. Steering checks the first half metre of each heading as well as its look-ahead, so a sliver of steep ground between the look-ahead's samples cannot wedge a mech. Paths detour around rocks, buildings and steep slopes, with terrain speed weighting for detours; direct clear routes remain direct. Waypoints feed the existing acceleration, braking, turning, and occupied-space avoidance. A unit nearing the end of its route while its goal has moved replans to the current goal, so a moving Follow leader cannot strand it short. Both sides seek a reachable clear firing position when a detected attack target is behind terrain, reconsidering at most once per simulated second. A unit whose last route search found no route, or a route ending where it already stands, searches again at most once a second, sooner only for a goal moved more than 22.5 m. A unit already on a route replans it, for a moving goal or after being held up, at most every half second. At most two route searches run in one simulation step; units over the budget keep their current route and search in a later step, so a few stranded or wedged mechs cannot slow the battle. A point's own navigation point is the nearest walkable one it can walk straight to within 4 grid cells (60 m); ground with none is stranded, and has no route. Mechs keep their radius plus 1 m clear of steep footing, and ledges and notches of gentle ground that steep ground encloses away from every navigation point count as steep, so no walk or jump ends where no route can start. A jump never lands on stranded ground. An enemy mech with no route on toward its goal may jump toward it. There is no deliberate cover-seeking AI. Shared detection cannot authorize a shot through solid terrain.

### Rock formations

Each rock is one of its biome's formations, drawn by weight, with a radius drawn from its formation's range and a height drawn as a share of that radius. Radii are authored in model units (`BattlefieldTerrain.SizeOf`) and scale with the mechs; the metres below are at 3.5 metres per model unit. Rock counts per biome are in the feature rows above.

| Formation | Radius | Height (× radius) |
|---|---|---|
| Boulder | 5.6–10.5 m | 0.7–1 |
| Split boulder | 6.3–11.2 m | 0.7–0.95 |
| Boulder pile | 8.4–14.7 m | 0.6–0.9 |
| Tor | 8.4–14 m | 1–1.5 |
| Slab | 9.1–16.1 m | 0.8–1.3 |
| Crag (also every hand-built rock) | 9.1–20.3 m | 0.9–1.4 |
| Mesa | 16.1–25.9 m | 0.45–0.7 |
| Butte | 10.5–16.1 m | 1–1.5 |
| Hoodoo | 4.9–8.4 m | 2–3 |
| Spires | 7–13.3 m | 1.6–2.4 |
| Basalt columns | 8.4–15.4 m | 0.8–1.4 |
| Fin | 10.5–18.2 m | 0.7–1.1 |
| Ledge | 11.9–20.3 m | 0.5–0.8 |
| Erratic | 6.3–10.5 m | 1–1.4 |

| Biome | Formation weights |
|---|---|
| Valley | Boulder 3, crag 3, split boulder 2, boulder pile 2, tor 2, slab 2, ledge 2, erratic 1 |
| Arctic | Erratic 3, boulder 3, crag 3, boulder pile 2, fin 2, slab 2, tor 1 |
| Lunar | Boulder 5, boulder pile 3, split boulder 2, crag 1 |
| Highlands | Tor 3, crag 3, ledge 2, slab 2, erratic 2, boulder 2, fin 1, basalt columns 1 |
| Desert | Mesa 4, butte 3, hoodoo 2, ledge 2, fin 2, spires 1, boulder 1 |
| Tropical | Boulder 2, crag 2, tor 2, ledge 1, boulder pile 1, spires 1 |
| Grassland | Boulder 3, erratic 3, boulder pile 2, tor 2, split boulder 2, slab 1 |
| Archipelago | Crag 2, boulder 2, ledge 2, spires 1, slab 1, boulder pile 1, basalt columns 1 |
| Volcanic | Basalt columns 4, crag 3, ledge 2, boulder pile 2, fin 1, spires 1 |
| Toxic | Crag 2, fin 2, ledge 2, spires 1, hoodoo 1, boulder pile 1, boulder 1 |

The model fills the simulated cylinder: its widest point lies at 98% of the footprint radius and its highest point at the rock's top. Parts at or below the ground at the rock's centre reach down to 3 m (or 30% of the rock's height, if less) below the lower of the ground there and at the centre.

## System biomes

A star system's biome comes from its primary world's 3025 climate in `Data/system-climate.json`. The first matching rule wins. Temperatures are equatorial °C, and Terra is recorded at 30 °C, so the thresholds sit relative to Terra.

| Rule | Biome | Systems |
| --- | --- | --- |
| Pressure vacuum or trace | Lunar | 2 |
| Toxic atmosphere | Toxic | 25 |
| Temperature above 50 | Volcanic | 43 |
| Temperature 24 or below | Arctic | 394 |
| Water 85% or more | Archipelago | 62 |
| Temperature above 40, or above 30 with water below 30% | Desert if water below 50%, else Tropical | 282 Desert |
| Temperature above 30 with water 50% or more | Tropical | 345 in all |
| Thin pressure | Highlands | 213 |
| Water below 40% | Grassland | 297 |
| Otherwise | Valley | 490 |

The Arctic, Tropical and Grassland thresholds were widened on November 4, 2026 to halve Valley (from 964 systems) and spread its worlds across those three biomes.

Systems of 4,000,000,000 people or more (116) are also Urban.

## Mission opposition

A mission's enemy pilots are unnamed, called by rank and number ("Lieutenant 2"). Since December 6, 2026 each has its own Gunnery, Piloting, Sensors and Grit, rolled when the offer is posted the way a new MechWarrior's are, around an average that rises with reputation (see [Enemy pilots](design.md#challenge-rating-confirmed-november-13-2026)). Their rank is the one their skill points make, as a MechWarrior's is, Private to Captain; Privates and Privates First Class fight as Corporals (see [enemy tactics](combat-design.md#enemy-tactics-confirmed-november-27-2026)).

| Value | Setting (`MissionTuning`) |
| --- | --- |
| Average skill points, no reputation → cap | 12 → 40 (`MinEnemyPoints`, `MaxEnemyPoints`) |
| Roll start below the average | 4 (`EnemyPointHeadStart`); points cap 60 |
| Difficulty weight by rank | Private 0.6 · Private First Class 0.7 · Corporal 0.8 · Sergeant 1.0 · Lieutenant 1.25 · Captain 1.5 (`RankMultiplier`) |

Offers saved before then keep their ranks, and their pilots have the same rating in every skill by rank (`MissionTuning.EnemySkill`; former names Green, Regular, Veteran and Elite still load as Corporal to Captain):

| Rank | Skill |
| --- | --- |
| Private | 7 (Untrained) |
| Private First Class | 6 (Green) |
| Corporal | 5 (Regular) |
| Sergeant | 4 (Veteran) |
| Lieutenant | 3 (Elite) |
| Captain | 2 (Legendary) |

Their mechs are stock designs, undamaged with full ammunition.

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

Weapons start ready; cooldowns progress only during unpaused simulation time, including thermal shutdown. Armor, structure and weapon damage are counted in tenths of a stock point, so the catalog holds stock values × 10: a medium laser deals 50, a Firestarter's center torso has 130 armor, 60 rear armor and 110 structure, and every head has 30 structure. The machine gun is cut to half a stock point, 5 per burst. The catalog holds each weapon's stock minimum and longest range, and combat converts both at 90 metres per stock point; weapon inspection shows effective ranges in metres. A medium laser's maximum range is therefore 810 metres. PPC minimum range is 270 metres and LRM minimum range is 540. Both sides use the same multiplier for targeting, firing, hit chance and terrain firing-position searches. Each missile of an LRM or SRM salvo rolls its own hit and location and deals its per-missile damage, 10 for LRMs and 20 for SRMs. Each successful flamer hit deals its ordinary damage and adds 2 target heat, including through armor. Misses add no target heat. Each discharge of an ammunition-fed weapon spends one shot from the emptiest intact compatible bin; stock bins hold 200 (machine gun), 45 (AC/2), 20 (AC/5), 10 (AC/10) and 5 (AC/20) shots per ton.

Laser damage falls off with range (`CombatRules.LaserRangeDamage`): `damage × (1 − 0.5 × distance / maximum)`, rounded to whole tenths with halves up, so a medium laser deals 50 at no distance, 38 at 405 m and 25 at its 810 m maximum. `CombatWeapon.DamageAt` gives every other weapon its full damage. Lasers split that damage across a one-second burn: half (rounded up) at discharge, the remainder 0.5 seconds later. At point-blank range, small 15 + 15, medium 25 + 25, large and ER large 40 + 40. If the target moved, turned or twisted its torso during the step it was struck, the second location is rolled at discharge, weighted by the hit-location table below among these neighbors; otherwise the remainder lands on the struck location:

| Struck location | Adjacent locations |
| --- | --- |
| Head | Center torso |
| Center torso | Head, left torso, right torso, left leg, right leg |
| Left / right torso | Center torso, same-side arm, same-side leg |
| Left / right arm | Same-side torso |
| Left / right leg | Center torso, same-side torso |

Effect sizes in this section (shell, bullet, beam, bolt, burst, blast, scorch, spark and fireball radii and lengths, debris and scatter offsets, missile skitter and miss offsets, particle sizes, speeds and forces) are authored at the old 15-metre model unit and multiplied in play by the body scale 7/30 (`CombatRules.BodyScale`), so they keep their size relative to the mechs: an AC/20 explosion reaches 4.2 metres and a destroyed location's fireball 8.75 metres. Flight speeds, ranges and times are not scaled.

Autocannon shells fly at 1,800 metres per second, so flight time is planar distance / 1,800: about 0.45 seconds at the AC/20's 810-metre maximum range and 1.2 seconds at the AC/2's 2,160. Impact is applied in the first 0.05-second step at or after that time.

| Caliber | Shell radius | Explosion radius | Explosion duration |
| --- | --- | --- | --- |
| AC/2 | 0.9 m | 4.5 m | 0.3 s |
| AC/5 | 1.2 m | 7.5 m | 0.4 s |
| AC/10 | 1.5 m | 12 m | 0.5 s |
| AC/20 | 1.95 m | 18 m | 0.6 s |

A machine gun burst lasts 1 second. Bullets fly at 3,600 metres per second, so the damage lands 0.075 seconds after discharge at the 270-metre maximum range, in the first 0.05-second step at or after that time. The burst shows 15 rounds, one every 1/15 second, each randomly bright yellow (1, 0.9, 0.3) or orange (1, 0.55, 0.1). A round is an additive streak 0.3 metres in radius, a third of the AC/2 shell's, and up to 6 metres long, trailing its head back toward the muzzle; hit rounds take the discharge's flight time. Each round re-lights a 1.2-metre muzzle flash that fades over 0.04 seconds. Hit rounds land within ±2.25 metres on each axis of the struck location's center and spark in a 0.75-metre white-yellow (1, 1, 0.75) flash that fades over 0.08 seconds. Missed rounds aim within ±6.75 metres of the miss point and fade over 0.1 seconds 300 metres beyond maximum range. Visual scatter and colors are seeded by the discharge and never touch simulation draws.

PPC bolts fly at one constant speed per weapon, the speed that reaches its maximum range in 0.4 seconds: 4050 metres per second for the stock PPC's 1620-metre maximum range, so a target at 540 metres is struck after 0.133 seconds. A miss flies on at the same speed. Splash is half the damage rounded down, 50 for the stock PPC, rolled in 10-point chunks (any remainder last), each uniformly among the adjacent locations except the head, so every hit deals 100 + 50 in total. Electro-interference adds +2 to the target's own target numbers for 5 seconds, restarting on each further hit. Every part uses bluish violet (0.6, 0.4, 1). The beam has a 0.3-metre halo with a core at 40% blended halfway to white; it holds for 0.4 seconds, past the bolt's landing at any range, and fades out by 0.5 seconds. The bolt is a 2.7-metre violet glow around a core of half that, white tinted 30% violet. The burst lasts 0.8 seconds: a violet glow swells from 5.4 to 13.5 metres at 80% opacity, fading linearly; a violet-tinted white flash reaches 6.75 metres over its first 30%. Six radial arcs reach about 15–23 metres, plus one arc per location the splash reached; each is three jagged segments, blended 60% toward white, re-randomized every 0.06 seconds.

LRM flight time is planar distance / 525 metres per second: about 1.03 seconds at the 540-metre minimum range and 3.6 seconds at the 1,890-metre maximum range. SRMs launch at 168 metres per second and accelerate steadily at about 462 metres/s², calibrated so the 810-metre maximum range takes as long as an LRM over that distance, about 1.54 seconds; flight time is `(−168 + √(168² + 2 · acceleration · distance)) / acceleration`, about 0.78 seconds at 270 metres. Indirect fire adds +1 to the target number. A salvo ripples out over 0.25 seconds (or 40% of the flight, if shorter), and each missile's flight is shortened to land on the impact step. Each missile accelerates steadily over its own launch-to-arrival window: an LRM leaves at 40% of its average speed and dives in at 160%, reaching its apex after about 64% of the flight; an SRM follows its launch speed and acceleration, including misses out to their ground point. SRMs fly flat. A direct LRM arc peaks at 15% of the planar range; an indirect arc peaks at 35% or high enough to pass blocking terrain by 90 metres, up to the full range. Each missile's skitter is two lateral and two vertical sine waves of 1.5–4 cycles per flight, with amplitude 5.6–11.25 metres; it builds over the first quarter of the path and fades to zero over the last fifth. The flame trail spans the last 0.04 seconds of flight, so it lengthens as a missile speeds up. It is additive and runs from white at the missile through yellow (1, 0.9, 0.2) at its middle to orange (1, 0.45, 0.05) at the tail, its opacity fading linearly to zero at the tail. Each impact bursts to 3.75 metres over 0.3 seconds. Missed missiles land 15–37.5 metres beside and 15–45 metres beyond their rolled location.

The muzzle flash lasts 0.1 seconds. The bullet is a capsule of brass yellow (1, 0.85, 0.3), one shell diameter wide and five shell radii long, with no trail. Each fireball's white core swells to 45% of the explosion radius over the first 40% of its duration while fading out.

A destroyed location's explosion lasts 1.1 seconds. Its white flash reaches 18.75 metres over the first quarter; the orange fireball swells from 11.25 to 37.5 metres, fading as 1 − t²; the dark-red bloom swells from 18.75 to 45 metres at 60% opacity, fading linearly. Five yellow debris blobs fly 45–67.5 metres outward and upward on directions seeded from the shot, shrinking from 4.5 to 2.25 metres. Misses fly on up to 300 metres beyond maximum range from the muzzle before fading over 0.1 seconds.

Critical-hit effects. An ammunition explosion's fireball radius is 20 + damage ÷ 25 metres, clamped to 25–60 (44 metres for 600 damage). Over 1.4 seconds its white flash reaches 55% of that radius in the first fifth; a yellow-white cook-off flash starts at 0.15 seconds and reaches 75% over the next quarter; the orange fireball swells from 30% to the full radius, fading as 1 − t²; the dark-red bloom swells from 50% to 125% at 60% opacity. 48 fragments burst at once at 1.3–2.1 radii per second within 60° of vertical, with gravity of 1.2 radii/s² and drag, living 2 seconds and shrinking to 40% from 15% of the radius, white through yellow to fading orange. The smoke plume emits 40 particles per 3-second lifetime for 4 seconds, rising at 12–22 m/s and swelling from 8 to 30 metres. 24 embers per 0.8-second lifetime rise from it for the first 2 seconds. A damaged system flashes to 4 metres for 0.3 seconds with 10 sparks living 0.45 seconds. A destroyed item or critically damaged system flashes to 7 metres with a small fireball for 0.5 seconds, 20 sparks, and a light grey puff emitted for 0.5 seconds whose particles live 1.5 seconds.

The extra location roll is drawn only for laser hits on a target in motion. Beam halo radii are 0.3 (small), 0.6 (medium) and 0.9 (large and ER large) metres, with a core at 40% of the halo. Halos are pure red (small), pure green (medium) and deep blue (large and ER large); the core blends that color 30% toward white so additive beams keep their color. The beam reaches full length 0.1 seconds after discharge, sweeps linearly from the first location to the second over the 1-second burn (holding still when they are the same) and fades over 0.15 seconds after the burn. A miss is solid to maximum range, then its halo and core fade linearly to invisible at 1.5 × maximum range from the muzzle: small 270 → 405 m, medium 810 → 1215 m, large 1350 → 2025 m, ER large 1710 → 2565 m. Terrain and rocks cut a miss short. Where it strikes, a charcoal (0.08, 0.06, 0.05) scorch disc of six times the halo radius (1.8, 3.6 and 5.4 metres) lies 0.3 metres above the surface, with a radial falloff from 85% opacity at its center to transparent at its rim. On a rock face it faces back along the beam. It holds full strength while the beam burns, then fades linearly over 5 seconds. A side's defeat starts a 3-second wind-down before the outcome.

A shot's target number is the sum:

`Gunnery + 3 (real-time aim modifier) + range + minimum-range penalty + attacker movement + target evasiveness + vegetation + attacker heat (+ 1 indirect) (+ 2 electro-interference)`

Values are exact, with no rounding before the hit chance; readouts round to one decimal. The chance of target number *t* follows the bell curve of 2d6 (`CombatRules.RollChance`): `(13 − t)(14 − t) / 72` from 7 up and `1 − (t − 1)(t − 2) / 72` below, 100% at 2 or less and 0 at 13 or more. At whole numbers these are the odds of rolling *t* or more on 2d6: 8 is 41.7%, 8.4 is 35.8%, 9 is 27.8%, 12 is 2.8% and 12.9 is 0.2%.

- Range: `share × 4 × (distance − clear) / (maximum − clear)`, where clear is the scaled minimum range, or 50 m without one; 0 at or inside it, and no shots beyond maximum range. The share (`CombatRules.RangeModifierShare`) is 0.5 for lasers, 0 for LRMs and 1 for every other weapon, PPCs and SRMs included.
- Minimum range: `3 × (scaled minimum − distance) / scaled minimum` when inside minimum.
- Attacker heat: `4 × (heat − 20) / 40` between 20 and 60; see [Heat](#heat).
- Vegetation contributes 0.25 for each standing tree within 5 m of the line of fire, between shooter and target: in full within 30 m of the target, falling linearly to a quarter at the shooter; fractional, capped at +2 (`BattlefieldTerrain.VegetationModifier`). Fallen trees count for nothing. Indirect LRM fire counts the spotter's line to the target instead. It does not block detection or reduce damage.
- A stationary attacker contributes −1, where stationary means not having moved in the current step. A moving one contributes `speed / walk` up to its walk, then `1 + (speed − walk) / (run − walk)` up to +2 at its run and above. In reverse it contributes `2 × speed / walk`, up to +2. Speed is actual; walk and run are its limits after damage, heat and the terrain's speed factor where it stands (`CombatUnit.ShooterMovementModifier`). Movement heat and the gauge's gait keep judging by the walk before heat and terrain.
- A target contributes its [evasiveness](evasiveness.md), 0 to +6: its speed averaged over the last 5 seconds, +1 per 50 km/h up to +3, plus its jank, +1 per 69.4 m it strays from where its speed and heading 5 seconds earlier predicted, up to +3, with an airborne target's +1 inside that cap (`CombatUnit.Evasiveness`). Heat, damage, water and roads count through the speed they leave.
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
| Target's hit difficulty | An airborne target adds 1 to its jank evasiveness, before the cap of 3, and its speed for [evasiveness](evasiveness.md) is distance / flight time toward the landing point, the same throughout the flight: 31 km/h for a 15 m jump, 72 km/h for 45 m, 108 km/h for 90 m and 154 km/h for 225 m |

Landing points are searched from the clamped click outward along a golden-angle spiral in 4.5 m rings, up to 160 candidates within range; a candidate must be passable and reach a navigation point. Enemy AI jumps toward its movement goal, capped at range, when the goal is at least 60 m away and either its waypoint route is at least 1.5 times the straight distance, its last route search found no route leading on, or it has detected but cannot see its Attack target. A fleeing mech does not jump.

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

Both stay at their heat-60 values above it, which only a mech in flight reaches. Cool, Warm (from 20) and Hot (from 40) are labels and colours, without rules of their own. Heat reduces walking and running limits without changing the underlying acceleration, braking or turn-rate tuning. Thermal shutdown is latched until heat falls below 20 (an airborne unit latches it on landing instead of in flight), then restarts automatically without another timer. It stops travel, leg/torso turning, firing and sensor contribution. The unit remains targetable, solid, alive for victory checks, and editable. Orders, Follow relationships, weapon settings and the heat limit survive shutdown. Excess flamer heat extends cooling time; multiple successful hits stack without a special cap.

The heat limit is a whole number from 0 to 60 (`CombatRules.DefaultHeatLimit` 20, `MaxHeatLimit` 60). Ready, enabled, usable weapons with valid firing arcs, targets and a hit chance above zero are ordered by expected damage per heat, highest first: expected damage is damage at the current range (`CombatWeapon.DamageAt`) × current hit chance, divided by the weapon's heat. Weapons that generate no heat (machine guns) have no ratio and come before all others, by expected damage. Ties go to higher expected damage, then mount order, including rear mounts. Each is checked in turn. A weapon that generates no heat always fires, whatever the heat, short of thermal shutdown. Any other fires if the running heat (current heat plus the heat of weapons already fired this step) is at or below the limit; once the running heat passes the limit, the rest of the heat-generating weapons wait. A weapon skipped for an emptied shared ammunition bin adds no heat. The running total decides only who may fire: hit chances use the heat penalty from the start of the step, and firing heat is applied after every discharge. Rolls follow the check order. Held weapons keep their cooldown ready; friendly readouts say "Too Hot!", and enemy readouts say Ready. Above the limit only weapons that generate no heat fire. Both sides use the same rules; enemies keep the default limit.

The stock total includes internal sinks. Explicit Heat Sink component entries publish their grouped contribution as `HeatSinkCount`, independently of critical-slot count; existing single-sink groups retain the previous contribution equal to their Slots count. Remove the whole group's contribution when its component is Destroyed or its mounting location is lost, including attached arm loss; do not subtract it twice. A Damaged sink item cools at half its rate, rounded down, so a damaged double sink cools like a single one. The unlisted internal remainder survives while the mech survives. Mauler's 11 internal double sinks remove 2.2 heat per second. A damaged engine adds heat while the mech runs (see [critical hits](#critical-hits)).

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

The "At heat" columns are ambient exchange only, before sinks. Ten single sinks shed 1 heat/s at 100%, 1.5 in the Arctic and 0.25 on Lunar; in the Volcanic biome they shed 0.8, just above the 0.6 ambient pull at heat 0. In the Valley an idle mech without sinks settles at 20 heat, one with a single sink at 10, and one with two or more sinks at 0. The numbers are provisional.

Friendly ground labels show a 30-pixel heat bar (full at the shutdown threshold) under the callsign, and every paperdoll shows a heat bar on the same scale, with ticks at 20 and 40 and a yellow/orange/red fill by band; the friendly unit card's tooltip shows heat band, heat limit, heat's effect on speed and aim, sink cooling × efficiency, and ambient temperature with its current exchange (Mission Details shows the biome's ambient temperature and cooling efficiency). The sidebar heat-limit handle applies to selected units including thermal shutdowns, with a Mixed group readout when appropriate. Exact enemy heat and cooling appear only at Detailed contact tier and disappear when that tier is lost. Water provides no cooling bonus. Heat damage, heat-triggered ammunition explosions and manual venting remain deferred.

Five-to-ten minutes remains a provisional ordinary-engagement target. With the expanded ranges and default heat limits, the seeded flat-ground mixed-lance check finishes in 451 simulated seconds; one-on-one Jenner, Griffin and Awesome checks finish in 157, 305 and 307 seconds (328, 167, 258 and 304 before [heat capacity doubled](combat-design.md#heat-buildup-and-dissipation-confirmed-october-29-2026)). The seeded natural-terrain (Valley) mixed-lance check, with enemy AI jumping, finishes in 474 seconds (604 before). These seeded results are repeatable comparisons, not guarantees for every fight. One-on-one light-mech fights can finish substantially sooner than lance battles.

## Critical hits

The rules are in [combat design](combat-design.md#critical-hits-confirmed-november-14-2026); the values live in `CombatRules` (`Scripts/CriticalHits.cs`). Critical rolls draw from their own random stream, seeded from the battle's seed, so hit and location rolls are unchanged by them.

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

The rules are in [combat design](combat-design.md#knockdowns-confirmed-november-15-2026); the values live in `CombatRules` (`Scripts/Knockdowns.cs`). Piloting rolls draw from their own random stream, seeded from the battle's seed, so hit, location and critical rolls are unchanged by them.

| Value | Default |
| --- | --- |
| Window | 1 second |
| Check | counted damage above 20% of tonnage (2 × tonnage in tenths) |
| Damage penalty | +1 per further 10% of tonnage, rounded down |
| Gyro, per level | +3 |
| Hip | +2 |
| Upper or lower leg or foot actuator | +1 each |
| Lost leg | +5 each |
| Stand-up time | MechWarrior's Piloting, in seconds |
| Fall animation | 0.6 s, easing in, forward about the feet |
| Rise animation | last 2 s of the stand-up time (all of it if shorter) |
| Rise keys (share of the rise) | arms braced 14%, kneeling 38% (torso 48° forward), crouching 68% (torso 18° forward), standing 100% |

A Griffin (55 t) checks above 110 damage: an AC/20 hit (200) makes the check at +1, so a Piloting 4 MechWarrior needs 5+ and falls 1 time in 6.

## Stress and nerve checks

The rules are in [combat design](combat-design.md#stress-surrender-and-ejection-confirmed-november-20-2026); the values live in `CombatRules` (`Scripts/Stress.cs`). Nerve rolls and clock offsets draw from their own random stream, seeded from the battle's seed.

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

## Enemy tactics

The [enemy tactics](combat-design.md#enemy-tactics-confirmed-november-27-2026) use these starting values, in `CombatRules` (`Scripts/EnemyTactics.cs`).

| Value | Setting |
|---|---|
| Enemy lances | Up to 4 mechs; as few lances as hold the force, dealt heaviest first |
| Decisions | Every 0.5 s in contact, and at once on first contact; movement goals, kept range included, are worked out only then |
| Target score | 100 base, +60 in reach, +40 × rank factor for the focus, +10 per mate in reach, +40 × visible damage share, +20 down or shut down, +0.1 per ton, −4 per 100 m; never below 1 |
| Target switching | Kept at least 8 s; replaced only by a target scoring 1.25 times as much |
| Covering a mate | +60 to whoever hit a mate pulling back in the last 5 s; a switch onto it needs only a higher score, with no hold |
| In range | Within 150 m of the preferred distance |
| Strafing | Aims 80 m ahead along the circle at the preferred distance; reverses after 10–20 s, or when the goal it can reach lies more than 40 m off |
| Standing still | Beyond every visible enemy's longest stock weapon range plus 60 m |
| Under fire | Shot at within the last 5 s |
| Spacing | Movement goals at least 60 m from mates |
| Advance | Out of contact, the anchor's lane on the centre line: 10% of its x position as the advance begins, mechs 100 m apart |
| Separated | Over 300 m from the anchor with no mate within 300 m; regrouping runs to 100 m from the anchor and ends within 150 m |
| Joining | The last fighting mech of a group joins another whose anchor stands within 1,000 m |
| Pull-back | 200 m behind the group's front; damage window 15 s; return after 20 s back without a hit |
| Routing | Lost a location, or armor plus structure at half stock or less; Panicked pilots rout at 1.5 |
| Route searches | A unit that found no route, or none leading on, searches again after 1 s; a route is replanned at most every 0.5 s; at most 2 searches per 0.05 s step |
| Fire support | LRMs give at least 50% of a full forward volley's damage; in contact its goals stay 100 m farther from the focus than the anchor; in the advance it heads 100 m short of the lane and crawls at 10 km/h until 100 m behind the anchor |
| Scout | 35 t or less with a run of at least 97 km/h; in the advance it heads 600 m beyond the lane at its own walk, crawling at 10 km/h while 600 m or more ahead of the anchor |
| Heat limit | 12 pulling back or fleeing; 28 as the last of a group of several, or with the focus seen in detail showing a location stripped of armor; otherwise 20. Walks when hot at its limit or 20, whichever is higher |
| Ammo economy | 0; 4 once the most-spent ammunition kind feeding a usable weapon is below half its full load; 8 below a fifth |

| Rank | Focus factor | Pull-back damage share | Pulls back when | Strafes | Rout ratio |
|---|---|---|---|---|---|
| Corporal (or below) | 0.25 | 35% | Panicked | No | 2.0 |
| Sergeant | 0.5 | 30% | Stressed | Yes | 2.5 |
| Lieutenant | 1 | 25% | Stressed | Yes | 3.0 |
| Captain | 1.25 | 20% | Stressed | Yes | 3.5 |


## Skill gain lottery

After a mission each surviving MechWarrior gets one [skill gain check](design.md#skill-growth-confirmed-november-24-2026) on a skill drawn by lottery. A skill's score is the sum of its uses, each times its weight; the weight is 1 ÷ the use's average per pilot in a mission battle (½ ÷ the average where a skill has two kinds of use), so each skill averages a score of about 1 (`SkillGrowth`):

| Skill | Use | Average per pilot | Weight |
| --- | --- | --- | --- |
| Gunnery | Hit landed (an LRM salvo once) | 17 | 1/17 |
| Piloting | Piloting check made | 0.28 | 0.5/0.28 |
| Piloting | 100 m moved while the side identifies an enemy | 24.5 | 0.5/24.5 |
| Sensors | Enemy first identified for the side | 1.0 | 0.5/1.0 |
| Sensors | 10 s as the only friendly identifying an enemy a friendly aims at | 4.0 | 0.5/4.0 |
| Grit | Nerve check of 12 or more | 61 | 1/61 |

The averages were measured on November 24, 2026 over 30 simulated lance battles (three mixed lances of four against randomized opposition on varied biomes, each friendly attacking the nearest enemy it can see; about 12 minutes of battle time on average). In the same battles a pilot averaged 0.18 kills, 0.18 Piloting checks passed, 0.9 defeated enemies they had first identified, and 3.2 extra Grit checks; most of those come from Panicked pilots holding on, check after check, so a pilot who panics usually banks a Grit success. Re-measure with `dotnet test --project Tests.Unit --filter "FullyQualifiedName~SkillUseRates" --explicit only --output Detailed` (`Tests/SkillUseMeasure.cs`, about ten minutes), and **revisit the weights whenever a new kind of skill check is added**.

## Calculation reuse

Navigation stores immutable per-edge movement costs alongside the terrain's connectivity graph. A* rents its cost and predecessor buffers per query and returns independent waypoint lists; concurrent queries share no writable search state. Firing-position searches limit candidates to the weapon-range bounding box and reuse a pooled sorting buffer. Equal scores still favor the original row-major node order.

The weapon sidebar evaluates each distinct main/rear target pair's heat volley once per refresh, sharing it across weapon statuses. Preview-only targets retain the existing mount-specific fallback. Results are discarded after that refresh so paused edits, cooldowns, contacts, heat and damage are reflected immediately; previews never consume random draws.

The terrain and heat checks cover stable route/firing choices, concurrent searches, allocation budgets, batched status equivalence and unchanged firing events. Allocation checks warm the buffer pools first and avoid wall-clock timing assertions.

## Interaction defaults

- Enter a terrain seed or use New terrain before launching; the chosen seed reproduces terrain only.
- Preselect the current eligible hangar mech, otherwise the first eligible mech. Choose one to four; unavailable entries explain why. Assignments remain in the hangar.
- Click / drag selects friendlies; Shift adds or removes selection. Right-click ground moves, a detected enemy attacks, or a friendly becomes the Follow leader. Orders issue on release only if the pointer stays within five screen pixels of its press position; small accidental movements still count as a click. Last-known markers are stationary ground destinations.
- Every mech click and hover shares one camera ray against the visible animated model bounds, padded by 0.08 local units. These envelopes include limb gaps, follow facing and zoom, and shrink with lost limbs. The nearest envelope wins overlaps regardless of allegiance, with terrain blocking hidden portions. Hover adds 1.3 pixels to the team outline and blends its color halfway to white, while retaining the gold selection ring. UI overlays, menus, drags and lost contacts suppress hover.
- Follow uses normal pathfinding to keep about 90 metres from its leader, choosing nearby free space when another follower occupies its approach. It waits when close enough and resumes when the leader moves. The clicked leader keeps its own order if selected; disabled or destroyed leaders cause followers to Hold. Movement, firing settings and priority targets are retained.
- Set priority target arms a separate right-click action; priority alone never causes pursuit. Friendly clicks keep that mode armed and issue no Follow, and Alt/Ctrl modifiers change no movement mode. Stop (Z) clears the active order while preserving priority.
- Alt+right-click sets the walking and Ctrl+right-click the running speed as the desired speed before issuing the ordinary order; Ctrl wins if both are held. X/C set the walking/running speed and F toggles Hold fire, for active selected units, with battlefield focus only.
- Group order, movement, firing, priority and distance edits affect active selected units. Weapon controls and the paperdoll show the primary unit. Unselected mode buttons indicate mixed settings; mixed distances have a tooltip.
- Space pauses with battlefield focus; the pause button always works. WASD/arrows pan across the ground relative to camera facing, starting and stopping immediately with normalized diagonal speed. Speed is half the orthographic zoom size in metres per second, five times that while Shift is held. Middle-drag also pans; wheel zoom and Q/E or Shift-middle yaw rotation remain available. Camera controls work paused with battlefield focus, but not while a menu or text field has focus.
- Right-drag orbits the center-view ground intersection. Rotation starts only after moving more than twelve screen pixels from the press position; threshold movement is discarded to avoid a jump. A drag never issues an order, even if it returns to its start. Sensitivity is 0.25° per screen pixel without smoothing: upward drag raises the camera, rightward drag orbits clockwise from above. Elevation is limited to 15°–85° downward. WASD can translate the orbit point during rotation; the point stays within the arena bounds.
- Shoulder view (T) has a 65° vertical field of view and looks 6° down. From a point at 95% of the mech's height, the camera stands 1.25 mech heights behind, 0.45 to the right and 0.15 up. The wheel scales the distance behind from 0.7 to 4 times. The view closes on the torso's heading at a rate of 5 per second, paused or not. Right-drag looks around at the same 0.25° per pixel, from 35° up to 60° down. The camera keeps 2 m from ground, rocks and buildings, rising by up to 45% of the mech's height as it is pulled in. Sight lines use the sight check's 5.25 m eye height plus any jump altitude.
- The cursor is hidden and captured during right-drag, allowing continuous rotation at window edges. Release restores its mode and press position. Menus, loss of window or battlefield focus, and leaving battle cancel the gesture and release capture. Home restores arena center, default elevation (~49°), zero yaw and orthographic size 6,600 metres; zoom ranges from 180 to 8,400. A new deployment starts at ground focus (0, 1,320), default elevation, zero yaw and size 1,500.
- Escape suspends combat. Resume restores the preceding running/paused state. End Simulation shows an ended damage summary; results return to the original hangar selection and tab.
- Enemy inspection at full range reveals only the chassis model. Within half range it also shows exact armor, rear armor, internals and effective equipment condition/availability. The side shares its best current observation; live details disappear when all close observers lose them. Physical damage remains visible.
- Inspection retains the friendly command selection and draws separate unions of target-specific identification (blue) and detailed-status (gold) ranges for all selected active mechs. Otherwise show the union of 100-ton identification ranges and label the 20–100-ton detection span. Only exposed outlines are drawn: no fill or internal overlap arcs; separated regions and uncovered holes remain. Disabled/destroyed mechs contribute no ranges. Multiple active contributors use “Selected mechs” with minimum–maximum ranges for each displayed tier; one active contributor keeps the single-mech readout. Terrain can block contacts within these boundaries; detection remains shared by the entire side independently of selection.
- Pilot skills are rated 2–7, from Legendary to Untrained. Since November 24, 2026 MechWarriors are generated, buying skills from Untrained with rolled points (see [Generated MechWarriors](design.md#generated-mechwarriors-confirmed-november-24-2026)), so any MechWarrior may have Untrained skills. Every formula takes a 7 as one step worse than 6; detection radius extends past 6 up to Untrained plus the panic penalty. No allocation screen is added; skills [grow with use](design.md#skill-growth-confirmed-november-24-2026) after missions.
- Procedural 3D mech stand-ins have faction colors, facing indicators, selection/priority rings, order lines and shot/hit effects. Selected mechs show team-colored ground lines for leg facing and longer gold lines with tip dots for torso facing; unselected mechs show no facing lines. Weapon arcs and incoming torso armor use those simulation headings.

## Validation

`./scripts/mech test combat-sim` runs the combat and terrain checks, including twist rates/limits, tracking, firing arcs, rear targets, directional damage transfer, heat rates, sink loss, heat-limit check order and running heat, heat penalties, shutdown/restart, flamer stacking and simultaneous heat resolution. Generated small loadouts check that the fired weapons are the longest prefix of the check order within the limit. The `combat-layout` group (also part of `combat-ui`) includes dragging and clicking the heat-limit handle for a group, editing during shutdown and enemy heat masking at both window sizes.

`./scripts/mech test` exercises seeded generation, connected spawns, slope/rock clearance, terrain detours, cover, sight, water movement, generated-map engagements, terrain picking and seed controls alongside the ten acceptance scenarios with deterministic model checks and actual mouse/keyboard input. `./scripts/mech capture` repeats the suite with graphical rendering and saves deployment, combat, minimum-window, menu and report captures in `TestResults/`. Linux checks do not establish native Windows/macOS runtime verification.

## Drop phase

| Value | Default |
| --- | --- |
| Drop zone | The whole edge less 200 m at each end; 200 m to 1,152 m (20% of the arena) in from the edge |
| Edge | Standard battles: random from the terrain seed, the enemy on the opposite edge. Patrols: the start edge |
| Drop site | 100 m radius; centre inside the zone; centres at least 200 m apart |
| Landing | Decided when the drop phase ends: random passable points in the site, on the main connected region, at least 40 m apart, facing into the arena |
| Enemy lances | The opposition in fours, in order, each at a random valid site in the enemy zone |
| Default sites | 300 m apart along the zone, centred, 960 m in from the edge (no drop phase, and Force Start's fallback) |
| Terrain | Lakes, ice, deep water and lava keep out of both zones; the clear band 960 m in from each edge stays connected |

The numbers live in `CombatRules` (`Scripts/Drop.cs`).

## Control zones

| Value | Default |
| --- | --- |
| Radius | 500 m |
| Capture time | 30 s from one end to the other for one leading unit; N leading units take 30 ÷ N s, with no cap |

The numbers live in `CombatRules` (`Scripts/ControlZone.cs`).

## Take and Hold

| Value | Default |
| --- | --- |
| Garrison and each wave | 0.5 × the challenge rating each, standard weight odds (`MissionTuning.GarrisonShare`, `WaveShare`) |
| Waves | 1, 2 or 3, equally likely |
| Objective settlement | 15–25 buildings, centred within 800 m of the arena centre |
| Garrison posts | Random inside 90% of the zone's radius, at least 40 m apart |
| Garrison leash | 250 m beyond the zone's edge |
| Wave timing | 180 s after the previous wave or the capture, or 5 s after no enemy is fighting, whichever is sooner |
| Wave arrival | 1,500 m beyond the zone's edge (2,000 m from the centre), at least 200 m inside the arena's edges |
| Wave lances | Up to four mechs, each lance at a 100 m site within 200 m of the arrival point, mechs at least 40 m apart and from any standing mech |
| Wave approach | Heads for the centre until within 250 m of it |

The numbers live in `CombatRules` (`Scripts/TakeAndHold.cs`).

## Patrols

| Value | Default |
| --- | --- |
| Visit radius | 100 m around the current patrol point |
| Extraction zone | 150 m radius, centred 150 m in from its edge so it touches the edge |
| Start | The drop zone on the start edge; default sites centred at a random point along it, 960 m in |
| Patrol points | At least 400 m from every edge; 800 m from each other, the start and extraction, relaxed by 20% at a time if they cannot fit |
| Clearings | 150 m around each nominal start position, their centre and each patrol point, 200 m around the extraction zone |
| Objectives and the drop zone | Patrol points and the extraction zone lie wholly outside the drop zone; a group post moved into it is pushed 100 m beyond it |
| Group posts | Leg midpoint, moved sideways by up to 300 m; members spiral out from the post at least 29 m apart |
| Reaction to fire | 1 s after the attack resolves: flight time, or at once for a laser |
| Search | Random points within 500 m of the lead, for 30 s after any member comes within 60 m of it or all have stopped near it |

The visiting order tries every order of the patrol points, up to six, and keeps the shortest walking route from the start's centre to the extraction zone. The numbers live in `CombatRules` (`Scripts/Patrol.cs`).
