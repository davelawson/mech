# Company and starting scenarios

Behavior owner for this topic. Related: [Draft/lobby UI](../ui/draft-lobby.md).

## Agreed direction

BattleTech mercenary-company management in 3025–3049, across the Inner Sphere and Periphery. The force persists through personnel deaths and departures; company scale is a scope guide, not a roster cap. Business decisions affect pausable real-time battles, whose results reshape the business.

Strategy owns contracts, economics and persistence; combat consumes deployment snapshots and returns battlefield facts ([ADR 0001](../adr/0001-strategy-and-combat-boundary.md)). The first milestone used authored outcomes before playable combat; current missions use [Quick Launch](settlement.md#quick-launch).

## First strategy milestone

Create and name a company through the [initial draft](../ui/draft-lobby.md#initial-draft), accept one single-mission contract at a time, deploy, settle results and manage recurring expenses. Contracts and missions remain distinct concepts. [Starting scenarios](#starting-scenarios) define the draft size and starting cash.

## Campaign and travel

Begin on 1 January 3025 in orbit at Galatea. Starting cash depends on the scenario. Use every named system on the pinned 3025 chart; travel and routing are specified under [Star travel](travel.md#star-travel).

Losing the deployable force does not end the campaign: sell assets, buy replacements and hire pilots. Quarterly bankruptcy is the financial game-over condition. Recovery contracts and transport-vessel management are deferred.

## Force readiness and repairs

Track location armor/structure, installed-system condition and MechWarriors who are healthy, recovering until a date, or dead. Deployment needs an operational mech and a healthy assigned MechWarrior. Damaged mechs need a working cockpit, engine, mobility and at least one usable weapon. [Repairs](hangar.md#hangar-repairs) and [refits](hangar.md#refits) use four bays and may continue during travel.

## Markets and recovery

In orbit at inhabited systems, use [equipment markets](markets.md#equipment-markets), [mech markets and sales](markets.md#buying-and-selling-mechs), and populated worlds' [hiring lists](personnel.md#hiring-and-dismissing-mechwarriors). Wrecks may retain sale value. Objective outcome, recovered condition, unrecoverable mechs and pilot casualties are separate result facts. [Quarterly accounting](calendar.md#quarterly-accounting) defines debt, grace and bankruptcy.

## Starting scenarios

**New Company** first asks how the company begins, in a *Starting scenario* dialog. Escape returns to the main menu.

- **Just starting out:** two light BattleMechs, a Corporal and a Private First Class MechWarrior, and 500,000 C-bills. The draft has four pools of three: *Light · I* and *Light · II* (six different light mechs between them) over *MechWarriors · Corporal* and *MechWarriors · Private First Class*, in two columns filling the screen width. Both mechs join Lance 1, each piloted by the MechWarrior in its column.

- **Established:** the eight-pool draft described under [Roster and initial draft interface](../ui/personnel.md#roster-and-initial-draft-interface), with 2,500,000 C-bills.

In co-op, the leader picks the scenario on the hosting form, beside the player count, and every player drafts for it. A company has two to eight players. MechWarrior candidates are generated for the whole company together, so no two players are offered the same portrait, name or callsign while any are left. The scenario is not saved.

Save compatibility: [migration reference](../migrations/saves.md#roster-and-loadouts); read only when working on older saves.
