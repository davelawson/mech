# Battlefield effects

Presentation contract.

## Movement and damage in the first slice

- Effects start at the mounted weapon's firing marker, cycling launcher tubes. Missing markers use an unclaimed same-kind marker elsewhere (e.g. Crusader torso racks for leg SRMs), else location centre. Hits track struck animated locations; misses pass beside/beyond them. All effects age in simulation time and freeze on pause. Weapon-specific visuals/timing follow below.

## Lasers

Visuals: glowing cylinders with lighter same-colour cores (small red, medium green, large/ER blue), wider with class. Extend to full length over 0.1 s; sweep between locations over the burn, midway when continuation lands, then fade. Stationary hits hold one location, with impact rings as reached. Misses aim beside the initial location, solid to maximum range then fading by 1.5×; ground/hill/rock stops them and receives a dark scorch that follows the burn then fades over 5 s. Shooter destruction removes its beam immediately.

## Autocannons

Visual: short muzzle flash, trail-free glowing yellow bullet sized by caliber, flying nose-first to the moving location. Misses pass beside/beyond and explode on ground/terrain or fade 300 m beyond maximum range. Impact is a fireball with brief white-hot core, size/duration increasing by caliber.

## Machine guns

Visual: continuous tiny yellow/orange tracer streaks, much smaller than AC/2 shells, each with a muzzle flash and its own live muzzle/target positions. Hits scatter near the location and spark without fireballs; misses spray beyond it, vanish on terrain or fade 300 m beyond maximum, without sparks. Destruction, shutdown or gun loss stops new visual rounds; those airborne continue.

## Missile racks

Visual: ripple through tubes with individual flashes, exhaust glow/flame white→yellow→orange. LRMs climb slowly then accelerate into a moderate direct or high terrain-clearing indirect arc; SRMs accelerate flat. Each missile follows a smooth random skitter, strongest mid-flight, converging on its moving location for a small explosion. Misses burst on ground beside/beyond. Visual randomness never consumes simulation draws.

## PPCs

Visual: full-length thin bluish-violet beam holds while a violet bolt races to the moving location, fading just after arrival. Impact flashes violet-white within swelling violet glow, with flickering lightning to splashed location centres. Misses burst on terrain or fade 300 m beyond maximum range. Flicker uses only visual randomness.

## Biomes

**Visuals:** code-built noise-textured ground, biome palette/sky/sun, [rocks](#rock-formations-confirmed-december-7-2026), [trees](../combat/terrain.md#trees), liquids and premade building parts/foundations. Lava glows; deeper water darkens/becomes opaque.

**Cliffs (confirmed December 7, 2026):** Valley, Highlands, Arctic, Tropical, Toxic and Archipelago terrace steep hills into near-level grassy ledges and impassable scarps; other biomes stay smooth. Break all steep and about half moderate slopes, retaining ramps; step levels drift with the terrain. Preserve planned drop zones/rendezvous, settlements, liquid/banks and roads (passes through cliffs). Draw steep ground as dark layered/weathered rock with grass at the lip, visual-only talus off roads/liquid, and dark minimap pixels wherever any sampled ground is cliff. Submerged cliffs retain bed colours.

## Trees

**Appearance:** exact simulation sites/sizes with visual-only shape/orientation/height/tint variation; stands about 150 m across favour one shape, blurred at edges. Standard shapes range from shrubs to ~20 m. Arctic: spruce/fir/snow-fir/tall pine/young fir; Highlands: snowless conifers, occasional birch; Valley: oak/round broadleaf/poplar/birch/fir; Grassland: oak/acacia/poplar/shrub; Desert: palms/saguaro/acacia/scrub; Tropical: jungle giants/palms/broadleaf/undergrowth; Archipelago: palms/broadleaf/shrub; Toxic: fungi/pustules/dead snags. All share trunk/cover/felling rules. Ground/minimap woodland tint uses initial density and does not update on felling; summary counts trees. Leader snapshots send newly felled tree IDs/directions.

<a id="rock-formations-confirmed-december-7-2026"></a>
**Rock formations (confirmed December 7, 2026):** 14 seeded forms, weighted/sized per biome in [tuning](../tuning/terrain.md#rock-formations):

| Kind | Shape |
| --- | --- |
| Boulder / split boulder / pile | Faceted lump / upward-opening crack / 3–4 stones with 1–2 atop |
| Tor / slab / crag | Rounded slab piles / tilted plate with foot stones / 3–5 peaks over apron |
| Mesa / butte | Broad layered cap, cliffs/talus / narrower taller mesa |
| Hoodoo / spires | Pinched capped column, optional neighbours / 3–6 needles |
| Basalt columns / fin / ledge / erratic | Stepped hexagonal columns / jagged blade / rising terraces / perched boulder |

Most are no taller than wide; tall hoodoos/spires are uncommon. Each rock's seed varies outline/lean/parts/facets; stratify mesas, buttes, hoodoos, fins and ledges. Darken bases, lighten sky-facing tops (Arctic snow-white), extend bases into sloping ground. Simulation remains one solid cylinder reaching the formation top: visible cracks/gaps stay solid.

## Jumping visuals

- The model springs from a crouch, tucks its legs through the apex, reaches for the ground and absorbs the landing, with dust where it takes off and lands. Rocket exhaust fires from every location holding jump jets: torso jets from low on the back, angled slightly rearward, and leg jets from the soles. Each plume leaves its nozzle white-hot with shock diamonds, flares and fades through yellow and orange to a dull red tail. Its length follows the thrust (full at takeoff, idling through the apex, braking before touchdown), its width follows the location's working jets, and it flickers out of step with the other plumes. Destroyed jets narrow their plume, and a location whose jets are all destroyed or lost goes dark. Selected details report jump range and whether the jets are ready or recharging.
