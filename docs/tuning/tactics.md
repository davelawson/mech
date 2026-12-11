# Tactics

Numerical defaults.

## Enemy tactics

The [enemy tactics](../combat/tactics.md#enemy-tactics) use these starting values, in `CombatRules` (`Scripts/EnemyTactics.cs`).

| Value | Setting |
|---|---|
| Enemy lances | Up to 4 mechs; as few lances as hold the force, dealt heaviest first |
| Decisions | Every 0.5 s in contact, and at once on first contact; movement goals, kept range included, are worked out only then |
| Target score | 100 base, +60 in reach, +40 × rank factor for the focus, +10 per mate in reach, +40 × visible damage share, +20 down or shut down, +0.1 per ton, −4 per 100 m; never below 1 |
| Target switching | Kept at least 8 s; replaced only by a target scoring 1.25 times as much |
| Covering a mate | +60 to whoever hit a mate pulling back in the last 5 s; a switch onto it needs only a higher score, with no hold |
| In range | Within 150 m of the preferred distance |
| Strafing | Aims 80 m ahead along the circle at the preferred distance; reverses after 10–20 s, or when the goal it can reach lies more than 40 m off |
| Standing still | Beyond every visible enemy's longest stock weapon range plus 60 m |
| Under fire | Shot at within the last 5 s |
| Spacing | Movement goals at least 60 m from mates |
| Advance | Out of contact, the anchor's lane on the centre line: 10% of its x position as the advance begins, mechs 100 m apart |
| Separated | Over 300 m from the anchor with no mate within 300 m; regrouping runs to 100 m from the anchor and ends within 150 m |
| Joining | The last fighting mech of a group joins another whose anchor stands within 1,000 m |
| Pull-back | 200 m behind the group's front; damage window 15 s; return after 20 s back without a hit |
| Routing | Lost a location, or armor plus structure at half stock or less; Panicked pilots rout at 1.5 |
| Route searches | A unit that found no route, or none leading on, searches again after 1 s; a route is replanned at most every 0.5 s; at most 2 searches per 0.05 s step |
| Fire support | LRMs give at least 50% of a full forward volley's damage; in contact its goals stay 100 m farther from the focus than the anchor; in the advance it heads 100 m short of the lane and crawls at 10 km/h until 100 m behind the anchor |
| Scout | 35 t or less with a run of at least 97 km/h; in the advance it heads 600 m beyond the lane at its own walk, crawling at 10 km/h while 600 m or more ahead of the anchor |
| Heat limit | 12 pulling back or fleeing; 28 as the last of a group of several, or with the focus seen in detail showing a location stripped of armor; otherwise 20. Walks when hot at its limit or 20, whichever is higher |
| Vehicles | Shuttling to 50 m either side of the preferred distance, turning back within 12 m of an end; a stopped turreted tracked or wheeled vehicle fronts whoever damaged it in the last 5 s; hovercraft take water the company cannot cross within 100 m of a goal or of themselves (300 m once on it) and plan routes as if it were 1.5 times as quick (`ShuttleSpan`, `ShuttleArrival`, `HoverRefugeReach`, `HoverRefugeHold`, `HoverRefugeRouteFactor`) |
| Ammo economy | 0; 4 once the most-spent ammunition kind feeding a usable weapon is below half its full load; 8 below a fifth |

| Rank | Focus factor | Pull-back damage share | Pulls back when | Strafes | Rout ratio |
|---|---|---|---|---|---|
| Corporal (or below) | 0.25 | 35% | Panicked | No | 2.0 |
| Sergeant | 0.5 | 30% | Stressed | Yes | 2.5 |
| Lieutenant | 1 | 25% | Stressed | Yes | 3.0 |
| Captain | 1.25 | 20% | Stressed | Yes | 3.5 |
