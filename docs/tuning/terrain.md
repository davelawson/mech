# Terrain

Numerical defaults.

## Natural terrain

Terrain is an immutable, seeded heightfield shared by combat, navigation, rendering and mouse picking. Ground positions remain continuous X/Z; elevation comes from the same triangulated heightfield, sampled every 30 metres, used by the mesh. Combat randomness has a separate seed. Deployment shows an editable signed 32-bit terrain seed, a New terrain button and a Biome picker; the battlefield, pause menu and results retain the seed and biome.

| Value | Default |
| --- | --- |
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
| Steepness limit | Gradient 0.65 (about 33°), tested on the whole heightfield triangle under the mech's centre and under four points at mech radius, so steep ground blocks in triangles, never in slivers |
| Slope speed factor | Divide terrain speed by 1 + local gradient, from height differences a quarter cell (3.75 m) either side |
| Solid clearance | Rock radius, or each building block's footprint, + mech radius + 1.5 metres. A raised block (a canopy, a tank on legs, a stilt house) blocks sight and fire only from its base up, but movement all the way down |
| Steep clearance | Mech radius + 1 metres from any heightfield triangle steeper than 0.65; gentle ground that steep ground encloses away from every navigation point counts as steep |
| Detection / firing height | 5.25 metres (1.5 model units) above the ground at each endpoint |
| Vegetation hit modifier | 0.25 per standing tree whose trunk lies within 5 m of the line of fire, between shooter and target, at full weight within 30 m of the target and falling linearly to a quarter at the shooter; fractional, capped at +2 |
| Navigation | Eight-neighbor 15-metre grid (also the heightfield's), continuous segment clearance checks every 3.75 metres (a quarter cell) |
| Sight checks | Every 6 metres along the elevated sight ray; rocks use ray/cylinder and buildings ray/box intersection |

Generation permits unrestricted asymmetry while reserving clear spawn bands and a clear central rendezvous: relief fades to flat within 400 metres of them, though a river trench may cross them. Lakes keep 150 metres from spawns and settlements, and other features 60 metres from spawns and 60 metres from buildings and settlement streets; rocks also keep 30 metres from liquid and river trenches. Trees follow their own clearance and may stand in the spawn bands. Buildings whose footprint reaches liquid or a river trench are left out. Generation validates paths between all possible spawn slots and the center, retries disconnected candidates, and requires every rock kind, trees in a forested biome and a lake of its biome's kind. It also retries, rarely, a battlefield with a river whose surface rises downstream, a lake not level or not held by its hollow, or a road across deep water or lava off a bridge. Patch placement avoids overlapping patches. A point's liquid surface interpolates over the same triangles as the ground, so shorelines follow the ground's contour. Hand-built test terrain may still use cosine hills. The 15-metre navigation and heightfield grid is 385 × 385.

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

## Rock formations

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
