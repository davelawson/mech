# Preparing mech assets

Offline asset preparation and provenance.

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

Centre-torso faces split by skeleton ancestry: bones under `Torso_Twist` form `CenterTorso/Core`, which twists, and the rest (pelvis and pelvis flaps) form `CenterTorso/Pelvis`, which stays with the legs. The manifest's `rig.waist` is the `Torso_Twist` joint position.

**Texture size (confirmed December 1, 2026):** each chassis has four textures, a paint and a normal map for its body and for its variant and weapon parts, mostly 2048px in the GLB. They ship at up to 1024px with lossy compression at quality 0.95, which takes 53 MB in the game instead of 425 MB and a quarter of the graphics memory. Full resolution only shows in the closest shoulder view. Preparation writes each texture as a PNG beside the GLB and these settings (`TEXTURE_IMPORT` in `scripts/mech_asset_tools.py`) to its `.png.import` file, and Godot applies them when it imports. The GLB and PNG files keep the source resolution, so changing the settings needs no source exports.

## Imported Awesome

`Assets/Models/Awesome.glb`: AWS-8Q, **18,243 triangles/20 rigid meshes**, **12.7 m** (3.64 authored units). `AWS-8Q_Loadout`/`Awesome_HPS` select three `EH1_PPC` visuals (right arm, side torsos) and head `EH1_Laser`; left source fist retained. Blueprints identify meshes; `Mech_SKL` sockets attach arm PPC to `Forearm_Right`, torso/head weapons to `Torso_Pitch`, exterior `AWS_TP_Cockpit_DM0_STM` to `Cockpit`, all identity-local. Head laser/cockpit belong to Head damage root; preserve source firing markers.

Shared pipeline retains source bone-owned faces without cutting/simplification, UVs/normals, olive default/wear masks, amber glass and source pivots with heavy gait. Hangar outlines are 0.65 px imported/1.15 px generic; battle 2 px universally. Superseded generated model is archived at `/home/dave/Models/Archive/mech-generated-Awesome.glb`; only current GLB/four companion PNGs/manifest/preparation code remain in repo.

## Imported Jenner

`Assets/Models/Jenner.glb`: JR7-D, **22,932 triangles/23 rigid meshes**, **8.4 m** (2.4 units), exterior cockpit nose, four arm lasers and CT SRM4. `JR7-D_Loadout` selects `Torso_Center_MH3_srm4`→`Jenner_HPS` **MH3 Missile4**; arm slots use `Forearm_Left/Right_EH1/EH2_Laser`. Identity sockets attach rack to `Torso_Pitch`, lasers to their forearms, `JR7_TP_Cockpit_DM0_STM` to `Cockpit` (glass section 0, nose/frame 1), all cockpit parts owned by Head.

Retain four `MissileTube` and four beam markers. Source hip/knee/ankle/shoulder pivots drive quick gait/restrained pods. Shared rigid-face grouping/material/outline pipeline applies; obsolete procedural geometry/helpers were removed.

## Imported Catapult

`Assets/Models/Catapult.glb`: CPLT-C1, **37,904 triangles/22 rigid meshes**, **11.1 m** (3.16 units). Inputs: body, `CPLT_TP_Cockpit_DM0_STM`, two launchers, four torso lasers, six source texture maps; exclude emissive/interior assets. Manifest records used input hashes/counts/attachments/normalized pivots.

Logical `Upperarm_*_MH1_lrm15` maps through `Catapult_HPS` to **MH3 Missile15** meshes, attached identity-local to upper arms; lasers to `Torso_Pitch`, canopy to `Cockpit`. Keep fifteen `LrmTube` markers/launcher and each laser's `WeaponMuzzle`; tube faces are extracted mesh. Source faces remain uncut/unsimplified, including toes/talons; source rest-pose solver preserves rearward knees.

Shared materials bake olive/light olive/steel/restrained wear from masks, retaining UVs and DirectX→glTF green-channel normal conversion, amber glass, shared meshes/textures and instance outlines. This is game-authored paint, not MW5's full shader.

## Imported Wolverine

`Assets/Models/Wolverine.glb`: WVR-6R, **25,911 triangles/21 rigid meshes**, **10.3 m** (2.94 units). Inputs: body, `WVR_TP_Cockpit_DM0_STM`, three stock weapons/buffers and six body/variant mask/normal maps, excluding interior/emissives. Manifest records only used inputs/hashes, attachments/evidence, pivots and counts; raw exports remain external.

