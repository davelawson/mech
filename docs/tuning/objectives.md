# Objectives

Numerical defaults.

## Drop phase

| Value | Default |
| --- | --- |
| Drop zone | The whole edge less 200 m at each end; 200 m to 1,152 m (20% of the arena) in from the edge |
| Edge | Standard battles: random from the terrain seed, the enemy on the opposite edge. Patrols: the start edge |
| Drop site | 100 m radius; centre inside the zone; centres at least 200 m apart |
| Landing | Decided when the drop phase ends: random passable points in the site, on the main connected region, at least 40 m apart, facing into the arena |
| Enemy lances | The opposition in fours, in order, each at a random valid site in the enemy zone |
| Default sites | 300 m apart along the zone, centred, 960 m in from the edge (no drop phase, and Force Start's fallback) |
| Terrain | Lakes, ice, deep water and lava keep out of both zones; the clear band 960 m in from each edge stays connected |
| DropShip approach | One Leopard per lance, starting 1,400 m short of its hover point at 500 m/s (1,800 km/h), braking evenly to a hover over the last 600 m; 4 s in all |
| Drop | Bomb bays open over 2.5 s as it brakes; it hovers 1 s, releasing its mechs evenly over it, the first as it stops; each comes down over 4 s, so the first is down 8 s into the battle and a lance of four by 8.75 s |
| DropShip departure | It turns about over 6 s, closing its bays over the first 2.5 s, then leaves over 14 s |
| DropShip flight (drawn only) | 40 m above the highest ground, rock or building under its hull; glides in no steeper than 1 in 4; climbs 60 m as it turns to leave; drawn only while its whole hull (55 m from its centre) is inside the arena |

The numbers live in `CombatRules` (`Scripts/Drop.cs`); the drawn flight's in `DropshipFlight` (`Scripts/DropshipFlight.cs`).

## Control zones

| Value | Default |
| --- | --- |
| Radius | 500 m |
| Capture time | 30 s from one end to the other for one leading unit; N leading units take 30 ÷ N s, with no cap |

The numbers live in `CombatRules` (`Scripts/ControlZone.cs`).

## Take and Hold

| Value | Default |
| --- | --- |
| Garrison and each wave | 0.5 × the challenge rating each, standard weight odds (`MissionTuning.GarrisonShare`, `WaveShare`) |
| Waves | 1, 2 or 3, equally likely |
| Objective settlement | 15–25 buildings, centred within 800 m of the arena centre |
| Garrison posts | Random inside 90% of the zone's radius, at least 40 m apart |
| Garrison leash | 250 m beyond the zone's edge |
| Wave timing | 180 s after the previous wave or the capture, or 5 s after no enemy is fighting, whichever is sooner |
| Wave arrival | 1,500 m beyond the zone's edge (2,000 m from the centre), at least 200 m inside the arena's edges |
| Wave lances | Up to four mechs, each lance at a 100 m site within 200 m of the arrival point, mechs at least 40 m apart and from any standing mech |
| Wave approach | Heads for the centre until within 250 m of it |

The numbers live in `CombatRules` (`Scripts/TakeAndHold.cs`).

## Patrols

| Value | Default |
| --- | --- |
| Visit radius | 100 m around the current patrol point |
| Extraction zone | 150 m radius, centred 150 m in from its edge so it touches the edge |
| Start | The drop zone on the start edge; default sites centred at a random point along it, 960 m in |
| Patrol points | At least 400 m from every edge; 800 m from each other, the start and extraction, relaxed by 20% at a time if they cannot fit |
| Clearings | 150 m around each nominal start position, their centre and each patrol point, 200 m around the extraction zone |
| Objectives and the drop zone | Patrol points and the extraction zone lie wholly outside the drop zone; a group post moved into it is pushed 100 m beyond it |
| Group posts | Leg midpoint, moved sideways by up to 300 m; members spiral out from the post at least 29 m apart |
| Reaction to fire | 1 s after the attack resolves: flight time, or at once for a laser |
| Search | Random points within 500 m of the lead, for 30 s after any member comes within 60 m of it or all have stopped near it |

The visiting order tries every order of the patrol points, up to six, and keeps the shortest walking route from the start's centre to the extraction zone. The numbers live in `CombatRules` (`Scripts/Patrol.cs`).
