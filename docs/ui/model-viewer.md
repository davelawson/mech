# Model viewer

Main menu **Model Viewer** opens a full-window screen for looking at every model the game draws and playing its animations. It changes no campaign state and is available whether or not a company is loaded. Back, Escape or a still right-click returns to the main menu with focus on its button. Reopening keeps the model that was last on the stage; the first opening shows the lightest mech.

## Layout

- **Catalogue (left).** A 320-pixel tree of every model, under five gold category headings, each split into muted groups:
  - **Mechs** by weight class, lightest first: one line per catalogue variant (`Atlas AS7-D`), on its prepared chassis model in the stock loadout.
  - **Vehicles** by motive type (Tracked, Wheeled, Hovercraft, VTOL), alphabetical: every variant in `Data/vehicle-models.json` ([preparation](../assets/vehicle-preparation.md)).
  - **DropShips** by hull form, alphabetical: every DropShip in `Data/dropship-models.json` ([preparation](../assets/dropship-preparation.md)), so far the Leopard under Aerodyne.
  - **Buildings** by settlement tier (Outskirts, Common, Core), alphabetical: the premade designs, drawn as the battlefield draws them in the first biome each appears in.
  - **Terrain Features**: trees, one per tree shape in the colours of the first biome whose forests grow it, and rock formations, one per shape at the middle of its size range on level ground.

  Only the first group starts open. Clicking a group's row, its arrow, Enter, or Left/Right opens and closes it; choosing a model's line puts it on the stage. Each line's tooltip repeats its details.
- **Stage (right).** The model on a dark disc ringed in the friendly outline colour, lit as the hangar preview is. The disc is sized to the model's footprint and the camera, looking from front-right and a little above, fits the model turned any way together with its disc and the room its animations need (a jump's height, a VTOL's flight, a felled tree's length). Mechs keep their hangar team outline.
- **Details (over the stage, top left).** Name in gold; a muted line of details (mech tonnage, class and role; vehicle motive type, or DropShip hull form, and length × width × height; building tier, height and biomes; tree biomes); then *Animation 2 of 5: Walking*, or *No animations*.
- **Hint (under the stage).** *Right-drag to turn the model · Space for the next animation · Escape to go back.* **Back** is under the catalogue.

## Turning

Turning works as on the [hangar blueprint](hangar.md): right-drag turns the model 0.5° per pixel, and on release it eases back to its starting angle by the shorter way over 0.3 seconds. A right-click that moves no more than 5 pixels goes back instead. Choosing another model starts it at its starting angle.

## Animations

Space plays the next animation, after the last returning to the first, even while a button or the catalogue has focus. A model's first animation is the model at rest, and a newly chosen model starts there. Animations loop.

| Model | Animations |
| --- | --- |
| Mech | Standing, Walking and Running at the mech's own speeds (in place), Torso twist (to its limit each way over 4 s), Jump (jump-capable mechs only: a 2.4 s flight with jets, the landing crouch, a pause), Knockdown and stand up (the hangar's loop at combat speed) |
| Tracked vehicle | Still, Turret traverse |
| Wheeled vehicle | Still, Turret traverse (if it has a moving mount), Driving (wheels rolling) |
| Hovercraft | Still, Turret traverse (if it has a moving mount), Hovering (riding a little above the ground) |
| VTOL | Landed, Turret traverse (if it has a moving mount), Flying (rotors spin up, it lifts off 4 m, hovers and sets down) |
| DropShip | Landed, Bay doors (shut 1.5 s, the side and bomb bay doors open over 5 s along MW5's door animations, stay open 3 s, close over 5 s) |
| Tree | Standing, Knocked down (topples as on the battlefield, lies a while, stands again) |
| Building, rock formation | None |

Vehicles sound as they animate, flat on the Effects bus ([audio](../audio/runtime.md#battlefield)). Engines idle when the vehicle is still or traversing. A wheeled vehicle's engine revs up while it drives, with its wheels rumbling. A hovercraft's turbine winds up while it hovers. A VTOL is silent landed; in flight its rotor beats faster and louder as it spins up and down. Other models, and leaving the viewer, are silent.

**Turret traverse** swings a tank's turret 150° each way; other mounts swing between the yaw and pitch limits their manifest records, and guns elevate and depress in their own time. A fixed gun mount, such as the Hetzer's, only elevates.
