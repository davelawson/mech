# Terrain

Unimplemented ideas and known issues.

## Map Generation

- It seems like roads going over bridges make for problems.  Don't have the road itself go over the bridge, but just meat it at either end, and give the bridge a speed boost equivalent to the road.

- Bridge decks are plain concrete with no road markings. Carry the asphalt and the yellow lines across them.

- Asphalt is the same in every biome. Consider a dustier tint in the desert and a paler one on the moon, keeping the markings.

- Cliff bands around the cleared drop zones and rendezvous follow those areas' straight edges, so from above they form rectangular rings. Vary the clear areas' edges so the cliffs around them look natural.

- Where a scarp is only a cell or two wide, faint streaks of grass colour show on the rock face.

- Vegetation level (none/light/heavy) should affect sensors and detection: decide whose level counts, how much range it costs, and how players read it.

- Weapons fire (missiles, autocannon, explosions) could knock trees down.

- Routes ignore woods on a clear straight line; consider making route straightening weigh trees so mechs skirt woods when a clearing is close.

- Trees felled by undetected enemies topple visibly and audibly; decide whether to hide them.

- The ground and minimap woodland shade doesn't update as trees fall.

- Add a proper tree crack-and-crash sound (it currently reuses the ground-impact clips).

- Other flora besides trees (grass, low scrub) as additional vegetation. Shrubs, cacti and fungi are drawn as tree types, so each still counts as a full tree for cover, slowdown and felling.

- Felling looks the same for every tree type: dead snags and cacti burst leaves like a broadleaf.

- Ledges filled in as cliff still look like gentle ground. Tint them like steep ground so players can see they can't stand there.

- A little stranded ground is left (about 0.05% of passable ground: thin strips along the arena edge and narrow channels). Jumps no longer land there, but a mech sliding along a cliff could still walk in. Consider marking it impassable with a finer check.

- Scatter small boulders around larger rock formations.

- The talus boulders at cliff feet still use the old lump model; draw them with the new boulder and boulder pile formations so they match.

- Gaps in a rock formation are solid to the simulation: under a hoodoo's cap, between a boulder pile's stones, along a split boulder's crack. Sight and fire stop at an invisible cylinder. Consider a per-part solid or a radius-by-height profile.

- Fins and slabs fill only part of their round footprint, so their solid reaches well beyond the visible rock to the sides. Consider an elongated, rotated footprint for them.

- Buildings on a slope stand on plain concrete foundations. Consider steps, retaining walls or stilts on the downhill side for designs that suit them.

- Buildings stand only along streets. Outbuildings in back lots, such as sheds behind farmhouses or tanks behind plant halls, would make farms and industrial sites look more natural.

- Where two settlement streets meet, their ribbons simply overlap. Give street junctions the clean joins roads have.

- The Urban overlay for populous systems could use the new settlements: larger towns with more side streets and more core buildings.
