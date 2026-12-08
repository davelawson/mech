# Mech presentation

Presentation contract.

## Preparing models

- Every mech is outlined in its team's colour. **In battle (confirmed November 24, 2026)** the outline traces the mech's whole on-screen silhouette: one solid line with the window-pixel width in [interaction defaults](../tuning/interaction.md#interaction-defaults), at every zoom, window size and chassis, with no lines inside the shape (gaps between limbs, where the ground shows through, are outside it and are traced). Where terrain hides part of the mech the outline is still drawn, at 50% opacity, and no line follows the terrain's own edge. A mech in front hides the outline of a mech behind it, while its own outline draws over that mech. The outline draws over weapon effects and under labels and the HUD. A mech out of the fight (Disabled, Destroyed, Surrendered, Fled or Extracted) loses it at once; Fleeing and prone mechs keep it. `Scripts/BattlefieldOutline.cs` renders each battle model's flat mask twins (`Scripts/MechSilhouette.cs`, visual layer 20) into a mask of mech ids and depths with a second camera, and one full-screen pass colours the pixels within the width of each silhouette, comparing the scene's depth to dim hidden edges. Mask bytes stay within 64–255, which pass the Compatibility output unchanged, so a battle outlines at most 191 mechs. **The hangar** keeps a pixel-width inverted-hull material pass on the armor. Friendly mechs take their lance's colour (lance 1, and single-player, `#85d0df` cyan; lance 2 `#9ee08a` green; lance 3 `#c2a8f0` lavender; lance 4 `#f29ad8` pink; lance 5 `#6f8ef5` blue; lance 6 `#f2e07a` pale yellow; lance 7 `#eef2f4` white; lance 8 `#c8f060` lime), opposition `#ee9c85`. The hangar preview uses the first lance's colour. Combat base markers project onto the ground. Allegiance does not recolor the custom chassis’s olive plates.

- The hangar shows `MechPreview` in blueprint mode: a front-on camera framed on the model's rest bounds, with no floor or turntable. A material overlay tints every mesh cyan, brightening its edges and adding contour lines every 3 metres of height; locations that have lost armor or structure tint amber. Because it is an overlay, the model's own paint and team outline stay untouched underneath. The model turns only while right-dragged (0.5° per pixel) and eases back to front-on over 0.3 seconds when released. Assignment refreshes preserve its model. Draft previews keep the automatic turntable, framed to fit every orientation together with its floor. The floor is a disc 6.1 metres in radius (the mechs' battlefield scale, `CombatRules.BodyScale`, applied to the original 26.25), so the mech, not the floor, fills the card: even the shortest light mech spans about half the card's height. `MechPreview.Gait` still drives Idle/Walk/Run previews for the visual checks; in the hangar, Tab cycles them and a fourth StandUp preview that loops a knockdown at combat speed (fall 0.6 s, lie 0.8 s, rise 2 s, stand 1 s).

## Chassis presentation

MW5 geometry defines all 49 catalog chassis silhouettes; the existing hangar illustrations guide the shared palette. Catalog specifications determine visible weapon counts and damage-location ownership. The illustrations remain unchanged.

| Chassis | Silhouette and weapons | Movement character |
| --- | --- | --- |
| Atlas AS7-D | Skull head, arm lasers, right torso AC/20, left torso LRM 20 and SRM 6, and two torso lasers. | Heavy, deliberate steps with arm swing. |
| Firestarter FS9-H | Two arm lasers, four flamers and torso machine guns. | Compact steps with restrained arm movement. |
| Crusader CRD-3R | Arm LRMs, lasers and machine guns; source SRM housings on the torso. | Heavy steps with restrained weapon movement. |
| Thunderbolt TDR-5S | Arm laser and machine guns, torso lasers and missile launchers. | Heavy steps with restrained arm movement. |
| Victor VTR-9B | Right-arm AC/20, left-arm lasers and left-torso SRM 4. | Heavy steps with braced arms. |
| Zeus ZEU-6S | Left-arm AC/5, right-arm LRM 15 and torso lasers. | Heavy steps with braced arms. |
| Panther PNT-9R | Compact humanoid profile, right-arm PPC and center-torso SRM 4. | Deliberate stride with a braced PPC arm. |
| Shadow Hawk SHD-2H | Shoulder-mounted AC/5, head SRM 2, right-torso LRM 5 and right-arm laser. | Balanced stride and arm swing. |
| Griffin GRF-1N | Right-arm PPC, right-torso LRM 10 and left fist. | Deliberate stride with a braced PPC arm. |
| Awesome AWS-8Q | Broad upright shoulders, amber cockpit, right-arm and side-torso PPCs, head small laser and left fist. | Heavy, deliberate steps. |
| Jenner JR7-D | Broad body, projecting amber cockpit nose, exposed angular legs and split toes. Two lasers in each stub arm; one center-torso SRM4. | Quick, compact steps and stable weapon stubs. |
| Wolverine WVR-6R | Upright humanoid body, helmet visor, right-arm AC/5, left-torso six-tube shoulder rack and head laser. | Balanced stride; left arm swings while the cannon arm stays braced forward. |
| Catapult CPLT-C1 | Rounded central hull and cockpit, narrow angular legs, enormous arm-mounted fifteen-tube launchers, four torso lasers. | Deliberate steps with restrained body and launcher movement. |

In the current visual scale the Jenner is about 8.4 metres tall, Wolverine 10.3 and Catapult 11.1, versus the imported Awesome about 12.7. The Catapult retains its source proportions and broad launcher silhouette. These presentation proportions do not change collision radii, movement stats or handling. Jenner retains four source SRM firing positions; Catapult has fifteen per launcher, matching their stock loadouts.
