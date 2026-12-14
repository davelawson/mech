# Personnel

Behavior owner for this topic. Related: [Personnel UI](../ui/personnel.md) · [Growth defaults](../tuning/skill-growth.md).

<a id="draft-travel-and-interface"></a>
## Skills and assignments

No draft rerolls. Any MechWarrior may pilot any owned mech; assignments persist. Gunnery, Piloting, Sensors and Grit use lower-is-better ratings: Untrained 7, Green 6, Regular 5, Veteran 4, Elite 3, Legendary 2. Display words, not numbers. [Generation](#generated-mechwarriors) buys skills; [growth](#skill-growth) rewards use. Grit steadies [nerve checks](../combat/heat-stress.md#stress-surrender-and-ejection). Special abilities and player allocation are deferred.

## Hiring and dismissing MechWarriors

**Salaries.** A MechWarrior's quarterly salary rises with their skill points spent: 2,000 C-bills for the first point and 400 more for each point after it, or 2,000·n + 200·n·(n − 1) for n points (confirmed November 24, 2026; before, it was 5,000 per point). Four points cost 10,400 a quarter, 12 points 50,400, 24 points 158,400 and 40 points 392,000. Every living MechWarrior is paid, injured or not, on each quarterly bill in advance (see [Quarterly accounting](calendar.md#quarterly-accounting)). Dismissed and deceased MechWarriors are not paid, and nothing is refunded.

**Hiring lists.** Every populated system has a hiring list, whether or not it has an equipment market. Its slots follow population: none for an uninhabited world, 1 below 100 million people, 2 below a billion and 3 from a billion up. Each empty slot fills two-thirds of the time when it rolls, with a newly [generated](#generated-mechwarriors) MechWarrior. A list is made on the first visit, and its empty slots roll on each arrival and once a day while the DropShip stays in orbit, never while it is away. Each listed MechWarrior has a 5% chance a day to leave, worked out for the days away too. A MechWarrior who leaves a list is gone for good. Lists are saved with the campaign.

**For hire.** The rolodex's *Pilots for hire* section lists the MechWarriors for hire where the DropShip is in orbit. In transit it reads *No recruits in transit*, and an empty list *No MechWarriors for hire here*. A card shows *FOR HIRE*, rank, the salary and the skills, and **Recruit · 63,000 C-bills**. The price is the rest of this quarter's salary, prorated by the days left and rounded up to 1,000 C-bills, plus a signing bonus of one quarter's salary. The tooltip breaks it down. Recruit is disabled, its tooltip saying why, when the company cannot afford it. It stays available while a quarterly payment is due or deferred. Recruiting pays at once; the MechWarrior joins healthy and unassigned, can be given a mech in the hangar immediately, and is on the next quarterly bill as normal. The company has no roster limit.

**Dismissal.** Active pilot cards offer **Dismiss**, memorial cards neither button. Dismiss asks first (*Dismiss MechWarrior?*), then unassigns the MechWarrior and removes them from the company entirely: they are not kept in memoriam and are gone from the game. Injured MechWarriors can be dismissed; the deceased cannot. In co-op, a MechWarrior piloting a mech in another player's lance cannot be dismissed (the button says why).

## Company officers

A new company starts with seven vacant posts. Weapons, Maintenance, Systems, Medical and Training each have one officer, alongside the Negotiator and Quartermaster. Each post can have only one occupant. Officers never pilot a mech or count toward deployment readiness.

Populated systems offer one to three officers in orbit, using the same population brackets as MechWarriors but separate slots. The local candidates cover different posts. Each has a 5% daily chance of leaving, including days away. Vacancies fill on arrival or the next day in orbit. Hiring does not refill the slot that day. Officers draw their names and portraits from the shared personnel pool.

Each candidate draws one to five distinct [expertises for their post](../../specialists.md). All five skill counts are equally likely. The count determines the specialist grade and quarterly pay. The [Systems Officer](../../specialists.md#systems-officer) draws only from the five implemented skills. All posts draw working skills first. Only the Quartermaster currently has fewer than five working skills, so higher grades include inactive proposals. Existing cards retain their original skills.

At launch, every company mech in every lance receives the current specialists’ battle skills. This includes practice and co-op. Opponents receive none, even in a mirror match. A personnel change applies to the next deployment.

The table shows the Medical post. The other specialties are Weapons, Maintenance, Systems, Training, Contract (Negotiator) and Logistics (Quartermaster).

| Specialist grade | Skills | Quarterly salary in C-bills |
| --- | --- | --- |
| Medical Specialist 3rd Class | 1 | 12,000 |
| Medical Specialist 2nd Class | 2 | 46,000 |
| Medical Specialist 1st Class | 3 | 84,000 |
| Senior Medical Specialist | 4 | 126,000 |
| Master Medical Specialist | 5 | 172,000 |

Hiring uses the same prorated pay and signing bonus as MechWarriors. An officer joins the next quarterly payroll. To replace an officer, dismiss the incumbent first. Dismissal is permanent and gives no refund. Changes after a bill comes due leave that bill intact.

## Generated MechWarriors

Generate draft/recruit pilots as needed, saving full records, never catalog IDs.

- **Identity:** randomly choose unused among 120 portraits, avoiding living/memorial rosters, all hiring lists and all drafts across players; repeat only after exhaustion. Portrait gender (man/woman/either, three androgynous) determines saved gender, random for either. Draw gendered first name, surname and callsign from 1,000 each in `Data/pilots.json`, avoiding used full names/callsigns while possible. Assign random gender-matching [voice](../ui/personnel.md#voices).

- **Budget:** start 3 points, add one per successful .83 roll until failure or 40. Skills start Untrained 7; successive improvements cost 1/2/3/4/5 (cumulative Green 1, Regular 3, Veteran 6, Elite 10, Legendary 15). Pick skills initially equally, multiply a raised skill's selection weight by ⅔, exclude Legendary. Stop if selected raise exceeds remaining points or all max; discard leftovers. Untrained skills may remain.

- **Rank:** spent points, not remaining budget: Private ≤3, PFC 4–7, Corporal 8–17, Sergeant 18–31, Lieutenant 32–49, Captain ≥50. These replace skill-label ranks. Recruit distribution ~22%/42%/31%/5%/.4% through Lieutenant; no specialties.

- **Draft pools:** begin at rank minimum, cap at maximum (PFC 4–7, Corporal 8–17, Sergeant 18–31). Purchasing may stop below advertised rank (~7%/8%/13% respectively). Cards show rank/word skills, never points.

## Skill growth

[Training specialists](../../specialists.md#training-officer) can grant extra checks for mistakes or defeats, redirect Legendary checks and share one success from the highest-ranking surviving mentor in the lance. The cap of one success per skill still applies. Survivor’s Grit guarantees one eligible Grit success on surviving mech destruction. Last mech and lance determine returning crew bonuses.

Every 30 days from campaign start, Classroom Instruction gives each healthy reserve pilot one success in their weakest skill below Regular. Convalescent Training includes injured pilots. Winning against greater challenge tonnage can add a Sergeant to an open local hiring slot with Veteran Network.

After every settled mission, deployed surviving company pilots (including injured/ejected/captured) roll skill gain checks regardless of outcome; never practice, dead or enemy pilots. A 1d6 succeeds below the skill rating; Legendary checks are lost. Bank at most one success/skill/mission, though multiple checks may roll. Thresholds from Untrained/Green/Regular/Veteran/Elite are 2/3/4/5/6 successes; advance then reset to zero.

- **Guaranteed check:** draw one skill by weighted use lottery. Gunnery: hits (salvo once). Piloting: checks and each 100 m travelled while side identifies an enemy. Sensors: first side identification and each 10 s solely identifying a friendly's aim target. Grit: nerve results ≥12. Weight each by inverse average mission frequency, split two-use skills equally; no use draws all four equally. [Tuning](../tuning/skill-growth.md#skill-gain-lottery) records measured weights; revisit when adding checks.

- **Extra checks:** Gunnery per kill; Piloting per passed check and leading a Take and Hold advance; Sensors per first-identified enemy later defeated; Grit per Panicked hold-on and once for finishing fighting/extracted after Stressed or worse.

- **Effects/display:** rank/salary follow gained points next quarter. Outcome shows progress/advancement only, no failures. Active roster/hangar skill bars show banked/threshold tooltip; none for Legendary, draft, hiring, memorial or combat cards.

- **Persistence/co-op:** save banked successes; leader rolls, battle state carries use, summaries agree.

## Service history

Record these events (mission entries name the mission, not just its system):

| Event | Sentence/content |
| --- | --- |
| Draft / hire | Founding member of <company>. / Hired at <system>. |
| First deployment or changed owned mech/lance | Took <mech> into <mission> with Lance N; omit unchanged mech/lance clauses. Lance-only: Fought with Lance N for the first time… / Rejoined Lance N… |
| Kill | Destroyed/Disabled an enemy <mech> with <weapon> during <mission>; pilot-killing hits instead name the cockpit strike/head destruction and weapon |
| Fifth career kill | Became an ace with their fifth kill (once, including earlier kills) |
| Leading advance | Led the advance on the objective during <mission>, at capture battle time |
| Ejection | Ejected as <mech> was destroyed / Ejected from <mech> / …and it was later destroyed; include total recovery days |
| Survived destroyed mech without ejection | Their <mech> was destroyed during <mission>; they walked away |
| Other injury | Injured by <ammo explosion/life-support overheating causes> during <mission>; total recovery, once per mission. After ejection name causes only (recovery already recorded) |
| Recovery | Returned to duty after N days' recovery, on recovery date |
| Friendly death | Saw <comrade> killed during <mission>, on every surviving company pilot across all lances |
| Skill / promotion | <skill> advanced to <level>. / Promoted to <rank>. No partial progress |
| Death | Killed during <mission> when an enemy <mech>'s <weapon> struck cockpit/destroyed head/set off <ammo>; omit attacker explanation without a causal enemy hit |

Mech identity distinguishes two owned mechs of the same design. Assignment/lance changes record only on deployment. Every settled outcome records, never simulations. Date mission events on settlement day; chronological order: mech/lance change, kills (ace after fifth)/leading advance/comrades in battle order, death/ejection/lost mech/injury, skill gains, promotion. Newest-first display reverses this.

Report data preserves kill enemy/weapon/manner, death cause, ejection during CT loss, mech destruction and other injury causes. Save entry kind and names captured at the time, formatting sentences on display; also save previous deployment's mech/lance. Leader records on settlement; all clients see identical histories.

## Skill use

A mission battle counts how each friendly MechWarrior uses their skills, for the [skill gain checks](#skill-growth) made once it is over. Counting changes nothing in the battle itself, and enemies count nothing.

- **Gunnery:** the unit's hits (an LRM salvo once) and kills, as its results already tally them.

- **Piloting:** each [Piloting check](../combat/damage.md#knockdowns) made and each one passed, and the metres moved while the side identifies a fighting enemy.

- **Sensors:** for each enemy, the first friendly pilot to identify it (the nearest, when several do so at once), and the seconds a pilot spends as the only friendly identifying an enemy that a friendly is aiming at. Both use the pilot's own detection radius, sight and [detection delay](../combat/targeting.md#sensors-and-pilot-budgets), not the side's shared contacts.

- **Grit:** each [nerve check](../combat/heat-stress.md#stress-surrender-and-ejection) with a result of 12 or more, each time a Panicked pilot holds on, and whether the pilot was ever Stressed or worse.

The checks are drawn from the battle's seed, the unit and these counts, so asking again gives the same results. The mission report carries the successful skills to the campaign. Co-op states carry each pilot's counts, so a joined player's summary rolls the same checks.

Save compatibility: [migration reference](../migrations/saves.md#personnel); read only when working on older saves.
