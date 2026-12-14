# Company specialists

The company can hire one non-combat specialist for each post. To appoint a replacement, the company must dismiss the current specialist and give up their bonuses.

Each candidate brings one to five [skills for their post](docs/campaign/personnel.md#company-officers). The first list under each post matches the active in-game tooltips. New candidates draw working skills first. Existing hires keep their skills, rank and salary. The rolodex marks unimplemented proposals as inactive.

## Weapons Officer

- **Laser Optics** — Lasers lose half as much damage over distance. At maximum range they retain 75% damage.
- **Beam Stabilization** — Both halves of a laser burn hit the same location, even against moving targets.
- **LRM Specialist** — LRMs reach 10% farther and ignore the +1 indirect fire penalty. Spotters are still required.
- **SRM Guidance** — SRMs ignore janking. Target speed still affects accuracy.
- **Ballistics Specialist** — Autocannons take 20% less time to recharge between shots.
- **Walking Fire** — Each consecutive autocannon miss improves aim by 1, up to 3. Hitting or switching targets resets it.
- **Fire for Effect** — Gain +1 to hit with LRMs for each ally whose last attack was an LRM salvo against your target, up to +3.
- **Capacitor Banks** — After a PPC spends 5 seconds fully charged, its next attack deals 25% more damage. A miss spends the charge.
- **EMP Blast** — PPC interference halves the target’s sensor range for 5 seconds.
- **Incendiary Compounds** — Flamer hits add 1 heat per second for 3 seconds. Further hits refresh the duration.
- **Explosive Rounds** — Machine guns deal double damage to internal structure, including damage that gets through the last of a location’s armor.
- **Ammo Conservation** — Each ammo-consuming attack has a 50% chance to spend no ammo. A missile salvo counts as one attack.
- **Concentrated Fire** — If any surviving location has exposed structure on the side facing you, hits on armored locations reroll their location once. The second roll stands.
- **Snap Shot** — When you assign a new target, the next shot against it ignores shooter movement penalties. Switching back to a previous target grants the bonus again.

### Weapons proposals

- **Weapons Integration** — A coordinated firing mode times shots with different flight times to arrive together.

## Maintenance Officer

- **Wreck Reclamation** — Claim a destroyed mech if its head and at least one side torso survive. Its first full repair costs an extra 10,000 C-bills per ton.
- **Assembly Line** — Consecutive repair or refit orders for the same chassis take 50% less time, rounded down to at least one day.
- **Battlefield Appraisal** — Hover over a salvage option to see its market value. Whole mechs show the price of a new mech of that model.
- **Component Recovery** — Recover the most valuable working item from each newly lost arm or leg into company storage.
- **Preventative Maintenance** — Each mech ignores the first critical hit to each location in every battle. Later critical hits to that location take effect normally.
- **Salvage Bundling** — One salvage pick claims up to three matching heat sinks or jump jets, even across wrecks.

### Maintenance proposals

- **Battlefield Recovery** — Damaged equipment becomes eligible for salvage. It needs repairs before use.
- **Cannibalization** — Combine two identical destroyed components into one working spare.
- **Field Repairs** — Temporarily restore a damaged system for one deployment. The underlying damage remains.
- **Parallel Maintenance** — Repair and refit the same mech simultaneously.
- **Jury-Rigging** — Temporarily substitute an improvised component with a drawback for a missing part.
- **Mobile Workshop** — Perform limited maintenance outside the four regular repair bays during travel.
- **Parts Broker** — Place standing orders for missing components. The company buys them when it visits a suitable market.
- **Modular Refits** — Save a completed loadout as a refit package. Restoring that configuration takes less time.
- **Scrapyard Engineer** — Recover scrap from otherwise unsalvageable wreckage and spend it on structural repairs in place of C-bills.

## Systems Officer

Only these five skills appear on Systems specialists. They apply to the company's deployed mechs.

- **Thermodynamics** — [Heat sinks](docs/combat/heat-stress.md#heat-buildup-and-dissipation) operate more efficiently, removing 10% more heat when the mech is cold and scaling up to 20% more at 40 heat.
- **Hot Start** — After a [heat shutdown](docs/combat/heat-stress.md#heat-buildup-and-dissipation), the mech restarts when heat falls below 30 instead of 20.
- **Sensor Fusion** — See an enemy unit’s details when [two friendly units detect it](docs/combat/targeting.md#sensors-and-pilot-budgets).
- **Jump Braking** — Jump jets can [break a mech’s fall](docs/combat/damage.md#knockdowns) and help it regain its footing.
- **Damage Isolation** — Overflow damage from a destroyed limb doesn’t [transfer to the torso](docs/combat/damage.md#damage-transfer).

### Other Systems ideas outside the game

- **Thermal Reservoirs** — A cold mech stores unused cooling capacity to absorb its next burst of heat.
- **Emergency Coolant** — Each mech can discharge emergency coolant once per deployment.
- **Silent Running** — A low-signature movement mode reduces speed and prevents firing.
- **Predictive Tracking** — Lost contacts show a projected path and an expanding area of uncertainty.
- **Passive Sensors** — Show the approximate direction of nearby unidentified enemies when they fire.
- **Redundant Wiring** — The first critical hit to sensors or life support activates a backup system.
- **Gyroscopic Stabilization** — Stationary mechs can brace against knockdowns until they move again.
- **Jump Jet Control** — Rotate in flight to choose a landing facing independently of jump direction.
- **Engine Governor** — Overdrive lets mechs exceed normal running speed while rapidly accumulating heat.
- **Reactive Armour** — The first blow that would breach a fully armoured location stops at the armour boundary.

## Medical Officer

- **Trauma Surgery** — Pilots have a 50% chance of surviving a cockpit critical with a 40-day injury. Head loss remains fatal.
- **Ejection Specialist** — Ordered ejections have a 50% chance of avoiding injury. Automatic and panic ejections still cause injury.
- **Rehabilitation** — Injuries heal concurrently. Only the longest recovery time counts.
- **Combat Medicine** — The first injury each battle adds no stress to nerve checks. Recovery time still applies.
- **Psychological Conditioning** — Panicked pilots who hold their nerve against a break immediately drop to Stressed.
- **Buddy System** — Nerve checks improve by 1 within 200 metres of an active lancemate. Both pilots must be returning to this lance.
- **Survivor's Grit** — Surviving mech destruction guarantees one Grit success, subject to the usual skill and mission limits.
- **Rescue Coordinator** — Move an active friendly mech within 100 metres of an ejected pilot to halve recovery time.
- **Convalescent Training** — Injured pilots can attend Classroom Instruction if the training specialist provides it.

### Medical proposals

- **Intensive Care** — Prioritize one injured pilot's recovery at the expense of slower recovery for others.
- **Flight Surgeon** — Clear an injured pilot for early deployment with temporary skill penalties and a risk of aggravating the injury.
- **Crisis Intervention** — Once per battle, issue a command that immediately calms one selected pilot.
- **Medical Exchange** — Return captured enemy pilots without ransom in exchange for treatment of injured company personnel.
- **Second Chance** — Once per quarter, fund an otherwise unavailable emergency procedure for a critically injured pilot.

## Negotiator

- **Read the Room** — See remaining patience and the chance of acceptance as you adjust a contract proposal.
- **Counteroffer** — After a refusal, the negotiator can suggest a guaranteed trade. Submit it to spend another round.
- **Last Word** — Make one last proposal after patience runs out. Only even trades and concessions can succeed.
- **Cooling-Off Period** — Keep the first reachable open negotiation overnight. Each offer can be protected once.
- **Intelligence Network** — Hover over opposition groups in the mission briefing to see their exact unit composition.
- **Back Channels** — One in four new offers can consider factions that normally refuse to hire you.

### Negotiator proposals

- **Right of First Refusal** — Reserve an offer for several days so another company cannot take it.
- **Advance Payment** — Negotiate partial payment upfront. Repay the advance if the company abandons the contract.
- **Salvage Futures** — Bank unused salvage picks for a future contract with the same employer.
- **Salvage Buyout** — Pay C-bills for extra salvage picks after battle to avoid the reputation penalty.
- **Recovery Rights** — Trade other contract benefits for prearranged salvage rights to a particular enemy chassis.
- **Damage Waiver** — Trade some payment for insurance that also covers damage brought into battle.
- **Discretion** — Accept less pay to conceal the company's involvement from the opposing faction.
- **Goodwill Ambassador** — Release captured pilots without ransom to repair relations with their faction.
- **Retainer** — Completing a mission can unlock a follow-up contract with the same employer on the favourable terms already negotiated.
- **Performance Clauses** — Negotiate optional secondary objectives for extra pay.
- **Extraction Clause** — Negotiate partial payment and a reduced failure penalty for withdrawing after completing part of the objective.
- **Procurement Contracts** — Accept equipment or a chassis from the employer's inventory in place of cash.

Possible performance clauses include completing a mission without losing a mech, capturing an enemy pilot alive, finishing a patrol without alerting every group, deploying below a tonnage limit, fielding only light and medium mechs, preserving a designated enemy mech, or beating a time limit.

## Training Officer

- **Mentorship** — Junior pilots can share one skill success from their highest-ranking surviving lancemate of Sergeant rank or higher.
- **Classroom Instruction** — Every 30 days, healthy reserve pilots gain one success in their weakest skill below Regular.
- **Learning from Failure** — Missing a shot, failing Piloting or breaking nerve grants an extra check per affected skill, once per mission.
- **Cross-Training** — Redirect checks on Legendary skills to skills that can still improve.
- **Chassis Familiarity** — Returning to the same mech improves Piloting by one level for this battle, up to Legendary.
- **Lance Cohesion** — Returning pilots gain one Sensors level, up to Legendary, while another returning lancemate remains active.
- **Veteran Network** — Defeat a heavier force to attract a Sergeant if a local hiring slot is open.
- **School of Hard Knocks** — Pilots who survive a failed mission get a second skill lottery draw.

### Training proposals

- **Simulator Access** — Assign a reserve pilot a particular skill to practise during travel.
- **Specialized Curriculum** — Choose a skill for each pilot to favour in their post-mission growth check.
- **After-Action Review** — Select a significant event from the last battle and use it to train the pilots involved.
- **Talent Scout** — Identify promising recruits in nearby systems before travelling there.
- **Headhunter** — Request a particular combination of skills. Suitable candidates contact the company as they become available.
- **Raw Potential** — Identify recruits with modest starting skills but unusually rapid development.
- **Cadet Program** — Hire inexpensive, untrained cadets who must complete training before deploying.
- **Field Promotion** — Exceptional battlefield achievements can unlock permanent personal abilities.

## Quartermaster

- **Wholesale Agreements** — Buy two or more identical items in one order or refit for 10% off those items.
- **Speculator** — Gold market rows flag expected sellouts tomorrow, assuming no further purchases today.

### Quartermaster proposals

- **Consignment Sales** — Leave equipment for sale on a planet and collect payment when a buyer appears.
- **Emergency Credit** — Borrow against an accepted contract's future earnings.
- **Surplus Dealer** — Gain access to markets for used and damaged equipment.
- **Warehouse Network** — Reserve equipment at distant markets for later collection.
