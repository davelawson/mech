# Runtime model contract

Runtime model contract.

## True BattleTech mech heights

Mechs stand at their canonical BattleTech heights, 8–14 metres, instead of 36–60 metres. One authored model unit is now 3.5 metres (`CombatRules.MetresPerModelUnit`), so the Atlas stands 14 metres tall and the Locust and Flea 7.8 metres, and every chassis keeps its size relative to the others. Ranges, speeds, sensors, the arena and terrain relief are unchanged, so battles play out over the same canonical distances.

- **Bodies.** Everything tied to a mech's body shrinks by the same 7/30 (`CombatRules.BodyScale`): its occupied radius (2.275 metres), detection and firing height (5.25 metres), group-move and landing spacing, the rock clearance a jump arcs over, battlefield markers (facing lines, selection rings, labels), and every weapon, destruction, critical-hit, ejection and dust effect. Hills and rocks hide mechs far more often, because sight now runs only 5.25 metres above the ground.

- **Props.** Rocks and buildings shrink by the same factor: rocks stand 7–47 metres tall and buildings 3.5–14 metres. Settlement layouts, roads and bridges halve, to 25-metre lots, 30-metre streets, 20-metre roads and 30-metre bridge decks. Trees keep their size, about as tall as a mech, and forests keep their density.

- **Navigation.** The heightfield and navigation grid is 15 metres instead of 30, so the narrower streets stay walkable. Steep ground blocks movement in whole heightfield triangles, so a mech never wedges against a thin sliver of slope. A mech boxed in by steep ground slides along whatever opens within a few metres, backing out if it must. A mech following a route goes on to its next waypoint once within 16.5 m of the current one only when the way there is clear, so it never cuts round the end of a cliff and presses against it; within 6 m of a waypoint it always goes on. Where a mech's footprint still meets a sliver of steep footing narrower than 10 cm, a slow step that would land in it steps 10 cm across it instead, when the footing there is clear. Mechs keep 1 m of clearance from steep footing, and a ledge in a cliff or a notch along a ridge that no route reaches counts as cliff, so a walk or a jump never strands a mech there; a jump never lands where no route can start. Route searches are budgeted, so a mech that is stranded or wedged anyway cannot slow the game. Map generation and long routes cost about three to four times as much as before.

- **Camera.** The closest zoom is 42 metres of view height instead of 180, so a mech fills the screen as before. The starting and overview zooms are unchanged.

- **Gait.** Legs are shorter while ground speeds stay canonical, so every chassis now steps at its full leg reach and quickens its steps with speed. A running Locust lands about 6.8 footfalls a second, 4.9 metres apart.

See [current tuning values](../combat-tuning.md).

## Mech models and condition display

Prepared MechWarrior 5 geometry supplies the 49 catalog chassis, using olive paint, amber exterior cockpits, team outlines and shared articulated locomotion. Importing models does not alter roster illustrations or gameplay specifications.

## Model contract

`Scripts/MechModel.cs` provides the factory and shared rendering/condition contract used by both combat and the hangar. `Scripts/PreparedMechModels.cs` is the single table of prepared chassis: each catalog chassis whose manifest exists in `Assets/Models/` maps to its GLB name and locomotion rig. `Scripts/PreparedModelLoader.cs` loads those GLBs, attaches rigid sections to damage roots and gives each instance independent team outlines. Chassis without an imported model use the generic geometry.

The table is generated; do not edit it by hand. `python3 scripts/generate-mech-rigs.py` reads rig pivots from each manifest and gait tuning from `Data/mech-gaits.json`, where `weighted` sets every chassis's [weighted gait](locomotion.md#shared-locomotion) by tonnage and height, `tuned` holds hand-tuned gaits by chassis ID and `default` applies to every other prepared chassis; tuned or default settings override weighted ones. Rerun it after preparing a model or changing a gait.

## Preparing models

Firing markers are named by weapon kind: `MissileTube` for SRMs, `LrmTube` for LRMs, `CannonMuzzle` for autocannons and `WeaponMuzzle_<part>` for other weapons.

- There are eight `Node3D` location roots. Every mesh, including weapons, visor and joints, belongs beneath one root.

- Shoulder slabs belong to arms; chest PPCs belong to side torsos. Hiding a destroyed location hides all its details. Combat's existing side-torso destruction also removes its attached arm.

- Local forward is negative Z, local up is positive Y, and the mech's anatomical right is positive X. The origin is at ground level. Model dimensions are scaled by the existing tonnage factor, then rendered at 3.5 metres per authored unit (`MechModel.MetresPerModelUnit`, set by `CombatRules.MetresPerModelUnit`), so every chassis stands 7.8–14 metres tall.

- Knocked-down poses (`PoseProne`, `AnimateStandUp`) use the same rig. They set world-frame torso, thigh, shin, foot and arm angles for each key and return a root posture (pitch and offset). The offset keeps the ankles where they stand and rests the lowest visible vertex, sampled from each mesh, on the ground. Arm angles are measured from each arm's rest direction, so arms that rest pointing forward (the Wolverine's cannon) still brace downward. Rearward knees mirror the leg angles and fold half as far in the crouch. `scripts/mech capture mech-visuals` saves side-view sheets of the keys as `TestResults/stand-up-<chassis>.png`.

- `SetCondition` accepts an intact-location predicate from combat or owned condition. The hangar preview shows the selected owned mech's current condition.

The silhouette should read at normal battlefield zoom. Individual visible locations should read through shape, seams and spacing at close zoom. This does not require small surface details to remain legible at the arena overview.

## Weapon hardpoints

A model shows the visuals for its spec's weapons, not just its stock loadout. MW5 exports every weapon visual a chassis's hardpoints accept, and preparation keeps those alongside the stock model. Libraries contain the visuals available in that chassis’s source export; see Coverage below. The source export must include all of the chassis's weapon meshes (`python3 ~/Models/MW5Mercenaries/extract.py --weapons <Chassis>...`); without them, a chassis's hardpoints offer only their stock visuals and non-stock weapons are unmounted.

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
