# Combat vehicles

Behavior owner for this topic. Related: [values](../tuning/vehicles.md) · [mission opposition](../campaign/missions.md#challenge-rating) · [salvage](../campaign/settlement.md#salvage-and-insurance) · [models](../assets/vehicle-preparation.md).

Land combat vehicles (tracked tanks, wheeled vehicles and hovercraft) fight beside BattleMechs in mission opposition, crewed and commanded by the enemy AI. The company never fields them. Unless this page says otherwise, a vehicle obeys the same detection, targeting, weapon, firing, stress and AI rules as a mech. VTOLs are not used.

## Catalog

`Data/vehicle-catalog.json` lists 39 vehicles, one for each prepared land model except the SRM carriers, whose SRM-10 launchers the game does not model. Each takes its weapons from its model's manifest in order, so each gun fires from its own mount. Tonnage, cruising speed and armour are authored, BattleTech-style figures; `VehicleCatalog` validates them on load.

- **Weapons** use the stock BattleMech figures for their kind, except that they make no heat. A gun on the turret is a turret weapon. Most other guns are front (hull) weapons; the Behemoth's sponson guns are side weapons.
- **Ammunition**: one-ton bins of the stock size, stored in the front: one per launcher, two per autocannon (at most four of a kind), and one shared bin for machine guns.
- **Locations**: Front, Left side, Right side, Rear and, for a turreted vehicle, Turret. Each has armour and internal structure of a tenth of the tonnage, rounded up, in stock points. There is no rear armour.
- **Movement**: walking speed is the cruising speed and running speed half as much again, as for mechs. No vehicle jumps, builds heat, falls or is knocked down.
- **Ids** never repeat a BattleMech's; `UnitCatalog` finds either.

## Hit locations

Each shot strikes the side of the vehicle facing the shooter: the front within 45° of the nose, the rear within 45° of the tail, otherwise the left or right side. A 2d6 roll then gives the location:

| Roll | Location |
| --- | --- |
| 10–12 | Turret, or the side struck when no turret stands |
| 5 | The next location clockwise: from the front, the right side; from a side, the front; from the rear, the left side |
| 9 | The next location anticlockwise: from the front, the left side; from a side, the rear; from the rear, the right side |
| any other | The side struck |

A laser burn on a moving vehicle sweeps, and a PPC's splash spreads, to adjacent locations, as on a mech. The turret is adjacent to every hull location, and each hull location to its two neighbours. Missiles roll locations one by one.

## Damage and defeat

Damage strips armour, then structure. Nothing carries on to another location: damage past a location's structure is lost.

- **Hull location lost**: losing the front, either side or the rear destroys the vehicle. Its crew bails out unhurt; they count as surviving enemies.
- **Turret lost**: the turret's guns are lost, and the vehicle fights on.
- **Destroyed outright**: an ammunition explosion (which also kills the crew) or a burst fuel tank (the crew bails out).
- **Disabled**: the crew was killed, or abandoned the vehicle after panicking, being crippled, or on surrender terms as a mech's pilot would.
- **Crippled**, for surrender and ejection, means any hull location's armour is gone or the vehicle is immobilized.

Disabled and destroyed vehicles leave wrecks that block movement as mech wrecks do. A destroyed vehicle settles askew rather than falling.

## Motive damage

Each damaging hit makes a motive roll at 25%: 2d6, plus 2 for a side hit or 1 for a rear hit, plus 2 for a wheeled vehicle or 3 for a hovercraft.

| Total | Effect |
| --- | --- |
| 7 or less | none |
| 8–9 | Minor: −10% of top speed |
| 10–11 | Moderate: −25% |
| 12–13 | Heavy: −50% |
| 14+ | Immobilized |

Losses add up. When they reach all of the vehicle's speed, it is immobilized. An immobilized vehicle neither drives nor turns its hull, but its turret turns and its guns fire.

## Critical hits

A vehicle rolls on its location's critical table when a hit damages internal structure in a location that still stands. It also rolls when a damaging hit gets lucky, at 1 in 18 (BattleTech's location rolls of 2 and 12), in the location struck.

| 2d6 | Front | Side | Rear | Turret |
| --- | --- | --- | --- | --- |
| 2–5 | — | — | — | — |
| 6 | Driver hit | — | Weapon damaged | Stabilizer |
| 7 | Weapon damaged | Weapon damaged | — | Turret jammed |
| 8 | Stabilizer | Crew stunned | Stabilizer | Weapon damaged |
| 9 | Sensors | Stabilizer | Weapon destroyed | Turret jammed |
| 10 | Crew stunned | Weapon destroyed | Engine hit | Weapon destroyed |
| 11 | Weapon destroyed | Engine hit | Ammunition | Ammunition |
| 12 | Crew killed | Fuel tank | Fuel tank | Turret blown off |

- **Weapon damaged / destroyed**: one working weapon in the location. A damaged weapon fires at +2, as a mech's does. With no weapon there, nothing happens.
- **Stabilizer**: +1 to the location's weapons, cumulative.
- **Sensors**: +1 to every weapon and a quarter less sensor range, as a mech's sensors damage level.
- **Driver hit**: −25% of top speed, as motive damage.
- **Crew stunned**: for 10 seconds the vehicle neither drives, turns its turret nor fires. It reads as shut down.
- **Crew killed**: the vehicle is disabled.
- **Engine hit**: immobilized.
- **Ammunition**: if any bin holds shots, every bin explodes and the vehicle and its crew are destroyed. Otherwise nothing happens.
- **Fuel tank**: the vehicle is destroyed and its crew bails out.
- **Turret jammed**: the turret stays where it points. **Turret blown off**: the turret is lost.

Vehicle criticals and motive rolls draw from their own random stream, so battles without vehicles roll as they did before.

## Turret and arcs

A turret turns all the way round at its weight class's torso-twist rate, the shorter way, toward the vehicle's target, and back to the nose without one. A jammed, lost or stunned turret holds still.

| Mount | Arc |
| --- | --- |
| Turret | 120° about the turret's heading |
| Front | 120° about the hull's heading |
| Left / right side | 120° about the hull's left or right |
| Rear | 120° about the hull's tail |

A hull gun turns only with the hull. A stopped vehicle turns toward its target as a mech does, except that a stopped tracked or wheeled vehicle whose turret carries its guns turns its front to whoever just damaged it ([tactics](tactics.md#enemy-tactics)).

## Terrain

A vehicle crosses the ground its motive type allows, and routes, firing positions, fleeing and placement all use that ground:

- **Tracked and wheeled** vehicles cross land, ice and bridges, and ford water no deeper than 2.5 m. Fords are slow, as for mechs. They may be cut off by a river that a mech would wade.
- **Hovercraft** cross any water, deep water and the sea included, at full speed, but never lava. Their routes favour water the company cannot cross, and the enemy tactics send them onto it ([tactics](tactics.md#enemy-tactics)).
- Steep ground, rocks and buildings block every unit alike. Trees fall before vehicles as before mechs.

Units are placed on ground a mech could stand on. A vehicle placed where its motive type cannot go, such as a tank set down in a deep river, moves to the nearest grid point it can stand on. Navigation for tracked and wheeled vehicles, and for hovercraft, is built from the finished terrain the first time a battle needs it.
