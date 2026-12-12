# Movement

Behavior owner for this topic. Related: [Controls](../ui/combat-controls.md) · [Drop UI](../ui/missions.md#drop-selection) · [Movement defaults](../tuning/space.md).

<a id="movement-and-damage-in-the-first-slice"></a>
## Ground movement

- Walk is the initial default; orders retain the chosen speed/mode. Running is faster but less accurate; [jets](#jumping) permit jumping. Group Move uses separate non-overlapping destinations. Mechs avoid occupied space without pushing/collision damage; destroyed wrecks cease obstructing movement, disabled mechs remain solid. Both stay inspectable.

- If preferred distance is unreachable, use the nearest achievable position within bounds. Distance is a movement goal, never a firing prerequisite.

## Maintain Range and priority targets

- **Movement:** with priority+Maintain Range and no Move/Follow, close/reverse along the target line or seek clear fire if blocked. On detection loss go to frozen last-known position and wait, retaining priority until defeat. Move/Follow override; arrival/Stop resumes range keeping. Unticking holds position.

- **Fire:** Hold fire stops all player shots, priority included. Checkbox applies to all, ticked only if all hold; mixed F/ticking makes all hold. AI retains internal [Attack tactics](tactics.md#enemy-tactics).

## Leaving the battlefield

A mech that leaves the battlefield, extracted or fled, is deselected at once; the rest of the selection stays. No key, card, click or drag selects it again, though its card keeps showing its status. Nothing of it is drawn on the battlefield: no model, name, heat bar, stress face, rings or facing lines. Disabled and destroyed mechs stay selectable.

## Queued orders

- **Queuing.** Shift+right-click on ground queues a Move, and on a friendly a Follow, behind each selected mech's other orders. A mech with no Move or Follow starts it at once, as does one under a plain Follow, which it replaces. Alt or Ctrl with Shift also sets Walk or Run, at once. Shift changes nothing for an enemy, which becomes the priority target, nor while a jump is armed, and a Shift+right-drag still orbits. Queuing works while paused.

- **Limit.** Each mech's queue holds 20 waiting orders, besides the one it is carrying out. A mech with a full queue ignores more, and a notice names it.

- **Carrying out.** A mech within 16.5 m of a point with orders queued behind it goes straight on to the next, as at a bend in its route; Maintain Range resumes only once the queue is done. A queued Follow with orders behind it ends once the mech is within 135 m of its leader; with none behind it, it carries on like any Follow. Each mech of a group gets its own spot at each point and moves at its own pace.

- **Clearing.** A plain Move or Follow, Stop (Z), a jump, defeat and leaving the field clear the queue; a priority target, a knockdown or a shutdown does not. A queued Follow of a mech that is defeated is dropped, and the rest of the queue stays.

- **Co-op.** Each player queues only for their own lance, and the queue reaches every replica.

## Jumping

- A jump's range follows the mech's effective jump MP: its loadout's jump MP less every jet that is destroyed or in a lost location, halved with a lost leg. A click beyond range lands at maximum range along the line. Each mech lands on free, passable ground from which a route can start: the clicked point if it can, otherwise the nearest free point in range, never on another mech or another jump's landing point. A group spreads its landings as a group Move does.

- Flight is a ballistic arc over rocks, slopes, water, vegetation and other mechs, rising high enough to clear every rock and ridge beneath it. The mech faces its landing point and cannot steer or turn its legs in flight; its torso still twists and its weapons still fire. Disablement or destruction in the air never stops the landing, and a wreck lands as a wreck. Heat never shuts a mech down in the air: one at or above shutdown heat in flight stays active and shuts down as it lands. An airborne mech blocks no one; its landing point is treated as occupied.

- A jump costs heat at takeoff and the jets must recharge after landing before the next jump. Unlike a weapon, a jump starts whatever the mech's heat and heat limit; it may carry heat past the limit, and a mech it takes to shutdown heat finishes the jump and shuts down on landing. It generates no walking or running heat in the air.

- Jumping is a manoeuvre: Attack and Follow orders and Maintain Range resume on landing, while a Move order ends with the jump and the mech holds at its landing point. A new Move given in flight is carried out after landing.

- An airborne attacker takes a jumping penalty to hit instead of its walking or running penalty; an airborne target adds 1 to its jank evasiveness, and its jump's speed counts toward its [evasiveness](../evasiveness.md). Jumping counts as motion for laser burns.

- A jumping mech's eyes rise with it, so it can see, detect, fire and spot over rocks and hills mid-flight.

- Enemy AI jumps toward its movement goal when its jets are ready, its heat is within its heat limit, and walking there means a long detour, no route leads on toward it, or a rock or hill hides its attack target.

## Drop phase

Every battle opens with a drop phase: each player chooses where in the shared drop zone their lance lands. Simulated Deployment, Quick Launch, missions, patrols, solo play and co-op all go through it. The numbers are in [combat tuning](../tuning/objectives.md#drop-phase).

- **Drop zones.** The company's zone runs along one arena edge: the whole edge less 200 m of padding at each end, from 200 m to 1,152 m (a fifth of the arena) in from the edge. A standard battle picks the edge at random from the terrain seed, so every co-op replica agrees; the opposition drops in the mirrored zone on the opposite edge, so the sides start at least three fifths of the arena apart. A patrol's zone lies on its start edge, and it has no enemy zone: each enemy group stands at its post as before.

- **Terrain.** Generation keeps lakes, ice, deep water and lava out of both zones, keeps a clear band across the middle of each, and makes sure that band connects to the other zone. Objectives, such as patrol points and the extraction zone, lie outside the company's zone.

- **Drop sites.** A drop site is a circle of 100 m radius. Its centre must lie inside the zone; the circle may reach into the edge padding. Sites may not overlap, so centres are at least 200 m apart. A site must hold enough passable ground, on the battlefield's main connected region, to land the whole lance.

- **Landing.** Where the lances land is drawn when the drop phase ends, not when their sites are chosen. Each mech lands at a random passable point inside its lance's site, at least 40 m apart, facing into the arena and holding. Where each mech lands is unknown and unpredictable until then: the points are drawn afresh as the phase ends, so the same site lands differently from battle to battle, and nothing shows them beforehand. (Whether a site can hold the lance at all is checked against a fixed trial scatter, the same on every machine; if the random draw ever fails to fit, that trial scatter is used.)

- **Starting.** There is no timer. Once every player is ready, the drop phase ends and the battle begins paused, every lance aboard its DropShip. In co-op the leader also has **Force Start**: every lance without a site, including a disconnected player's, drops at a random valid site, chosen sites stand, and the battle begins.

- **DropShips.** Each lance has its own Leopard. It flies in from beyond the company's edge along the zone's inward direction and comes to a hover over the middle of its lance's landing points, its bomb bays already open, and releases its mechs one after another, in lance order, over a second. Each comes down on its jets and joins the battle as it touches down at its landing point, facing into the arena and holding. Until then the mech is inbound: off the field, unseen, not solid, out of the fight, and it cannot be selected or ordered. The company is not beaten while any of its mechs is inbound. The DropShip then turns about, closing its bays, and flies back out. It takes no part in the battle and cannot be targeted. The battle clock runs throughout, so the enemy moves meanwhile.

- **Enemies.** Each enemy lance (dealt heaviest first; see [enemy tactics](tactics.md#enemy-tactics)) drops at a random valid site in the enemy zone, with the same landing rules, at once and without a DropShip.

- **Tests and simulations without a drop phase.** A battle created without one lands every lance at once on its default site, without DropShips: evenly 300 m apart along the middle of the zone, centred on it.
