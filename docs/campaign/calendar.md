# Calendar

Behavior owner for this topic. Related: [Strategy UI](../ui/strategy-shell.md).

## Calendar and persistence

- **Save slots:** unlimited named campaigns; no automatic loading and no solo autosave. The office cabinet has Save/Load tabs; main menu Load Game is load-only. State includes date, cash, bills/debt/bankruptcy, events, roster, missions, travel and reputation; settled missions cannot settle again.

- **Folders:** one JSON per slot under Godot user data, `saves/solo/` or `saves/coop/`. Solo play/main menu see solo saves; co-op hosting/leader's cabinet see co-op saves.

- **Unsaved changes:** New Company, Load Game, Quit and window close confirm discard only when campaign data differs from the last successful save/load. A new company is dirty; time, assignments, seen offers and plotted routes count, navigation/view selections do not. Prompts name the discard action (including Quit Without Saving). Failed saves/loads preserve dirty status.

## Quarterly accounting

- Due April 1, July 1, October 1 and January 1. Bill = 100,000 C-bill company charge + completed transit days × 2,000 + every living pilot's [salary](personnel.md#hiring-and-dismissing-mechwarriors) + [officer salaries](personnel.md#company-officers) + carried debt. Company/transit charges are retrospective; salaries cover the opening quarter, including injured pilots. Detailed overhead is deferred.

- On a due date, stop time, show red Payment Due on the calendar and blink the safe's live cash readout (balance also in its tooltip). The safe opens finances with Pay Now/Pay Later; list salaries with pilot and officer counts and a combined total. Once due, the bill retains its original counts and total.

- Pay Now requires and collects the full bill, clearing debt. Pay Later confirms a bankruptcy warning, preserves cash and carries the whole bill to the next quarter (three-month grace); no partial payments or second deferral. Stop blinking after either resolution, retain a red countdown during grace, and leave time stopped until requested. Cash remains spendable during grace.

- Accrue a boundary day's transit before billing. Hold other same-day events, including arrivals/settlement, until payment resolves. At grace expiry, inability to pay debt plus the new bill dissolves the company; dismissing bankruptcy returns to the main menu and preserves the manual save.

## Time controls and initial content

Time advances only by explicit office actions, visibly at 100 ms/day. The calendar shows date and “bills due in XX days” (singular for one), with date/countdown and Show upcoming events in its tooltip; its Snooze post-it advances one day. Any click stops advancement and activates the clicked object, except calendar/post-it clicks only stop it. Empty-space clicks stop it too.

Normal advancement stops for arrivals, repair/refit completions, healed injuries, mission results/deadlines and quarterly bills. Missing a deadline currently has no effect. Quarterly payments guarantee a next event; the [events panel](../ui/strategy-shell.md#upcoming-events) can skip intermediate stops while holding their notices.

Save compatibility: [migration reference](../migrations/saves.md#save-slots-and-campaign-state); read only when working on older saves.
