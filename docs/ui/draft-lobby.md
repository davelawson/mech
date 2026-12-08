# Draft lobby

Presentation contract.

<a id="equipment-markets"></a>
## Initial draft

A new company first chooses a [starting scenario](../campaign/company.md#starting-scenarios), then opens the shared initial draft before normal operations. In the *Established* scenario, eight pools of three candidates are simultaneously visible: Light, Medium, Heavy and Assault BattleMechs, plus three Corporal MechWarrior pools and one Sergeant pool. MechWarrior candidates are [generated](../campaign/personnel.md#generated-mechwarriors) within their pool's rank. Individual candidate records can be inspected without selecting. There are no rounds or rerolls. Each new draft samples three distinct candidates per weight class from all 49 chassis and generates twelve MechWarriors. A random company name and one randomly selected candidate per pool are filled in, so the company can be established immediately. The screen is titled *Select Initial Mechs and Pilots*, with the company name and **Establish Company** in the header. Each pool is headed only by its weight class or warrior group. Mech cards list the chassis, then designation, tonnage and compact movement ("40/60 km/h · J 120 m") on separate lines. Warrior cards list the callsign, then Gunnery, Piloting, Sensors and Grit each on its own line as a word: Untrained (7), Green (6), Regular (5), Veteran (4), Elite (3) or Legendary (2). The tooltip and the full record add the name and rank. All eight pools remain visible at 900 × 500. Click a candidate to change a selection; use **…** to inspect the full record without selecting. Escape from a record returns to drafting.

The company name and all eight choices remain editable until **Establish Company** commits the complete roster. Escape from an unfinished draft asks to abandon it and return to the main menu. Right-click is not a back gesture in the draft (December 7, 2026): it neither asks to abandon nor closes a candidate's inspection, which closes with **Back to draft** or Escape. It still cancels the abandon confirmation and closes popups such as the name field's menu. Unfinished drafts cannot be saved, and established drafts cannot reopen. Existing finance-only saves require this same draft while retaining their date, cash, obligations and scheduled events; loading or drafting does not overwrite the save.

## Co-op sessions

- **Host Co-op:** name, UDP port (default 24525), new company for 2–8 players or Choose Save from co-op saves. Disable resume without saves; saved players determine seats. The lobby grows to eight seats and enables Start Campaign only when all are filled. Player counts require enough pilot candidates.

- **Addresses/UPnP:** hosting form/lobby show local addresses and the router-reported internet address with port, plus Copy address. Ask only the router (about 2 s), once per run, retrying on the next visit after failure; show asking/failure guidance. Opening the lobby requests UDP forwarding; report opening/success/failure and advise manual forwarding when needed. Leaving removes it; a crash may leave it behind.

- **Join Co-op:** enter name/address/port, then Take seat. Reject full games or mismatched builds with a reason and both versions on mismatch. Export versions match across platforms; development builds match only themselves. Resumed seats show saved names until claimed.

- **Draft:** simultaneous, one lance/player. Leader names the company; others see Draft your lance. Confirm Lance locks choices until everyone confirms; establish paired assignments and enter the office together.

- **Leader-only UI:** Snooze explains ownership; events remain readable. Accept/Abandon disabled; the phone follows the board. If the viewed offer leaves, show Offer withdrawn with its name and return/focus the first offer on Back to offers; other removals simply redraw. Nonleaders cannot plot/embark/cancel travel or save/load. Bills show Waiting for leader and close on resolution; events reach everyone.
