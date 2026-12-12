# Preparing DropShip models

Offline preparation of MechWarrior 5 DropShips as runtime models. The [Model Viewer](../ui/model-viewer.md) shows them, and every battle with a [drop phase](../combat/movement.md#drop-phase) flies each lance in aboard a Leopard. Only the Leopard is prepared. Vehicle preparation, whose scale and paint this follows, is in [Preparing vehicle models](vehicle-preparation.md).

## Source exports

The exports live outside the project in `~/Models/MW5Mercenaries/`, beside the mech and vehicle exports:

```sh
python3 -I ~/Models/MW5Mercenaries/extract-dropships.py --list   # resolve only
python3 -I ~/Models/MW5Mercenaries/extract-dropships.py          # export meshes, textures, door animations and dropships.json
```

`extract-dropships.py` resolves the Leopard blueprint with the vehicles' `ue_assembly.py` and adds what that resolver cannot recover from the cooked packages:

- **Child actors.** The Leopard's construction script sets its bay doors' and landing gear's classes (`SideBayDoor`, `BombBayDoor`, `LandingGear`), so the script names them per component.
- **Static mesh sockets.** The hull mesh's eight `Leopard_Bay<n>_SideDoor` and `Leopard_Bay<n>_BombDoor` sockets place the doors.
- **Door animations.** `Leopard_SideDoor_OpenClose_ANI` (31 frames at 31 fps) and `Leopard_BombDoor_OpenClose_ANI` (151 frames at 30.2 fps) export as ActorX `.psa` files. They are read into per-frame bone transforms relative to the parent bone, in Unreal space. UE Viewer mirrors Y in that format and ActorX stores non-root rotations conjugated; the reader undoes both.
- **Base-material maps.** The hull's trim sheet, heat-shield tiles and bay insulation keep their maps on base materials, not as instance parameters, so the script exports them by name.

Thruster effects, ground effects, collision blockers, audio emitters and the eight turret spawners are left out; the thrusters' positions are kept by hand in `Data/dropship-models.json` (see below). The holotable bakedown `Leopard_EXT_Complete` does not parse in UE Viewer and is not used.

## Preparing

```sh
python3 scripts/prepare-dropship.py --all
scripts/mech test mech-visuals model-viewer
```

`Data/dropship-models.json` lists each prepared DropShip (`id`, display `name`, `hull` form for the viewer's group, MW5 `blueprint`) and its `thrusters`: groups by `role` and nozzle `radius`, each nozzle `at` a point in metres in the model's space. Preparation ignores them. The Leopard's 26 come from its blueprint's thruster child actors: 20 `lift` (twelve small and two large under the nose, six under the wings), which fire down, and 6 `drive` (two main and four flight thrusters at the tail), which fire back. The scale is the vehicles' shared factor in `Data/vehicle-models.json`, 0.653 game metres per MW5 metre, so the Leopard is 88.3 m long, 108.2 m across the wings and 35.2 m tall on its gear. Preparation needs Python 3 and Pillow, is deterministic, and takes about 30 seconds.

**Assembly** (`scripts/prepare_mw5_dropship.py`) follows the vehicles' attachment rules: a child actor's root takes its component's world transform times its own template transform, and other components compose parent world, socket and relative transform. A socket can be a static mesh socket as well as a skeletal mesh bone.

## Model contract

`Assets/Models/Dropships/<Id>.glb` uses the vehicles' axes: forward is negative Z, up positive Y, right positive X, and the lowest vertex (the landing gear's feet) rests on y = 0. Nodes carry rotation and translation only, in authored units of 3.5 metres.

- **Hull parts.** `Exterior`, `RearDoor` and `ProxyInterior` (the low-detail bay interior seen through open doors) are top-level nodes. `LandingGear` is a pivot with its mesh beneath.
- **Doors.** Each door is a pivot named after its component (`SideBayDoor1`–`4`, `BombBayDoor1`–`4`) at its hull socket. Its rig is split by each triangle's dominant bone into rigid `<Pivot>_<Bone>` nodes that keep the rig's hierarchy (`BombBayDoor1_InnerDoor_Left` under `BombBayDoor1_OuterDoor_Left` under `BombBayDoor1_Platform`).
- **Shared meshes.** Identical door meshes are written once and shared by every door node, so the 563,000 drawn triangles are 211,000 stored ones (10.8 MB).

`DropshipModel` (`Scripts/DropshipModel.cs`) loads a prepared DropShip in metres for both, poses its doors by fraction open, finds its bomb bays, where the battlefield stands its mechs, and fires its thrusters with the jump jets' `RocketExhaust` plume; in flight the battlefield hides `LandingGear`.

Each `<Id>.json` manifest records the size in metres, drawn and stored triangle counts, parts, source file hashes, and `animations`. `animations["Bay doors"]` holds, per door rig, the source animation and its length, the pivots that use it, and for every bone that moves, 32 evenly spaced keys of its local transform (translation in authored units, then the rotation quaternion x, y, z, w) from shut to open. Preparation checks that each animation starts at its rig's bind pose.

## Materials

Paint follows the vehicles' olive palette (`prepare_mw5_vehicle.py`). Each source material is baked once into `Assets/Models/Dropships/Textures/<Material>_Paint.png` and `_Normal.png`, referenced from the GLB by relative URI, with the mech texture import settings.

- **Hull trim sheet** (`Leopard_EXT_Trim`, most of the hull and the side doors' trim): olive shaded by the sheet's detail map, with its normal map. MW5's two-tone hull pattern uses a second UV set and is left out.
- **Heat-shield tiles and bay insulation:** dark machinery shaded by their colour maps. The bay interior's walls are steel.
- **Bay and door machinery** (MW5's interior blend materials): steel shaded by the first layer's colour map, with its normal map.
- **Side door outer skins and the rear door:** the vehicles' paint-mask and wear bake.
- **Glass** is the mechs' amber canopy. The landing gear is flat machinery and the cyan door lights flat cyan. The decal cards (hatch markings, damage) and the faction logo are dropped.

## Verification

`mech-visuals` checks every listed DropShip:

- it loads and rests on the ground at its manifest size;
- it uses its baked paint with normal maps;
- it keeps every door part its manifest animates;
- every texture has the mech import settings.

`model-viewer` checks that the Leopard's side and bomb bay doors open and close; `combat-ui` checks the Leopard flying in on its drive thrusters and hovering on its lift thrusters over a drop site in battle (`dropship-approach` and `dropship-drop` captures).
