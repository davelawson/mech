# Terrain

Behavior owner for this topic. Related: [Generation defaults](../tuning/terrain.md) · [Features](../tuning/terrain-features.md) · [Roads/buildings](../tuning/settlements-roads.md) · [Appearance](../ui/battlefield-effects.md).

## Confirmed terrain design

Reproducible asymmetric heightfields, rocks, trees, hills, liquids, settlements and roads share a seed independent of combat rolls. Clear spawn areas and guarantee traversable paths between sides. Rocks/buildings block movement, detection and fire; elevation governs hills without a separate height bonus. [Trees](#trees) provide capped cover and impact slowdown; liquid rules follow below.

Both sides path around solids and seek clear firing positions for blocked Attack orders. Inaccessible Move destinations resolve/display the nearest reachable point. Shared detection does not authorize blocked fire except specified indirect LRMs. Explain blocked fire and vegetation in combat information. [Tuning](../tuning/terrain.md#natural-terrain) owns generation dimensions and checks.

## Biomes

A biome sets climate, heightfield/features and appearance, without changing gravity, Sensors or jumping. [System classification and numerical defaults](../tuning/terrain.md#system-biomes) own the climate mapping.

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

Grow streets along contours from a two-way main street with sharply branching side streets, rather than a grid. Maximum planning grade 15% along/30% across; towns of ten or more buildings must face more than one/two grid directions. Streets have unmarked paving, with width and clearance specified in [generation defaults](../tuning/settlements-roads.md#natural-terrain). Buildings face both sides with varied yards/gaps/lots, at least 15 m from centreline and 2.5 m apart; leave 35 m clear at street ends. Place only on ground varying at most 3 m under the footprint, floor at the highest point and foundation down to the lowest, without levelling. Favour core/landmark buildings centrally and sheds at edges; landmarks appear once, and repeated designs lose weight.

River cuts remove severed streets/descendants and buildings no longer facing a street; surviving crossings use bridges. Validate every finished street as traversable from drop zones and no steeper than a road; retry failed maps. Each building part blocks separately, leaving module/wing gaps open. Raised tanks/canopies/stilt houses permit sight/fire below but no mech passage; their supports remain solid. Visuals extend at most 1 m beyond/above solids.

## Trees

Individual seeded simulation trees have positions/sizes; co-op replicas rebuild the same forest. Trees never block movement, sight, fire or jumps. Most gather in density-field woods with dense cores/thinning edges; others scatter or form copses, without circular boundaries. Tropical is densest, then Valley; Grassland mostly lone/copse trees, Desert sparse, Lunar/Volcanic none. Keep off roads/streets, solids, liquid/trenches, cliffs and arena edges, but allow settlement yards, drop zones and rendezvous. Test terrain may fill legacy circles evenly at core density.

**Felling:** ground movement in any direction knocks down intersecting trunks and immediately loses a mass-dependent share of current speed (light mechs stop, assaults barely slow), regaining it by normal acceleration. Woods have no speed-zone modifier. Landings fell trees underfoot without speed loss; prone/wreck bodies flatten trees along their facing; airborne mechs and weapons touch none. Trees topple away with crashes/leaves/needles, remain inert logs and give no cover/slowdown. Limit concurrent crashes.

**Cover/vegetation:** count standing trunks within 5 m of the shooter-target line; full weight within 30 m of target, linearly falling to ¼ near shooter, fractional total capped +2. Indirect fire uses the best spotter's line. Live nearby standing-tree counts give none/light/heavy vegetation level within 30 m; show only light/heavy in friendly/Detailed-enemy sidebar. The level shrinks a grounded target's [detection signature](targeting.md#sensors-and-pilot-budgets) and affects nothing else. Navigation cost uses initial tree density, favouring clear detours but keeping clear straight routes through woods; never steer around individual trunks.

## Lakes, rivers and the sea

Water, ice and lava conform to the heightfield. **Lakes** flood connected low ground until intended area or spill level, with flat surfaces and unchanged beds unless an irregular bowl is needed. Keep away from drop zones, clear areas and settlements; volcanic pools start in calderas. Only Tropical/Archipelago water deeper than 8 m is impassable; other biomes remain wadeable at any depth. [Combat vehicles](vehicles.md#terrain) cross water by their motive type.

**Sea:** Archipelago uses one level over ~40% of the map, shallow at shores/deep offshore; settlements stay dry. Raise sand bars where needed to connect spawns, rendezvous, clearings and objective settlement.

**Rivers:** biome counts are in [Biomes](#biomes). Flow from higher to lower edges (possibly the same edge), preferring winding low ground/lakes, carving climbable-bank trenches. Bed/surface only fall downstream, cutting gorges through rises; passed lakes take the river's level (lowering if necessary), adjacent hollows fill. Rivers neither cross nor share lakes. Lava rivers breach a caldera flank and end at an edge/pool.

Deep/lava rivers have 2–3 ~120 m fords, shallow water/cooled crust; also ford across spawns/rendezvous/clearings. Shallow/frozen rivers may cross spawn bands unchanged. Rivers may cut settlements, removing trench buildings and lost streets, bridging surviving ones, but never cross a Take and Hold objective. Mission Details counts lakes/rivers and notes sea.

## Roads and bridges

Every biome links settlements by a nearest-neighbour minimum spanning tree plus one loop link, and 1–2 through roads from an edge to the nearest road/settlement. No drop-zone connection is required. Routes favour gentle ground, avoid lakes/edges and cut/fill the bed to passable grades. Roads, streets and decks give 1.25× open-ground speed; pathfinding benefits naturally. Keep solids/trees off paving; adjacent trees still give cover/vegetation. [Road tuning](../tuning/settlements-roads.md#natural-terrain) owns widths, grading and span dimensions.

Bridge water/ice/lava rivers and settlement-street crossings, detouring short distances or sharing nearby spans where possible. Decks permit travel only lengthwise: no climbing from sides or passing beneath; use a ford/bank instead. They are indestructible and transparent to sight/fire; lava spans use basalt piers. Archipelago sea spans reach 1.2 km by shortest crossings; omit links needing longer spans, then add sand bars only for essential areas still disconnected.

**Junctions:** split new roads where they enter/leave existing paving; only open-ground stretches become roads, ending exactly on the receiving centreline. Preserve existing beds and fade cut/fill near streets/buildings. Dark fine-grained asphalt is shared across biomes; roads have dashed yellow centres/solid yellow edges, streets/decks unmarked. Joining paving sinks below the receiving surface; joining lines stop at its edge, through-road near edge breaks at the mouth, far edge/centre continue. Draw roads/streets 1 m above ground. Mission Details shows road length and bridge count.
