# Reputation

Behavior owner for this topic. Related: [Mission UI](../ui/missions.md).


The mercenary force has a reputation with each **tracked faction**: the five Great Houses (Federated Suns, Draconis Combine, Capellan Confederation, Free Worlds League and Lyran Commonwealth) and ComStar. Pirates have no collective reputation, since each band is independent; local forces (a governor's feud, a planetary concern below the Great Houses' notice) and Periphery states have none either. The tracked factions are a data list in `Factions`, so more can be added later.

- **Scale.** Reputation runs from −100 to +100. Every faction starts at 0, neutral, and reputation never drifts back on its own. It is stored in tenths of a point, so half-point changes stay exact, and shown in whole points rounded half away from zero.

- **Tiers.** Hated ≤ −60, Hostile ≤ −20, Neutral −19 to +19, Friendly ≥ +20, Honored ≥ +60. The numbers live in `ReputationTuning`.

- **Effects.** A faction that hates you posts no offers; it can still be fought. Reputation with the employer sets its initial patience in a [negotiation](../negotiation.md#quantities).

- **Saves.** Reputation is stored in tenths, keyed by faction name.

**Contract sides.** Every offer has an employer and an opponent, drawn by these odds (in `MissionTuning`) among the systems within the offer's reach. Two Houses **border** each other at a location when the other holds a system within 2 jumps of it.

The contract kind is drawn first (each 25%). A raid or a Take and Hold **attacks**; a defense or a patrol **guards** the employer's own world.

- **Employer:** a Great House 75%, ComStar 10%, pirates 15% for an attack; a Great House 75 and ComStar 10 (about 88/12%) for a guard, since pirates never guard. Overall Houses hire about 82% of offers, ComStar 11% and pirates 7%. Local forces never hire. A Hated faction is never drawn.

- **A Great House attacking** fights another House 50%, local forces 20% or ComStar 10%: a rival world bordering its own, local forces at a system it doesn't hold, or ComStar on one of its own worlds. When there is no bordering rival it attacks local forces, and failing those ComStar.

- **A Great House guarding** its own world fights a bordering rival 50% or pirates 20%; with no bordering rival, pirates.

- **ComStar** works at any held system, attacking or guarding alike, against pirates 40%, local forces 30%, or a House 30% (the system's House, or one bordering it; pirates if there is none).

- **Pirates** only attack, at a House's world, against local forces 60% or that House 40%.

- **Local forces** are generated per offer, such as "Galatea Planetary Guard" or "Governor Brandt's Household Troops".

- When no employer within reach can offer the drawn kind, the other way round is tried, with the counterpart kind: a raid becomes a defense and a Take and Hold a patrol, and back. When the drawn employer has nothing suitable within reach either way, a random system's owner guards it against pirates; if that owner is untracked or hates you, pirates attack its local forces instead. The kind follows the same counterpart rule.

**Mission conduct** (scored by `Reputation.MissionChanges`, applied once when a mission is settled). Changes in points; they add up when a faction plays several roles, such as ComStar hiring the force.

| Fact | Employer | Opponent | ComStar | System owner |
|---|---|---|---|---|
| Success | +6 | | +1 | |
| Failure with reasonable effort | −2 | | | |
| Failure without effort, abandonment, missed deadline | −8 | | −1 | |
| Fighting them (base) | | −3 | | |
| Each enemy MechWarrior who survives | | +1 | +0.5 | |
| Each enemy mech allowed to flee | | +1 | +0.5 | |
| Each salvage pick taken over the allotment | −1 | | −0.5 | |
| Each building destroyed beyond 3 | | | −0.5 | −1 |
| Raiding for pirates | | | −2 | −2 |

- Opponent, honor, building and pirate-raid changes need a battle; abandoning or missing the deadline involves none. Only tracked factions change: pirates and local forces hold no reputation, though sparing them still earns ComStar's respect.

- **Reasonable effort** means the force lost armor equal to at least a quarter of the most armor its deployed mechs' tonnages allow (the sum of their location armor limits), whatever they actually carried, so fielding damaged or lightly armored mechs doesn't help.

- Building destruction is reported as zero until that mechanic exists. Fleeing enemy mechs count once they leave the battlefield, and their pilots as spared. A MechWarrior dies when the head is destroyed or the cockpit takes a critical hit, unless they ejected first (see [combat design](../combat/damage.md#location-loss-and-defeat)).

Save compatibility: [migration reference](../migrations/saves.md#save-slots-and-campaign-state); read only when working on older saves.
