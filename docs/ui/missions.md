# Missions

Presentation contract.

## Mission offers

The phone flashes silently for unseen offers; opening marks all seen. Selection/seen state persist. The centred dispatch terminal reaches 1320 × 820 and compacts to 900 × 500.

- **Standing bar:** faction-coloured/emblemed cards with Tier Score and −100…+100 gauge; selected employer gold, opponent crimson.

- **Feed:** pin Current Mission above Available Offers. Filter All/Raid/Defense/Patrol/Hold; sort oldest (default), payment, total value, travel or peak relative threat without mutating board order. Cards show kind edge/tag, title, sides/emblems, Active/Negotiating/Closed badge, payment, salvage, days, threat; the tooltip opens with the posted date and the expiry date (deadline when accepted).

- **Dossier:** no scroll at 1440 × 900, compact scroll with pinned actions. Header shows emblems/standings/base victory stakes; briefing/objective shows group/wave structure. Compensation shows payment/picks/insurance, proportional split, initial vs standing terms and disposition/patience. Opposition uses seven-segment [relative strength](../campaign/missions.md#relative-strength) without revealing units/ranks/tonnage, beside biome/ambient/cooling/owner. Transit/schedule pairs location/route/days/cost/deadline (an offer's expiry date and the days left, "22 DEC 2026 · 9 days left"; the accepted mission's deadline date) with interactive sector radar (DropShip, nearby network, leg-day route, target, clickable board-offer pins).

**Negotiation UI** (mechanics in [negotiation.md](../negotiation.md)): Negotiate Terms opens an HPG console up to 1120 px wide, no scroll down to 900 × 500. Disable while holding a mission or after walking away; show Negotiating/Negotiations broken off and standing/initial terms as applicable.

- Header: employer accent, live/round/exhausted/broken/following status, kind/system/title, sides/emblems/standing, Back to offers.

- Term cards: gold payment, jade salvage, steel-blue insurance; initial/standing/proposed, range track/delta. C-bill steppers ±10k/±100k (Shift on fine step =100k), salvage ±1/±2; card wheel steps too. Changed money aligns to 10,000 (292,000→300,000/290,000), lower bound zero.

- Package Value: synchronized initial/standing/proposed split bars and initial hairline; Even Trades Pay→+1 Salv, Salv→+Pay, Ins→Pay, Pay→Ins restructure on the 10k grid at no extra demand (Certain). Reset restores standing.

- Liaison/risk: emblem/standing/proposal count, animated waveform, faction-voiced state quote, patience word/six-band meter; proposal class No Changes/Concession/Even Trade/Demand, acceptance/patience words and six-band meters, exhaustion warning; last result Accepted/Refused/None, value gained, flash and round ledger.

- Propose Terms stays open/reset to new standing; Walk Away confirms/returns; Accept Mission takes standing, never an unsubmitted proposal. Once accepted, back in the office, a *Set course?* dialog names the mission's system with its jumps, transit days and cost; **Set Course** plots and embarks on that route (replacing any embarked journey), **Not Now** leaves travel alone. It is not offered in transit, at the mission's system or when already bound for it. Back/Escape/right-click pauses negotiation and returns. Accepting while other talks remain, or advancing time with open talks, confirms first.

- Only leader negotiates; others follow read-only with synced ledger, closing if the offer leaves.

## Reputation

- **Display.** The phone's mission overlay lists every tracked faction under its heading, as "Draconis Combine · Friendly +24", in red for Hated and Hostile, grey for Neutral and green for Friendly and Honored. The star map's hover tooltip shows your reputation with the system's owner (see [System owners](../campaign/travel.md#star-travel)).

## Quick Launch

- **Force selection** opens a single-view modal that fits without scrolling down to the 900×500 minimum window: a header with the mission or simulation title and live selected count and tonnage, two side-by-side cards for the mission briefing (or simulation rules) and battlefield settings (biome picker and leader-only terrain seed), a 2×2 grid of clickable lance cards (every available mech in the player's lance starts selected)—each showing the BattleMech's 3D preview, name, tonnage, condition or unavailable reason, and its assigned MechWarrior's portrait, name and four skills—and a footer with **Back to hangar** and **Launch mission** / **Launch simulation**. For a mission, the biome is fixed to the mission system's (Valley for a system without one) and there is no opponent choice.

## Biomes

**Selection/campaign:** practice has Random/named biome above terrain seed; named choices show ambient, efficiency and description. Same seed+biome reproduces terrain. Header, pause menu and results retain both; selected cooling separates sinks×efficiency from ambient exchange. Missions use the host system's biome. Each system has one biome; Urban (population ≥4 billion) is a future settlement-density overlay, not another biome. Weather is a deferred independent layer affecting sensors/visibility; snow/dust particles are deferred.

## Drop selection

- **Choosing.** All players choose at once. A left-click inside the zone places or moves the player's site; other players see it straight away. The cursor previews the site, in red with the reason when it cannot be used. **Ready** locks the site; **Not Ready** reopens it. The leader settles conflicting choices in the order they arrive: a site that overlaps one chosen first is turned away, and that player is told.

- **What players see.** The map, its terrain and objectives; the company's zone tinted gold and, in a standard battle, the enemy zone tinted red, without the enemy's sites. Every chosen site is a ring in its lance's colour, labelled with its player's name and a tick once ready. Only the site rings are shown: no friendly mech appears until the drop phase ends. Nothing is detected, and the battle cannot be unpaused, until the drop phase ends. The camera opens over the drop zone with north up, whichever edge the zone is on, and moves to where the player's own lance will land when the battle begins.

- **DropShips.** Each lance's Leopard is drawn streaking in over the terrain on its rear drive thrusters, gear retracted, then braking to a brief hover on its downward lift thrusters, bomb bays opening, and turning about and climbing away until its drive lights again. Nothing of it is drawn beyond the arena's edge: it appears once its whole hull has crossed it. Its mechs stand in its bays, then come down on their jets with legs tucked, braking before touchdown, and raise dust as they land. Until a mech touches down it has no name, rings or outline and cannot be picked; its card reads *Drops in 4 s*, then *Dropping*. The player's first mech to touch down is selected unless they have already selected one. Every co-op player sees the same flight, drawn from the battle clock.

## Objective markers

- **Display.** Each patrol point is a numbered ring on the ground: gold for the current one, dim for later ones, green once visited. The extraction zone is a blue ring, dim until every point is visited. The objective text reads *Patrol point 2 of 3*, then *Extract: 1 out · 2 still on the field*, and the battle log records each visited point and each extraction. The camera opens over the drop zone for the drop phase.

- **Display.** Each zone is a ring on the ground, in the company's blue or the opposition's salmon, gold while contested, labelled with its name and the company's share ("OBJECTIVE 45%"). The combat HUD stacks one bar per zone at the top left, directly under the objective text: the zone's name and share ("OBJECTIVE · 45% · CONTESTED") over a bar that fills from the left in the company's colour against the opposition's.

- **Display.** The objective text reads *Take the objective*, then *Hold the objective*, then *Destroy the remaining enemies* once every wave has arrived. Under the control bar a line reads *Reinforcements: 2 waves once the objective is taken*, then *Reinforcements: wave 1 of 3 in 2:14*, then *Reinforcements: all 3 waves have arrived*. The battle log records the objective contested (each time control leaves its owner's end), taken, retaken by the enemy, each wave's arrival and bearing ("Reinforcement wave 1 of 3 arriving from the north-east"), and who led the advance.

- **Results.** The Outcome tab says *The objective was held.* on a victory or *The objective was retaken.* after a retake. The highlights note the capture ("Wolverine WVR-6R (Ace) took the objective.") and each wave's arrival ("Reinforcement wave 2 of 3 arrived from the west."). A wave that never arrived is listed with the pilot status *Not engaged*, cannot be salvaged, and its MechWarriors do not count as spared.
