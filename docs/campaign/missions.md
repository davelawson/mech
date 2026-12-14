# Missions

Behavior owner for this topic. Related: [Mission UI](../ui/missions.md).

## Mission offers

[Contract specialists](../../specialists.md#negotiator) can reveal the opposition by group or wave on hover. Back Channels allows normally hostile employers to be considered on one in four new offers without changing reputation.

One active single-mission contract; negotiate to accept, return to office, and confirm abandonment before taking another. [Quick Launch](settlement.md#quick-launch) currently bypasses travel.

**Board generation:** ten offers oldest first, each posted near the company (see location below). Daily, even in transit/with an accepted mission, an offer leaves the board when:

- another mercenary company takes it: each offer rolls a 5% chance every day;
- the company can no longer reach its location by its expiry date: today plus the travel time (finishing the current jump first) falls after it, or no route reaches it;
- it is accepted. An accepted mission is gone once settled, whether won or lost, or abandoned.

The board then refills to ten. Acceptance leaves nine until next day; the accepted mission never rolls the 5% and is never dropped for being out of reach. New offers are unseen/flash phone, never stop time.

**Offer fields:**

- Kind drawn first, 25% each Raid/Defense/Patrol/Take and Hold, then compatible [sides](reputation.md#reputation). Names/briefings follow kind and system, name employer; raid/defense defeat defenders/attackers, patrol visits then extracts, Take and Hold captures then holds against waves.

- Fixed location within three jumps when posted (from current destination in transit), compatible with sides, plus its biome.

- Fixed opposition filled to [challenge rating](#challenge-rating): stock BattleMechs and land [combat vehicles](../combat/vehicles.md), each enemy a vehicle at even odds, with Light/Medium/Heavy/Assault weights 40/35/18/7 (lighter patrol odds), unnamed challenge-generated pilots and crews. Briefings reveal only relative strength.

- Expiry date = posted date + estimated travel from where the company was when it was posted (finish current jump first) + 7–21 spare days, each count equally likely. Accepting keeps it as the contract deadline, so spare days spent before accepting are gone. The deadline stops time but missing it currently has no effect.

- Reward budget = enemy tonnage weighted by pilot rank (Private .6, PFC .7, Corporal .8, Sergeant 1, Lieutenant 1.25, Captain 1.5) ×4,000 C-bills ±20%. Allocate at least 40% to payment, remainder randomly salvage/insurance. Salvage share ÷50,000 rounded, 0–12 picks; money terms round to 1,000. Negotiation changes terms; [settlement](settlement.md#salvage-and-insurance) pays payment/covered damage.

`MissionTuning` owns numbers. Saved RNG state reproduces offers/removals after reload.

## Challenge rating

Every offer's opposition is filled to a target tonnage, its **challenge rating**, rolled when it is posted. The rating counts the company's mechs in lances, but not their weight, condition or MechWarriors.

- **Default.** Each tracked faction's whole-point standing counts from 0 up, negative standing counting as 0, and the six are added together. A total of 0 gives the minimum default of 100 t per full company lance; the default rises linearly to 400 t at a total of 300 or more. Davion +40, Kurita −30 and Steiner +20 total 60, a default of 160 t.

- **Spread.** The tonnage is the default times a normal draw centred on 1 with σ 0.2224, so half of all offers lie within ±15% of the default; the multiplier is clamped to 0.5–1.75. Easy jobs and brutal ones both turn up.

- **Per mech in lances (December 4, 2026).** The default is for a full lance of four, so each mech in any player's lance adds a quarter of it, whatever its tonnage, damage or MechWarrior; reserves do not count. Two mechs in lances meet half the default (50 t at no reputation), and a two-lance co-op company with eight about twice it. A company with no mechs in lances is offered work as if it had one. Each offer counts the mechs in lances on the day it is posted, and keeps its opposition when they change; the first board is posted again for the drafted mechs when the company forms. Simulated patrols and Take and Holds count the same way. Before December 4, 2026 every lance counted as full.

- **Patrols** carry 1.5 × the rolled tonnage.

- **Enemy pilots (December 6, 2026).** Enemy pilot quality rises with reputation as the default tonnage does: an enemy pilot holds 12 skill points on average at a summed standing of 0 (about all Regular, a Corporal), rising linearly to 40 at 300 or more (about all Elite, a Lieutenant); Davion +40, Kurita −30 and Steiner +20 give 17.6. The offer's own tonnage roll does not change it. Each pilot is made as a [generated MechWarrior](personnel.md#generated-mechwarriors) is, from the offer's random stream: points start 4 below the average (8 at no reputation, 36 at the cap), each roll adds one at a chance of 0.83 up to 60 (four Legendary skills), and they buy skills one level at a time from Untrained, so pilots vary in level and their skills differ from one another. Rank comes from the points spent, Private to Captain. About four in five pilots at no reputation are Corporals, the rest mostly Private First Class or Sergeant; at the cap about nine in ten are Lieutenants, the rest Captains.

- **Take and Holds** fill their garrison to 0.5 × the rolled tonnage, and each reinforcement wave to another 0.5 ×, so 1.0–2.0 × in all.

- **Filling.** Each enemy is drawn as a combat vehicle at 50% and otherwise as a BattleMech, of a weight class drawn by the contract's weight odds, while it still fits under the target. A vehicle counts half its tons (December 10, 2026): per ton it fights at about half a mech's strength, so vehicle-heavy forces hold more units. When the next would overshoot, the force ends with the unit of the kind drawn next that lands closest to the target, if that is closer than stopping short; a force always has at least one unit. The result is usually within 10–20 t of the target. About half the units drawn are vehicles, and most forces (about 85%) mix both.

- **Pilots and reward.** The rating sets tonnage only. Pilot ranks roll separately, and the reward follows the difficulty, tonnage (vehicles at half) weighted by rank, as before, so a 200 t force of Captains pays more than a 200 t force of Corporals.

The numbers live in `MissionTuning`.

## Relative strength

A briefing never names the mechs to be faced, their number, their pilots' ranks or their tonnage. Instead it rates each part of the opposition: each enemy group on a patrol ("Group 1: easy"), the garrison and each wave of a Take and Hold ("Garrison: easy", "Wave 1: trivial"), and the whole opposition on a raid or a defense ("Opposing force: close fought"). There is no overall rating, so a patrol of several easy groups may add up to more than the company.

The rating is the part's tonnage, vehicles at half their tons, as a share of the company's tonnage in lances, shown only as an adjective:

| Share | Adjective |
|---|---|
| below 50% | trivial |
| below 75% | easy |
| below 90% | manageable |
| below 110% | close fought |
| below 125% | challenging |
| below 150% | long shot |
| 150% or more | overwhelming |

- **Company tonnage.** Every mech in any player's lance counts in full, whatever its damage and whether or not it has a MechWarrior or will deploy; the reserves do not count. With no mechs in lances, everything is overwhelming.

- **Pilot ranks** do not affect it.

- **Where it shows.** Under EXPECTED OPPOSITION on the phone and in the battle's Mission Details, and in force selection. The phone and force selection rate against the lances as they stand when shown; Mission Details keeps the ratings from launch.

## Take and Hold

A Take and Hold sends the company to seize an objective settlement from its garrison, then hold it against reinforcement waves sent to retake it. The battle is described in the [combat design](../combat/objectives.md#take-and-hold).

- **Who offers them.** Like a raid, a Take and Hold attacks the opponent's ground, so it uses the attacking sides (see [Contract sides](reputation.md#reputation)); pirates offer them too.

- **Names.** "Take and Hold at Galatea", "Seizure of Galatea" or "Securing Galatea"; the briefing asks for a settlement taken from the opponent and held against their reinforcements.

- **Opposition.** A garrison, then 1, 2 or 3 reinforcement waves, each count equally likely. The garrison and each wave are filled separately to half the challenge rating with the standard weight odds. The opposition lists the garrison first, then each wave in order, and every mech carries its wave (0 for the garrison). The reward follows the whole opposition's difficulty, waves included.

- **Terms.** The phone shows "CONTRACT Take and Hold", "TAKE AND HOLD A garrison · 2 reinforcement waves", and the [relative strength](#relative-strength) of the garrison and each wave ("Garrison: easy", "Wave 1: trivial"). Force selection repeats them.

- **Simulated Deployment** offers a **Take and Hold** choice, its garrison and waves rolled from the company's reputation as an offer's would be.

## Patrols

A patrol sends the company across the battlefield: it visits a series of locations in order, past passive enemy groups, and leaves through an extraction zone. The battle is described in the [combat design](../combat/objectives.md#patrols).

- **Who offers them.** A patrol guards the employer's world, so it uses the guarding sides (see [Contract sides](reputation.md#reputation)): Houses and ComStar offer them, pirates never do. A quarter of all offers are patrols.

- **Locations.** 2, 3 or 4 locations (25/45/30%), the last being the extraction zone, so 1–3 patrol points.

- **Opposition.** One enemy group on each leg between consecutive locations, none between the deployment and the first point, so the company can settle in before contact: the number of locations minus one. The patrol's 1.5 × tonnage is split evenly between the groups, and each is filled to its share with lighter weight odds, Light 55 / Medium 30 / Heavy 12 / Assault 3, with no limit on the number of mechs.

- **Terms.** The phone shows "CONTRACT Patrol", "PATROL 2 points + extraction · 2 enemy groups", and each enemy group's [relative strength](#relative-strength) ("Group 1: easy"). Force selection repeats them.

## Mission opposition

A mission's enemy pilots are unnamed, called by rank and number ("Lieutenant 2"). Since December 6, 2026 each has its own Gunnery, Piloting, Sensors and Grit, rolled when the offer is posted the way a new MechWarrior's are, around an average that rises with reputation (see [Enemy pilots](#challenge-rating)). Their rank is the one their skill points make, as a MechWarrior's is, Private to Captain; Privates and Privates First Class fight as Corporals (see [enemy tactics](../combat/tactics.md#enemy-tactics)).

| Value | Setting (`MissionTuning`) |
| --- | --- |
| Average skill points, no reputation → cap | 12 → 40 (`MinEnemyPoints`, `MaxEnemyPoints`) |
| Roll start below the average | 4 (`EnemyPointHeadStart`); points cap 60 |
| Difficulty weight by rank | Private 0.6 · Private First Class 0.7 · Corporal 0.8 · Sergeant 1.0 · Lieutenant 1.25 · Captain 1.5 (`RankMultiplier`) |


Their mechs and vehicles are stock designs, undamaged with full ammunition. A vehicle's crew is rolled and named as a pilot is, and fights, panics, surrenders and is ransomed the same way.

Save compatibility: [migration reference](../migrations/saves.md#mission-offers); read only when working on older saves.
