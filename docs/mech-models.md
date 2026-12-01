# Mech models and condition display

Confirmed October 26, 2026. Awesome AWS-8Q, Jenner JR7-D, Wolverine WVR-6R and Catapult CPLT-C1 use assembled MechWarrior 5 source geometry with this game's olive palette, amber exterior cockpits and team outlines. All four have articulated walking, running, reverse walking and pivot steps. Their roster illustrations and gameplay specifications are unchanged.

## Model contract

`Scripts/MechModel.cs` provides the factory and shared rendering/condition contract used by both combat and the hangar. `Scripts/PreparedMechModels.cs` is the single table of prepared chassis: each catalog chassis whose manifest exists in `Assets/Models/` maps to its GLB name and locomotion rig. `Scripts/PreparedModelLoader.cs` loads those GLBs, attaches rigid sections to damage roots and gives each instance independent team outlines. Chassis without an imported model use the generic geometry.

The table is generated; do not edit it by hand. `python3 scripts/generate-mech-rigs.py` reads rig pivots from each manifest and gait tuning from `Data/mech-gaits.json`, where `weighted` sets every chassis's [weighted gait](#shared-locomotion) by tonnage and height, `tuned` holds hand-tuned gaits by chassis ID and `default` applies to every other prepared chassis; tuned or default settings override weighted ones. Rerun it after preparing a model or changing a gait.

## Preparing models

Every imported chassis is rebuilt by one entry point with Python 3 and Pillow:

```sh
python3 scripts/prepare-mech.py <chassis>...          # e.g. jenner shadow-hawk
python3 scripts/prepare-mech.py catapult --source /path/to/Catapult/Model
python3 scripts/prepare-mech.py --all
python3 scripts/generate-mech-rigs.py
scripts/mech test mech-visuals
scripts/mech capture mech-visuals
```

`Data/mech-models.json` holds each chassis's MW5 prefix, variant, displayed height (in authored model units; the battlefield shows 3.5 metres per unit), model scale, cockpit glass section, stock weapon attachments (damage location, part name, source bone, weapon mesh), and optionally its SRM tube count, source tree and attachment evidence. Preparation reads external UE Viewer exports from `~/Models/MW5Mercenaries/<source tree>/Objects/Mechs/<Chassis>/Model/` (source tree `Game` unless recorded otherwise; Crusader uses `Game/DLC4`); `--source` overrides it for a single chassis. Rigid assembly lives in `scripts/prepare_mw5_mech.py`, and the glTF reader, GLB writer and paint baking in `scripts/mech_asset_tools.py`. Raw exports and first-person cockpit interiors stay outside the project. Runtime builds require only prepared assets.

**Texture size (confirmed December 1, 2026):** each chassis has four textures, a paint and a normal map for its body and for its variant and weapon parts, mostly 2048px in the GLB. They ship at up to 1024px with lossy compression at quality 0.95, which takes 53 MB in the game instead of 425 MB and a quarter of the graphics memory. Full resolution only shows in the closest shoulder view. Preparation writes each texture as a PNG beside the GLB and these settings (`TEXTURE_IMPORT` in `scripts/mech_asset_tools.py`) to its `.png.import` file, and Godot applies them when it imports. The GLB and PNG files keep the source resolution, so changing the settings needs no source exports.

Firing markers are named by weapon kind: `MissileTube` for SRMs, `LrmTube` for LRMs, `CannonMuzzle` for autocannons and `WeaponMuzzle_<part>` for other weapons.

