# Damage, criticals and knockdowns

Behavior owner for this topic. Related: [Damage defaults](../tuning/damage.md) · [Feedback](../ui/battle-feedback.md).

<a id="movement-and-damage-in-the-first-slice"></a>
## Damage resolution

- Hits roll Head, Center/Left/Right Torso, Left/Right Arm or Left/Right Leg, consuming incoming-facing armor then structure. Only torsos have rear armor. [Transfer](#damage-transfer), [criticals](#critical-hits), [knockdown](#knockdowns) and [defeat](#location-loss-and-defeat) have separate rules.

- Armor, structure and damage are integer tenths of stock points (machine-gun half point = 5). Roll at discharge; damage is immediate except delayed laser continuation and shell/burst/missile/PPC impacts below. No physical interception or friendly fire; effects illustrate resolved shots. Lasers split damage, missiles roll individually and PPCs splash; no cluster table.

## Damage transfer

Further damage to a destroyed location transfers according to these paths:

| Destroyed location | Transfer destination |
| --- | --- |
| Left or right leg | Center torso |
| Left arm | Left torso |
| Right arm | Right torso |
| Left or right torso | Center torso |
| Center torso | Head |

Excess damage from the blow that destroys a location transfers immediately. **Damage Isolation** discards that excess when an arm or leg is destroyed, including by an ammunition explosion. Later hits to the missing limb still transfer. Transferred damage uses the original incoming attack bearing against torso facing to select front or rear armor whenever it reaches a torso, before reducing internal structure. Continue along the path if the receiving location is already destroyed. A leg transfers directly to the center torso, without passing through a side torso.

## Location loss and defeat

Combat vehicles have [their own locations and defeat](vehicles.md#damage-and-defeat); the rules below are a mech's.

- A location is destroyed when its internal structure reaches zero; its mounted weapons cease functioning.

- Destroying a side torso also destroys its attached arm.

- One destroyed leg halves movement speed; both destroyed legs immobilize the mech.

- Only center-torso destruction destroys the mech. Head destruction disables it and kills its MechWarrior, so it can still be salvaged whole or rebuilt (changed November 20, 2026; it used to destroy the mech).

- **MechWarrior death** (confirmed November 5, 2026; ejection added November 20, 2026). A MechWarrior dies when the head is destroyed or when a [critical hit](#critical-hits) strikes the cockpit. A destroyed center torso always ejects its MechWarrior first, injured, so overkill carried up to the head no longer kills them; an ejected pilot is safe from anything that happens to the mech afterwards. The rule is the same for both sides; the results show the pilot as *Killed*. Enemy MechWarriors who survive count toward [reputation](../campaign/reputation.md#reputation).

- Loss of both legs, loss of the head, a critical hit on the cockpit, or an ejected MechWarrior disables the mech. Losing every weapon no longer disables it (changed November 20, 2026): an **unarmed** mech can still move, extract, flee or surrender. Player weapon enable/disable settings do not themselves constitute physical weapon loss.

- Destroyed, disabled, surrendered, fled and extracted mechs count as defeated and no longer participate in combat. Thermal shutdown is not defeat.

- **Losing focus (confirmed November 30, 2026).** Once a mech is defeated, every opposing mech drops it as its priority target, attack target, and current front and rear target, and an enemy lance drops it as its focus, whether or not it was in sight. An Eject order or an accepted surrender has this effect at once, even while paused. Move and Follow orders carry on, shots already in flight still resolve, and a mech maintaining range from it stays where it is.

- **The end of a battle.** A side is beaten when none of its mechs is still fighting: every one is defeated, unarmed or fleeing. A beaten enemy's fleeing mechs hold the battle open until each has left the map or been defeated (changed November 29, 2026); an unarmed last enemy waiting for its surrender to be answered holds it open the same way. The company can go on firing at them meanwhile. If the company itself is beaten first, the battle is a draw. An unarmed enemy left on the field can be salvaged whole and its pilot counts as spared; your unarmed mechs come home as usual.

- **Kills** (confirmed November 11, 2026). The hit that leaves an enemy mech defeated, disabled or destroyed, credits its shooter with one kill; the mission report carries each friendly mech's kills to its MechWarrior's record.

- When one side is beaten and no enemy is still fleeing, a three-second wind-down begins and cannot be undone. The simulation continues without new discharges so pending effects can conclude and the player can see the final shots. The outcome is decided when the wind-down ends, so a pending burn that defeats the other side produces a draw. Pause, camera and inspection remain available, and ending the simulation manually remains immediate.

- Component damage and MechWarrior injury follow [critical hits](#critical-hits).

## Critical hits

Structure damage can hit mounted systems, equally for both sides. Armor-only hits and locations destroyed by that damage never roll. Each missile rolls separately; other shots roll per structure-damaged location, transfers included, PPC splash separately from bolt. 2d6 yields 1/2/3 potential criticals on 7–9/10–11/12.

Choose a random slot (head/legs 6, torso/arms 12), including empties; reroll slots already struck this battle, stop if exhausted. Empty/destroyed/critically-damaged slots waste the hit. Cross-location items are one item. Forget struck-slot history after battle, retain item hits/levels.

[Preventative Maintenance](../../specialists.md#maintenance-officer) cancels the first effective critical hit to each location of each company mech per battle. Empty or already ruined slots do not use up protection. The ignored hit leaves the slot eligible for later hits and causes no component damage, injury or ammunition explosion. Structure damage still applies.

One-slot weapons/sinks/bins/jets are destroyed. Multi-slot items take damage first, destruction second: damaged weapons +2 to hit, double sinks cool as single, legacy jet groups retain half jets floored. Destroyed items lose function. Critical systems gain levels to maximum, never critical-hit destruction (Damaged below max, Critically damaged at max); location loss still destroys them.

| System (maximum levels) | Effect per level |
| --- | --- |
| Engine (3) | +5 heat per heat clock while the mech runs |
| Gyro (2) | −25% top speed, acceleration and turn rate |
| Sensors (2) | +1 on every weapon's target number, −25% sensor range |
| Cockpit (1) | The mech is disabled and its MechWarrior killed; the hit's shooter earns the kill. The mech comes home repairable. |
| Life Support (1) | The MechWarrior is injured the first time the mech's heat reaches 30 while it is damaged |
| Shoulder (1) | +2 on that arm's weapons' target numbers |
| Upper or lower arm actuator (1) | +1 each on that arm's weapons' target numbers |
| Hand actuator (1) | None |
| Hip (1) | −50% top speed and acceleration, as a lost leg, and not on top of one |
| Upper or lower leg or foot actuator (1) | −10% top speed and acceleration each |

Aim penalties add; gyro/hip/actuators never shorten jumps.

**Ammo explosion:** a struck bin is destroyed; with remaining shots it explodes 50%, dealing half remaining shots×stock damage/shot×10 (missile shot = full salvo), directly to structure then ordinary transfer. Each structure-damaged location rolls further criticals, permitting chains. Each explosion injures; causal shot earns resulting kills. Damaged Life Support at heat 30 injures once/battle. Surviving pilots recover 10–20 days/injury, summed from settlement day.

## Knockdowns

Heavy damage in a short time can knock a mech off its feet. The same rules apply to both sides; the numbers are in [combat tuning](../tuning/damage.md#knockdowns).

**What counts.** Autocannon shells, PPC bolts, LRM and SRM missiles, and ammunition explosions, whatever set them off. Lasers, machine guns, flamers and a PPC's splash never count. A shot counts its full damage, armor or structure alike.

**When to check.** Each mech keeps a rolling total of its counted damage from the last two seconds; each hit drops out of it two seconds after it landed. Every counted hit that leaves that total above 20% of its tonnage (in stock points: 10 for a 50-ton mech) makes a Piloting check at once, so sustained fire makes check after check against a growing total. A check does not clear the total; a fall does. A destroyed mech makes no check, and neither does one already prone or falling, nor do hits on it count toward the total.

**The check.** Roll 2d6; the mech keeps its footing on a roll of at least its MechWarrior's Piloting plus:

- +1 for each further 10% of tonnage in the rolling total, rounded down

- +3 per gyro damage level

- +2 for a damaged hip

- +1 per damaged upper leg, lower leg or foot actuator

- +5 per lost leg

**Jump Braking.** After a failed check, a grounded mech able to jump automatically fires its jets to stay upright, clearing the rolling damage total. This costs [heat and a normal recharge](../tuning/damage.md#knockdowns) and can cause shutdown. The combat log reports the save. The failed check earns no successful Piloting credit. Airborne, shut-down and recharging mechs cannot brake.

**Prone.** A mech that fails without braking falls prone. It cannot fire, twist its torso, turn, move or jump; it still spots, stays solid and can be targeted as a stationary mech. Its orders, follows, weapon toggles and heat limit are kept. It stands up by itself after as many seconds as its MechWarrior's Piloting; that time does not run while the mech is shut down, and a disabled mech never stands. A mech that fails in the air finishes its jump and lands prone. Falling does no damage.