Source loadout/hardpoint blueprints/sockets attach `BH1_AC5` to `Forearm_Right`, left-torso `MH1_Missile6` and head `EH1_Laser` to `Torso_Pitch`, cockpit to `Cockpit`, identity-local. Laser placement uses torso frame but Head damage ownership. Retain six `MissileTube` and one `CannonMuzzle` markers. Pelvis flaps stay CT; thigh flaps follow thighs. Forward knees, swinging free left arm and braced cannon use shared source-face/material/outline pipeline. Runtime retains GLB, four PNGs and manifest; only rebuilding needs source exports.

## Imported Atlas

`Assets/Models/Atlas.glb`: AS7-D, **50,045 triangles/25 rigid meshes**, **14 m** (4 units), source skull/amber eyes, stock weapons, olive/normal detail and shared weighted gait. Manifest holds input hashes/pivots.

Source loadout/maps place right-torso AC/20, left-torso LRM20/SRM6, arm lasers and two CT lasers. LRM20 uses the ten-position visual, SRM six; catalog CT lasers are rear-facing under the [combat arc rules](../combat/targeting.md#torso-twisting). Eligible assault draft entry, same model in draft/hangar/combat.

## Imported Panther, Shadow Hawk and Griffin

The existing draft candidates PNT-9R, SHD-2H and GRF-1N use prepared MW5 source models in the hangar and combat, retaining their existing tabletop statistics and draft entries. Their displayed heights are 8.7, 10.5 and 10.5 metres respectively. The models contain 40,503, 29,896 and 24,401 triangles, with source cockpit geometry, weapons, masks and normals. Source joints drive the same shared faster movement and weighted gait as the other imports.

The MW5 loadouts and hardpoint visual mappings select the stock weapons; Shadow Hawk's right-arm laser blueprint references `Arm_Right_EH1_Laser_SKM`. Its head SRM, left torso AC/5 and right torso LRM stay with their corresponding damage roots. Panther has four SRM firing markers and Griffin has ten LRM markers; Shadow Hawk has two SRM and five LRM markers. The Panther and Shadow Hawk source bodies have a few cross-bone torso seam faces; each intact triangle is assigned to its predominant torso region.

## Imported Firestarter, Crusader, Thunderbolt, Victor and Zeus

The existing draft candidates FS9-H, CRD-3R, TDR-5S, VTR-9B and ZEU-6S use MW5 geometry, stock source weapons, exterior cockpits and source-derived joints in the hangar and combat. The existing draft choices and tabletop specifications are unchanged. Their displayed heights are 8.7, 11.1, 11.1, 12.7 and 12.7 metres respectively. The corresponding prepared models contain 28,442, 43,232, 24,785, 25,913 and 29,849 triangles.

The MW5 CRD-3R source locates both SRM 6 visuals on the torso; the tabletop catalog assigns the weapons to the legs. Source visuals remain with their torso damage groups while gameplay uses the existing leg-mounted equipment record. The Firestarter and Zeus also retain tabletop rear-facing equipment records; MW5 source visual mounts and the existing combat firing-arc rules remain unchanged. Crusader source exports are under the DLC4 tree. Each manifest records the input hashes and attachments.

## Additional catalog imports

The 36 remaining exported base-game chassis are eligible in the initial draft according to weight class; existing companies are unchanged. Their selected variants are listed below. `Data/additional-mechs.json` records the pinned stock-data paths, while their entries in `Data/mech-models.json` record the installed game's source hardpoints and weapon blueprints. Their weapon libraries hold every hardpoint visual MW5 provides, like the other imports (see [Weapon hardpoints](../models/runtime.md#weapon-hardpoints)). Each prepared GLB has a manifest with source hashes, rig pivots, geometry counts and the number of source seam or weighted faces assigned to their predominant damage region.

All additional rigs inherit the shared movement speed and weighted gait. The Mauler has an XL engine, double heat sinks and ER lasers; the catalog retains those facts and the UI displays double heat-sink dissipation. XL-engine vulnerability and other unspecified advanced equipment effects remain unmodeled; heat follows the shared combat rules. Its missing unweighted Cockpit export uses the equivalent source Torso_Head transform. The Rifleman's wear and default masks have different dimensions, so the default mask is resampled to preserve the larger wear texture during baking.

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
