# Roster art

Offline asset preparation and provenance.

## Roster artwork

The original roster artwork was generated with the built-in `image_gen.imagegen` tool on October 24, 2026. The prompt manifest includes all 96 portraits added to complete the roster. [Roster art prompts](../roster-art-prompts.json)

- The former `dropship-office-rosters.png` was an edit of the integrated office that added a physical rolodex and an enclosed repair-bay view beyond the porthole. The active missions office retains those additions; the intermediate office images were removed during cleanup.

- `Assets/Roster/hangar-background.png` is an empty maintenance bay with matching olive steel, amber lamps and painted industrial textures.

- `Assets/Roster/{firestarter,jenner,panther,griffin,shadow-hawk,wolverine,catapult,crusader,thunderbolt,awesome,victor,zeus}.png` are individually generated transparent mech illustrations. They are visual interpretations of the chassis, not technical record sheets; the adjacent classic specifications are authoritative.

- `Assets/Roster/` holds 120 individually generated original MechWarrior portraits, named after the authored pilots they were first painted for. The original 24 are 1254 × 1254 PNGs. The other 96 are opaque 512 × 512 PNGs made with the same built-in tool. Since November 24, 2026 MechWarriors are generated, and a portrait is combined with a random name and callsign; `Data/pilots.json` tags each portrait as a man, a woman or either, from its prompt or, for the 12 without a recorded prompt, by eye.

All new textures are imported losslessly with mipmaps. Cutout transparency is preserved. No project asset depends on an image remaining in the generator's output directory.

The new office hotspot rectangles in the existing 1672×940 source coordinate system are: rolodex `(695,552,124,104)` and hangar porthole `(1470,70,202,390)`. The live ready-count readout sits on the rolodex plaque and scales with the same artwork transform.

## Awesome reference redesign (October 25, 2026)

The active `Assets/Roster/awesome.png` (1254 × 1254 RGBA) replaces the original illustration with a detailed 3D-render appearance. The design followed a supplied `Awesome.avif` reference: segmented torso and shoulder armour, upright outer shoulder panels, head dish, articulated legs and round knee guards. The standalone reference was removed during cleanup. The active illustration preserves olive drab, dark steel, muted brass and amber, with restrained wear, a grounded three-quarter stance, three PPCs and a lowered left fist.

Generated with the built-in `image_gen.imagegen` tool using the previous Awesome PNG as the palette/material reference and a lossless PNG decode of the AVIF as the primary design reference. A second built-in edit repaired the framing to include the complete shoulder tips and leave transparent margins. The selected output is copied directly into the active asset path with its alpha intact. Existing lossless import and mipmap settings are retained. The separate runtime 3D mech model is unaffected by this raster artwork replacement.

Initial generation prompt:

```text
Use case: sketch-to-render.
Asset type: replacement production BattleMech roster illustration for a Godot game, a single isolated transparent PNG.
Input image 1 (/home/dave/dev/mech/Assets/Roster/awesome.png): PALETTE AND MATERIAL REFERENCE ONLY. Preserve its weathered olive drab paint, dark steel joints, muted brass edges, amber cockpit visor and subtle amber PPC glow. Do not preserve its simpler slab silhouette.
Input image 2 (/home/dave/.codex/generated_images/awesome-inspiration-reference.png): PRIMARY DESIGN REFERENCE. Closely translate this Awesome drawing into a beautifully detailed, high-polygon 3D-render appearance, adopting its new silhouette, proportions and armour geometry. Follow its broad segmented upper torso, tall upright outer shoulder panels, small central recessed head with a small circular dish above it, layered bevelled chest and abdomen plates, complex waist and hip armour, large round knee shields, articulated mechanical legs and segmented broad feet. This must visibly resemble image 2 in form, not merely add texture to image 1.
Subject: a recognizable classic Awesome AWS-8Q, a massive 80-ton humanoid assault BattleMech. Exactly THREE main PPC weapons: one long right-forearm cannon (on viewer left in this view) and two round chest-mounted PPC muzzles, plus an articulated left arm and clenched hand. No missiles or extra guns.
Pose/composition: grounded stable front three-quarter display stance, both feet planted, legs slightly apart, left fist lowered in a natural relaxed display pose rather than raised for combat. Right cannon visible angled forward without obscuring chest. Entire mech including shoulder panels, head dish, arms and both feet visible with comfortable 5-8% transparent margins. Centered square composition at high resolution, ideally 2048x2048. Strong readable silhouette when reduced for roster cards.
Style/materials: polished detailed 3D-render appearance, smoothly rendered bevels and curved joints, convincingly engineered armour with meaningful layered plates, inset vents, panel seams, fasteners, pistons and mechanical joints. Restrained military wear: subtle scratches, chipped edges, dark recesses, broad readable olive panels, no excessive grunge. Warm amber overhead highlights and cool green shadows matching input 1. Dark steel mechanisms, subdued brass trim, amber lights, no new bright colour accents.
Background: genuine transparent alpha cutout, no environment, no ground plane, no cast floor shadow.
Avoid: white or checkerboard baked-in background; text, signature, logos, watermarks, labels, human figures, scenery, smoke, firing beams, explosion, excessive glow, cropped extremities, old simple slab silhouette, low-poly faceting, sketch lines or illustration paper.
```

Final framing edit prompt (input: the first generated candidate):

```text
Use case: precise-object-edit. Input image is the approved design candidate for a transparent game roster cutout. Change ONLY framing: zoom out / expand the square canvas around the mech so the COMPLETE mech fits inside the image with a clearly visible transparent margin of at least 8% of canvas width on ALL FOUR SIDES. Currently the top ends of the tall shoulder panels are cut off at the top edge: complete those panel tops as needed and include them entirely. Both feet, both shoulder tips and the head dish must all be fully visible. The mech should occupy at most 82% of the canvas height and width. Keep the exact same mech design, grounded three-quarter pose, silhouette and proportions, three PPCs, left hand, segmented olive armour, round knee guards, dish, steel joints, muted brass and amber palette, fine details, restrained scratches and realistic high-polygon 3D-render appearance. No redesign, no new weapons. Output a square high-resolution PNG, preferably 2048x2048, with genuine transparent alpha, no ground plane, scenery, shadow on background, text, watermark or checkerboard. This is a framing repair; preserve the mech appearance.
```