- There are eight `Node3D` location roots. Every mesh, including weapons, visor and joints, belongs beneath one root.
- Shoulder slabs belong to arms; chest PPCs belong to side torsos. Hiding a destroyed location hides all its details. Combat's existing side-torso destruction also removes its attached arm.
- Local forward is negative Z, local up is positive Y, and the mech's anatomical right is positive X. The origin is at ground level. Model dimensions are scaled by the existing tonnage factor, then rendered at 3.5 metres per authored unit (`MechModel.MetresPerModelUnit`, set by `CombatRules.MetresPerModelUnit`), so every chassis stands 7.8–14 metres tall.
- Knocked-down poses (`PoseProne`, `AnimateStandUp`) use the same rig. They set world-frame torso, thigh, shin, foot and arm angles for each key and return a root posture (pitch and offset). The offset keeps the ankles where they stand and rests the lowest visible vertex, sampled from each mesh, on the ground. Arm angles are measured from each arm's rest direction, so arms that rest pointing forward (the Wolverine's cannon) still brace downward. Rearward knees mirror the leg angles and fold half as far in the crouch. `scripts/mech capture mech-visuals` saves side-view sheets of the keys as `TestResults/stand-up-<chassis>.png`.
- `SetCondition` accepts an intact-location predicate from combat or owned condition. The hangar preview shows the selected owned mech's current condition.
- Every mech is outlined in its team's colour. **In battle (confirmed November 24, 2026)** the outline traces the mech's whole on-screen silhouette: one solid line 2 window pixels wide, at every zoom, window size and chassis, with no lines inside the shape (gaps between limbs, where the ground shows through, are outside it and are traced). Where terrain hides part of the mech the outline is still drawn, at 50% opacity, and no line follows the terrain's own edge. A mech in front hides the outline of a mech behind it, while its own outline draws over that mech. The outline draws over weapon effects and under labels and the HUD. A mech out of the fight (Disabled, Destroyed, Surrendered, Fled or Extracted) loses it at once; Fleeing and prone mechs keep it. `Scripts/BattlefieldOutline.cs` renders each battle model's flat mask twins (`Scripts/MechSilhouette.cs`, visual layer 20) into a mask of mech ids and depths with a second camera, and one full-screen pass colours the pixels within the width of each silhouette, comparing the scene's depth to dim hidden edges. Mask bytes stay within 64–255, which pass the Compatibility output unchanged, so a battle outlines at most 191 mechs. **The hangar** keeps a pixel-width inverted-hull material pass on the armor. Friendly mechs take their lance's colour (lance 1, and single-player, `#85d0df` cyan; lance 2 `#9ee08a` green; lance 3 `#c2a8f0` lavender; lance 4 `#f29ad8` pink; lance 5 `#6f8ef5` blue; lance 6 `#f2e07a` pale yellow; lance 7 `#eef2f4` white; lance 8 `#c8f060` lime), opposition `#ee9c85`. The hangar preview uses the first lance's colour. Combat base markers project onto the ground. Allegiance does not recolor the custom chassis’s olive plates.
- The hangar shows `MechPreview` in blueprint mode: a front-on camera framed on the model's rest bounds, with no floor or turntable. A material overlay tints every mesh cyan, brightening its edges and adding contour lines every 3 metres of height; locations that have lost armor or structure tint amber. Because it is an overlay, the model's own paint and team outline stay untouched underneath. The model turns only while right-dragged (0.5° per pixel) and eases back to front-on over 0.3 seconds when released. Assignment refreshes preserve its model. Draft previews keep the automatic turntable, framed to fit every orientation together with its floor. The floor is a disc 6.1 metres in radius (the mechs' battlefield scale, `CombatRules.BodyScale`, applied to the original 26.25), so the mech, not the floor, fills the card: even the shortest light mech spans about half the card's height. `MechPreview.Gait` still drives Idle/Walk/Run previews for the visual checks; in the hangar, Tab cycles them and a fourth StandUp preview that loops a knockdown at combat speed (fall 0.6 s, lie 0.8 s, rise 2 s, stand 1 s).

The silhouette should read at normal battlefield zoom. Individual visible locations should read through shape, seams and spacing at close zoom. This does not require small surface details to remain legible at the arena overview.

## Imported Awesome

`Assets/Models/Awesome.glb` replaces the previous generated model in combat and the hangar. The MW5 AWS-8Q contains **18,243 triangles in 19 rigid render meshes** at the existing **12.7-metre displayed height** (3.64 model units). Its stock loadout has a right-arm PPC, one PPC in each side torso and a head-mounted small laser. The left forearm retains the source fist.

Preparation reads external exports at `~/Models/MW5Mercenaries/Game/Objects/Mechs/Awesome/Model/`. `AWS-8Q_Loadout` selects the stock hardpoints; `Awesome_HPS` selects the three `EH1_PPC` visuals and the head `EH1_Laser`. Blueprint defaults identify the source skeletal meshes. Shared `Mech_SKL` sockets attach the right PPC to `Forearm_Right`, both torso PPCs and head laser to `Torso_Pitch`, with identity local transforms. The exterior `AWS_TP_Cockpit_DM0_STM` attaches to `Cockpit`. The laser and exterior cockpit belong to Head for gameplay damage hiding. Source firing points are retained as non-rendering markers inside the prepared weapons.

Source bone weights define the rigid damage groups and thigh/shin/foot sections. Armor faces are neither cut nor simplified. Source pivots replace the generated model's joint coordinates while preserving the heavy gait. Default/wear masks produce olive paint, source UVs and normal detail remain intact, and exterior glass is amber. In the hangar, all imported MW5 chassis use a 0.65-pixel team outline and generic geometry uses 1.15 pixels; battle outlines are 2 pixels for every chassis.

The superseded generated source is archived outside the project at `/home/dave/Models/Archive/mech-generated-Awesome.glb`. Its runtime texture companions and Blender preparation code have been replaced. Only the current runtime GLB, four required Godot companion PNGs, manifest and preparation code remain in the project.


## Imported Jenner

`Assets/Models/Jenner.glb` replaces the procedural JR7-D in combat and the hangar. It retains **22,932 triangles in 22 rigid render meshes**, grounded and facing negative Z at the existing **8.4-metre displayed height** (2.4 model units). This includes the complete exterior cockpit nose, four arm lasers and the center-torso SRM4. The obsolete procedural Jenner geometry and its unused authoring helpers have been removed.

Preparation reads external exports at `~/Models/MW5Mercenaries/Game/Objects/Mechs/Jenner/Model/`. The stock `JR7-D_Loadout` selects `Torso_Center_MH3_srm4`, which maps through `Jenner_HPS` to the **MH3 Missile4** visual. The four arm slots select `Forearm_Left/Right_EH1/EH2_Laser`. Blueprint defaults identify matching skeletal meshes. Shared skeleton sockets attach the rack to `Torso_Pitch` and each pair of lasers to the corresponding `Forearm_Left/Right`, with identity local transforms. The exterior `JR7_TP_Cockpit_DM0_STM` attaches to `Cockpit`; its glazing is material section 0 and its detailed nose/frame is section 1. The entire exterior cockpit belongs to Head.

Four non-rendering `MissileTube` markers and four beam muzzle markers preserve source firing positions. Source bone ownership groups the body without cutting or simplification; source hip, knee, ankle and shoulder pivots drive the existing quick gait and restrained weapon-pod motion. Paint, normal detail and independent team outlines use the shared MW5 pipeline.

## Imported Catapult

`Assets/Models/Catapult.glb` replaces the procedural CPLT-C1 in both combat and the hangar. It contains **37,904 triangles in 21 rigid render meshes**, retaining the source silhouette at the existing **11.1-metre displayed height** (3.16 model units). It faces negative Z, is grounded, and owns every mesh beneath one of the eight damage roots. The existing illustration is retained.

Preparation reads external exports at `~/Models/MW5Mercenaries/Game/Objects/Mechs/Catapult/Model/` through the shared pipeline. The selection contains the body, exterior `CPLT_TP_Cockpit_DM0_STM` canopy, two launcher meshes, four torso laser meshes and six source texture maps. Unused emissive maps and the first-person cockpit interior are excluded. `Assets/Models/Catapult.json` records every input hash, per-part counts, attachment choices and normalized joint coordinates.

The stock loadout's logical `Upperarm_*_MH1_lrm15` slots map through `Catapult_HPS` to the **MH3 Missile15 visual meshes**. Source weapon blueprints and shared `Mech_SKL` sockets establish identity attachments onto `Upperarm_Left/Right`; the four lasers attach onto `Torso_Pitch`, and the exterior canopy attaches onto `Cockpit`. `Data/mech-models.json` records these attachments. Each launcher retains fifteen source firing positions, represented by non-rendering `LrmTube` markers, and each laser has a `WeaponMuzzle` marker; the visible tube faces are the extracted mesh, not overlaid procedural geometry.

The source body is rigidly weighted, and each triangle belongs wholly to one bone. Preparation groups these source faces into damage locations and thigh/shin/foot sections without cutting or simplifying the armor. Feet include the source toes and talons. Pivot coordinates come from the source skeleton. The shared leg solver chooses its bend direction from each rig's rest pose, preserving the Catapult's rearward knees alongside the existing chassis.

Source UVs and normal maps are retained. Olive, light olive, steel and restrained wear are baked from the default and wear masks; normal-map green channels are converted from DirectX to glTF convention. The exterior glass is amber. These are authored game materials, not a reconstruction of MW5's full paint shader. Friendly and enemy instances share meshes and textures with independent outline passes.

## Imported Wolverine

`Assets/Models/Wolverine.glb` replaces the procedural WVR-6R in combat and the hangar. It retains **25,911 triangles in 20 rigid render meshes**, grounded and facing negative Z at the existing **10.3-metre displayed height** (2.94 model units). The roster illustration, gameplay statistics, damage rules and weapon behavior remain unchanged.

Preparation reads the external exports at `/home/dave/Models/MW5Mercenaries/Game/Objects/Mechs/Wolverine/Model/`. Raw exports are not copied into the project. The selected inputs are the body, exterior `WVR_TP_Cockpit_DM0_STM`, three stock weapon meshes, their binary buffers and six body/variant mask and normal maps. The first-person cockpit interior and unused emissive maps are excluded. `Assets/Models/Wolverine.json` records only the inputs actually used, with their hashes, attachment evidence, source-derived pivots and part counts.

The WVR-6R source loadout, hardpoint mappings, visual blueprint defaults and shared skeleton sockets establish the attachments: the right-arm `BH1_AC5` mesh attaches to `Forearm_Right`; the left-torso `MH1_Missile6` and head `EH1_Laser` meshes attach to `Torso_Pitch`. The exterior cockpit attaches to `Cockpit`. All local attachment transforms are identity. The head laser uses the source torso coordinate frame for placement, but belongs to this game's Head damage root. Six `MissileTube` markers and one `CannonMuzzle` marker retain source firing positions without adding visible geometry.

Rigid source faces are grouped by their owning bones without geometric cutting or simplification. Pelvis flaps remain with the center torso; thigh flaps follow the corresponding thigh. The gait uses the source's forward-bending knees, preserves the free left-arm swing and braces the right cannon arm. Source UVs, mask/normal detail, the shared olive palette, amber canopy and independent team outlines follow the Catapult approach.

The project retains the prepared GLB, four required Godot companion textures and the manifest. Rebuilding requires the external source exports; running the game does not.

## Imported Atlas

`Assets/Models/Atlas.glb` supplies the AS7-D model, at a 14-metre displayed height (4 model units) with 50,045 triangles in 24 rigid render meshes. It uses the source skull cockpit, amber eyes, stock weapon meshes, olive paint and source normal detail. Its articulated rig uses the shared weighted gait and movement speed. The preparation manifest records source files, hashes and joint pivots.

MW5's AS7-D source loadout and hardpoint mappings place the AC/20 on the right torso, LRM 20 and SRM 6 on the left torso, one laser on each arm and two on the center torso. The LRM 20 uses MW5's ten-position missile visual; the SRM retains six positions. The tabletop stock catalog records the two center-torso lasers as rear-facing. Existing combat rules do not yet enforce weapon firing arcs, so their rear-facing status is currently informational.

Atlas is eligible in the assault draft pool and uses its 3D model in draft previews, the hangar and combat.

## Imported Panther, Shadow Hawk and Griffin

The existing draft candidates PNT-9R, SHD-2H and GRF-1N use prepared MW5 source models in the hangar and combat, retaining their existing tabletop statistics and draft entries. Their displayed heights are 8.7, 10.5 and 10.5 metres respectively. The models contain 40,503, 29,896 and 24,401 triangles, with source cockpit geometry, weapons, masks and normals. Source joints drive the same shared faster movement and weighted gait as the other imports.

The MW5 loadouts and hardpoint visual mappings select the stock weapons; Shadow Hawk's right-arm laser blueprint references `Arm_Right_EH1_Laser_SKM`. Its head SRM, left torso AC/5 and right torso LRM stay with their corresponding damage roots. Panther has four SRM firing markers and Griffin has ten LRM markers; Shadow Hawk has two SRM and five LRM markers. The Panther and Shadow Hawk source bodies have a few cross-bone torso seam faces; each intact triangle is assigned to its predominant torso region.

## Imported Firestarter, Crusader, Thunderbolt, Victor and Zeus

The existing draft candidates FS9-H, CRD-3R, TDR-5S, VTR-9B and ZEU-6S use MW5 geometry, stock source weapons, exterior cockpits and source-derived joints in the hangar and combat. The existing draft choices and tabletop specifications are unchanged. Their displayed heights are 8.7, 11.1, 11.1, 12.7 and 12.7 metres respectively. The corresponding prepared models contain 28,442, 43,232, 24,785, 25,913 and 29,849 triangles.

The MW5 CRD-3R source locates both SRM 6 visuals on the torso; the tabletop catalog assigns the weapons to the legs. Source visuals remain with their torso damage groups while gameplay uses the existing leg-mounted equipment record. The Firestarter and Zeus also retain tabletop rear-facing equipment records; MW5 source visual mounts and the existing combat firing-arc rules remain unchanged. Crusader source exports are under the DLC4 tree. Each manifest records the input hashes and attachments.

## Additional catalog imports

The 36 remaining exported base-game chassis are eligible in the initial draft according to weight class; existing companies are unchanged. Their selected variants are listed below. `Data/additional-mechs.json` records the pinned stock-data paths, while their entries in `Data/mech-models.json` record the installed game's source hardpoints and weapon blueprints. Their weapon libraries hold every hardpoint visual MW5 provides, like the other imports (see [Weapon hardpoints](#weapon-hardpoints)). Each prepared GLB has a manifest with source hashes, rig pivots, geometry counts and the number of source seam or weighted faces assigned to their predominant damage region.

All additional rigs inherit the shared movement speed and weighted gait. The Mauler has an XL engine, double heat sinks and ER lasers; the catalog retains those facts and the UI displays double heat-sink dissipation. The current simplified combat rules do not model XL-engine vulnerability, heat accumulation or other advanced equipment effects. Its missing unweighted Cockpit export uses the equivalent source Torso_Head transform. The Rifleman's wear and default masks have different dimensions, so the default mask is resampled to preserve the larger wear texture during baking.

| Chassis | Selected variant |
| --- | --- |
| Annihilator | ANH-1A |
| Archer | ARC-2R |
| Assassin | ASN-21 |
| Banshee | BNC-3E |
| Battlemaster | BLR-1G |
| Blackjack | BJ-1 |
| Blackknight | BL-7-KNT |
| Cataphract | CTF-1X |
| Centurion | CN9-A |
| Cicada | CDA-2A |
| Commando | COM-2D |
| Crab | CRB-20 |
| Cyclops | CP-10-Z |
| Dragon | DRG-1N |
| Enforcer | ENF-4R |
| Flea | FLE-15 |
| Grasshopper | GHR-5H |
| Highlander | HGN-733 |
| Hunchback | HBK-4G |
| Jagermech | JM6-S |
| Javelin | JVN-10N |
| Kingcrab | KGC-0000 |
| Kintaro | KTO-18 |
| Locust | LCT-1V |
| Marauder | MAD-3R |
| Mauler | MAL-1R |
| Orion | ON1-K |
| Phoenixhawk | PXH-1 |
| Quickdraw | QKD-4G |
| Raven | RVN-2X |
| Rifleman | RFL-3N |
| Spider | SDR-5V |
| Stalker | STK-3F |
| Trebuchet | TBT-5N |
| Warhammer | WHM-6R |
| Wolfhound | WLF-1 |

## Weapon hardpoints

A model shows the visuals for its spec's weapons, not just its stock loadout. MW5 exports every weapon visual a chassis's hardpoints accept, and preparation keeps those alongside the stock model. Every prepared chassis has its full set. The source export must include all of the chassis's weapon meshes (`python3 ~/Models/MW5Mercenaries/extract.py --weapons <Chassis>...`); without them, a chassis's hardpoints offer only their stock visuals and non-stock weapons are unmounted.

- **Library.** Each `prepare-mech.py` run also writes `Assets/Models/<Chassis>Weapons.glb`. The library is built in the same model space, scale and ground as `<Chassis>.glb`, which stays byte-identical. The library has one node per hardpoint, holding `<Hardpoint>_<Visual>` meshes and `<Hardpoint>_<Visual>_Fire<nn>` firing markers. Godot makes imported node names unique scene-wide, which is why every name carries its hardpoint. The library carries no textures: at runtime its placeholder `<Chassis>VariantOlive` material is replaced by the model's own same-named weapon paint and team outline. The library is loaded lazily, the first time a model needs a non-stock visual.
- **Hardpoints.** A file `Weapon_Mech_<PREFIX>_<Bone>_<Class>H<n>_<Visual>_SKM` adds a visual to hardpoint `<Bone>_<Class>H<n>`. Classes are `B` ballistic, `E` energy, `M` missile and `A` AMS.
  - **Blank covers:** a `<Bone>_<Class>B<n>` file is a blank cover for the matching hardpoint (visual `Blank`). Generic `GB` covers and covers without a weapon hardpoint are dropped. `Hero_` hardpoints belong to MW5 hero-variant bodies and are dropped too.
  - **Location:** `Torso_Left/Right/Center` belong to that torso and `Head` to Head; `Forearm_`, `Upperarm_`, `Clavicle_` and `Arm_` hardpoints belong to their side's arm.
  - **Socket bone:** torso and head hardpoints attach to `Torso_Pitch`; `Arm_<side>` uses `Forearm_<side>`; other hardpoints use their own bone. A stock entry's recorded location and bone take precedence, and an optional `hardpoint_overrides` map in `Data/mech-models.json` can correct either.
  - **Library contents:** only visuals that game weapons can use are kept: Laser, PPC, Flamer, MG, AC2/5/10/20, Missile<n> and Blank.
- **Manifest and table.** Each manifest records a `hardpoints` block (class, location, bone, visuals with triangle and marker counts, and the stock visual, part and markers) plus `library_bytes`. `generate-mech-rigs.py` turns it into the hardpoint table in `Scripts/PreparedMechModels.cs`.
- **Resolver.** `WeaponMounts.Resolve` (`Scripts/WeaponMounts.cs`) turns a spec into a mount map.
  - **Kind → visual:** lasers map to `Laser`, PPC to `PPC`, Flamer to `Flamer`, machine guns to `MG`, autocannons to `AC<n>`, and SRM and LRM racks to `Missile<n>`. Sized families use the largest visual no bigger than the weapon, else the smallest larger one.
  - **Stock identity:** a spec whose weapons match the catalog by location, kind and facing returns the stock map, which builds exactly the prepared model.
  - **Other loadouts:**
    1. Each weapon first keeps a stock hardpoint in its location. It does so if that hardpoint's stock visual is the one the weapon would choose, or if it's of the same family while the stock weapon is still fitted (Atlas's LRM 20 keeps its ten-tube rack).
    2. A weapon then takes the first free compatible hardpoint in its location, stock-filled hardpoints first.
    3. Finally, a weapon takes an unused stock hardpoint elsewhere showing its stock visual. This keeps the Crusader's catalog leg SRMs on their torso racks.
  - **Empty and unmounted:** emptied stock hardpoints show their blank cover where one exists. Weapons left over are unmounted and have no visual.
- **Model.** `MechModel.Create(spec, side, mounts)` resolves the spec unless given a map. Swapped hardpoints drop the stock part and its markers and add the library visual under the location root before the rig is built, so arm visuals ride the shoulder pivot and damage hiding applies unchanged. With a non-stock map, each mounted weapon fires from its hardpoint's markers: the library markers for a swapped visual, the stock part's markers otherwise. Stock maps, unmounted weapons and markerless hardpoints use the shared marker heuristics.
- **Coverage.** Atlas, Awesome, Catapult, Crusader, Firestarter, Griffin, Jenner, Panther, Shadow Hawk, Thunderbolt, Victor, Wolverine and Zeus have full weapon exports, with 1.1–7.4 MB libraries. The 36 batch imports exported only their stock visuals, so they can only show stock visuals or blank covers until their `Weapons/` folders are re-exported from UE Viewer and `prepare-mech.py` rerun.
- **Debug preview.** In debug builds, F6 in the hangar selects the previewed mech's next hardpoint and F7 cycles its visual, including empty. The current hardpoint and visual are labelled on the blueprint. This changes the preview only; owned mechs and saves are untouched, and selecting another mech clears it.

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

## Shared locomotion

`Scripts/MechLocomotion.cs` uses a joint-position profile and gait profile per chassis. It articulates hips, knees and ankles beneath the existing leg damage roots, and shoulder pivots beneath arm roots. Upper-body weight transfer uses a waist pivot without changing location ownership. The same controller runs in combat and the hangar.

The grounded gait uses chassis-specific steps, overlapping stance phases, restrained shoulder movement and subtle body sway. Two-link leg articulation derives segment lengths and rest angles from each rig, lifts swing feet and keeps support feet at ground level. Cadence follows signed actual travel speed and model scale. Speeds above walking speed blend into the running stride; reversing plays walking backward. Stationary rotation produces alternating pivot steps. Stopping eases back to the neutral pose. Combat pause freezes the animation while leaving camera controls available.

Every prepared chassis has a *weighted gait*, confirmed November 27, 2026. Before it, strides were proportional to speed (`StrideSeconds = 0.4383` metres per m/s, the Marauder's old walk) and capped at a leg reach found with the hips held almost level. At BattleTech speeds every chassis hit that cap, so step length depended on how straight each source model's legs stood at rest rather than on its size: the Atlas walked at 4.0 footfalls a second, two and a half times as often as the Marauder, and the Jenner at 14.6. `StrideSeconds` and the level-hip reach remain only for a rig without weighted settings. Combat passes each unit's current walking and running speeds (`CombatRules.MovementSpeed`), so heat- or damage-slowed mechs take shorter strides.

Weighted gaits use these settings in `Data/mech-gaits.json`:

- `WalkCadence` and `RunCadence` are target footfalls per second. They set the stride amplitude to speed × stance ÷ cadence. The leg-reach cap still applies, so a chassis that cannot reach its target steps faster instead.
- `WalkStance` and `RunStance` are each foot's planted share of a stride, at least 0.5 so a foot is always down (except in a flight run). A shorter stance means fewer footfalls for the same stride. Walking defaults to 0.65 and running to 0.60.
- `WalkDip` and `RunDip` lower the hips, in model units, in the middle of double support, when the feet are furthest apart. The body rises again to vault over the planted leg in mid single support, so a nearly straight leg reaches further and the mech visibly shifts its weight. `Bob` is 0, because the old bob raised the hips as each foot landed.
- `FootRoll` is a pitch in radians. A landing foot touches down rocked back on its heel, settles flat by 20% of its stance, then rocks forward onto its toes from 55% to push off. It pivots about the heel's or toe's bottom corner, so that corner stays put and the foot never slides. The corners come from each foot's own mesh bounds, because source feet are not always mirror images (the Spider's left heel reaches 0.37 m behind its ankle, its right 0.26 m). A swinging foot is lifted wherever its rolled heel or toe would otherwise dip below the ground.
- `MaxRunCadence` caps running footfalls per second (4.5 for every chassis). A run whose grounded stride would step faster becomes a *flight run*: its stance drops to at most 0.5, and further (to no less than 0.25) until full running speed lands footfalls no faster than the cap, so both feet are off the ground for the rest of each step. A run under the cap stays grounded. Whether a run flies is settled from the unit's current running speed, so damage or heat can ground it.
- `FlightBounce`, in model units, is how far the body arcs up in a flight run's airborne phase, exaggerated beyond a true ballistic arc (millimetres at these speeds) so the airtime reads. It sinks half as far at mid-stance, while each foot lands and pushes off with the hips held down by `RunDip`. The airtime fades in through the walk-to-run blend as the stance shortens.

The reach caps are found numerically: the longest stride amplitude for which every planted pose of each foot, with full dip and roll, stays within thigh plus shin. The walk, the grounded run and the flight run each have their own hip profile and cap. When a stride uses less than its reach, the dip and roll shrink in proportion.

`scripts/generate-mech-rigs.py` gives every chassis its weighted settings from the `weighted` block of `Data/mech-gaits.json`. Stance, cadence targets, dips and foot roll are interpolated by tonnage between its `from` (20 tons) and `to` (100 tons) ends: walking stance 0.58–0.60, cadence 2.0–1.2 walking and 2.7–1.6 running, walking dip 0.08–0.12, running dip 0.08–0.10 and foot roll 0.45–0.35. `fixed` adds `Bob` 0 and the 4.5 cap, and `FlightBounce` is 3% of the model's height (displayed height over the tonnage scale factor). A chassis's `tuned` or `default` settings override any of them. The Atlas, Jenner and Spider keep the values they were first tuned with, and the Jenner keeps a deeper crouch (`BodyDrop` 0.06, `RunDrop` 0.03).

At true BattleTech heights every chassis walks at 1.2–4.4 footfalls a second and runs at 1.6–4.5, with no foot ever below the ground:

| Chassis | Walk footfalls/s (before) | Run footfalls/s (before) | Run |
|---|---|---|---|
| Atlas | 1.2 (4.0) | 2.0 (4.8) | grounded |
| Marauder | 1.5 (1.6) | 2.0 (2.1) | grounded |
| Griffin | 2.5 (7.2) | 4.0 (8.7) | grounded |
| Wolverine | 2.7 (9.3) | 4.2 (10.5) | grounded |
| Jenner | 4.0 (14.6) | 4.5 (18.1) | 13% airborne |
| Spider | 4.0 (8.4) | 4.5 (10.3) | 8% airborne |
| Cicada | 4.4 (11.3) | 4.5 (12.1) | 13% airborne |
| Locust | 4.0 (7.2) | 4.5 (6.8) | 8% airborne |

Flight runs are the Locust, Commando, Spider, Jenner, Assassin and Cicada; the Commando and Assassin barely leave the ground. A few fast lights (Javelin, Firestarter) reach the cap's half stance without any airtime, running on one planted foot. Assault mechs walk slowest, at 1.2–1.6. The Cicada's walk, at 4.4, is the fastest; walks never leave the ground.

The Locust's running settings, from its earlier lighter, loping run, are a 0.50 running stance, a deeper landing compression (`RunDrop` 0.07), a higher foot recovery (`RunLift` 0.16) and more forward lean (0.05). Its `RunBounce` (the body lowest as each foot lands, rising through mid-stance) is retired in favour of its flight bounce; the setting remains for gaits that are not flight runs.

Reverse uses the walking stride. Stationary pivot-step lengths, foot lift, arm swing, sway, lean and body drop retain each chassis's settings in `Data/mech-gaits.json`. When importing another rig, rerun the generator and check that a support foot stays in contact and that no foot sinks below the ground.

Jump jet exhaust lives in `Scripts/JumpJets.cs`. No model has authored jet markers. `PlaceJumpJets` puts one nozzle per location holding jets in the installed loadout, measured from rest-pose bounds when the model is built. Torso nozzles sit on the back face (+Z) of the location's bounds, 30% up from its bottom, aimed 20° rearward of straight down. Leg nozzles hang from the ankle pivot at the sole, aimed straight down, so they follow the jump poses; generic models use the bottom of the leg's bounds. Nozzle radius grows with the square root of the location's jet count. Plume nodes (`JumpJet_<Location>`) are built on the first jetting and are left out of rest bounds, pick bounds and `LocationCenter`.

Generic chassis receive the shared movement speed immediately and retain their static geometry until imported. New imported models inherit weighted gaits from the generator and their leg-reach caps through `BuildLocomotionRig` without a chassis-specific speed or stride exception.

## Shared paperdoll

`Scripts/CombatPaperdoll.cs` draws the same simplified shape for every chassis. It appears directly below the primary selection's centred title at the top of the right sidebar, and both stay pinned while the details below them scroll, with a full front schematic and smaller rear-torso inset, without labels or a colour legend. Its control is cropped to the schematic (drawing heights 23–210, 163 pixels high, matching the width-bound drawing in the 1440-pixel sidebar), so the details below sit directly under the feet. The doll is about 3% smaller than the earlier labelled layout, because the heat-limit pointer reserves width. Multiple selection follows the first selected mech. Detected enemy inspection uses the same data presentation as friendly selection; lost contacts expose no updating condition panel.

Hovering a front or rear region shows a tooltip headed by the location name, listing its weapons, then components, then ammunition bins in mount order. Systems with the same name, rear mounting and condition are grouped as "N x Name". Lines are green `#6fcf6a` when operational, yellow `#f1d34c` when damaged and red `#e84c43` when destroyed or in a lost location. The doll passes wheel input through to the sidebar scroll.

Each combat unit card shows a compact doll: the same regions and colours with the rear-torso strip moved 26 units left to sit beside the front view, and no labels, legend or tooltip. It fills the card's left 54% beneath the callsign and chassis line, less its gauge strips, with the card's readouts at its right; a card under 200 pixels wide has no readouts and gives the doll its whole width. The unit bar is 15.5% of the screen height, between 78 and 140 pixels, so short windows keep the battlefield clear.

An enemy contact card shows a silhouette doll: only the eight front regions, scaled to fit the card above its name, each filled with its front armour's condition colour (`#26312f` once the armour or location is gone) and outlined in `#101916`. Before the contact is Detailed every region is plain grey `#7c8480`. It has no rear strip, bars, gauges or tooltip.

Both dolls draw a [jump-fuel and a heat bar](combat-design.md#heat-and-jump-fuel-bars-confirmed-november-17-2026) inside their own control, and shrink the schematic to leave room for them. The fuel bar sits outside the doll's left edge and the heat bar outside its right edge (beyond the rear-torso inset in the sidebar), with a gap of 0.6 bar widths. On cards a bar spans the compact doll's height and is 10% of the doll height wide, 5–8 pixels; in the sidebar it spans the front schematic from head to feet and is 5% of the control height wide, 10–16 pixels. A friendly sidebar doll also draws the heat-limit line (2 pixels, `#f2f4f3`) across the heat bar and a matching left-pointing pointer 0.8 bar widths wide beyond its right edge; that width is reserved on every sidebar doll so the layout does not shift. The handle can be grabbed up to 3 pixels around the track and pointer and 6 pixels above or below it. The icon, twice the bar width, takes the bottom of that span. Fill colours are pale blue `#a8d8f0` for fuel and the damage colours `#f1d34c`, `#ef8a32` and `#e84c43` for heat; the track is `#121a18` with a `#62706b` outline and `#c8cdcb` ticks. The icons are white SVGs in `Assets/Icons/` (`jump-fuel.svg`, `heat.svg`) tinted at draw time. A friendly sidebar doll also draws its MechWarrior's [stress level](combat-design.md#stress-surrender-and-ejection-confirmed-november-20-2026) as a 20-pixel face centred along its top edge, and a friendly unit card shows the same face, 18 pixels, 6 pixels in from its top right corner, with the names kept clear of it. The faces are white SVGs in `Assets/Icons/` (`stress-calm.svg` … `stress-panicked.svg`): a ring with line features, tinted with the level's colour (Calm `#b8e6c0`, Steady `#4fbf5a`, Excited `#f1d34c`, Stressed `#f0973c`, Panicked `#ec5a4a`). Enemy dolls never show it. A unit card's [status glyph](combat-design.md#order-shortcuts-and-condition-displays-confirmed-november-1-2026), also 18 pixels, sits 6 pixels in from its top left corner, and the names keep clear of both. The glyphs are white SVGs in the same style (`status-shutdown.svg`: power symbol; `status-prone.svg`: a body lying on the ground under a down arrow; `status-fleeing.svg`: double chevrons; `status-disabled.svg`: a slashed gear; `status-destroyed.svg`: a burst; `status-surrendered.svg`: a white flag; `status-fled.svg`: an arrow out through a door; `status-extracted.svg`: an arrow rising from a landing zone), tinted Destroyed `#ec5a4a`, Disabled `#f0973c`, Surrendered `#d8dcd6`, Fled `#aab2ad`, Extracted `#4fbf5a`, Fleeing and Prone `#f1d34c`, Shutdown `#8fb0d8`. A surrendered mech's model stands with its arms hanging straight down and its torso tipped 0.12 radians forward.

The sidebar doll adds two 28-pixel strips along its foot, the [speed gauge](combat-design.md#speed-gauge-and-desired-speed-confirmed-november-18-2026) and beneath it the [ammo economy gauge](combat-design.md#ammo-economy-confirmed-november-18-2026), so its minimum height is 219 pixels, and the schematic and vertical bars fit into the height above them. The ammo strip is left blank for a mech without ammo weapons; its fill and shells icon (`Assets/Icons/ammo.svg`) are yellow `#f1d34c`, and its pointer is the same white as the others. Each strip starts directly under the one above, the first under the drawn feet, and spans from the fuel bar's left edge to beyond the heat pointer: a 20-pixel icon (`Assets/Icons/speed.svg`), then a 10-pixel track. Forward fill is green `#6fcf6a`, reverse `#3a7a3c`, and the walk/run notches and desired-speed pointer are white `#f2f4f3`, the heat pointer's colour.

A compact card doll draws the same two strips beneath its schematic, from the fuel bar's left edge to the heat bar's right edge. Each strip is 10% of the doll height, 10–14 pixels, and its icon, track, notches and pointer scale with it from the sidebar's 28; lines are 1.5 pixels instead of 2. The schematic and bars fit into the height above them. When that would leave less than 30 pixels, the card drops both strips and the schematic takes the whole doll again, as it does at the minimum unit bar.

An outer band represents armor and the inner core represents structure, independently. Each uses the stock maximum in `MechSpec.Locations`, including when a unit deploys already damaged. Deployment-time condition is not a maximum.

| Remaining fraction | Color |
| --- | --- |
| Full | Gray `#b4b8b6` |
| Greater than two thirds, below full | Yellow `#f1d34c` |
| Greater than one third, at most two thirds | Orange `#ef8a32` |
| Positive, at most one third | Red `#e84c43` |
| No armor | Armor band disappears |
| No structure | Faint empty location outline |

This follows the MWO visual language described in the [community Mech Manual](https://mwo.fandom.com/wiki/Mech_Manual). These RGB values and thirds-based thresholds are this project's explicit choices, not claimed exact MWO constants. Rear armor reflects stored values; combat's existing front-only damage rules remain in effect.

## Verification

`Tests/LocomotionChecks.cs` verifies actual faster travel for every catalog chassis and the default speed for an unfamiliar future chassis ID. `Tests/ChassisVisualChecks.cs` verifies stock weapon counts and anatomical ownership, damage hiding, relative proportions, articulated walking/running/reversing/pivoting, stable weapon carriage, neutral settling, pause behavior, front blueprint framing at both window sizes, and the shared combat/hangar factory. `Tests/ImportedChassisVisualChecks.cs`, `Tests/CatapultVisualChecks.cs` and `Tests/WolverineVisualChecks.cs` check the imported geometry budgets, preserved heights, exterior canopies, texture size, firing positions inside extracted weapons, shared meshes and independent outlines. Wolverine checks also verify the forward-facing right-arm cannon and unarmed left fist. `TestMechTextures` in `Tests/ImportedChassisVisualChecks.cs` checks the import settings and shipped size of every chassis's textures. `Tests/WeaponMountChecks.cs` verifies every library against its hardpoint table, stock resolution for all chassis, swapped visuals and markers, shoulder-pivot carriage, damage hiding, blank covers, unmounted weapons and the Atlas and Crusader resolver cases. `Tests/JumpVisualChecks.cs` verifies jump poses and one exhaust per jet location on every jumping chassis: owned by that location, plume below its nozzle, torso nozzles behind the torso and leg nozzles at the soles, going dark when the location's jets are lost. Capture runs add `jump-jets-jenner` and `jump-jets-panther` rear renders at takeoff, and `weapon-mounts-*` hangar renders of a stock and AC/10 Wolverine, a Jenner arm PPC and a covered Jenner SRM rack. `Tests/MechVisualChecks.cs` measures the Awesome triangle budget, render-mesh limit and front blueprint framing. Both visual suites measure the full 50% longer foot excursion and planted support at fine time resolution for every imported walk/run gait. They also exercise owned damage, condition colors and enemy information parity. `Tests/RunningGaitChecks.cs` verifies the Locust's single-support run, its cadence, footprint spacing and landing dip, its unchanged walk, and that an untuned run (Jenner) keeps double support. These run in the `mech-visuals` group (`scripts/mech test mech-visuals`); see [testing](testing.md). `scripts/mech capture mech-visuals` exercises rendered Compatibility materials and writes idle/walk/run hangar captures and mixed-chassis combat captures, alongside AWESOME front/rear hangar and combat captures at 1440×900 and 900×500 to `TestResults/`.
