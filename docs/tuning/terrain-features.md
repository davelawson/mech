# Terrain features

Numerical defaults.

## Natural terrain

| Value | Default |
| --- | --- |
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

| Value | Default |
| --- | --- |
| Trees per biome | About the feature tables' number of trees (1.5 times the trees the old vegetation patches held), of which a share stands alone, spread evenly over open ground: Valley, Tropical, Archipelago and Toxic 15%, Arctic 10%, Highlands 12%, Desert 30%, Grassland 40%. The rest gather in woods where fractal noise (3 octaves) of the biome's wavelength is highest: Valley 900 m, Tropical 800 m, Arctic and Highlands 700 m, Archipelago and Toxic 600 m, Desert 320 m, Grassland 260 m |
| Tree sites | A 12 m grid, each site jittered up to 3 m on each axis, so trunks stand at least 6 m apart. A wood's core fills 45% of its sites (about one tree per 320 m²), thinning to none over 0.14 of noise below its core; the woods' threshold is found so they hold their trees. Tree size 0.8–1.35 of the standard tree |
| Tree clearance | Off roads and decks; off settlement streets to 5 m beyond their paving; 3 m beyond rocks and buildings; 5 m from liquid and river trenches (measured on the 15 m grid); off cliffs and within 10 m of the arena's edge |
| Tree trunks | Radius 0.7 m × the tree's size. A mech on the ground knocks a tree down when its trunk comes within mech radius (2.275 m) of the mech's path |
| Tree impacts | Each tree knocked down takes 30 / tons of the mech's current speed, all of it at 30 tons or less (Locust, Jenner stopped short), 30% at 100 tons (Atlas). A landing knocks down the trees under the mech's feet; a fall or wreck those along its body, 3 model units (10.5 m) ahead of it, mech radius either side |
| Tree fall | A felled tree topples over 1.1 s, about its base, along the mech's direction of travel and away from its path; it rests 85° from upright |
| Vegetation level | Standing trees within 30 m: light from 3, heavy from 8 |
| Route cost | Reaching a navigation point costs 1 + 0.5 per tree standing within 10.65 m of it at the battle's start |
