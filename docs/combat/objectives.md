# Objectives

Behavior owner for this topic. Related: [Objective defaults](../tuning/objectives.md) · [Objective UI](../ui/missions.md#objective-markers).

## Patrols

A [patrol](../campaign/missions.md#patrols) is fought on its own layout. The numbers are in [combat tuning](../tuning/objectives.md#patrols).

- **Layout.** The company's [drop zone](movement.md#drop-phase) lies on a random start edge; lances without a chosen site drop around a random point along it. The extraction zone touches a different edge. The patrol points and the extraction zone lie wholly outside the drop zone, and a group's post moved into it is moved back out. The patrol points lie at least 400 m from every edge and, where they fit, 800 m from each other, the start and the extraction zone. They are then visited in the order that walks least from the start, through every point, to extraction, measured along the battlefield's paths. Terrain generation keeps the start, every point and the extraction zone clear and connected. Everything follows from the terrain seed, so co-op replicas rebuild the same layout.

- **Enemy groups.** One group guards each leg between consecutive locations, posted around the leg's midpoint, moved sideways by up to 300 m, each mech facing a random way. There is no group between the deployment and the first point.

- **Passive.** A group starts passive: powered and ready, but unaware of the company. It stands still and neither turns, twists its torso nor fires, and it ignores what the rest of its side has detected.

- **Waking.** A group becomes active, and stays active, when one of its own mechs detects a company mech by its own range, sight and [detection delay](targeting.md#sensors-and-pilot-budgets), or one second after an attack on one of its mechs resolves, hit or miss, even from beyond its sensors. An attack resolves when the shot or salvo lands or reaches its miss point, at once for a laser. Only that group wakes.

- **Hunting.** An active group engages the company mechs its side detects, under the [enemy tactics](tactics.md#enemy-tactics). With none detected, the group heads for its freshest unsearched lead: a company mech's last known position, or where fire on it came from. Once there it searches, each mech moving between random points within 500 m. If nothing is found within 30 seconds of arriving, the group returns to its posts, still active and ready to react to its side's contacts. Any new detection ends the search.

- **Visiting.** A company mech within 100 m of the current patrol point visits it; points count only in order. The point turns from gold to green, and the log notes it.

- **Extraction.** A company mech entering the extraction zone, at any time, leaves the battle for good with its current damage, as *Extracted*. It can no longer be seen, targeted, selected or ordered (see [leaving the battlefield](movement.md#leaving-the-battlefield)), and an attack already on its way to it does no damage.

- **Outcome.** The patrol is decided once no company mech remains on the field, after the usual three-second wind-down. It succeeds if every patrol point was visited and at least one mech extracted; it fails if the field emptied first through extraction (*Extracted before the patrol was complete*), and is a defeat if nobody extracted. Destroying every enemy does not end a patrol.

- **Co-op.** The points are shared by the whole company, each mech extracts on its own, and visited points, extractions, awake groups and the patrol log reach every player's replica.

## Control zones

A **control zone** is a circle of ground the two sides fight to control. It is generic: a mission sets up its zones and reads their owners, and the zone knows nothing of the mission. Take and Hold uses one; later missions may use several. The numbers are in [combat tuning](../tuning/objectives.md#control-zones).

- **Control** runs from 0, the opposition's, to 1, the company's.

- **Counting.** Only Fighting units inside the zone count: not defeated, fled, extracted, surrendered or unarmed, and not reinforcements yet to arrive. They are sorted by distance to the centre, and the unbroken run of one side's units at the front **leads**. With N leading units, control moves toward that side at N ÷ 30 per second: a lone unit takes 30 s from one end to the other, two take 15 s, four 7.5 s, with no cap. A unit of the other side nearer the centre ends the run, so the units behind it add nothing.

- **An empty zone** keeps its control.

- **Ownership** changes only at the ends: the company takes the zone when control reaches 1, the opposition when it reaches 0. Between the ends the previous owner keeps it and the zone is **contested**.

- **Co-op.** The leader steps the zones; each player's replica takes on every zone's control and owner.

## Take and Hold

A [Take and Hold](../campaign/missions.md#take-and-hold) sends the company to take an objective settlement from its garrison, then hold it against reinforcement waves. The numbers are in [combat tuning](../tuning/objectives.md#take-and-hold).

- **Layout.** The objective is a settlement of 15–25 buildings, its main street running through a point within 800 m of the arena centre so a wave has room to arrive on every side. Its [control zone](#control-zones) has a 500 m radius around it, every building inside, and starts held by the opposition. The company drops in its usual edge [drop zone](movement.md#drop-phase), which the zone never reaches; there is no enemy drop zone. The drop phase shows the objective's ring. Terrain generation builds the objective settlement in place of the central rendezvous and keeps its streets connected to the company's ground. Everything follows from the terrain seed, so co-op replicas rebuild the same layout.

- **Garrison.** The garrison stands at posts at random inside the zone, at least 40 m apart, on ground connected to the company's, each mech facing a random way. It is alert from the start. A garrison mech engages the company mechs its side detects within 250 m of the zone's edge, under the [enemy tactics](tactics.md#enemy-tactics), its movement kept inside that leash; beyond the leash, or with nothing to engage, it returns to its post.

- **Waves.** The waves exist from the start but are **inbound**: off the field, unseen, not solid and out of the fight. They start only once the company first takes the objective. Each wave arrives at whichever comes first: 3 minutes after the previous wave arrived (for the first, after the capture), or 5 seconds after no enemy on the field is fighting. Destroying the garrison before the capture brings no wave until the capture happens.

- **Arrival.** A wave arrives 1,500 m beyond the zone's edge, on a fresh random bearing that keeps it 200 m inside the arena's edges, preferring passable ground. It lands in its lances (dealt as the [enemy tactics](tactics.md#enemy-tactics) describe), each at a 100 m site within 200 m of the arrival point, its mechs at least 40 m from every mech already standing there, on ground connected to the company's, facing the objective. A wave may land in the company's drop zone, on top of company mechs, spaced out among them. Its mechs then need detecting as usual.

- **Wave AI.** A wave mech heads for the objective's centre, firing at whatever it can engage on the way. Inside the zone it engages the company mechs its side detects within the garrison's leash, under the [enemy tactics](tactics.md#enemy-tactics), and otherwise keeps heading in until it is within 250 m of the centre.

- **Victory** comes once every wave has arrived, no enemy is fighting or still fleeing on the map and the company owns the objective, after the usual three-second wind-down.

- **Defeat.** The enemy retaking the objective (control back to 0) at any time after the company first took it fails the mission at once, after the wind-down; so does the company being beaten. There is no time limit, and Withdraw still fails the mission unless only fleeing enemies keep it from being won. If the company is beaten as the last enemy falls with the objective held, it is a draw.

- **Leading the advance.** The first company mech to come into the zone while fighting is first in; when several come in on the same step, the one nearest the centre. If it stays in the zone until the capture completes, its MechWarrior **led the advance**: a highlight, a line in the battle log, an entry in their [service history](../campaign/personnel.md#service-history) and one extra Piloting [skill gain check](../campaign/personnel.md#skill-growth). It loses the chance by leaving the zone, by being defeated (destroyed, disabled, ejected, fled or surrendered), or when the enemy drives control back to 0 after it had risen; then nobody earns it that battle, and it never passes to the next mech in. Becoming unarmed in the zone does not lose it. Recaptures earn nothing.

- **Co-op.** The leader steps the battle; every replica takes on the zone, the capture, the arrived waves and their positions, the clocks behind the countdown, the retake, the log, and who led the advance.
