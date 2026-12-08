# Agreed direction

- Use the actual BattleTech setting, factions, and BattleMechs.
- Business decisions create tactical consequences, and battles reshape the business.
- The mercenary force is the persistent protagonist; personnel may die or leave without ending its story.
- Company scale is a rough scope, not a strict roster or deployment cap.
- Combat is real time with pausing.
- Strategy and combat have agreed inputs and outputs and can be developed somewhat independently.
- First milestone: create a mercenary force, accept a contract, deploy to its mission, and apply mission results without playable combat.

# First interface slice

- Open at a main menu with New Company, Load Game, [Update](#updates-confirmed-december-1-2026) and Quit, and the build version under the title (exported builds only; see README.md). New companies enter a painted captain’s office aboard a worn mercenary DropShip.
- Standalone Windows 11 x64, Linux x64, and macOS (Apple Silicon and Intel) applications are the initial targets, built with Godot and C#. Resizing keeps the complete office image and its hotspots aligned. Strategic screens have no header bar; the date shows on the office calendar and the current location on a strip along the bottom of the wall chart.
- Every office hotspot (wall chart, calendar, safe, filing cabinet, rolodex, phone, hangar porthole and jacket) responds only within a polygon traced around its painted object, and hover or keyboard focus outlines that shape in gold. The jacket on the wall opens the main menu.
- Sound: every button and hotspot ticks on hover and clicks when pressed. Committing actions confirm, and back actions (including right-click and Escape) sound a back tone. Menu, strategic screens and battles each have their own looping music track, crossfaded on change. Main menu **Audio** sets Master, Music, Effects and Interface volume and a mute, saved per machine outside every save. See [audio](audio.md).
- The painted wall chart is the clickable wall map, with no persistent marker. Click it, or focus it with Tab and press Enter/Space. Hover or keyboard focus outlines the painted frame in gold, with the tooltip “Open star map”. Its miniature always shows the complete reference chart, independently of the opened map’s zoom and pan.
- The wall map opens a separate screen displaying the official 3025 map of the entire Inner Sphere, with pan, zoom, and “Back to office”.
- The default window is 1440 × 900, with a 900 × 500 minimum. The interface is laid out at a 1440 × 900 base and scales up uniformly with larger windows (by the smaller of the width and height ratios), with the longer direction gaining extra layout space rather than letterboxing. It never scales below full size, so smaller windows keep full-size text and use their compact layouts. 3D views render at the window’s pixel density, so they stay sharp.
- Every named system on the full reference chart participates in travel; geography and clickable labels are extracted from its pinned vector source.
- The office now includes a digital wall calendar and attached “Snooze...” post-it, a company safe, and a filing cabinet. Other campaign simulation follows in the first strategy milestone.
- Acceptance includes office/map navigation, animated time controls, quarterly payment and bankruptcy flows, and manual save/load, including keyboard navigation and resized windows.

# First strategy milestone

- Personal playable development is the immediate target.
- Setting: Late Succession Wars–Renaissance, 3025–3049, across the entire Inner Sphere and Periphery.
- Create and name a mercenary force by drafting four BattleMechs and four MechWarriors concurrently. Each individual selection offers three options; all eight pools are visible simultaneously, with no rounds. Options within each pool are of similar caliber. Any MechWarrior can pilot any owned mech; assignments persist until changed.
- Supply mission results through authored outcomes with editable details.
- Contracts and missions are distinct; initially offer single-mission contracts.
- Apply payment, mech damage and loss, repair costs and time, pilot casualties, and recurring expenses.
- Salvage is settled after a won mission (see [Salvage and insurance](#salvage-and-insurance-confirmed-november-17-2026)). Reputation is described under [Reputation](#reputation-confirmed-november-5-2026).
- Advance an explicit calendar; allow one active contract initially.

# Campaign and travel

- Campaigns begin in 3025.
- Use the named systems of the full 3025 chart, connected by jumps of at most 30 light-years.
- Start new companies in orbit at Galatea with 2,500,000 C-bills. Older saves without travel state also start at Galatea.
- Accrue transport costs at 2,000 C-bills per whole transit day and collect them with the quarterly company bill. Transport vessel management is outside the first milestone.
- Present regional contract offers with terms: payment, destination, deadline, and expected opposition. Payment, salvage and insurance are [negotiated](negotiation.md) before acceptance.
- Allow asset sales for financial recovery. Recovery contracts are deferred. Losing the deployable force does not immediately end the campaign; players may sell assets, buy replacements, and hire pilots. Quarterly bankruptcy is the financial game-over condition.

# Force readiness and repairs

- Track armor and internal structure by location, plus damaged or destroyed installed components.
- Authorize repair orders per mech (armor alone, or everything), quoted with a cost and duration; repairs may proceed during travel. See [Hangar repairs](#hangar-repairs-confirmed-november-13-2026).
- MechWarriors are available, injured until a recovery date, or dead, and have a small set of combat skills.
- Each deployed mech requires an available MechWarrior. Initially allow deployments of one to four operational mechs; this is a first-version limit, not a permanent company-scale constraint.

# Deployment and settlement

- Every deployment goes through a force-selection panel before launch, including simulated deployments from the hangar.
- Launch commits a snapshot of deployed mechs, condition, equipment, assigned MechWarriors and skills, mission objectives, and opposition.
- The interim authored-outcome tool consumes the same snapshot intended for combat.
- Combat reports battlefield facts; strategy calculates payment, contractual penalties, and repair quotes.
- Contracts have a mission completion deadline. Missing it fails the contract; payment occurs on settlement.
- Quarterly obligations block time at calendar boundaries, including during transit, until explicitly paid or deferred. The company charge is 100,000 C-bills per quarter, plus accrued transit costs and [salaries](#hiring-and-dismissing-mechwarriors-confirmed-november-21-2026); detailed operating costs follow later.
- Preview the selected route, transit days, and transit cost before embarking; no cash is collected upfront.

# Markets and recovery

- Each inhabited system's mech market sells complete mechs, and mechs can be sold wherever the DropShip orbits an inhabited world: see [Buying and selling mechs](#buying-and-selling-mechs-confirmed-december-3-2026). Populated systems list MechWarriors for hire: see [Hiring and dismissing MechWarriors](#hiring-and-dismissing-mechwarriors-confirmed-november-21-2026). Each inhabited system's market sells mech systems, limited by its technology and industry: see [Equipment markets](#equipment-markets-confirmed-november-13-2026).
- Four repair bays operate, one per mech hangar; work continues during travel. Repair orders may be queued and payment is taken when work starts. Queued jobs can be cancelled freely; cancelling active work forfeits payment.
- Damaged mechs may deploy if cockpit, engine, mobility, and at least one usable weapon function.
- Objective outcome, recovered mech condition, unrecoverable mechs, and pilot casualties are separate results. Destroyed mechs recovered as wrecks may retain sale value.
- Failed or abandoned contracts pay no completion payment; any fixed failure penalty is disclosed before acceptance. Contracts may be abandoned explicitly.
- Explicitly deferring a quarterly payment starts a three-month grace period ending at the next quarterly payment. Deferral preserves cash and carries the entire bill. At that deadline, both carried debt and the new quarter must be paid in full or bankruptcy dissolves the force. There are no partial payments or second deferrals. Spending rules are unchanged during grace.

# Calendar and persistence

- Missions have a declared duration, initially one day, visible before launch. Every outcome, including retreat, consumes that full day for preparation, deployment, combat, and recovery. Completion must occur by the deadline; authored outcomes cannot silently alter elapsed time.
- Mission offers are generated around the DropShip and replaced from the oldest; see [Mission offers](#mission-offers). Offers disclose location, travel estimate and deadline before acceptance.
- Campaigns are saved in **save slots**, any number of them. The office filing cabinet opens the save grid with **Save** and **Load** tabs; main menu **Load Game** opens it for loading only. Single-player play has no autosave, and nothing loads automatically at launch. A save holds the date, cash, pending payment, debt, next quarter, bankruptcy state, scheduled events, roster, missions, travel and reputation. A mission may be settled only once.
- **Save grid.** A grid of 3 × 3 slots per page. Each slot shows its name, the in-game date (`dd MMM yyyy`) and the balance, and its tooltip gives the company and the real time it was saved. Slots are ordered by the real time they were last written, newest first. When saving, an empty slot comes first. When there are more slots than fit, **Previous**, *Page N of M* and **Next** move between pages; with one page they are hidden. A file that cannot be read is listed last as *Unreadable save*. Escape or right-click closes the grid, or the prompt over it.
- **Saving.** Clicking a slot opens a prompt with a name field and **Save** and **Cancel**. The name defaults to the company name for the empty slot and to the slot's own name when overwriting a save; the prompt says which save it replaces. Names are trimmed and at most 40 characters, and **Save** is disabled while the name is blank. Enter saves. The grid stays open and moves the save to the top.
- **Loading.** Clicking a save loads it at once, unless the current company has unsaved changes; then a confirmation offers **Cancel** and **Load Game**. A failed load leaves the current company and its unsaved status alone.
- **Folders.** Saves are stored in Godot's per-user application-data directory, outside the installation folder: single-player saves in `saves/solo/` and co-op saves in `saves/coop/`, one JSON file per slot. A single-player game, and main menu Load Game, see only solo saves; Host Co-op and the leader's cabinet in a co-op game see only co-op saves. A `campaign.json` from before save slots moves into the folder of its kind at launch, named after its company.
- New Company, Load Game, Quit, and closing the window ask before discarding campaign data only when it differs from the last successful save or load. A newly established company is unsaved until its first save. Time, assignments, seen mission offers and plotted routes count as campaign changes; navigation and view selections do not. Prompts offer Cancel and the explicit discard action, including **Quit Without Saving**. Failed saves or loads preserve the current unsaved status.

# Draft, travel, and interface

- Generate eight draft pools at campaign creation, without a reroll button.
- MechWarrior skills are Gunnery, Piloting, Sensors and Grit, each rated 2–7 with lower values better. They are bought with skill points when a MechWarrior is [generated](#generated-mechwarriors-confirmed-november-24-2026): every skill starts at 7, **Untrained**, and each level costs one point more than the one before. Grit is a MechWarrior's determination under stress: it steadies their [nerve checks](combat-design.md#stress-surrender-and-ejection-confirmed-november-20-2026), so they hold up better to heat, damage and losses. Everywhere skills are displayed they read as words, not numbers: Untrained (7), Green (6), Regular (5), Veteran (4), Elite (3) and Legendary (2). Skills [grow with use](#skill-growth-confirmed-november-24-2026) after missions; special abilities and player allocation controls are deferred.
- Systems connect when separated by at most 30 light-years. Choose the fewest jumps, breaking ties by total distance. Each jump takes ceil(distance / 6) whole days. Explicit regions will determine regional offer visibility.
- Damaged mechs and wrecks have guaranteed local sale at a displayed condition-adjusted price. Selling cancels associated repair orders under the cancellation rules. See [Buying and selling mechs](#buying-and-selling-mechs-confirmed-december-3-2026).
- The first playable interface is a standalone Godot game written in C#, targeting Windows 11 x64, Linux x64, and macOS on Apple Silicon and Intel.

# Quarterly accounting

- Campaigns start January 1, 3025. First payment is due April 1, followed by July 1, October 1, and January 1.
- Each quarterly bill includes the flat 100,000 C-bill company charge, accrued transit days at 2,000 C-bills each, the salaries of every living MechWarrior (injured ones included), and any carried bill. Salaries are billed in advance, for the quarter the bill opens; the charge and transit are billed for the quarter just ended. The finances list them as *Salaries · 5 pilots: 210,000 C-bills*. Saves from before salaries start paying them at their next bill. Detailed overhead is deferred.
- On a due date, stop advancing time, replace the calendar countdown with red “Payment Due”, and blink the safe. Clicking the safe opens the quarterly finances; while payment is pending, offer Pay Now and Pay Later.
- The safe’s digital display shows live cash, such as “₡ 2,500,000”. While payment is pending, that readout blinks until the bill is paid in full or Pay Later is confirmed. Hover the safe for the current balance in small windows.
- Pay Now collects the entire bill and clears debt. Disable it when funds are insufficient. Pay Later requires confirming a bankruptcy warning, preserves all cash, and carries the entire bill to the following quarter. It stops the safe blinking and resumes the countdown, which stays red until the bill is paid in full. Advancement remains stopped until the player requests it again.
- Incoming cash during grace remains available for normal spending. The next quarterly bill includes the deferred bill; a second deferral is unavailable.
- Accrue the completed transit day before calculating a boundary-day bill. Quarterly payment blocks presentation of other same-day events, including arrivals and mission settlement. Hold those events until payment is resolved. If funds cannot cover debt plus the new charge at the end of grace, show a bankruptcy dialog and return to the main menu when dismissed. Preserve the manual save.

# Time controls and initial content

- Time advances only through explicit player action, with next-day and next-event controls.
- The far-wall calendar displays the date and days to the next quarter. Clicking it opens the [upcoming events](#upcoming-events-confirmed-november-22-2026); clicking its attached “Snooze...” post-it (tooltip *Advance one day*) advances one day. Tick visibly through individual days at 100 ms per day.
- The painted calendar display reads “bills due in XX days” (or “day” when one remains) and stays synchronized with campaign time. Hover the calendar for its date and countdown in small windows, with *Show upcoming events*.
- Any click stops advancement and activates the clicked object, except calendar and post-it clicks, which only stop advancement. Clicking empty space also stops advancement.
- Stop at arrivals, repair and refit completions, healed injuries (*Injury healed · “Ace” Jane Doe · back on the active roster*), mission results, mission deadlines (*Mission deadline · <mission>*; missing one still has no effect), and quarterly payments.
- Quarterly payments always guarantee an upcoming event. Other event producers will connect to the scheduling foundation as their systems are implemented.
- Begin at Galatea, with all named chart systems available for route plotting, randomized draft candidates, and a small set of repeatable contract templates.

## Upcoming events (confirmed November 22, 2026)

Clicking the calendar opens a centred **Upcoming events** panel over the office, stopping any advance. It is a table of every dated event still ahead, soonest first: **Days** to go (e.g. 3), the **Date** as the calendar writes it (`dd MMM yyyy`), and the **Event**.

- **Events:** the next quarterly payment (*Quarterly payment · 312,000 C-bills (projected)*, only the next quarter), every remaining arrival of the plotted journey (*Arrive at Hesperus II*, intermediate ones *Arrive at Hesperus II · stop 2 of 4*), started repairs and refits (*Repair complete · Atlas AS7-D*, *Refit complete · …*; queued orders have no date yet), each injured MechWarrior's recovery (*Injury healed · “Ace” Jane Doe*), the current mission's deadline (*Mission deadline · <mission>*) and any other scheduled event. Events on one date follow the order they are handled in: payment, arrival, repair or refit, healing, deadline.
- About twelve rows show at once, fewer in a short window; more scroll. The list holds only what is still ahead, and a jump that was stopped is not remembered.
- **Clicking a row** closes the panel and ticks day by day to its date without stopping for the events on the way. Their notices are held and shown together, in date order, once time stops. Intermediate journey stops continue on as usual. A quarterly payment still stops time on its due date; the jump does not resume after paying. Any click stops the jump, as with other advancing.
- **Next Day** advances one day and keeps the panel open, its days counting down; that day's notices appear over it. **Close**, Escape or right-click closes the panel.
- The panel always opens. While a payment is due the rows and Next Day are disabled with *Resolve the quarterly payment first.*; for co-op players other than the leader with *Only the leader advances time.*, and while a player is disconnected with *Time cannot advance until … reconnects.*

# Acceptance scenarios

1. Draft a force, accept a contract, pay for travel, deploy, and apply an authored costly victory.
2. Receive payment, queue repairs, sell or replace a lost asset, and accept another contract.
3. Save and resume the campaign with its commitments and consequences intact.
4. Miss a quarterly payment, then demonstrate recovery or bankruptcy at the next due date.

# Design review status

The user confirmed shared understanding of this design on October 24, 2026. The design interview is complete. Specific content and economic values remain authoring and tuning work.

# Content and tuning work

- Select specific starting systems and catalog entries appropriate to the setting.
- Tune prices, salaries, future detailed overhead, repair costs and durations, travel fares, and contract rewards. The current slice fixes starting cash at 2,500,000 C-bills (500,000 when just starting out), the quarterly charge at 100,000 C-bills and salaries at 5,000 C-bills a quarter per skill point.
- Author route data, market inventory, mission templates, and outcome examples. The first draft configuration is authored in the roster slice.


## Updates (confirmed December 1, 2026)

Main menu **Update** checks for a newer version, and a Windows or Linux build installs it. It is on the menu of every build, and disabled during a co-op game, because a large download would compete with the game's traffic. Nothing is asked of any server until it is clicked.

- **Check.** The latest GitHub release's `update.json` holds the version and the Windows and Linux archives' names, sizes and SHA-256 hashes, signed with ECDSA P-256. A manifest not signed by the key whose public half is in `Scripts/UpdateKey.cs` is ignored. Only a higher version counts, compared by number; there is one release channel and no going back to an older version.
- **Builds that cannot install.** Development builds say the newer version's number and offer **Open download page**, as does a Windows or Linux build that is not laid out as its archive (a renamed `Mech.exe` or `Mech.x86_64`, say). macOS says the version is *not yet for macOS*.
- **Download.** A Windows or Linux build downloads the whole archive at once into `update` in its own folder, showing the versions, the progress and the size, over the main menu, with **Cancel**. First the folder must be writable and its drive have 2.5 times the archive free; nothing asks for administrator rights. An interrupted download continues the next time while that version is still the latest, and is discarded otherwise. Silence for 30 s counts as interrupted. A download whose hash is wrong is deleted.
- **Restart.** The verified archive is unpacked (a `.zip` on Windows; a `.tar.gz` on Linux, where permissions are kept and links are refused), and the player chooses **Restart now** or **Cancel**; after Cancel the next Update goes straight back to this choice unless a newer version has appeared. Restart now first asks about unsaved changes; keeping them returns to the menu. Then the unpacked new version starts without a window, and the game exits only once it says it is running. If it does not within 20 s it is stopped, and the game stays open with an error.
- **Install.** The new version waits up to 60 s for the old one to exit, copies itself, moves the game's files to `update/backup`, moves the copies in, and starts the installed game. The game's files are `Mech.exe`, `Mech.pck` and `data_Mech_windows_x86_64` on Windows, `Mech.x86_64` and `data_Mech_linuxbsd_x86_64` on Linux. Other files in the folder are left alone. The started version deletes the `update` folder; if files are still in use, the next start does.
- **Failure.** If any step of the install fails, the old files are put back and the old version starts and says why. Every failure message names the log (`update.log` in the per-user data folder) and, except on macOS, offers **Open download page**. An install cut off midway leaves the backup and a `README.txt` explaining how to restore it in `update`.

A development build takes another release address from `-- --update-url=<address>`; exported builds ignore it.

## Roster and initial draft interface (confirmed October 24, 2026)

The desk rolodex displays the number of healthy MechWarriors ready for immediate deployment, including assigned warriors. Clicking it opens a panel over the office: one personnel card at a time, previous/next controls and a name index. The panel is headed PERSONNEL. A card shows the name and callsign over two tabs, **Record** and **History** (see [Service history](#service-history-confirmed-november-25-2026)); a card for hire has only its record. The Record tab shows portrait, Gunnery, Piloting, Sensors, Grit, the [voice](#voices-confirmed-december-4-2026), health/recovery date, the BattleMech the warrior is piloting ("Piloting: <mech>" or Unassigned), Deployments, Kills and quarterly salary. Its section list offers *Active personnel*, *In memoriam* and *For hire* (see [Hiring and dismissing MechWarriors](#hiring-and-dismissing-mechwarriors-confirmed-november-21-2026)). A deployment is any settled mission, won or lost, in which the warrior piloted a deployed mech; a kill is an enemy BattleMech the warrior's hit left disabled or destroyed. Both are saved with the warrior and stay on memorial cards. Injured warriors retain assignments. Deceased warriors are automatically unassigned and retained separately in memoriam. Flip individual cards or choose a name from the index. The desk count includes healthy assigned and unassigned warriors, excludes injured and deceased warriors, and updates after recovery.

The existing right porthole looks into an enclosed repair bay. Clicking it opens a dedicated hangar interface with a new painted background, a large selected BattleMech, roster selection along the bottom, classic specifications and pilot assignment controls. Assignment is one-to-one. Choosing a warrior who pilots another mech moves them at once, with no confirmation: the button reads **Swap warriors** when the selected mech has a pilot, who takes the vacated seat, and **Transfer warrior** when its seat is empty, which leaves the other mech unassigned. Establishing a company assigns the drafted warriors to the mechs in their corresponding columns: Warriors I to Light, Warriors II to Medium, Warriors III to Heavy, and Sergeants to Assault. Later hangar changes and established saves retain their assignments, including empty seats. This slice provides viewing and assignment, without sales, renaming or combat resolution; [sales](#buying-and-selling-mechs-confirmed-december-3-2026) came later, [dismissal](#hiring-and-dismissing-mechwarriors-confirmed-november-21-2026) came later, from the rolodex, and [repairs](#hangar-repairs-confirmed-november-13-2026) came later. Choose a living warrior to assign, or unassign the current pilot. Drafted mechs start intact with full ammunition.

## Hangar blueprint and storage (confirmed October 31, 2026)

The hangar is laid out for 1440 × 900 and leads up to refitting, which is not yet available:

- **Inventory and Market** tabs fill the left column. **Inventory** is storage: spare equipment stacked and grouped as Energy, Ballistic, Missile, Ammo and Equipment, each line showing the spare's name and count, drawn as a slot (filled rectangle with an outline) in the colour the item takes in a location panel. **Market** lists, in the same groups and style, what the [market](#equipment-markets-confirmed-november-13-2026) where the DropShip is in orbit holds, each line with how many are left beyond every mech's pending purchases (*Medium Laser ×3*) and its price. Above the lines it names the market and its ratings (*Galatea market · 47 items*, then *Regressed · Developing*) and the total of pending purchases. Opening the tab views the market, stocking or rolling it over. In transit the tab says "No market while in transit"; on an uninhabited world, "No market on this world".
- **Funds** sit in a small panel at the top right of the centre column, above the blueprint: the company's cash, such as *2,500,000 C-bills*, updated whenever it changes. It is green while cash covers the next quarterly payment and red when it falls short. The next payment is the projected bill (quarterly charge, carried debt, transit so far and salaries) or, while a bill is pending, the bill due now. Hovering the amount shows *Next quarterly payment: 312,000 C-bills · due in 47 days*, or *Quarterly payment: 312,000 C-bills · due now* while a bill is pending. The colour compares cash alone: pending purchases and repair orders are not counted against it. The [tonnage warning](#tonnage-and-speed-confirmed-november-29-2026) is centred in the rest of that strip.
- **The selected mech** fills the centre as a blueprint: its real 3D model, front-on, tinted cyan over a darkened bay and a faint grid. Locations that have lost armor or structure tint amber; destroyed locations stay hidden. Right-drag spins it at half a degree per pixel; on release it eases back to front-on over 0.3 seconds. A right click that moves no more than five pixels between press and release still returns to the office.
- **One panel per location** sits roughly over that body part, its name centred across the top, with the mech's right side on the viewer's left. Each has a 12-pixel bar of installed armor against the most the location can carry at the mech's tonnage (twice its structure, or nine stock points for the head), with lost armor shaded inside the installed section; the torsos have a second bar beneath it for rear armor, against the same limit. Directly beneath those is a 12-pixel grey bar of current against maximum structure. Armor and rear armor as current/installed and structure as current/maximum are written over their bars, falling back to AR / RR / IS in narrow panels; bar colours are dimmed so the text stays legible. Each armor bar ends in − and + buttons (hidden on a destroyed location) that take off or put on one stock point of that armor (front or rear), or ten with Shift held, as a pending loadout change; front and rear together stay between zero and the location's limit. Added armor arrives intact; armor taken off leaves the current armor at most the new installed amount, so existing damage is kept for repair. Below are all of the location's critical slots (six for the head and legs, twelve elsewhere), coloured by kind; weapons take their hardpoint class's colour, the same as a free mount of that class. Each item is one block, however many slots it takes; every heat sink and jump jet is its own item, even when several share a location. Damaged items show amber; destroyed items show red and crossed out. Hovering a slot names the item with its mass, slots and condition. Space hides or shows all the location panels to give a clear view of the model, even while a button has focus; they are shown again whenever the hangar opens. Tab cycles the mech preview between standing still, walking, running and getting up from a knockdown (a loop of toppling forward, lying face down, getting up and standing a moment), then back to still, even while a button has focus.
- **The summary** fills the right column, without section headings: the MechWarrior (portrait, name, callsign, skills, and the assignment controls), then the mech's name with its current / maximum tonnage beneath in the same large type (yellow while over or under it, red when too far over to apply), its class, role, engine and status; walk and run speeds in km/h and jump range in metres, one per line (see [Movement readouts](#movement-readouts-confirmed-november-11-2026)); then three 30-pixel bars, each with its value written over it and its colours dimmed so the text stays legible. **Armor** and **Structure** read current / stock on a bar whose full width is the most the tonnage allows (the sum of the location armor limits; structure is fixed by tonnage, so its stock is its maximum). The remaining amount is one solid colour from a red → orange → yellow → green scale at the fraction remaining, and the amount still to repair up to stock is grey. **Cooling** reads as a percentage: heat sunk per second (working sinks × dissipation per sink / 10 s) over the most heat per second the mech can sustain, every usable weapon firing as soon as its cooldown allows plus running heat (2 per 10 s; jumping adds no heat). It fills on the same colour scale, full at 100%, and shows ⚠ at its right end when cooling exceeds 100%. Hovering it shows both rates per second. Beneath the bars, **Repair Armor** and **Repair All** order a [repair](#hangar-repairs-confirmed-november-13-2026); a mech with an order shows its status and **Cancel Repair** instead.
- **The mech buttons** run along the bottom, with **Reset**, **Apply**, **Back to office** and **Simulate Deployment** at their right. Each shows the chassis, then designation and tonnage (• for pending changes, · Pool for a mech outside the lances). A damaged mech gets a third line and a 3-pixel border: **Armour Damaged** with a yellow border when only armor is missing, or **Internals Damaged** / **Systems Damaged** with a red border when internal structure is below stock or a component, weapon or ammunition bin is damaged or destroyed. The line names the worst damage, internals before systems before armor; spent ammunition is not damage. A mech with a repair order reads **Under Repair** or **Repair Queued** there instead, keeping its damage border. The selected mech keeps its green fill, and its gold border gives way to a damage border. The buttons use 12-pixel text so the third line fits. Below 1100 pixels wide the columns narrow, the location panels form three columns and the blueprint scrolls.

Critical slots follow the stock record-sheet layout: the catalog's fixed systems first, then weapons, heat sinks and jump jets, then ammunition. Stock weapon slot sizes and masses come from the standard tables. A stock design that cannot fit a large weapon into one location splits it into the neighbouring location, as the King Crab's AC/20s do.

A new company starts with one spare of every weapon, ammunition bin, heat sink (including those held inside engines) and jump jet mounted across its mechs, so every mech could be fully re-armed and re-sunk. Jump jets are stored by mass class. Engines, gyros, actuators and cockpit systems have no spares, and armor is never stored. Storage is stocked once, when the company is established; a save from before storage existed is stocked once from its mechs when loaded. Later mechs do not add spares.

## Hangar loadouts (confirmed November 1, 2026; installation confirmed November 1, 2026)

Each owned mech has its own **loadout**: its stock design less the items removed in the hangar, plus the spares installed there from storage, with each location's installed armor as changed in the hangar. Armor weighs a ton per 16 stock points, counted from the stock amount; it is never stored. Combat, heat, jump movement, readiness and the hangar summary all use it, and it is saved with the company. Saves from before heat sinks and jump jets were separate items give each one the condition of its old group.

- **Installation.** Drag a storage line onto a location panel to install one spare there; storage lines say "Drag onto a location to install", and a line at ×0 cannot be dragged. Installing is mouse only. The item takes the first empty slots, after everything already in the location: empty slots are always the bottom-most, so removing an item moves the items below it up. Items are never split across locations (stock designs that split a weapon keep it, but the split cannot be recreated). Installed items arrive operational and bins full, and from then on follow the same rules as stock items: they take critical hits, can be marked ⚠, count for operational status and ammunition pairing, and right-click takes them out again (back to storage, or scrapped if destroyed). Market lines are dragged the same way ("Drag onto a location to buy and install"), whatever storage holds: the item is installed as a **pending purchase**, its tooltip saying "Pending purchase · 40,000 C-bills". Pending purchases never touch storage counts or cash, but hold the item back from the market's line; taking one out cancels it. A market line at ×0 cannot be dragged ("None left in the market"). **Right-click** a market line to buy one straight into Inventory, paid at once and not undone by Reset; **Shift+right-click** buys five, or as many as are left and affordable. A drop is refused when:
  - the location's structure is gone ("Location destroyed"), or it has too few empty slots ("Needs N free slots");
  - a weapon has no free mount of its class (energy, ballistic or missile) in that location (see **Weapon mounts** below). Installed weapons face forward. A weapon shows on the 3D preview only where its chassis has a visual for it on that hardpoint (see [mech models](mech-models.md#weapon-hardpoints)); otherwise it fights without one;
  - a heat sink is not the mech's type, single or double;
  - a jump jet is going in the head or an arm, is not of the mech's mass class, or would raise jump MP above walking MP.
  Ammunition and heat sinks otherwise go anywhere with room. While a spare is dragged, the location panels are shown even if Space hid them, and each panel's empty slots are tinted green where it can go and red where it cannot, with the reason written over them. Escape or right-click during a drag cancels only the drag; releasing anywhere but a valid panel does nothing.
- **Weapon mounts.** A location's hardpoints are critical slots of their class; the rest of its slots are regular. Each weapon takes one mount of its class while one is left, whatever its size and wherever it was dropped. Stock weapons beyond the hardpoints, or in a location without one, are kept but take no mount, so once removed they can only go back where a mount is free. A non-weapon dropped on a mount slot covers that mount, even with regular slots free. Every other slot, including a weapon's extra slots, fixed systems and stock items, fills regular slots first and then covers free mounts from the bottom up: Missile, then Energy, then Ballistic. A covered mount takes no weapon until the item covering it is removed. Free mounts are the location's hardpoints less those its weapons take and those other items cover. The mount an installed item was dropped on is saved with the loadout; all other coverage is worked out afresh from the loadout, so removing an item that took a regular slot can uncover a mount. The location panel labels its first empty slots with its free mounts, Ballistic, Energy then Missile, in pale yellow `#e6dc82`, cyan-green `#5fd3b0` and orange-red `#e07a5a`, with regular empty slots as "—" below them; destroyed locations show none. Hovering an empty slot of a location with free mounts names its mount (or "Empty slot"), lists the location's free mounts and says to drag a weapon from storage. An item covering mounts has a 3-pixel bar in each covered mount's colour down its left edge, one row tall per mount, and a "Covering a … mount" tooltip line. The labels stay visible under the drag tint.
- **Removal.** Right-click a weapon, ammunition bin, heat sink or jump jet in a location panel to remove it, freeing all its slots (both halves of a weapon split across two locations). Engines, gyros, actuators, cockpit systems and engine-held heat sinks cannot be removed. A right click on any slot never navigates back; elsewhere it still does. The slot tooltip says "Right-click to remove", or "Right-click to scrap" for a destroyed item.
- **Effects.** Current tonnage is the rated tonnage less the mass of removed items plus that of installed ones; stock designs are taken to be exactly at their rating. Each removed heat sink removes one sink's cooling, and each removed jump jet one jump MP; each installed one adds them back.
- **Free heat sinks (confirmed November 18, 2026).** A mech's first ten heat sinks weigh nothing, wherever they sit; each beyond ten weighs 1 t, single or double. The engine's internal sinks (its rating ÷ 25, rounded down, as the catalog gives them) count first toward the ten, then slotted sinks in mount order, stock before installed. Removing or installing a heat sink therefore changes the mech's tonnage only above ten, and removing one may make a later slotted sink free. A 300-rated Atlas holds 12 sinks in its engine, 10 free and 2 weighted, and all 8 of its slotted sinks weigh 1 t; a Flea's 10 sinks (4 in the engine, 6 slotted) are all free; a Blackjack's engine holds 7, its first three slotted sinks are free and its fourth weighs 1 t. In the location panels, the centre-torso engine slot reads e.g. "Fusion Engine · 12 HS", and its tooltip adds "12 heat sinks inside the engine · 10 free, 2 at 1 t each". Free slotted sinks read "Heat Sink (free)" and are shaded a lighter blue (`#a9d8f2`), row by row for an item that is only partly free; their tooltip reads "Free (within the first 10 heat sinks)" where weighted ones give "1 t".
- **Ammunition shots (confirmed December 6, 2026).** In the location panels an ammunition bin shows its shots as its Inventory and Market lines do, e.g. "AC/10 Ammo (10)", and its tooltip adds "10 shots". The count is the bin's full load, since installed bins refill for free after every battle.
- **Over and under tonnage.** A loadout may differ from the rated tonnage, at a cost or gain in speed; see [Tonnage and speed](#tonnage-and-speed-confirmed-november-29-2026). A mech left with no usable weapon is not operational.
- **Storage.** Removed items join storage, damaged ones as ordinary spares; destroyed items are scrapped. Installed items leave it. A bin is stored as a full bin whatever it held. Ammunition is not tracked between battles: every installed bin refills for free after each battle (applied once missions report results), so hangar tooltips show no shot counts.
- **Weapon tooltips.** Hovering a weapon gives its figures below its name: mass and critical slots ("12 t · 7 slots"), damage and heat generated ("Damage 10 · Heat generated 3"), range in metres ("Range 810 m", or "Range 540–1890 m" with a minimum range) and the ammunition it needs ("Ammo: AC/10 Ammo", or "Ammo: none"). Inventory and Market lines show all of it; an installed weapon's slot shows its usual mass and slots line, then the rest. The roster record's Weapons tab and the [salvage](#salvage-and-insurance-confirmed-november-17-2026) list use the same lines. `DefinitionText.WeaponStats` and `WeaponDetails` produce them.
- **Pending changes.** Removals, installations and armor changes stay pending, per mech, until applied. Several mechs may have pending changes at once, and their buttons along the bottom are marked with a gold •. The hangar shows pending loadouts throughout: panels, tonnage, summary, the 3D preview's weapon mounts and storage counts. Storage counts show what the selected mech's refit can use: they include items taken out in its own pending loadout, which can go back in elsewhere in the same refit, and exclude spares taken from storage by every mech's pending loadout, so two mechs cannot both claim the last spare. Items taken out of other mechs are not counted, since they only reach Inventory when their refits complete; the counts change as another mech is selected. Taking out a pending installed item returns it to storage at once. **Apply** orders a [refit](#refits-confirmed-november-21-2026) of the selected mech to its pending changes and pays for its pending purchases at once (the company then has unsaved changes; nothing is written to disk); the mech keeps its old loadout until the refit completes. Its tooltip lists the refit's work and days, whether it starts today or waits for a bay, and "Buys N items · X C-bills". Apply is disabled, saying "Not enough C-bills to buy…", while the selected mech's purchases cost more than the company's cash. It is also disabled, saying "Not enough <item> in storage", while Inventory lacks a spare the pending loadout installs, as when a co-op player's refit took the last one. **Reset** discards the changes and cancels their purchases at no cost. Both are disabled unless the selected mech has pending changes.
- **Suspect items.** An installed weapon with no bin of its ammunition anywhere on the mech, and a bin that no installed weapon fires, show a yellow ⚠ after their name, whatever the location or damage, with a tooltip line saying why. Applying a loadout with ⚠ items asks "This loadout has items marked ⚠. Apply anyway?".
- **Leaving.** Leaving the hangar for the office (Back to office, Escape or right-click) with pending changes on any mech warns how many mechs have unapplied changes, offering **Stay in hangar** or **Abandon changes and leave**; abandoning cancels pending purchases. Viewing MechWarriors does not warn. **Simulate Deployment** does not warn either: the simulation fields the pending loadouts, and they are still pending on return.

### Tonnage and speed (confirmed November 29, 2026)

A mech's loadout may weigh more or less than its **rated tonnage**, the mass its chassis is built for. Its mass is the [current tonnage](#hangar-loadouts-confirmed-november-1-2026-installation-confirmed-november-1-2026) of the loadout: damage, destroyed items and spent ammunition don't lighten it, so speed changes only through refits. Enemy and salvaged mechs are stock, exactly at their rating.

- **Walk speed.** At or over the rating, walk speed in km/h is 10 × engine rating / (current tons + overtonnage), so each ton over counts twice. Under it, walk speed is 10 × engine rating / current tons. A 160-rated Locust (20 t) walks at 80 km/h; at 22 t it walks at 1600 / 24 = 66.7 km/h, and at 18 t at 1600 / 18 = 88.9 km/h. Run speed, turn rate and acceleration follow it ([numbers](combat-tuning.md#space-and-time)).
- **Undertonnage.** It has no limit, but weight saved beyond 20% of the rating gives no more speed, so the bonus is at most 25% and no mech runs faster than 150 km/h.
- **Overtonnage.** A refit may go up to and including 20% over the rating (24 t for a Locust). Heavier loadouts can be built in the hangar and fielded in a simulated deployment, where the penalty keeps growing, but Apply is disabled and the refit is refused.
- **Nothing else** goes by the actual mass: jump range and the limit on jump MP, detection, knockdowns, armor limits, jump jet size, weight class, repairs, salvage and the enemy AI all use the rated tonnage and stock walking MP.
- **Warning.** While the selected mech's loadout, applied or pending, is off its rating by any amount, **⚠ Over Tonnage** or **⚠ Under Tonnage** shows above the blueprint in yellow, or in red when it is more than 20% over. The tonnage figure takes the same colour, so red always means the loadout can't be applied. Hovering the warning gives the difference and its effect, such as *2 t over tonnage (10%)* and *Speed reduced by 17%: walk 67 km/h (normally 80)*, then *More than 20% over tonnage: cannot be applied* or *No further speed beyond 20% under tonnage* where it applies. Differences under half a percent read *less than 1%*. A disabled Apply says *More than 20% over tonnage (max 24 t)*. Applying a loadout off its rating asks for no confirmation.

## Hangar repairs (confirmed November 13, 2026)

Two buttons in the hangar summary, beneath the condition bars, order a repair of the selected mech:

- **Repair Armor** restores front and rear armor to the installed amount on every location that still has structure. A destroyed location needs **Repair All**.
- **Repair All** restores armor and internal structure everywhere, repairs every damaged item, and replaces every destroyed weapon, ammunition bin, heat sink and jump jet with a spare from Inventory, refilling the bins. Engines, gyros, actuators and cockpit systems are always repaired in place and never need parts.

**Damage levels.** Each item records the hits it has taken from [critical hits](combat-design.md#critical-hits-confirmed-november-14-2026): one for a damaged weapon or double heat sink, and one per damage level for a critical system, up to its maximum. An item lost with its location counts as fully hit: every critical slot of a weapon, bin, heat sink or jump jet, or every damage level of a critical system. A damaged item in a save from before hits were counted has one hit. Hangar slot tooltips and the roster read *Damaged*, *Critically damaged* (a critical system at its maximum level) or *Destroyed*, with a critical system's level count ("Damaged 1/3").

**Parts.** Destroyed weapons, bins, heat sinks and jump jets each take one matching spare from Inventory; spares claimed by any mech's pending loadout changes are not available. The parts leave storage when the order is placed and return to it if the order is cancelled, whether queued or started. A destroyed item with no spare is left destroyed and out of the days and cost; the tooltip lists it under *Missing parts*. When missing parts are all that is left to repair, Repair All is disabled with that list.

**Time and price.** The order's days and cost are fixed when it is placed. The numbers live in `RepairTuning` and are placeholders for tuning; repair times were tripled on November 21, 2026.

| Work | Time | Price |
| --- | --- | --- |
| Armor (16 stock points a ton) | ¾ day per ton | 10,000 C-bills a ton |
| Internal structure (a tenth of rated tonnage when whole) | 3 days per ton | 40,000 C-bills a ton |
| Damaged weapon, bin, heat sink or jump jet | 1½ days per hit slot | hit slots ÷ its slots × its [base price](#equipment-markets-confirmed-november-13-2026) |
| Destroyed weapon, bin, heat sink or jump jet (with a spare) | 1½ days per slot it takes | 10,000 C-bills per slot it takes |
| Engine (3 levels at most) | 3 days per level | rating ÷ 400 × 100,000 C-bills per level |
| Gyro (2 levels at most) | 3 days per level | tonnage ÷ 100 × 50,000 C-bills per level |
| Cockpit (1 level) | 1½ days per level | 30,000 C-bills per level |
| Sensors (2 levels) | 1½ days per level | 20,000 C-bills per level |
| Life Support (1 level) | 1½ days per level | 15,000 C-bills per level |
| Hip (1 level) | 1½ days per level | 20,000 C-bills per level |
| Shoulder (1 level) | 1½ days per level | 15,000 C-bills per level |
| Other actuators (1 level) | 1½ days per level | 10,000 C-bills per level |

The engine rating is read from the engine's name. The total time rounds up to whole days, at least one. The Repair All tooltip lists the work line by line (*Armor 3.4 t*, *Structure 1.2 t*, *Fusion Engine · 3 levels*, *PPC · 2 of 3 slots*, *AC/10 · replaced*, *Parts used: AC/10 ×1*, *Missing parts: AC/20 ×1*) above the days and C-bills.

**Bays.** Four repair bays work at once, one per mech hangar. Orders beyond four queue, first ordered first served. A bay takes an order on the day it is placed or the day a bay frees, and the order is paid for then; a queued order the company cannot afford waits until it can, holding up those behind it. An order can only be placed while its cost is affordable, the mech has no other order and no pending loadout changes, and the mech is in the player's lance or the reserves.

**While ordered.** The mech cannot deploy (Quick Launch and Simulate Deployment list it as *Under repair* or *Repair queued*, or for a refit *Being refitted* or *Refit queued*) and its loadout cannot change. Pilot and lance changes are still allowed. The summary shows *Under repair · completes 14 JAN 3025*, or the order's place in the queue, with **Cancel Repair**.

**Cancelling.** A queued order cancels at once at no cost. Cancelling work already started asks first: the payment is forfeited and the damage stays. Either way its parts return to Inventory. Either way the next queued order may take the bay.

**Completion.** On the completion date the mech is restored, a *Repair complete · <mech>* event stops the calendar like other events, and the freed bay takes the next queued order that day. Orders are saved with their mechs.

## Refits (confirmed November 21, 2026)

Changing a mech's loadout takes bay time. **Apply** in the hangar places a **refit order**: the mech keeps its current loadout until the refit completes, then changes to the new one. Refits and repairs share the four repair bays and one queue, first ordered first served, and a mech holds one order at a time. A refit order can only be placed while the mech has no other order and the pending changes are at most 20% over tonnage, affordable and in stock.

| Work | Time |
| --- | --- |
| Installing a weapon, bin, heat sink or jump jet | 1½ days per slot it takes |
| Removing one | ¾ day per slot it takes |
| Armor put on or taken off, front or rear | ¾ day per ton |

The total rounds up to whole days, at least one. The numbers live in `RefitTuning` and are placeholders for tuning. There is no labor charge: a refit costs nothing beyond its purchases, which are paid for when Apply is pressed and join Inventory, so a refit never waits on cash. The spares it installs, bought or already stored, are reserved from Inventory when it is ordered, except spares taken from Inventory that items of the same kind the refit takes out can replace: moving a weapon to another location needs no spare. Bought items are always reserved.

While ordered the mech shows *Refitting · completes 14 JAN 3025* or *Refit queued*, with **Cancel Refit**; its roster button reads *Refitting* or *Refit Queued*. Cancelling a refit, queued or started, is free and asks nothing: the reserved spares return to Inventory, bought items stay there, and the mech keeps its old loadout. On the completion date the new loadout is fitted (items taken out join Inventory, destroyed ones are scrapped, as before), and a *Refit complete · <mech>* event stops the calendar.

## Starting scenarios (confirmed November 21, 2026)

**New Company** first asks how the company begins, in a *Starting scenario* dialog. Escape returns to the main menu.

- **Just starting out:** two light BattleMechs, a Corporal and a Private First Class MechWarrior, and 500,000 C-bills. The draft has four pools of three: *Light · I* and *Light · II* (six different light mechs between them) over *MechWarriors · Corporal* and *MechWarriors · Private First Class*, in two columns filling the screen width. Both mechs join Lance 1, each piloted by the MechWarrior in its column.
- **Established:** the eight-pool draft described under [Roster and initial draft interface](#roster-and-initial-draft-interface-confirmed-october-24-2026), with 2,500,000 C-bills.

In co-op, the leader picks the scenario on the hosting form, beside the player count, and every player drafts for it. A company has two to eight players. MechWarrior candidates are generated for the whole company together, so no two players are offered the same portrait, name or callsign while any are left. The scenario is not saved; older saves count as established.

## Hiring and dismissing MechWarriors (confirmed November 21, 2026)

**Salaries.** A MechWarrior's quarterly salary rises with their skill points spent: 2,000 C-bills for the first point and 400 more for each point after it, or 2,000·n + 200·n·(n − 1) for n points (confirmed November 24, 2026; before, it was 5,000 per point). Four points cost 10,400 a quarter, 12 points 50,400, 24 points 158,400 and 40 points 392,000. Every living MechWarrior is paid, injured or not, on each quarterly bill in advance (see [Quarterly accounting](#quarterly-accounting)). Dismissed and deceased MechWarriors are not paid, and nothing is refunded.

**Hiring lists.** Every populated system has a hiring list, whether or not it has an equipment market. Its slots follow population: none for an uninhabited world, 1 below 100 million people, 2 below a billion and 3 from a billion up. Each empty slot fills two-thirds of the time when it rolls, with a newly [generated](#generated-mechwarriors-confirmed-november-24-2026) MechWarrior. A list is made on the first visit, and its empty slots roll on each arrival and once a day while the DropShip stays in orbit, never while it is away. Each listed MechWarrior has a 5% chance a day to leave, worked out for the days away too. A MechWarrior who leaves a list is gone for good. Lists are saved with the campaign.

**For hire.** The rolodex's *For hire* section lists the MechWarriors for hire where the DropShip is in orbit. In transit it reads *No recruits in transit*, and an empty list *No MechWarriors for hire here*. A card shows *FOR HIRE*, rank, the salary and the skills, and **Recruit · 63,000 C-bills**. The price is the rest of this quarter's salary, prorated by the days left and rounded up to 1,000 C-bills, plus a signing bonus of one quarter's salary. The tooltip breaks it down. Recruit is disabled, its tooltip saying why, when the company cannot afford it. It stays available while a quarterly payment is due or deferred. Recruiting pays at once; the MechWarrior joins healthy and unassigned, can be given a mech in the hangar immediately, and is on the next quarterly bill as normal. The company has no roster limit.

**Dismissal.** Active personnel cards offer **Dismiss**, memorial cards neither button. Dismiss asks first (*Dismiss MechWarrior?*), then unassigns the MechWarrior and removes them from the company entirely: they are not kept in memoriam and are gone from the game. Injured MechWarriors can be dismissed; the deceased cannot. In co-op, a MechWarrior piloting a mech in another player's lance cannot be dismissed (the button says why).

## Voices (confirmed December 4, 2026)

Every MechWarrior has a voice, which they will speak in when they report in battle. The voices are 10 women's (Alloy, Aoede, Bella, Heart, Jessica, Kore, Nova, River, Sarah and Sky) and 8 men's (Adam, Echo, Eric, Fenrir, Liam, Michael, Onyx and Puck), rendered offline (see [Voice tools](audio.md#voice-tools)). A generated MechWarrior is given one of their gender at random. Draft candidates and recruits keep the voice they were generated with, and enemy pilots have one too.

The rolodex Record tab shows the voice beside the skill bars: a **Voice** list, **Play**, **Apply** and **Reset**.

- The list names each voice (*Kore*, not `af_kore`), and holds only the voices that suit the MechWarrior's gender: a woman's card lists the 10 women's voices, a man's the 8 men's. The game never names a gender to the player; the list just holds those voices.
- Choosing a voice from the list, or pressing **Play**, plays that voice saying *Reporting for duty, sir!*. A new clip cuts off the one before.
- Choosing does not change the MechWarrior. **Apply** keeps the chosen voice and saves it with the campaign; **Reset** goes back to the MechWarrior's own. Both are disabled until the chosen voice differs. A voice chosen but not applied is dropped when the card is turned.
- Only an active MechWarrior's voice can change. A card for hire or in memoriam can play the voice, but its list is disabled and it has no Apply or Reset; the list's tooltip says why for a recruit. In co-op, a MechWarrior piloting a mech in another player's lance is that player's to change.

## Generated MechWarriors (confirmed November 24, 2026)

MechWarriors are generated when they are needed, as draft candidates and to fill hiring-list slots. There is no fixed catalog of pilots. Generated MechWarriors are saved in full with the campaign; saves from before November 24, 2026, which named catalog pilots, no longer load.

- **Portrait.** One of the 120 painted portraits in `Assets/Roster/`, picked at random from those not in use: not on the roster (living or in memoriam), on any hiring list or among the current draft's candidates, across every player's draft. Once every portrait is in use, they may repeat.
- **Gender, name and callsign.** A first name, a surname and a callsign, each picked at random from 1,000 in `Data/pilots.json`. Each portrait is tagged as a man, a woman or either, and the MechWarrior's gender follows it (at random for the three androgynous portraits). The first name comes from that gender's list. The gender is saved with the MechWarrior (December 4, 2026; saves whose MechWarriors have no gender and voice no longer load). A full name or callsign already in use is avoided while unused ones are left.
- **Voice.** One of the pilot voices (see [Voices](#voices-confirmed-december-4-2026)), picked at random from the 10 women's or 8 men's to match the MechWarrior's gender.
- **Skill points.** Start at 3. Each roll adds another point at a chance of 0.83, until a roll fails or the MechWarrior has 40 points.
- **Skills.** Every skill starts Untrained (7). A skill is picked at random and raised one level, paying that level's cost: 1 point to Green, 2 to Regular, 3 to Veteran, 4 to Elite and 5 to Legendary. So a skill at Green holds 1 point, Regular 3, Veteran 6, Elite 10 and Legendary 15. The four skills start equally likely to be picked, and each raise multiplies that skill's chance by 2/3. A skill at Legendary is no longer picked. Buying stops when the picked skill costs more than the points left, or when every skill is Legendary; leftover points are lost. Any MechWarrior may have Untrained skills.
- **Rank** is worked out from the skill points spent, roughly the level all four skills would have: Private up to 3, Private First Class 4–7, Corporal 8–17, Sergeant 18–31, Lieutenant 32–49 and Captain 50 or more. Pilot ranks have names of their own so they are not mistaken for skill levels (renamed November 24, 2026 from Green, Regular, Veteran, Elite and Legendary; Private was split from the lowest bracket). MechWarriors for hire come out about 22% Private, 42% Private First Class, 31% Corporal, 5% Sergeant and 0.4% Lieutenant. There are no specialties.
- **Draft pools.** A pool's candidates roll their points from the bottom of the pool's rank bracket, capped at its top (4–7 for Private First Class, 8–17 Corporal, 18–31 Sergeant). Buying can still stop short, so a candidate is sometimes less skilled than the pool advertises: about 7% of Private First Class, 8% of Corporal and 13% of Sergeant candidates come out one rank lower.
- **Cards** show the rank and the four skills as words, never the skill points.

## Skill growth (confirmed November 24, 2026)

MechWarriors improve their skills by using them. Once a mission's battle is over, every MechWarrior who deployed and survived makes **skill gain checks**: injured, ejected and captured pilots included, the killed excluded, whether the mission was won, lost or abandoned. Simulated deployments roll none. Enemy pilots never improve.

- **The check.** Roll 1d6; it succeeds if the roll is below the skill's rating: always from Untrained (7), 1–5 from Green (6), 1–4 Regular, 1–3 Veteran, 1–2 Elite. A check on a Legendary skill is lost.
- **Successes.** A skill rises one level once it has banked its threshold of successes: 2 from Untrained, 3 from Green, 4 Regular, 5 Veteran, 6 Elite. Its count then starts again from zero. A pilot can make several checks on one skill in a mission, but only the first success for each skill counts; a pilot can progress in all four skills in one mission.
- **The guaranteed check.** Every surviving pilot makes one check, on a skill drawn by lottery, weighted by how they used each skill in the battle: hits landed for Gunnery (an LRM salvo counts once); Piloting checks made, and each 100 m moved while their side identifies an enemy, for Piloting; each enemy they were the first on their side to identify, and each 10 seconds as the only friendly identifying an enemy a friendly is aiming at, for Sensors; nerve checks with a result of 12 or more for Grit. Each use is weighted by 1 ÷ how often it happens in an average mission battle, so an ordinary mission gives each skill about the same chance; a skill with two kinds of use gives each half its weight. A pilot who used no skill draws any of the four alike. The weights and the measured rates are in [combat tuning](combat-tuning.md#skill-gain-lottery). **Revisit the weights whenever a new kind of skill check is added to the game.**
- **Extra checks.** Each of these adds one check on its skill: Gunnery, each kill; Piloting, each Piloting check passed, and [leading the advance](combat-design.md#take-and-hold-confirmed-november-26-2026) on a Take and Hold's objective; Sensors, each enemy the pilot was first on their side to identify that was later defeated; Grit, each time a Panicked pilot holds on, plus one for seeing the battle out still fighting (or extracted) after being Stressed or worse.
- **Rank and salary.** A risen skill can promote the pilot, since rank comes from the skill points spent, and their salary rises with it from the next quarterly bill.
- **Display.** The results' Outcome tab, beside each pilot's injuries, lists each success under its pilot: *Showed progress in their Gunnery skills*, or *Gunnery skills advanced to Veteran* when it reaches the threshold. Failed and lost checks are not shown. Roster (rolodex) and hangar pilot cards show a thin bar under each skill with the successes toward its next level; hovering it gives the count ("1 of 3 toward Regular"). A Legendary skill has no bar, and draft, hiring, memorial and combat cards show none.
- **Saves and co-op.** Each MechWarrior's banked successes are saved; MechWarriors from earlier saves start with none. In co-op the leader rolls the checks; the battle state carries each pilot's skill use, so every player's summary shows the same results.

## Service history (confirmed November 25, 2026)

Every MechWarrior in the company keeps a service history: the significant moments of their career, so the player comes to know them. The deceased keep theirs in memoriam; a dismissed MechWarrior's goes with them.

- **Display.** The rolodex card's **History** tab lists the history newest first, one row per entry: the campaign date (*14 JAN 3025*) and one sentence. It scrolls, with no filters or icons. Active and memorial cards have the tab, and it stays chosen while flipping between cards; a card for hire has only its **Record** tab. The history is shown nowhere else.
- **What is recorded**, with its sentence:
  - *Founding member of Wolf's Hounds.* Every drafted MechWarrior, dated the day the company formed.
  - *Hired at Hesperus II.* A recruit, dated the hire day.
  - *Took the Wolverine WVR-6R into Raid on Hesperus II with Lance 2.* A deployment in a different owned mech or lance from the MechWarrior's previous deployment, and always their first. Two mechs of the same design are different mechs. With only the mech new: *Took the Wolverine WVR-6R into Raid on Hesperus II.* With only the lance: *Fought with Lance 2 for the first time in Raid on Hesperus II.*, or *Rejoined Lance 1 for Raid on Hesperus II.* when they have fought with it before. Assignment and lance changes in the hangar record nothing until the MechWarrior deploys.
  - *Destroyed an enemy Atlas AS7-D with a PPC during Raid on Hesperus II.* Each kill, by the same rule as the card's Kills count: *Destroyed* when the hit destroyed the mech, *Disabled* otherwise. A hit that killed the enemy MechWarrior makes one entry instead: *Killed the MechWarrior of an enemy Marauder MAD-3R with a Medium Laser strike to the cockpit…*, or *…by destroying the head with an AC/20…*.
  - *Became an ace with their fifth kill.* After the fifth kill, counting kills from before histories; only once.
  - *Led the advance on the objective during Take and Hold at Hesperus II.* The first company mech into a Take and Hold's objective, if it stayed in the zone until the capture (see [Take and Hold](combat-design.md#take-and-hold-confirmed-november-26-2026)), at the capture's battle time among the kills.
  - *Ejected as their Griffin GRF-1N was destroyed during Raid on Hesperus II; 14 days to recover.* An ejection, with the battle's whole recovery time; *Ejected from their Griffin GRF-1N during …* when the mech survived, or *…, and it was later destroyed; …* when it fell afterwards.
  - *Their Griffin GRF-1N was destroyed during Raid on Hesperus II; they walked away.* A mech destroyed under a MechWarrior who survived without ejecting.
  - *Injured by an ammunition explosion during Raid on Hesperus II; 14 days to recover.* One entry per mission for injuries other than ejecting, naming their causes (ammunition explosions, overheating with damaged life support). After an ejection, which carries the recovery time, it only names the causes.
  - *Returned to duty after 14 days' recovery.* Dated the day an injured MechWarrior recovers.
  - *Saw “Ace” Jane Doe killed during Raid on Hesperus II.* Every friendly MechWarrior who survived the battle, in every lance, for each one who died in it.
  - *Gunnery advanced to Veteran.* A skill reaching its next level. Banked progress short of a level is not recorded.
  - *Promoted to Sergeant.* A rise in rank, after the skill gains that caused it.
  - *Killed during Raid on Hesperus II when an enemy Jenner JR7-D's Medium Laser struck the cockpit.* How the MechWarrior died: the enemy mech and weapon, and whether the hit struck the cockpit, destroyed the head (*…destroyed the head.*) or set off ammunition (*…when their SRM 6 ammunition exploded after a hit from an enemy Jenner JR7-D's PPC.*); *Killed during Raid on Hesperus II.* when no enemy hit is to blame.
- **Missions.** Every settled mission records, whatever its outcome; simulated deployments record nothing. A mission's entries are dated its settlement day and name the mission rather than its system. Within it they run in this order, so the newest-first list shows them reversed: the mech or lance entry, kills (an ace after the fifth), leading the advance and fallen comrades in battle order, then death, ejection, a lost mech or injury, then skill gains, then promotion. The mission report carries what this needs: each kill's enemy, weapon and manner, how a MechWarrior died, whether they ejected as the center torso fell, whether their mech was destroyed, and the causes of their other injuries.
- **Saves and co-op.** Each entry is saved with its MechWarrior as a kind and the names captured when it happened (mechs, mission, system, comrade), and its sentence is written when shown. The owned mech and lance of the previous deployment are saved too. MechWarriors from saves made before histories start with an empty one; their tab ends *No service record before 25 NOV 3025*, the date the save was first loaded, and nothing earlier is filled in. In co-op the leader records the battle while settling the mission, and every player sees the same histories with the campaign.

## Equipment markets (confirmed November 13, 2026)

Every inhabited system has a market for mech systems: weapons, ammunition bins, single and double heat sinks, and the three jump jet classes. Engines, gyros, actuators and cockpit systems are never sold; they cannot be swapped, and they can always be repaired.

**Ratings.** Each system's two ratings come from its USILR socio-industrial code in the MegaMek data (technology, industrial development, raw materials, industrial output, agriculture, graded A–F; X for uninhabited worlds, which have no market). The star map's system tooltip and route readout show them (*Regressed tech · Developing*).

- **Technological Level** follows the technology grade: F Primitive, D Regressed, C Standard, B Advanced, A Star League. The former Star League worlds Terra, Tharkad, New Avalon, Luthien, Sian and Atreus are one level above their grade, so only Terra and Tharkad (grade B) reach Star League.
- **Industrial Capacity** follows the output grade, and sets how many items a full market holds: F Backwater (20), D Developing (50), C Industrial (100), A or B Major Industrial (180). The BattleMech factory worlds Hesperus II, Coventry, New Avalon, Luthien, Alshain, Gibson, Irian, Kathil and Galax are Factory Worlds (300) whatever their grade.

Galatea, where companies start, is Regressed and Developing.

**What is stocked.** A market holds exactly its capacity, counted item by item, each a weighted random draw from the items its technology level reaches. Ammunition bins share their weapon's level and draw at twice its weight. Prices are base prices, the same in every market. The numbers live in `MarketTuning`.

| Lowest level | Items: draw weight, base price (C-bills) |
| --- | --- |
| Primitive | Machine Gun 10, 5,000 · Flamer 5, 7,500 · AC/2 5, 75,000 · AC/5 5, 125,000 · SRM 2 10, 10,000 · Heat Sink 10, 2,000 |
| Regressed | Small Laser 10, 11,250 · Medium Laser 10, 40,000 · SRM 4 10, 60,000 · LRM 5 5, 30,000 · LRM 10 5, 100,000 · AC/10 5, 200,000 · Jump Jets 5, 10,000 (≤55 t) / 20,000 (60–85 t) / 40,000 (90+ t) |
| Standard | Large Laser 5, 100,000 · SRM 6 5, 80,000 · LRM 15 5, 175,000 · PPC 2, 200,000 |
| Advanced | AC/20 2, 300,000 · LRM 20 2, 250,000 |
| Star League | ER Large Laser 2, 200,000 · Double Heat Sink 2, 6,000 |

Ammunition bins cost: Machine Gun 1,000, AC/2 1,000, AC/5 4,500, AC/10 6,000, AC/20 10,000, any LRM 30,000, any SRM 27,000.

**Viewing and rollover.** A market is stocked the first time it is viewed: opening the hangar's Market tab while the DropShip orbits its system. It remembers the date. Each later view brings it up to today: it replaces round(capacity × (1 − 0.95^days)) items (5% a day), first filling gaps left by purchases and then swapping out randomly chosen items still held, and records today's date. A second view on the same day changes nothing, and a market bought out refills at the same 5% a day.

**Buying.** Stock is finite. Pending purchases hold items back from the market's lines, Apply takes them from the market for good, and right-click buys straight into Inventory. If another player has bought the last of an item first, Apply is disabled with "Only 0 Medium Laser left in the market".

**Saves and co-op.** Markets that have been viewed are saved in the campaign with their stock and date, and stock is drawn from a saved seed. Markets are shared by every player: any player opening the Market tab asks the leader to bring that market up to date, and the result reaches everyone with the campaign. Saves from before markets stock each market when it is first viewed.

**Movement readouts** (confirmed November 11, 2026). Screens never show movement points. Walk and run show as km/h at 10 km/h per MP, the combat movement rate, run being 1.5 × walk, and jump as its range in metres (45 m per jump MP); a mech without jump jets shows no jump. The hangar lists them one per line, the roster's overview on one line ("Walk 40 km/h  ·  Run 60 km/h  ·  Jump 120 m"), and draft cards in compact form ("40/60 km/h · J 120 m", jump abbreviated to fit the card; its tooltip and record spell it out). Owned mechs show their refitted values and draft candidates stock ones. `CombatRules.MovementSummary` and `CompactMovement` produce all of them.

Roster art includes a maintenance-bay background, original warrior portraits, and 3D model previews for draft candidates. Unit detail includes classic stock 3025 loadouts, front/rear armor and internal structure by location, component condition, weapons and ammunition, movement and heat information.

A new company first chooses a [starting scenario](#starting-scenarios-confirmed-november-21-2026), then opens the shared initial draft before normal operations. In the *Established* scenario, eight pools of three candidates are simultaneously visible: Light, Medium, Heavy and Assault BattleMechs, plus three Corporal MechWarrior pools and one Sergeant pool. MechWarrior candidates are [generated](#generated-mechwarriors-confirmed-november-24-2026) within their pool's rank. Individual candidate records can be inspected without selecting. There are no rounds or rerolls. Each new draft samples three distinct candidates per weight class from all 49 chassis and generates twelve MechWarriors. A random company name and one randomly selected candidate per pool are filled in, so the company can be established immediately. The screen is titled *Select Initial Mechs and Pilots*, with the company name and **Establish Company** in the header. Each pool is headed only by its weight class or warrior group. Mech cards list the chassis, then designation, tonnage and compact movement ("40/60 km/h · J 120 m") on separate lines. Warrior cards list the callsign, then Gunnery, Piloting, Sensors and Grit each on its own line as a word: Untrained (7), Green (6), Regular (5), Veteran (4), Elite (3) or Legendary (2). The tooltip and the full record add the name and rank. All eight pools remain visible at 900 × 500. Click a candidate to change a selection; use **…** to inspect the full record without selecting. Escape from a record returns to drafting.

The company name and all eight choices remain editable until **Establish Company** commits the complete roster. Escape from an unfinished draft asks to abandon it and return to the main menu. Right-click is not a back gesture in the draft (December 7, 2026): it neither asks to abandon nor closes a candidate's inspection, which closes with **Back to draft** or Escape. It still cancels the abandon confirmation and closes popups such as the name field's menu. Unfinished drafts cannot be saved, and established drafts cannot reopen. Existing finance-only saves require this same draft while retaining their date, cash, obligations and scheduled events; loading or drafting does not overwrite the save.

Opening roster interfaces pauses time. Escape from the hangar, map, or office rolodex returns to the office; Escape in the office opens the main menu. Clicking the jacket on the office wall opens it immediately. Escape or right-click in the main menu acts as **Resume** when it is available, and otherwise does nothing. The main menu offers **Resume** when an established, solvent company remains in memory, except while a battle is in progress. Resume restores the previous strategic screen, panels, selections and focus, preserving unsaved company state while leaving time paused. It retains the session only while the app is open and does not write a save. Starting or loading another company asks before replacing a live company only when it has unsaved changes, as described under Calendar and persistence.


## Buying and selling mechs (confirmed December 3, 2026)

Complete BattleMechs are bought and sold in the hangar while the DropShip orbits an inhabited world.

**Value.** A mech's value is its canon construction cost for its installed loadout. Its fixed parts are priced by the BattleTech construction rules: cockpit 200,000; life support 50,000; sensors, musculature and internal structure 2,000, 2,000 and 400 per ton of rated tonnage; actuators per ton (upper arm 100, lower arm 50, hand 80, upper leg 150, lower leg 80, foot 120); the engine 5,000 × rating × tonnage ÷ 75; the gyro 300,000 per ton (the rating ÷ 100, rounded up); and armor 10,000 per installed ton. Weapons, ammunition bins, jump jets and heat sinks beyond the free ten are priced at their [market base prices](#equipment-markets-confirmed-november-13-2026). The total is multiplied by (1 + tonnage ÷ 100), so stock prices match canon: a Locust LCT-1V is worth 1,512,400 C-bills and an Atlas AS7-D 9,626,000. Refits change the value. The numbers live in `MechValueTuning`.

**Selling.** The hangar summary's **Sell Mech · 1,234,000 C-bills** button, under the repair buttons, sells the selected mech; its tooltip gives just the price, or why it cannot be sold: *Another player's lance*, *Mechs can only be sold in orbit*, *No buyers on this world* (an uninhabited one).

- **Price.** 60% of the value, less twice the cost of a full repair, but never below a scrap floor of 10% of the value. The repair cost is what Repair All would cost with every destroyed weapon, bin, heat sink and jump jet priced at market price plus installation, whether or not storage holds a spare, as [insurance](#salvage-and-insurance-confirmed-november-17-2026) prices them; spent ammunition does not count. So repairing a mech before selling it always pays when a bay is free, and a wreck fetches its scrap floor.
- **Confirmation.** Selling always asks first, titled *Sell Atlas AS7-D for 1,234,000 C-bills?*. The body works the price out (*Value 9,626,000 × 60% = 5,775,600*, *Repairs 343,000 × 2 = −686,000*, *Scrap floor 962,600 (10% of value)* when it applies, and *After Repair All: 5,775,600* for a damaged mech), then says what else the sale does: the MechWarrior unassigned, a repair or refit cancelled, unapplied loadout changes discarded, and that everything installed goes with the mech and the sale cannot be undone. **Cancel** or **Sell Mech**.
- **What goes.** The mech leaves the game with everything installed on it, and never joins the mech market. Its MechWarrior is unassigned and stays with the company. Its unapplied loadout changes and pending purchases are discarded. A repair or refit order is cancelled as **Cancel Repair** would: queued orders cost nothing, a started repair's payment is forfeited, and parts and reserved spares return to Inventory.
- Selling the last deployable mech, or every mech, is allowed. A company with no mechs opens the hangar on the **Mechs** tab with an empty bay (*No BattleMechs*), and Quick Launch and Simulate Deployment are disabled.

**Mech markets.** Every inhabited system has a mech market, shown on the hangar's third left-column tab, **Mechs**.

- **Count.** Each system's count of mechs for sale wanders between 50% (rounded up) and 200% of a base set by its Industrial Capacity: Backwater 0 (no mechs), Developing 1–2 (base 1), Industrial 1–4 (2), Major Industrial 2–6 (3), Factory World 3–10 (5).
- **Stocking.** The first time the Mechs tab is opened in a system, its market is stocked with a count drawn evenly from its range, each mech drawn evenly from the whole catalog, duplicates allowed, whatever its introduction year. Prices are the mech's value, the same in every market.
- **Days passing.** Each later view brings it up to today one day at a time: each listed mech has a 5% chance a day of selling elsewhere, never taking the count below the minimum, and a new mech arrives with a chance of 5% × the base a day (a Factory World 25%), never taking it above the maximum. The count settles around the base and the line-up turns over at about 5% a day. Purchases can take the count below the minimum, even to none, and arrivals refill it. A market unseen for more than 50 days is stocked afresh instead. A second view on the same day changes nothing. The numbers live in `MarketTuning`.
- **Lines.** Above the lines the tab names the market and its capacity (*Galatea mech market · 1 mech*, then *Developing*). Lines are grouped under LIGHT, MEDIUM, HEAVY and ASSAULT, lightest first, each reading *Locust LCT-1V · 20 t* over its price; hovering gives its class, role and speeds. In transit the tab says "No mech market while in transit", on an uninhabited world "No mech market on this world", on a Backwater world "No mechs are sold on this world", and when the market is bought out "No mechs for sale".
- **Viewing.** Clicking a line shows that mech, new and in its stock loadout, read-only in the bay: the blueprint, location panels (without armor buttons), tonnage, class, speeds and the condition bars, with *For sale · new · price* as its status. The pilot, lance, repair and sale controls give way to **Buy · 1,512,400 C-bills**; Apply and Reset are disabled and nothing can be installed or removed. Clicking a roster button, choosing a lance, or leaving the Mechs tab returns to the selected owned mech.
- **Buying.** **Buy** is disabled with *Not enough C-bills*, or *Already sold* once the mech has gone (another player bought it first); otherwise its tooltip says where the mech goes. It asks first (*Buy Locust LCT-1V?*, then the price and where it goes), offering **Cancel** or **Buy Mech**. The price is paid at once. The mech joins the buyer's lance, or the reserves when that lance holds four, new, intact, with its stock loadout, full ammunition and no MechWarrior; it adds no spares to Inventory. The bay then shows it.

**Mech ids.** Owned mechs are numbered in the order they join, and a sold mech's number is never reused, so a MechWarrior's last mech is never mistaken for a newer one. Saves from before sales number on from the highest id in use.

**Saves and co-op.** Mech markets that have been viewed are saved with their mechs, date and next offer number, drawn from the campaign's market seed on a stream separate from the equipment markets'. Any player may open the Mechs tab, which asks the leader to bring the market up to date, buy into their own lance (or the reserves), and sell mechs in their own lance or the reserves; all of it is paid from, and into, the company's cash.

## Star travel (confirmed October 25, 2026)

Click a named system or select a destination while in orbit to plot a blue candidate route. This does not replace an embarked green journey. Embark commits the candidate as the active journey but leaves the company in orbit until the next day. Cancel Journey clears only the embarked journey; a candidate can be ignored and remains available while in orbit.

Time advances only in the office. Advancing a day departs orbit, clears any unembarked candidate, and counts the first transit day. Plotting, embarking, and cancellation are unavailable partway through a jump. Arrival is a calendar-stopping event at every system, including intermediate stops. The company spends that date in orbit and automatically continues its embarked journey when time advances to the next day. Final arrival completes the journey.

A 30-light-year jump takes five days; shorter jumps scale linearly and round up independently to whole days, with a minimum of one day. Embarking on day 10 for a 30-light-year jump produces arrival on day 15. Every transit day costs 2,000 C-bills, including a completed day on a quarterly boundary. Orbit incurs no transit charge. Transit costs join the current calendar-quarter bill and use the same full-payment, one-deferral, and bankruptcy rules. Same-day arrival notifications wait for payment or deferral.

Persist location, candidate and embarked routes, current jump progress, accrued transit days, and the frozen transit component of a pending bill. Use the source map's coordinates and scale; duplicated system names retain distinct stable identities. Unreachable destinations cannot be embarked.

**System owners** (confirmed November 5, 2026). Every system has the owner it had on 1 January 3025, from [`Data/system-factions.json`](../Data/README.md#star-system-owners): a Great House, ComStar (Terra only), a Periphery state, an Independent world, or several claimants when contested. Abandoned and unsurveyed systems have no owner. The hover tooltip has a second line, "Owner: Lyran Commonwealth · Neutral 0", giving the owner and your [reputation](#reputation-confirmed-november-5-2026) with it. Contested systems and owners that aren't tracked factions are named without a reputation, and unowned systems show no owner line. A third line says whether a click plots a journey.

**System biomes** (confirmed November 4, 2026). Every system has a [biome](combat-design.md#biomes-confirmed-november-4-2026) derived from its primary world's 3025 climate (`Data/system-climate.json`), and systems of 4 billion people or more are also **Urban**. The biome shows in the system's hover tooltip, in the location readout while in orbit ("In orbit · Galatea · Volcanic"), and as the destination's biome in candidate and embarked routes.

Find a system with the destination search as an alternative to clicking it. Drag to pan; scroll or use the + / − buttons to zoom. With the map focused, + / − zoom, arrow keys pan, and Home fits the complete chart. 100% zoom fits the whole chart; maximum zoom is 1200%. Resizing preserves the image aspect ratio, hotspot alignment, and map location. Return with “Back to office”, right-click, or Escape; map position survives navigation, and keyboard focus returns to the wall chart.


## Back navigation and DropShip visibility

Outside tactical combat, right-click closes the topmost popup, confirmation, or subscreen and returns one level toward the office, except on the initial draft, where only Escape goes back. Tactical combat uses right-click for movement and attack commands, with Escape opening the combat menu. Reuse the existing cancel/back action, restore focus, and consume both press and release. Right-click in the unobstructed office stops time and opens the main menu; in the main menu it resumes the suspended screen, if any. Draft abandonment and bankruptcy retain their existing confirmation and dismissal rules. Personnel opened from the hangar returns to the same hangar selection; its visible Back action and Escape follow that parent too.

A fixed-size gold DropShip silhouette, dark backing, halo, and permanent location label identify the current orbit or interpolated position in transit on the chart. Offscreen position is indicated by a clickable direction arrow. The arrow and Find DropShip button center the current position at the existing zoom, within map bounds, without changing candidate or embarked journeys. Preserve the chosen camera view when reopening the chart. Keep the marker label and locator clear of the zoom controls and usable at 900 × 500.


## Mission offers

A silent flashing light on the office phone indicates new mission offers. Opening it marks all available offers as seen. The phone opens a centred contract dispatch terminal over the office (up to 1320 × 820, compacting down to 900 × 500):

- **Diplomatic standing bar.** Across the top sits one compact card per tracked faction with its House colour stripe, faction emblem, `"Faction · Tier Score"` standing text and a centred −100 to +100 gauge. Viewing an offer highlights the employer's card in gold and the opponent's in crimson.
- **Dispatch feed.** The left column lists the accepted mission pinned under **Current Mission**, followed by **Available Offers**. Filter pills (**All**, **Raid**, **Defense**, **Patrol**, **Hold**) narrow the available list by contract kind, and an **Order** selector sorts by posted order (oldest first, the default), highest payment, highest total value, shortest travel or lowest peak relative threat without altering the underlying board. Each offer card shows a kind-coloured edge bar, title, kind tag, employer vs. opponent with faction emblems, status badge (**Active**, **Negotiating** or **Closed**), payment, salvage picks, travel days and peak relative threat.
- **Contract dossier.** The right pane presents the viewed offer in structured cards (fitting without scrolling at 1440 × 900, scrolling in compact windows while keeping actions pinned below): a header banner with faction emblems, standings and base victory standing stakes; the briefing and highlighted objective with patrol or Take and Hold structure; a **Compensation Package** card with payment, salvage picks, insurance ceiling, proportional value split bar, initial-vs-standing comparison once negotiated, and opening disposition or patience; an **Expected Opposition & Battlefield World** card showing 7-segment relative-strength threat gauges (rated against lance tonnage without revealing mechs, ranks or tonnage) beside the host system's biome, ambient heat, cooling efficiency and owner; and a **Sector Transit & Schedule** card pairing an interactive local star-sector radar (plotting the DropShip, nearby jump network, plotted jump route with leg days, target reticle and clickable pins for every board offer) with location, jump route, travel estimate with projected transit cost, and deadline.

Accepting returns to the office; abandon with confirmation before accepting another. Mission selection and seen status are saved with the company. Deployment follows starmap movement. Each offer is a contract with a single mission.

**Negotiation.** Every offer is accepted at the end of a negotiation over its payment, salvage picks and insurance limit, described in [Contract negotiation](negotiation.md). An available offer's **Negotiate Terms** opens the **negotiation panel** over the board; it is disabled while a mission is held and for an offer walked away from, whose status reads *Negotiations broken off* (one being negotiated reads *Negotiating*). The board's terms show the standing terms, and the initial terms too once they differ.

- **Terms table.** One row each for payment, salvage and insurance, with columns for the initial, standing and proposed terms and the change proposed, and a Value row totalling each column at the rates in [Value of a set of terms](negotiation.md#value-of-a-set-of-terms). Everything fits without scrolling, down to a 900 × 500 window.
- **Steppers.** − and + beside each proposed term move payment and insurance by 10,000 C-bills, landing on multiples of 10,000 (a posted 292,000 rises to 300,000 or falls to 290,000), or by 100,000 with Shift held; salvage moves a pick at a time. − is disabled at 0. **Reset** returns the proposal to the standing terms.
- **The employer.** Cards give the employer's patience in words with the number of proposals made, the last proposal's answer (*Accepted* in green, *Refused* in red, *None yet*), and this proposal's acceptance and patience cost in words, or dashes when it changes nothing.
- **Actions.** **Propose Terms** puts the proposal to the employer; the panel stays open and the proposal returns to the new standing terms. **Walk Away** asks for confirmation, then returns to the board. **Accept Mission** takes the standing terms, not the proposal, and returns to the office. **Back to offers**, Escape or right-click returns to the board, the negotiation paused.
- **Warnings.** Accepting while other negotiations are open, and letting time pass with any open (Snooze, Next Day or an upcoming event), first asks *Accept mission?* or *End negotiations?*.
- **Co-op.** Only the leader negotiates. The other players can open the panel and follow the negotiation read-only; it closes when the offer leaves the board.

**The mission offer board** (confirmed November 3, 2026) holds 10 offers, listed oldest first. A new company starts with 10 generated offers. On every day advanced, including in transit and with a mission accepted, there is a 50% chance that the oldest offer is removed (at most one per day); the board is then refilled to 10. Offers have no expiry date, only the date they were posted. Accepting an offer takes it off the board, which holds 9 until the next day's refill; the daily roll never removes the accepted mission. Abandoning a mission removes it for good. New offers are posted that day, unseen, and flash the phone; offers never stop the calendar.

**Each generated offer** has:

- an employer and an opponent (see [Contract sides](#reputation-confirmed-november-5-2026)), and a **contract kind**: a **raid** (the employer attacks), a **defense**, a **patrol** (see [Patrols](#patrols-confirmed-november-13-2026)) or a **Take and Hold** (see [Take and Hold](#take-and-hold-confirmed-november-26-2026)). Each kind is equally likely, 25%: the kind is drawn first, then sides that suit it. The placeholder name and briefing follow the kind ("Raid on Galatea", "Defense of Galatea", "Patrol of Galatea", "Take and Hold at Galatea") and name the employer; the objective is "Defeat the defending force" on a raid, "Defeat the attacking force" on a defense, "Visit each patrol point in order, then reach the extraction zone" on a patrol and "Take the objective, then hold it against 2 reinforcement waves." on a Take and Hold. The phone's offer list shows each offer's sides, as "Davion vs. Kurita", and the terms show the employer, opponent and contract kind with your reputation with each tracked faction.
- a biome: the location's, shown in the terms. Missions will be fought on it once they launch battles.
- a location: a named system within 3 jumps of the DropShip when the offer is posted, counted from the system being jumped to while in transit, chosen to suit the sides. It never changes.
- its opposition, filled to the offer's [challenge rating](#challenge-rating-confirmed-november-13-2026): stock catalog mechs of weight classes drawn Light 40 / Medium 35 / Heavy 18 / Assault 7 (lighter on a patrol), each piloted by an unnamed pilot whose skills are rolled for the challenge (see [Enemy pilots](#challenge-rating-confirmed-november-13-2026)). The force is fixed when the offer is posted, but the briefing shows only its [relative strength](#relative-strength-confirmed-december-1-2026).
- a completion deadline of travel days to the location plus 14, shown as "N days after acceptance" and fixed as a date on acceptance. The travel estimate finishes the current jump first.
- rewards, which open the [negotiation](negotiation.md). Difficulty is the enemy tonnage, each mech weighted by its pilot's rank (Private 0.6, Private First Class 0.7, Corporal 0.8, Sergeant 1.0, Lieutenant 1.25, Captain 1.5). The budget is difficulty × 4,000 C-bills, ±20%, split at random: at least 40% to payment, the rest between salvage and the insurance limit. **Payment** is in C-bills. **Salvage** is a number of picks from wrecks and equipment after the battle: its share ÷ 50,000 C-bills, rounded, from 0 to 12. **Insurance** pays the lesser of the cost of repairing the battle's damage to the deployed mechs, destroyed parts at replacement value, and the contract's negotiated limit. Payment and the insurance limit are rounded to 1,000 C-bills.

Payment, salvage and insurance are settled when a mission is fought through [Quick Launch](#quick-launch-confirmed-november-9-2026); see [Salvage and insurance](#salvage-and-insurance-confirmed-november-17-2026). The deadline is recorded and stops the calendar, but missing it has no effect yet. The numbers live in `MissionTuning`.

Generation uses a seeded random number generator whose state is saved, so reloading and advancing repeats the same offers and removals. Saves before version 8 receive a freshly generated board and lose their accepted mission. Offers saved before contract kinds existed stored only whether they were a raid; they load as a raid or a defense and keep their opposition.

### Challenge rating (confirmed November 13, 2026)

Every offer's opposition is filled to a target tonnage, its **challenge rating**, rolled when it is posted. The rating counts the company's mechs in lances, but not their weight, condition or MechWarriors.

- **Default.** Each tracked faction's whole-point standing counts from 0 up, negative standing counting as 0, and the six are added together. A total of 0 gives the minimum default of 100 t per full company lance; the default rises linearly to 400 t at a total of 300 or more. Davion +40, Kurita −30 and Steiner +20 total 60, a default of 160 t.
- **Spread.** The tonnage is the default times a normal draw centred on 1 with σ 0.2224, so half of all offers lie within ±15% of the default; the multiplier is clamped to 0.5–1.75. Easy jobs and brutal ones both turn up.
- **Per mech in lances (December 4, 2026).** The default is for a full lance of four, so each mech in any player's lance adds a quarter of it, whatever its tonnage, damage or MechWarrior; reserves do not count. Two mechs in lances meet half the default (50 t at no reputation), and a two-lance co-op company with eight about twice it. A company with no mechs in lances is offered work as if it had one. Each offer counts the mechs in lances on the day it is posted, and keeps its opposition when they change; the first board is posted again for the drafted mechs when the company forms. Simulated patrols and Take and Holds count the same way. Before December 4, 2026 every lance counted as full.
- **Patrols** carry 1.5 × the rolled tonnage.
- **Enemy pilots (December 6, 2026).** Enemy pilot quality rises with reputation as the default tonnage does: an enemy pilot holds 12 skill points on average at a summed standing of 0 (about all Regular, a Corporal), rising linearly to 40 at 300 or more (about all Elite, a Lieutenant); Davion +40, Kurita −30 and Steiner +20 give 17.6. The offer's own tonnage roll does not change it. Each pilot is made as a [generated MechWarrior](#generated-mechwarriors-confirmed-november-24-2026) is, from the offer's random stream: points start 4 below the average (8 at no reputation, 36 at the cap), each roll adds one at a chance of 0.83 up to 60 (four Legendary skills), and they buy skills one level at a time from Untrained, so pilots vary in level and their skills differ from one another. Rank comes from the points spent, Private to Captain. About four in five pilots at no reputation are Corporals, the rest mostly Private First Class or Sergeant; at the cap about nine in ten are Lieutenants, the rest Captains. Offers saved earlier keep their ranks, and their pilots have every skill at the rank's rating (Corporal 5 to Captain 2).
- **Take and Holds** fill their garrison to 0.5 × the rolled tonnage, and each reinforcement wave to another 0.5 ×, so 1.0–2.0 × in all.
- **Filling.** Mechs are drawn by the contract's weight odds while each still fits under the target. When the next would overshoot, the force ends with the catalog mech that lands closest to the target, if that is closer than stopping short; a force always has at least one mech. The result is usually within 10–20 t of the target.
- **Pilots and reward.** The rating sets tonnage only. Pilot ranks roll separately, and the reward follows the difficulty, tonnage weighted by rank, as before, so a 200 t force of Captains pays more than a 200 t force of Corporals.

The numbers live in `MissionTuning`.

### Relative strength (confirmed December 1, 2026)

A briefing never names the mechs to be faced, their number, their pilots' ranks or their tonnage. Instead it rates each part of the opposition: each enemy group on a patrol ("Group 1: easy"), the garrison and each wave of a Take and Hold ("Garrison: easy", "Wave 1: trivial"), and the whole opposition on a raid or a defense ("Opposing force: close fought"). There is no overall rating, so a patrol of several easy groups may add up to more than the company.

The rating is the part's tonnage as a share of the company's tonnage in lances, shown only as an adjective:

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

### Take and Hold (confirmed November 26, 2026)

A Take and Hold sends the company to seize an objective settlement from its garrison, then hold it against reinforcement waves sent to retake it. The battle is described in the [combat design](combat-design.md#take-and-hold-confirmed-november-26-2026).

- **Who offers them.** Like a raid, a Take and Hold attacks the opponent's ground, so it uses the attacking sides (see [Contract sides](#reputation-confirmed-november-5-2026)); pirates offer them too.
- **Names.** "Take and Hold at Galatea", "Seizure of Galatea" or "Securing Galatea"; the briefing asks for a settlement taken from the opponent and held against their reinforcements.
- **Opposition.** A garrison, then 1, 2 or 3 reinforcement waves, each count equally likely. The garrison and each wave are filled separately to half the challenge rating with the standard weight odds. The opposition lists the garrison first, then each wave in order, and every mech carries its wave (0 for the garrison). The reward follows the whole opposition's difficulty, waves included.
- **Terms.** The phone shows "CONTRACT Take and Hold", "TAKE AND HOLD A garrison · 2 reinforcement waves", and the [relative strength](#relative-strength-confirmed-december-1-2026) of the garrison and each wave ("Garrison: easy", "Wave 1: trivial"). Force selection repeats them.
- **Simulated Deployment** offers a **Take and Hold** choice, its garrison and waves rolled from the company's reputation as an offer's would be.

### Patrols (confirmed November 13, 2026)

A patrol sends the company across the battlefield: it visits a series of locations in order, past passive enemy groups, and leaves through an extraction zone. The battle is described in the [combat design](combat-design.md#patrols-confirmed-november-13-2026).

- **Who offers them.** A patrol guards the employer's world, so it uses the guarding sides (see [Contract sides](#reputation-confirmed-november-5-2026)): Houses and ComStar offer them, pirates never do. A quarter of all offers are patrols.
- **Locations.** 2, 3 or 4 locations (25/45/30%), the last being the extraction zone, so 1–3 patrol points.
- **Opposition.** One enemy group on each leg between consecutive locations, none between the deployment and the first point, so the company can settle in before contact: the number of locations minus one. The patrol's 1.5 × tonnage is split evenly between the groups, and each is filled to its share with lighter weight odds, Light 55 / Medium 30 / Heavy 12 / Assault 3, with no limit on the number of mechs.
- **Terms.** The phone shows "CONTRACT Patrol", "PATROL 2 points + extraction · 2 enemy groups", and each enemy group's [relative strength](#relative-strength-confirmed-december-1-2026) ("Group 1: easy"). Force selection repeats them.

## Reputation (confirmed November 5, 2026)

The mercenary force has a reputation with each **tracked faction**: the five Great Houses (Federated Suns, Draconis Combine, Capellan Confederation, Free Worlds League and Lyran Commonwealth) and ComStar. Pirates have no collective reputation, since each band is independent; local forces (a governor's feud, a planetary concern below the Great Houses' notice) and Periphery states have none either. The tracked factions are a data list in `Factions`, so more can be added later.

- **Scale.** Reputation runs from −100 to +100. Every faction starts at 0, neutral, and reputation never drifts back on its own. It is stored in tenths of a point, so half-point changes stay exact, and shown in whole points rounded half away from zero.
- **Tiers.** Hated ≤ −60, Hostile ≤ −20, Neutral −19 to +19, Friendly ≥ +20, Honored ≥ +60. The numbers live in `ReputationTuning`.
- **Display.** The phone's mission overlay lists every tracked faction under its heading, as "Draconis Combine · Friendly +24", in red for Hated and Hostile, grey for Neutral and green for Friendly and Honored. The star map's hover tooltip shows your reputation with the system's owner (see [System owners](#star-travel-confirmed-october-25-2026)).
- **Effects.** A faction that hates you posts no offers; it can still be fought. Reputation with the employer sets its initial patience in a [negotiation](negotiation.md#quantities).
- **Saves.** Version 7 saves record each faction's reputation in tenths, keyed by faction name. Older saves start neutral with everyone.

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
- Building destruction is reported as zero until that mechanic exists. Fleeing enemy mechs count once they leave the battlefield, and their pilots as spared. A MechWarrior dies when the head is destroyed or the cockpit takes a critical hit, unless they ejected first (see [combat design](combat-design.md#location-loss-and-defeat)).

## Initial combat design (confirmed October 25, 2026)

The [combat design](combat-design.md) records the initial pausable real-time combat slice. A **Simulated Deployment** button in the hangar offers a randomized enemy or mirror match before force selection and terrain setup. Randomized enemies use fresh legal drafts to match the selected count and weight categories, including repeated categories; mirror matches copy mech types and pilot skills with both sides pristine. Simulation reports outcomes without advancing time or modifying the campaign; missions are fought through Quick Launch below. The initial design was confirmed October 25, 2026, and these simulation choices October 29, 2026. Numerical defaults remain authoring and tuning work.

## Quick Launch (confirmed November 9, 2026)

A **Quick Launch** button in the hangar, beside **Simulate Deployment**, deploys straight to the current mission, wherever the DropShip is: there is no travel. Accept the mission on the office phone first. The button is disabled, its tooltip saying why, with no accepted mission, while the hangar holds pending loadout changes (the battle's damage must land on applied loadouts), or while a quarterly payment is due.

- **Force selection** opens a single-view modal that fits without scrolling down to the 900×500 minimum window: a header with the mission or simulation title and live selected count and tonnage, two side-by-side cards for the mission briefing (or simulation rules) and battlefield settings (biome picker and leader-only terrain seed), a 2×2 grid of clickable lance cards—each showing the BattleMech's 3D preview, name, tonnage, condition or unavailable reason, and its assigned MechWarrior's portrait, name and four skills—and a footer with **Back to hangar** and **Launch mission** / **Launch simulation**. For a mission, the biome is fixed to the mission system's (Valley for a system without one) and there is no opponent choice.
- **The battle** sets the selected mechs in their current condition against the offer's exact opposition: stock, undamaged and fully supplied, each pilot skilled by rank (see [combat tuning](combat-tuning.md#mission-opposition)). The combat menu's **Withdraw** ends the battle early.
- **Outcome.** Victory succeeds. Defeat, a draw or withdrawing fails.
- **Settlement** happens once, when the results appear, and the results list it:
  - Deployed mechs keep their battle damage, and every installed bin refills.
  - A MechWarrior whose head was destroyed or whose cockpit took a critical hit dies and leaves the cockpit. A struck cockpit keeps the mech not operational until Repair All mends it.
  - A MechWarrior who ejected (by order, by panicking, or automatically as the center torso was destroyed) comes home Injured, one injury of 10–20 days, and the mech's cockpit comes home damaged, needing Repair All.
  - A MechWarrior injured in the battle (by an ammunition explosion, or overheating with Life Support damaged; see [critical hits](combat-design.md#critical-hits-confirmed-november-14-2026)) is Injured for 10–20 days per injury, added together and counted from the settlement day.
  - **Hostages.** After a victory, each enemy MechWarrior whose surrender was accepted is ransomed by rank: Private 5,000, Private First Class 10,000, Corporal 20,000, Sergeant 40,000, Lieutenant 80,000, Captain 150,000 C-bills (`SalvageTuning.Ransom`), listed as *Ransom for N hostages*. A defeat or a withdrawal leaves them behind. Keeping hostages in the campaign is deferred.
  - Success pays the offer's payment; failure pays no fee. [Insurance](#salvage-and-insurance-confirmed-november-17-2026) pays towards the battle's damage either way.
  - After a victory, the results offer the field's [salvage](#salvage-and-insurance-confirmed-november-17-2026) first, and settlement waits for **Claim Salvage** or **Take Nothing**.
  - Reputation changes by the [mission conduct](#reputation-confirmed-november-5-2026) table, with the armor the force lost, the enemy MechWarriors who survived and the salvage picks taken. Fleeing and buildings count as zero.
  - The mission is finished, and the calendar advances one day, with that day's events and any quarterly payment presented on returning to the hangar.
- Backing out of force selection, or leaving a battle for the main menu before the mission settles, settles nothing: the mission stays current.

## Salvage and insurance (confirmed November 17, 2026)

**Salvage** is chosen on the results of a won mission, before it settles. A failed mission has none, and a victory with nothing left to take settles at once.

- **What is on the field.** A surrendered mech stays with its pilot's side and a fled one is gone: neither can be salvaged, whole or in pieces. A patrol that succeeds by extracting while the opposition still has a mech fighting (not defeated and still armed) leaves no salvage at all, and the results say *No salvage: the opposition still holds the field*. Every working weapon, ammunition bin, heat sink and jump jet left on an enemy mech, in a location with structure left, is one pick and goes into hangar storage. A bin counts as one bin whatever shots are left. Damaged items, and everything in a lost location, are scrap.
- **Whole mechs.** An enemy mech left on the field and not destroyed (its center torso intact: disabled, headless, abandoned by an ejected pilot, or unarmed) can be claimed whole: Light 6 picks, Medium 9, Heavy 12, Assault 15. It joins the reserves with no pilot, its stock loadout and its battle damage, its bins refilled. A mech claimed whole cannot also be stripped.
- **Picks.** The contract allows its salvage picks. Up to 6 more can be taken, each costing reputation as the [mission conduct](#reputation-confirmed-november-5-2026) table says (employer −1, ComStar −0.5). The results show the count and the cost of extra picks. (Until December 3, 2026, a pick was worth 100,000 C-bills, offers allowed at most 6, whole mechs took 2 to 5 picks, and 3 extra picks were allowed at employer −2, ComStar −1 each.)
- **Choosing.** The results list each enemy mech with a toggle for the whole mech and one for each item. **Claim Salvage** settles with the choice; **Take Nothing** settles without salvage. Escape does not close the results until one is pressed. Each salvaged weapon's tooltip gives its figures, as in the hangar's [weapon tooltips](#hangar-loadouts-confirmed-november-1-2026-installation-confirmed-november-1-2026), above "Goes into hangar storage". In co-op the leader chooses. The other players see the same list, read-only (labels, not toggles), under *The leader is choosing salvage…*, until the settlement arrives.

**Insurance** pays, on any outcome, the cost of repairing the damage the battle did, up to the contract's insurance limit.

- Each deployed mech's claim is what a full repair would cost after the battle less what it would have cost before. Destroyed weapons, bins, heat sinks and jump jets are priced at market price plus installation, as if no spare were in storage. Damage brought into the battle is not covered.
- The results list *Insurance paid*, with the claim and the limit, then each item and mech salvaged and any picks taken over the allotment.

The numbers live in `SalvageTuning`; insurance prices come from `Repairs.Estimate` and `EquipmentMarket`.

## Lances and player slots (confirmed November 9, 2026)

Co-op multiplayer is planned in [ADR 0003](adr/0003-cooperative-multiplayer.md). Its first step is in place: lances, player slots and campaign commands, used by single-player.

- **Lances.** A company has one lance per player slot, fixed when it forms; a single-player company has one. A lance holds up to four BattleMechs. Mechs in no lance are in the **reserves**. A new company's mechs fill the lances in order, and saves from before lances form one lance from their first four mechs.
- **Deployment.** Only lance mechs deploy. Force selection lists only the player's own lance; reserve mechs are left out.
- **Hangar.** The summary panel shows the selected mech's lance, with **Move to reserves**, or **Add to Lance 1** for a reserve mech. The button is disabled when the lance is full. A mech keeps its MechWarrior when it moves.
- **Hangar roster strip.** The mech buttons along the bottom show one group at a time: a lance, or the reserves. A drop list at the bottom left chooses it (left of the buttons, or at the foot of the left column in windows narrower than 1100 pixels), with one item per lance (*Lance 2 · Sam · 3/4* in co-op, naming its player) and a last item, *Reserves · 4*. Groups with no mechs are disabled. Opening the hangar from the office shows the player's own lance, or the first group with mechs when it is empty. Choosing a group selects its first mech. The strip always holds the selected mech: moving the selected mech to the reserves or into a lance switches the strip to its new group, with the mech still selected.
- **Commands.** Every campaign change a screen makes is a command sent from the local player's slot:
  - **Leader only:** travel, accepting and abandoning missions, advancing time, quarterly payments and mission settlement.
  - **Any player:** loadouts, pilot assignments and lance moves, but only on mechs in the player's own lance or the reserves. Moving a MechWarrior off another mech needs control of both mechs. Any player may recruit; a player dismisses only unassigned MechWarriors and those piloting mechs they control.
  - A player adds mechs only to their own lance.

## Co-op sessions (confirmed November 9, 2026)

The second step of [co-op multiplayer](adr/0003-cooperative-multiplayer.md): the lobby, connection, drafts and strategy-layer sync.

- **Hosting.** **Host Co-op** on the main menu opens a form: your name, the port (24525 by default), and either a new company for 2 to 8 players or a saved co-op campaign. Resuming is disabled when there are no co-op saves; otherwise **Choose Save** opens the co-op save grid for loading, and the chosen save's players set the seats. A player count is disabled only if the catalog lacks MechWarriors for it. The lobby then lists one seat per lance, growing taller to fit eight, and **Start Campaign** is enabled once every seat is filled. The form and the lobby show where other players join: the internet address the home router reports over UPnP and this computer's local-network addresses, each with the port, plus **Copy address** for the internet one. Nothing outside the local network is asked. While the router is asked (up to about two seconds) the line reads *asking your router…*. If it does not answer, as when UPnP is off, the line says so and suggests finding the address on the router or by searching *what is my IP*. The router is asked once per run, and again on the next visit if it did not answer. Opening the lobby also asks the router over UPnP to forward the UDP port to this computer, and leaving the co-op game removes the forwarding (a crash can leave it behind, which is harmless). The form says the port is opened when you host; the lobby reads *Opening UDP port … on your router…*, then that the port is open, or that the router did not open it (UPnP may be off, or the port is forwarded to another computer) and the leader should forward it on the router.
- **Joining.** **Join Co-op** asks for your name and the leader's address and port. A player on another build, or joining when every seat is taken, is refused with the reason; a build refusal names both versions. Builds match by export version (shown on the main menu), so Linux, Windows and macOS exports of the same version play together; a build run from the editor or `scripts/mech run` is a development build and matches only itself. In the lobby, **Take seat** claims a free seat; a resumed campaign shows each seat's saved name until someone takes it.
- **Drafts.** Every player drafts their own lance at the same time. The leader's draft names the company, and the others' show *Draft your lance* with no name field. **Confirm Lance** locks a draft until every player has confirmed. The company then forms with each lance's mechs piloted by the MechWarriors drafted in their columns, and every player goes to the office.
- **Sync.** The leader's machine holds the campaign. Other players' changes are commands the leader carries out or refuses (refusals appear as *Not possible*). The campaign goes to every player at most five times a second while it changes. Pending hangar changes that still apply survive each update.
- **Leader-only controls for the other players:**
  - Snooze explains that only the leader advances time; the calendar still lists the upcoming events, with advancing disabled.
  - The phone's Accept and Abandon buttons are disabled. The offer list follows the leader's board while it is open. If the offer a player is reading leaves the board, as when the leader advances time, a notice (*Offer withdrawn*) names it, and **Back to offers** returns to the list with its first offer shown and focused. Losing any other offer only redraws the list. The leader advances time only from the office, so only the other players can see this.
  - The star map shows no Embark or Cancel Journey, and plotting explains that only the leader plots travel.
  - The filing cabinet only explains that the leader saves and loads.
  - When the quarterly bill falls due, it opens for them with a disabled *Waiting for leader* button, and it closes once the leader settles it.
  - Scheduled events are shown to every player.
- **Lances in the hangar.** The lance line names its player (*Lance 2 · Sam · 4/4*). Another player's lance mechs are read-only: no installing, removing, armor, Apply, pilot assignment or lance changes.
- **Missions.** Co-op missions are fought as below. Simulated deployments stay available, as local practice on each player's own lance.
- **Saving and loading.** Co-op saves are kept apart from solo saves (see Calendar and persistence). The leader's save records the players' names. The leader's filing cabinet saves and loads co-op saves only. Loading one mid-game always asks first, then ends the game for every player and reopens the host lobby, with the same name and port, holding the loaded save's seats; the other players join again. While the ended game is still telling the other players, the lobby reads *Ending the previous game…*.
- **Disconnects.** When a player drops, every player is told. Time cannot advance until they reconnect, and they rejoin through the lobby to their empty seat, receiving the campaign. When the leader leaves, the others return to the main menu with the reason and keep no copy of the campaign. Leaving through the main menu or the draft asks first; for the leader it ends the game for everyone.

## Co-op missions (confirmed November 9, 2026)

The third step of [co-op multiplayer](adr/0003-cooperative-multiplayer.md): missions fought together. The battle itself is described in the [combat design](combat-design.md#co-op-battles-confirmed-november-9-2026).

- **Scaling.** A co-op company's mission board is generated for all its lances: the challenge rating counts every mech in any player's lance, and the reward follows the whole opposition's difficulty. The board is regenerated for every lance's mechs when the company forms.
- **Quick Launch** belongs to the leader. It is disabled, its tooltip saying why, unless a mission is accepted, no quarterly payment is due and every player is present. The other players' button explains that only the leader launches missions.
- **Force selection.** Quick Launch pulls every player into force selection, from wherever they are, by way of the hangar. Each player chooses 1–4 mechs from their own lance and presses **Ready**; a ready force is locked until **Not Ready**. The list under the choices shows every player's readiness. Only the leader sees the terrain seed and **Back to hangar**, which closes force selection for everyone. **Launch mission** is enabled once every other player is ready.
- **During the mission** the campaign is held: other players' campaign commands are refused until the battle's results are closed.
- **Autosave.** The leader's machine saves the campaign when the mission launches and again once it is settled, over the session's own co-op slot: the one it was resumed from or last saved to, keeping its name. A new co-op company gets a new slot, named after the company, on its first autosave.
- **Results.** Only the leader withdraws and settles. Every player sees the results and the leader's settlement; the others' return button reads *Waiting for leader*, and every player returns to the hangar when the leader leaves the results.
- **Disconnects.** A player who leaves force selection is no longer ready, and the leader cannot launch until they return. A player who drops out of the battle holds it paused. A returning player takes their seat through the lobby and goes straight back into force selection or the battle as it stands. Disconnects are handled as described below.

## Co-op disconnects (confirmed November 9, 2026)

The fourth step of [co-op multiplayer](adr/0003-cooperative-multiplayer.md). A player who quits, closes the game or loses their connection counts as disconnected; a dropped connection is noticed within ten seconds.

- **Outside a mission:** every player is told; time cannot advance and the leader cannot launch until the player returns. Everything else stays available.
- **In force selection or a battle:** a banner over the screen reads *Waiting for Sam to reconnect…* for every player, and clears when they return. A disconnected player holds the battle paused.
- **Stop Waiting.** During the battle the leader's banner offers **Stop Waiting**, which asks first and then ends the game for everyone. The battle is lost, but the campaign keeps the save made when the mission launched: Host Co-op and resume it to fight the mission again. The other players are told the leader stopped waiting.
- **Rejoining.** A player whose connection dropped is offered **Rejoin**, which reconnects to the same leader under the same name and retakes their seat as soon as it is free. They return to the campaign, force selection or the battle as it stands. Joining through **Join Co-op** and **Take seat** works too.
- **The leader leaving** (through the main menu, the draft or by quitting) ends the game for everyone. The other players return to the main menu told *The leader left the game.*, with no Rejoin; a dropped leader connection reads *The connection to the leader was lost.* Either way they keep no copy of the campaign.
