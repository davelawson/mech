# Mission launch and settlement

Behavior owner for this topic. Related: [Mission UI](../ui/missions.md) · [Results](../ui/results.md).

## Deployment and settlement

Every deployment, including practice, uses force selection. Launch snapshots mechs, condition, loadouts, assignments/skills, objectives and opposition; combat reports facts and strategy settles them once. Current mission behavior and one-day duration are specified under [Quick Launch](#quick-launch). Deadlines are recorded but currently have no failure effect; see [Mission offers](missions.md#mission-offers).

### Specialist exceptions

[Medical skills](../../specialists.md#medical-officer) can save a pilot from a cockpit critical or prevent an ordered ejection injury. A rescued pilot halves recovery days, rounded up. Rehabilitation takes the longest injury duration, including any trauma surgery.

[Component Recovery](../../specialists.md#maintenance-officer) returns the highest-value working item from each newly lost limb to storage. Recovered spares cost no picks. Salvage Bundling charges one pick per three matching sinks or jets, rounded up across all wrecks. The same total drives the selection limit and reputation penalty.

## Quick Launch

A **Quick Launch** button in the hangar, beside **Simulate Deployment**, deploys straight to the current mission, wherever the DropShip is: there is no travel. Accept the mission on the office phone first. The button is disabled, its tooltip saying why, with no accepted mission, while the hangar holds pending loadout changes (the battle's damage must land on applied loadouts), or while a quarterly payment is due.

- **The battle** sets the selected mechs in their current condition against the offer's exact opposition: stock, undamaged and fully supplied, each pilot skilled by rank (see [combat tuning](missions.md#mission-opposition)). The combat menu's **Withdraw** ends the battle early.

- **Outcome.** Victory succeeds. Defeat, a draw or withdrawing fails.

- **Settlement** happens once, when the results appear, and the results list it:
  - Deployed mechs keep their battle damage, and every installed bin refills.
  - A MechWarrior whose head was destroyed or whose cockpit took a critical hit dies and leaves the cockpit. A struck cockpit keeps the mech not operational until Repair All mends it.
  - A MechWarrior who ejected (by order, by panicking, or automatically as the center torso was destroyed) comes home Injured, one injury of 10–20 days, and the mech's cockpit comes home damaged, needing Repair All.
  - A MechWarrior injured in the battle (by an ammunition explosion, or overheating with Life Support damaged; see [critical hits](../combat/damage.md#critical-hits)) is Injured for 10–20 days per injury, added together and counted from the settlement day.
  - **Hostages.** After a victory, each enemy MechWarrior whose surrender was accepted is ransomed by rank: Private 5,000, Private First Class 10,000, Corporal 20,000, Sergeant 40,000, Lieutenant 80,000, Captain 150,000 C-bills (`SalvageTuning.Ransom`), listed as *Ransom for N hostages*. A defeat or a withdrawal leaves them behind. Keeping hostages in the campaign is deferred.
  - Success pays the offer's payment; failure pays no fee. [Insurance](#salvage-and-insurance) pays towards the battle's damage either way.
  - After a victory, the results offer the field's [salvage](#salvage-and-insurance) first, and settlement waits for **Claim Salvage** or **Take Nothing**.
  - Reputation changes by the [mission conduct](reputation.md#reputation) table, with the armor the force lost, the enemy MechWarriors who survived and the salvage picks taken. Fleeing and buildings count as zero.
  - The mission is finished, and the calendar advances one day, with that day's events and any quarterly payment presented on returning to the hangar.

- Backing out of force selection, or leaving a battle for the main menu before the mission settles, settles nothing: the mission stays current.

## Salvage and insurance

**Salvage** is chosen on the results of a won mission, before it settles. A failed mission has none, and a victory with nothing left to take settles at once.

- **What is on the field.** A surrendered mech stays with its pilot's side and a fled one is gone: neither can be salvaged, whole or in pieces. A patrol that succeeds by extracting while the opposition still has a mech fighting (not defeated and still armed) leaves no salvage at all, and the results say *No salvage: the opposition still holds the field*. Every working weapon, ammunition bin, heat sink and jump jet left on an enemy mech, in a location with structure left, is one pick and goes into hangar storage. A bin counts as one bin whatever shots are left. Damaged items, and everything in a lost location, are scrap. A [combat vehicle](../combat/vehicles.md) gives only its working weapons and bins and is never claimed whole; one that exploded leaves nothing.

- **Whole mechs.** An enemy mech left on the field and not destroyed (its center torso intact: disabled, headless, abandoned by an ejected pilot, or unarmed) can be claimed whole: Light 6 picks, Medium 9, Heavy 12, Assault 15. Wreck Reclamation also allows a destroyed mech with its head and at least one side torso intact. The picker shows its [one-time repair charge](hangar.md#hangar-repairs) of 10,000 C-bills per ton on hover. A claimed mech joins the reserves with no pilot, its stock loadout and its battle damage, its bins refilled. A mech claimed whole cannot also be stripped.

- **Picks.** The contract allows its salvage picks. Up to 6 more can be taken, each costing reputation as the [mission conduct](reputation.md#reputation) table says (employer −1, ComStar −0.5). The results show the count and the cost of extra picks. (Until December 3, 2026, a pick was worth 100,000 C-bills, offers allowed at most 6, whole mechs took 2 to 5 picks, and 3 extra picks were allowed at employer −2, ComStar −1 each.)

- **Choosing.** The results list each enemy mech with a toggle for the whole mech and one for each item. **Claim Salvage** settles with the choice; **Take Nothing** settles without salvage. Escape does not close the results until one is pressed. Each salvaged weapon's tooltip gives its figures, as in the hangar's [weapon tooltips](hangar.md#hangar-loadouts), above "Goes into hangar storage". With Battlefield Appraisal, hovering over each option shows the market price of that part or the new price of the whole model. In co-op the leader chooses. The other players see the same list, read-only (labels, not toggles), under *The leader is choosing salvage…*, until the settlement arrives.

**Insurance** pays, on any outcome, the cost of repairing the damage the battle did, up to the contract's insurance limit.

- Each deployed mech's claim is what a full repair would cost after the battle less what it would have cost before. Destroyed weapons, bins, heat sinks and jump jets are priced at market price plus installation, as if no spare were in storage. Damage brought into the battle is not covered.

- The results list *Insurance paid*, with the claim and the limit, then each item and mech salvaged and any picks taken over the allotment.

The numbers live in `SalvageTuning`; insurance prices come from `Repairs.Estimate` and `EquipmentMarket`.
