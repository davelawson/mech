# Preparing vehicle models

Offline preparation of MechWarrior 5 combat vehicles (tanks, hovercraft, wheeled vehicles and VTOLs) as runtime models. The [Model Viewer](../ui/model-viewer.md) shows every one; the land vehicles also fight as [combat vehicles](../combat/vehicles.md). Mech preparation is in [Preparing mech assets](mech-preparation.md), DropShips in [Preparing DropShip models](dropship-preparation.md).

## Source exports

The exports live outside the project in `~/Models/MW5Mercenaries/`, next to the mech exports:

```sh
python3 -I ~/Models/MW5Mercenaries/extract-vehicles.py --list   # resolve only
python3 -I ~/Models/MW5Mercenaries/extract-vehicles.py          # export meshes, textures and vehicles.json
```

`extract-vehicles.py` finds every blueprint under `Objects/Tanks`, `Objects/VTOL` and their DLC trees that derives from MW5's `Tank` or `AbstractVTOL` class: 79 variants, with civilian vehicles left out. `ue_assembly.py` resolves each one into its component tree from the cooked packages that `umodel -save` caches in `~/UmodelSaved/`:

- **Class chain.** Native components come from each class default object, the rest from Simple Construction Script nodes and inherited-component overrides. Cooked templates store only the properties that differ from their parent, so properties merge from the base class down.
- **Child actors.** A turret or weapon mount's class comes from the template's `ChildActorClass`, from `SetChildActorClass` calls in the construction script (a class constant or a class-default variable such as the J. Edgar's `Turret`), or, for a tank's `TurretActor`, from the class default `TurretBlueprint`.
- **Meshes.** A component's mesh comes from `SkeletalMesh`, `StaticMesh` or a destructible piece's `InitialMesh`; weapon component classes can supply their own. Collision, debris, damage-state, light and hidden meshes are skipped.

The script exports every visible mesh as glTF and the paint, detail, wear and normal maps that their materials name. It writes `vehicles.json`, which holds each vehicle's tree (parent, socket, relative transform, mesh, MW5 weapon data asset, pivot limits) and each material's texture and colour parameters. A few cooked material references name a texture that only exists with a suffix (`Manticore_RGB` is `Manticore_RGB_2`); the exporter resolves them to the same-folder asset.

MW5 shares hulls heavily. Every tracked tank uses the `Manticore_SKM` hull, scaled per variant (the Scorpion's root is 0.7), with its own turret. Hovercraft use `Jedgar_SKM`. The Hetzer, Riverjack, Warrior and Igor have hulls of their own.

## Preparing

```sh
python3 scripts/prepare-vehicle.py --all
python3 scripts/prepare-vehicle.py Scorpion "LRM Carrier 20"
scripts/mech test mech-visuals
```

`Data/vehicle-models.json` lists the 49 prepared variants (`id`, display `name`, MW5 `blueprint`) and the shared scale. It includes only variants whose weapons the game models: Inner Sphere lasers, PPCs, flamers, machine guns, AC/2–20, SRMs and LRMs. Clan, LB-X, Ultra, Gauss, light-AC, heavy-rifle, MRM, pulse, ER, Streak, Artemis and Arrow IV variants are left out, as are the Fancy Warrior (a decorative VTOL skin) and the DLC1 convoy test vehicle. Preparation needs Python 3 and Pillow and is deterministic; reruns write byte-identical files. Raw exports stay outside the project.

**Scale.** One factor serves every vehicle: 0.653 game metres per MW5 metre, the median ratio of each prepared mech's displayed height to its MW5 height. Models are written in authored units of 3.5 metres (`MechModel.MetresPerModelUnit`) and have no tonnage factor.

**Assembly** (`scripts/prepare_mw5_vehicle.py`) follows Unreal's attachment rules:

- An actor's root takes its child actor component's world transform times the root template's own transform, as UE 4.26 spawning does.
- Other components compose parent world, socket and relative transform.
- Sockets on a skeletal mesh are its bones, in bind pose.

## Model contract

Each `Assets/Models/Vehicles/<Id>.glb` mirrors the source hierarchy, so every pivot is at its source position:

- **Axes and origin.** The axes match mech models: forward is negative Z, up is positive Y, right is positive X. The lowest vertex rests on y = 0.
- **Hull.** The skinned hull is split by its dominant bone into rigid `Hull_<Bone>` meshes under `Hull`, each at its bone's pivot: body, tracks, wheels, hover blowers and flaps, VTOL rotors, landing gear and flaps.
- **Turret and pivots.** Each child actor is a pivot node, named by its component path: `Turret` for a tank's turret actor, nested pivots such as `Turret_PontDefense_MainGun`. The node sits at the component's world frame, so turret yaw and gun pitch turn about the source axes. A turret or weapon actor's meshes are its children.
- **Hull mounts.** Components attached to a hull bone hang under that bone's node, such as a bow machine gun under `Hull_Body`. Mounts on bones without geometry of their own hang under `Hull`.
- **Firing markers.** Each weapon mesh keeps its source `Fire*` bones as `<WeaponNode>_Fire<nn>` children. Invisible launchers (MW5's blank missile boxes) keep their markers with no mesh.
- **Scale in nodes.** Node transforms carry rotation and translation only. Scales are baked into the vertices, and mirrored mounts (the Behemoth's right gun arm, the Warrior's right wing pod) have their triangle winding reversed.

Each `<Id>.json` manifest records:

- the motive type: tracked, wheeled (MW5 files wheeled hulls with the tanks; their rigs have wheel bones), hover or VTOL;
- the hull, scale, size in metres, triangle counts and source file hashes;
- `pivots`: each child actor's blueprint with its yaw and pitch limits (`yaw: null` means unbounded);
- `weapons`: each weapon's MW5 weapon data asset, its node, mesh and firing markers.

## Materials

Paint uses the mech olive palette (`mech_asset_tools.paint`). Each source material is baked once into `Assets/Models/Vehicles/Textures/<Material>_Paint.png` and `_Normal.png`, which every GLB that uses it references by relative URI. Godot loads the shared imported textures rather than extracting copies per model.

- **Vehicle blend materials.** The paint-region mask selects olive (R), light olive (G), steel (B) or dark machinery. The source detail map adds grime and panel shading without darkening the paint overall.
- **Mech-style materials.** The paint mask (often flat red or black) and the wear mask's blue channel select paint and wear, as on mechs.
- **Normal maps.** Normal maps convert from DirectX's green channel to OpenGL's. Baked maps are at most 1024 px and use the mech `TEXTURE_IMPORT` settings.
- **Flat materials.** Weapon barrels, launchers and rubber have flat colours. VTOL glazing is the mechs' amber canopy, and MW5's `NoDraw` material is dropped.

## Verification

`mech-visuals` checks every listed vehicle:

- it loads, rests on the ground at its manifest size, and uses the shared paint with normal maps;
- it keeps every manifest pivot, weapon mount and firing marker;
- every shared texture has the mech import settings.

## Prepared vehicles

Sizes are length × width × height in metres. Weapons are MW5 weapon data assets.

| Vehicle | MW5 blueprint | Type | Hull | Size | Weapons |
| --- | --- | --- | --- | --- | --- |
| Behemoth | `Behemoth` | tracked | Manticore | 8.6 × 5.0 × 5.8 | 2× Autocannon10, 4× LRM5, 4× MachineGun, 4× SRM2, 2× SRM6 |
| Behemoth (Armor) | `Behemoth_Armor` | tracked | Manticore | 8.6 × 5.0 × 5.8 | 2× Autocannon10, 4× LRM5, 2× SRM6 |
| Bulldog | `Bulldog` | tracked | Manticore | 7.3 × 4.2 × 3.9 | LargeLaser, MachineGun, 2× SRM4 |
| Bulldog AC/2 | `Bulldog_AC2` | tracked | Manticore | 8.0 × 4.2 × 3.9 | 2× Autocannon2, MachineGun, 2× SRM4 |
| Bulldog LRM | `Bulldog_LRM` | tracked | Manticore | 7.3 × 4.2 × 4.0 | LRM20, MachineGun, 2× SRM4 |
| Condor | `Condor` | hover | J. Edgar | 6.7 × 4.5 × 2.9 | Autocannon5, MachineGun, 2× MediumLaser |
| Condor (Davion) | `Condor_Davion` | hover | J. Edgar | 6.7 × 4.5 × 2.9 | 2× Autocannon2, MachineGun |
| Condor (Liao) | `Condor_Liao` | hover | J. Edgar | 6.7 × 4.5 × 2.9 | MachineGun, 4× MediumLaser |
| Demolisher | `Demolisher` | tracked | Manticore | 10.5 × 6.0 × 4.4 | 2× Autocannon20 |
| Drillson | `Drillson` | hover | J. Edgar | 6.3 × 4.5 × 3.4 | LRM10, LargeLaser, 2× MachineGun, 2× SRM2 |
| Drillson SRM | `Drillson_SRM` | hover | J. Edgar | 6.3 × 4.5 × 3.4 | LargeLaser, 2× MachineGun, 6× SRM2 |
| Harasser | `Harasser_ML_x2` | hover | J. Edgar | 5.7 × 3.0 × 2.7 | 2× MediumLaser |
| Harasser LRM | `Harasser_LRM10` | hover | J. Edgar | 5.7 × 3.0 × 2.6 | LRM10 |
| Hetzer | `Hetzer` | wheeled | Hetzer | 4.9 × 3.0 × 2.9 | Autocannon20 |
| Hetzer Laser | `Hetzer_Laser` | wheeled | Hetzer | 4.2 × 3.0 × 2.9 | 4× MediumLaser |
| Hetzer SRM | `Hetzer_SRM` | wheeled | Hetzer | 3.8 × 3.0 × 2.9 | 5× SRM6 |
| Igor | `VTOL_Igor` | VTOL | Igor | 20.0 × 14.0 × 7.4 | 2× Autocannon5 |
| Igor AC/10 | `VTOL_Igor_AC10_1x1` | VTOL | Igor | 20.0 × 14.0 × 7.6 | 2× Autocannon10 |
| Igor AC/2 | `VTOL_Igor_AC2_2x2` | VTOL | Igor | 20.0 × 14.0 × 7.4 | 4× Autocannon2 |
| J. Edgar | `Jedgar` | hover | J. Edgar | 5.7 × 3.0 × 2.7 | MediumLaser, 2× SRM2 |
| J. Edgar Flamer | `Jedgar_Flamer` | hover | J. Edgar | 5.7 × 3.0 × 2.7 | 2× Flamer, MediumLaser |
| J. Edgar MG | `Jedgar_MachineGun` | hover | J. Edgar | 5.7 × 3.0 × 2.7 | 2× MachineGun, MediumLaser |
| LRM Carrier 20/40/60 | `MissileCarrier_LRM20/40/60` | tracked | Manticore | 8.4 × 5.0 × 4.5 | 2×/4×/6× LRM10 |
| Manticore | `Manticore` | tracked | Manticore | 8.8 × 5.0 × 4.0 | LRM10, MediumLaser, PPC, SRM6 |
| Ontos | `Ontos` | tracked | Manticore | 8.4 × 5.0 × 6.0 | 2× LRM5, 8× MediumLaser |
| Ontos LRM | `Ontos_LRM` | tracked | Manticore | 8.4 × 5.0 × 6.0 | 2× LRM10, 2× LRM20 |
| Partisan | `Partisan` | tracked | Manticore | 11.2 × 6.0 × 4.3 | 4× Autocannon5, 2× MachineGun |
| Partisan AC/2 | `Partisan_AC2_x5_MG_x2` | tracked | Manticore | 11.3 × 6.0 × 4.3 | 5× Autocannon2, 2× MachineGun |
| Patton | `Patton` | tracked | Manticore | 8.9 × 5.0 × 3.4 | Autocannon10, Flamer, LRM5, SmallLaser |
| Po | `PoHeavyTank` | tracked | Manticore | 7.3 × 4.2 × 3.8 | Autocannon10, 2× MachineGun |
| Riverjack | `Riverjack` | wheeled | Riverjack | 2.9 × 1.6 × 1.7 | MachineGun |
| Riverjack Inferno / SRM | `Riverjack_Inferno` / `_SRM` | wheeled | Riverjack | 2.9 × 1.6 × 1.7 | SRM2 (Inferno / standard) |
| Schrek | `Schrek` | tracked | Manticore | 10.5 × 6.0 × 4.3 | 2× MachineGun, 3× PPC |
| Scorpion | `Scorpion` | tracked | Manticore | 6.6 × 3.5 × 2.4 | Autocannon5, MachineGun |
| Scorpion Laser | `Scorpion_ML_x2_MG` | tracked | Manticore | 5.9 × 3.5 × 2.4 | MachineGun, 2× MediumLaser |
| Scorpion LRM | `Scorpion_LRM10+5` | tracked | Manticore | 5.9 × 3.5 × 2.9 | LRM10, LRM5, MachineGun |
| Scorpion SRM | `Scorpion_SRM6x2` | tracked | Manticore | 5.9 × 3.5 × 2.4 | MachineGun, 2× SRM6 |
| SRM Carrier 20/40/60 | `MissileCarrier_SRM20/40/60` | tracked | Manticore | 8.4 × 5.0 × 4.5 | 2×/4×/6× SRM10 |
| Von Luckner | `VonLuckner` | tracked | Manticore | 8.2 × 4.2 × 4.1 | Autocannon20, Flamer, LRM10, MachineGun, SRM4, 2× SRM6 |
| Von Luckner K70 | `VonLuckner_K70` | tracked | Manticore | 8.2 × 4.2 × 4.1 | Autocannon10, Flamer, LRM10, MachineGun, PPC, SRM4 |
| Warrior | `VTOL_Warrior` | VTOL | Warrior | 9.8 × 8.1 × 2.6 | MediumLaser, 2× SRM2 |
| Warrior AC/2 | `VTOL_Warrior_AC2` | VTOL | Warrior | 9.8 × 8.1 × 2.6 | Autocannon2, 2× SRM2 |
| Warrior AC/5 | `VTOL_Warrior_AC5` | VTOL | Warrior | 9.8 × 8.1 × 2.6 | Autocannon5 |
| Warrior LRM | `VTOL_Warrior_LRM` | VTOL | Warrior | 9.8 × 8.1 × 2.7 | LRM10, 2× SRM2 |

The MW5 weapon names carry suffixes for MW5's own tuning (`Autocannon5_Scorpion`, `LRM10_LRMCarrier`, `SRM2_Stream`); the manifests keep them as written.
