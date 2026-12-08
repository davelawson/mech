# Agreed direction

BattleTech mercenary-company management in 3025–3049, across the Inner Sphere and Periphery. The force persists through personnel deaths and departures; company scale is a scope guide, not a roster cap. Business decisions affect pausable real-time battles, whose results reshape the business.

Strategy owns contracts, economics and persistence; combat consumes deployment snapshots and returns battlefield facts ([ADR 0001](adr/0001-strategy-and-combat-boundary.md)). The first milestone used authored outcomes before playable combat; current missions use [Quick Launch](#quick-launch-confirmed-november-9-2026).

# First interface slice

Godot/C# desktop game for Windows 11 x64, Linux x64 and macOS (Apple Silicon/Intel). Main menu: New Company, Load Game, [Update](#updates-confirmed-december-1-2026), Quit, and exported build version.

The painted DropShip office has polygonal hotspots for the wall chart, calendar/post-it, safe, filing cabinet, rolodex, phone, hangar porthole and jacket (main menu). Hover/focus outlines each object in gold. Strategic screens have no header: date is on the calendar and location below the chart. The chart miniature always shows the full 3025 reference map, with no persistent marker; click or Tab then Enter/Space opens the separate map.

Layout: 1440 × 900 base/default, 900 × 500 minimum. Larger windows scale uniformly by the smaller dimension ratio and use extra space along the other axis; smaller ones retain full-size text with compact layouts. Resizing preserves image/hotspot alignment; 3D views render at window pixel density. Sound, buses and settings are specified in [audio](audio.md).

# First strategy milestone

Create and name a company through the [initial draft](#equipment-markets-confirmed-november-13-2026), accept one single-mission contract at a time, deploy, settle results and manage recurring expenses. Contracts and missions remain distinct concepts. [Starting scenarios](#starting-scenarios-confirmed-november-21-2026) define the draft size and starting cash.

# Campaign and travel

Begin on 1 January 3025 in orbit at Galatea; older saves without travel state also start there. Starting cash depends on the scenario. Use every named system on the pinned 3025 chart; travel and routing are specified under [Star travel](#star-travel-confirmed-october-25-2026).

Losing the deployable force does not end the campaign: sell assets, buy replacements and hire pilots. Quarterly bankruptcy is the financial game-over condition. Recovery contracts and transport-vessel management are deferred.

# Force readiness and repairs

Track location armor/structure, installed-system condition and MechWarriors who are healthy, recovering until a date, or dead. Deployment needs an operational mech and a healthy assigned MechWarrior. Damaged mechs need a working cockpit, engine, mobility and at least one usable weapon. [Repairs](#hangar-repairs-confirmed-november-13-2026) and [refits](#refits-confirmed-november-21-2026) use four bays and may continue during travel.

# Deployment and settlement

Every deployment, including practice, uses force selection. Launch snapshots mechs, condition, loadouts, assignments/skills, objectives and opposition; combat reports facts and strategy settles them once. Current mission behavior and one-day duration are specified under [Quick Launch](#quick-launch-confirmed-november-9-2026). Deadlines are recorded but currently have no failure effect; see [Mission offers](#mission-offers).

# Markets and recovery

In orbit at inhabited systems, use [equipment markets](#equipment-markets-confirmed-november-13-2026), [mech markets and sales](#buying-and-selling-mechs-confirmed-december-3-2026), and populated worlds' [hiring lists](#hiring-and-dismissing-mechwarriors-confirmed-november-21-2026). Wrecks may retain sale value. Objective outcome, recovered condition, unrecoverable mechs and pilot casualties are separate result facts. [Quarterly accounting](#quarterly-accounting) defines debt, grace and bankruptcy.

# Calendar and persistence

- **Save slots:** unlimited named campaigns; no automatic loading and no solo autosave. The office cabinet has Save/Load tabs; main menu Load Game is load-only. State includes date, cash, bills/debt/bankruptcy, events, roster, missions, travel and reputation; settled missions cannot settle again.
- **Grid:** 3 × 3 per page, newest write first, with an empty slot first when saving and unreadable saves last. Show name, in-game date (`dd MMM yyyy`), balance, and company/write time in the tooltip. Hide paging controls on a single page. Escape/right-click closes the topmost prompt or grid.
- **Save:** clicking a slot prompts for a trimmed, nonblank name of at most 40 characters (default company name for a new slot, slot name for overwrite), identifies any replacement and offers Save/Cancel. Enter saves; keep the grid open with the slot moved to the top.
- **Load:** clicking loads immediately unless it would discard unsaved changes; then offer Cancel/Load Game. Failures leave the current campaign and dirty status intact.
- **Folders:** one JSON per slot under Godot user data, `saves/solo/` or `saves/coop/`. Solo play/main menu see solo saves; co-op hosting/leader's cabinet see co-op saves. Migrate legacy `campaign.json` at launch to its matching folder, named after its company.
- **Unsaved changes:** New Company, Load Game, Quit and window close confirm discard only when campaign data differs from the last successful save/load. A new company is dirty; time, assignments, seen offers and plotted routes count, navigation/view selections do not. Prompts name the discard action (including Quit Without Saving). Failed saves/loads preserve dirty status.

# Draft, travel, and interface

No draft rerolls. Any MechWarrior may pilot any owned mech; assignments persist. Gunnery, Piloting, Sensors and Grit use lower-is-better ratings: Untrained 7, Green 6, Regular 5, Veteran 4, Elite 3, Legendary 2. Display words, not numbers. [Generation](#generated-mechwarriors-confirmed-november-24-2026) buys skills; [growth](#skill-growth-confirmed-november-24-2026) rewards use. Grit steadies [nerve checks](combat-design.md#stress-surrender-and-ejection-confirmed-november-20-2026). Special abilities and player allocation are deferred.

# Quarterly accounting

- Due April 1, July 1, October 1 and January 1. Bill = 100,000 C-bill company charge + completed transit days × 2,000 + every living pilot's [salary](#hiring-and-dismissing-mechwarriors-confirmed-november-21-2026) + carried debt. Company/transit charges are retrospective; salaries cover the opening quarter, including injured pilots. Older saves start salaries at their next bill. Detailed overhead is deferred.
- On a due date, stop time, show red Payment Due on the calendar and blink the safe's live cash readout (balance also in its tooltip). The safe opens finances with Pay Now/Pay Later; list salaries with pilot count and total.
- Pay Now requires and collects the full bill, clearing debt. Pay Later confirms a bankruptcy warning, preserves cash and carries the whole bill to the next quarter (three-month grace); no partial payments or second deferral. Stop blinking after either resolution, retain a red countdown during grace, and leave time stopped until requested. Cash remains spendable during grace.
- Accrue a boundary day's transit before billing. Hold other same-day events, including arrivals/settlement, until payment resolves. At grace expiry, inability to pay debt plus the new bill dissolves the company; dismissing bankruptcy returns to the main menu and preserves the manual save.

# Time controls and initial content

Time advances only by explicit office actions, visibly at 100 ms/day. The calendar shows date and “bills due in XX days” (singular for one), with date/countdown and Show upcoming events in its tooltip; its Snooze post-it advances one day. Any click stops advancement and activates the clicked object, except calendar/post-it clicks only stop it. Empty-space clicks stop it too.

Normal advancement stops for arrivals, repair/refit completions, healed injuries, mission results/deadlines and quarterly bills. Missing a deadline currently has no effect. Quarterly payments guarantee a next event; the [events panel](#upcoming-events-confirmed-november-22-2026) can skip intermediate stops while holding their notices.

## Upcoming events (confirmed November 22, 2026)

Clicking the calendar stops time and opens a centred table of future events, soonest first: Days, Date (`dd MMM yyyy`), Event. Include the next projected quarterly bill; every remaining journey stop (number intermediate stops); dated, started repairs/refits (not queued jobs); injury recoveries; current mission deadline; and other scheduled events. Same-date order: payment, arrival, repair/refit, healing, deadline. Show about twelve rows, fewer in short windows, with scrolling.

Clicking a row closes the panel and advances day by day to its date, holding intermediate notices until time stops and presenting them in date order. Intermediate journey stops continue. A quarterly bill or any click interrupts the jump permanently; paying does not resume it. Next Day advances once while keeping the panel open and showing notices above it. Close/Escape/right-click closes.

The panel always opens, but disables rows/Next Day with the reason while a bill is due, the viewer is not the co-op leader, or a player is disconnected.

# Acceptance scenarios

1. Draft a force, accept a contract, pay for travel, deploy, and apply an authored costly victory.
2. Receive payment, queue repairs, sell or replace a lost asset, and accept another contract.
3. Save and resume the campaign with its commitments and consequences intact.
4. Miss a quarterly payment, then demonstrate recovery or bankruptcy at the next due date.

# Design review status

The design interview was confirmed on October 24, 2026. Later dated sections record subsequent decisions; numerical values remain tunable.

# Content and tuning work

Tune economics, repair/refit duration, travel fares, rewards and future overhead; author setting-appropriate catalog, route, market, mission and outcome content. Current values are specified in their owning sections below.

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

The office rolodex opens PERSONNEL over the office, showing one card with previous/next controls and a name index. Sections: Active personnel, In memoriam, For hire. The desk count includes all healthy warriors, assigned or not, and updates after recovery. Injured pilots retain assignments; the deceased are unassigned and retained in memoriam.

Cards show name/callsign, Record and [History](#service-history-confirmed-november-25-2026) tabs (recruits have only Record). Record contains portrait, four skills, [voice](#voices-confirmed-december-4-2026), health/recovery date, assigned mech or Unassigned, Deployments, Kills and quarterly salary. Every settled mission counts as a deployment; a hit disabling/destroying an enemy counts as a kill. Both counts persist on memorial cards.

The right porthole opens the hangar: painted repair bay, selected 3D mech, roster strip, specifications and one-to-one pilot assignments. Assigning a warrior from another mech swaps pilots if the selected seat is occupied (Swap warriors), otherwise transfers them and leaves the previous seat empty (Transfer warrior), without confirmation. Assign a living warrior or unassign the current one. Draft columns pair Warriors I/II/III/Sergeants with Light/Medium/Heavy/Assault; drafted mechs start intact and supplied. Later edits and saves preserve assignments, including empty seats.

## Hangar blueprint and storage (confirmed October 31, 2026)

The hangar uses a 1440 × 900 layout; below 1100 pixels its columns narrow, location panels form three columns and the blueprint scrolls.

- **Left column:** Inventory/Market, grouped Energy, Ballistic, Missile, Ammo, Equipment, with item-coloured outlined slot blocks and counts. Market also shows price, system/ratings, stock excluding all pending purchases, and pending purchase total; opening it stocks/rolls over the market. Show No market while in transit / No market on this world where appropriate. Complete mechs use the [Mechs tab](#buying-and-selling-mechs-confirmed-december-3-2026).
- **Funds:** top-right of centre, live cash green if it covers the next projected quarterly bill, red otherwise. Use the bill due now while pending; include charge, debt, accrued transit and salaries, ignoring pending purchases/repairs. Tooltip gives amount and days until due (or due now). Centre the [tonnage warning](#tonnage-and-speed-confirmed-november-29-2026) beside it.
- **Blueprint:** actual model, front-on/cyan over a darkened bay and faint grid; damaged locations amber, destroyed ones hidden. Right-drag rotates 0.5°/pixel, easing to front over 0.3 s on release. A right-click moving at most 5 pixels still returns to the office.
- **Location panels:** positioned over body parts, mech-right on viewer-left. Show 12-pixel front armor, rear torso armor and grey structure bars, with dimmed colours under current/installed or current/maximum text (AR/RR/IS in narrow panels). Armor limit = twice stock structure, head nine stock points; front+rear share that limit. −/+ changes pending installed armor by one stock point, ten with Shift, hidden for destroyed locations. Added armor is intact; removing armor caps current at new installed amount, retaining remaining damage.
- **Critical slots:** six in head/legs, twelve elsewhere; fixed systems, weapons, sinks/jets, then ammo. A multi-slot item is one block; each sink/jet is separate. Weapon colours match hardpoint class. Damaged items amber, destroyed ones red/crossed out; hover gives mass, slots, condition. Stock oversized weapons may span adjacent locations (e.g. King Crab AC/20s).
- **Preview keys:** Space toggles panels even with button focus; reopen with panels visible. Tab cycles still/walk/run/knockdown recovery (fall, prone, rise, stand), regardless of button focus.
- **Right summary:** pilot portrait/name/callsign/skills and assignments; mech name, current/max tonnage, class, role, engine, status; movement in km/h/metres. Tonnage is yellow off-rating, red above the apply limit. Three 30-pixel bars show Armor/Structure current vs stock with full width at tonnage's maximum; red→orange→yellow→green remaining fraction, grey repair deficit, dimmed under text. Cooling = sink output/sec ÷ (all usable weapons at full cadence + running heat 2/10 s); jumping adds none. Show percent, full at 100%, ⚠ above 100%, rates in tooltip. Repair buttons/status follow [repairs](#hangar-repairs-confirmed-november-13-2026).
- **Bottom strip:** chassis, designation/tonnage, gold • for pending changes and · Pool outside lances; Reset, Apply, Back to office, Simulate Deployment at right. Third line names worst damage: Internals Damaged, Systems Damaged (red 3-pixel border), then Armour Damaged (yellow); spent ammo is not damage. Orders replace the line with Under Repair/Repair Queued, retaining damage borders. Selection retains green fill; damage border replaces gold. Text is 12 pixels. [Lance selection](#lances-and-player-slots-confirmed-november-9-2026) controls which group appears.

At establishment, stock one spare per mounted weapon, bin, sink (including engine-held) and jump jet across all company mechs, enough to re-arm/re-sink them; jets are mass-classed. No armor or fixed-system spares. Pre-storage saves initialize once from their mechs; later acquisitions add none.

## Hangar loadouts (confirmed November 1, 2026; installation confirmed November 1, 2026)

A saved owned loadout = stock minus removals plus installations and changed location armor. All combat/readiness/summary calculations use it. Armor weighs 1 t/16 stock points relative to stock and is never stored. Legacy grouped sinks/jets give each separated item the group's condition.

- **Install:** mouse-drag Inventory/Market items to a location's first empty slots; items compact upward on removal. No new cross-location splits (existing stock splits remain). New items are operational, bins full, and obey ordinary condition/readiness rules. Show panels during drag, valid slots green/invalid red with reasons; Escape/right-click cancels only drag, invalid release does nothing. Zero-count lines cannot drag.
- **Restrictions:** location must retain structure and enough slots; weapons need a free class mount and face forward, with a model visual only where supported. Sinks must match single/double type. Jets cannot go in head/arms, must match mass class and cannot exceed stock walking MP. Ammo/sinks otherwise fit anywhere.
- **Market:** dragging creates a price-labelled pending purchase, reserving displayed stock without cash/storage changes; removal/reset/abandon cancels it. Right-click buys one directly into Inventory immediately, Shift buys up to five affordable/remaining; Reset never undoes these purchases.
- **Mount allocation:** each weapon takes one free same-class hardpoint regardless of size/drop slot. Excess stock weapons remain mountless; reinstalling needs a free mount. A nonweapon dropped on a mount covers it even if regular slots remain. Other slots (extra weapon slots, fixed/stock items) use regular space first, then cover Missile→Energy→Ballistic from the bottom. Save explicit drop mounts; recompute other coverage after edits. Free mounts = hardpoints minus weapon use and coverage.
- **Mount display:** empty slots list Ballistic/Energy/Missile first (pale yellow `#e6dc82`, cyan-green `#5fd3b0`, orange-red `#e07a5a`), then —; destroyed locations show none. Empty-slot tooltip names mount, free mounts and install instruction. Covered mounts add one 3-pixel coloured left bar/row plus Covering a … mount; labels remain under drag tint.
- **Remove:** right-click weapons/bins/slotted sinks/jets, freeing all slots including stock splits. Fixed systems and engine-held sinks cannot be removed. Slot right-click never goes back. Tooltip says remove or scrap when destroyed. Removed damaged items become ordinary spares, destroyed items scrap, bins full; installations consume storage. All installed bins refill free after battle. Location/Inventory/Market bin labels show full-load shots (e.g. AC/10 Ammo (10), tooltip 10 shots).
- **Mass/cooling/jump:** stock mass is exactly rated; subtract removed/add installed mass. Each sink adds/removes its cooling, each jet one MP. First ten sinks weigh zero, others 1 t single/double: count engine sinks (`floor(rating/25)`) first, then slotted stock before installed in mount order. Removing one can make a later sink free. Atlas 300 has 12 internal (10 free) plus 8 weighted slotted; Flea's 4 internal+6 slotted are free; Blackjack 7 internal+first 3 slotted free. Engine slot shows internal HS count/free-vs-weighted tooltip; free slotted rows read Heat Sink (free), lighter blue `#a9d8f2`, with free/1 t tooltips.
- **Weapon tooltips:** shared `DefinitionText.WeaponStats`/`WeaponDetails` lines show mass/slots, damage/heat, effective min–max metres and ammo kind/none in Inventory, Market, installed slots, roster Weapons and salvage. [Tonnage limits](#tonnage-and-speed-confirmed-november-29-2026) apply; no usable weapon means not operational.
- **Pending state:** independent per mech, gold • on buttons, reflected in panels/summary/tonnage/model mounts/storage. Available storage includes selected mech's own removals (reusable within its refit), excludes every mech's claimed spares, and excludes other mechs' removals until their refits complete. Removing a pending installation releases it immediately.
- **Apply/Reset:** enabled only with selected-mech changes. Apply orders a [refit](#refits-confirmed-november-21-2026), pays purchases immediately and marks campaign dirty without saving; old loadout remains until completion. Tooltip lists work/days/start-or-queue and purchases. Refuse insufficient cash/stock with explicit reasons, including co-op races. Reset drops changes/purchases free.
- **Suspect items:** weapons without any compatible bin and bins without any matching weapon show yellow ⚠ regardless of damage/location, with reason; Apply asks before accepting them.
- **Leave:** office Back/Escape/right-click warns with count of mechs holding changes, Stay in hangar / Abandon changes and leave. Personnel inspection and practice do not warn; practice uses pending loadouts and preserves them on return.

### Tonnage and speed (confirmed November 29, 2026)

Current loadout mass changes only through refits: damage, lost items and spent ammunition do not lighten it. Stock enemies and salvage start exactly at rated tonnage.

- Walk km/h = 10 × engine rating ÷ (current tons + overtonnage), or ÷ current tons below rating, with effective mass at least 80% of rated tonnage. Engine rating = stock walk MP × rated tons. Run, acceleration and turning follow [combat tuning](combat-tuning.md#space-and-time). A 160-rated Locust walks 80 km/h at 20 t, 66.7 at 22 t, 88.9 at 18 t.
- Undertonnage is unlimited, but speed bonus caps at +25% (20% under), and run at 150 km/h. Apply allows up to 20% over; heavier pending loadouts may be simulated but not applied.
- Other rules use rated tonnage/stock walk MP: jumping and its MP limit, detection, knockdowns, armor, jet class, repairs, salvage and AI.
- Off-rating loadouts show yellow ⚠ Over/Under Tonnage above the blueprint and matching tonnage text, red above +20%. Tooltip gives tons/percent difference, changed vs normal walk speed and any limit; below 0.5% reads less than 1%. Disabled Apply names the maximum allowed mass. No confirmation is required.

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

Generate draft/recruit pilots as needed, saving full records, never catalog IDs. Pre-November-24 catalog-pilot saves and pre-gender/voice saves no longer load.

- **Identity:** randomly choose unused among 120 portraits, avoiding living/memorial rosters, all hiring lists and all drafts across players; repeat only after exhaustion. Portrait gender (man/woman/either, three androgynous) determines saved gender, random for either. Draw gendered first name, surname and callsign from 1,000 each in `Data/pilots.json`, avoiding used full names/callsigns while possible. Assign random gender-matching [voice](#voices-confirmed-december-4-2026).
- **Budget:** start 3 points, add one per successful .83 roll until failure or 40. Skills start Untrained 7; successive improvements cost 1/2/3/4/5 (cumulative Green 1, Regular 3, Veteran 6, Elite 10, Legendary 15). Pick skills initially equally, multiply a raised skill's selection weight by ⅔, exclude Legendary. Stop if selected raise exceeds remaining points or all max; discard leftovers. Untrained skills may remain.
- **Rank:** spent points, not remaining budget: Private ≤3, PFC 4–7, Corporal 8–17, Sergeant 18–31, Lieutenant 32–49, Captain ≥50. These replace skill-label ranks. Recruit distribution ~22%/42%/31%/5%/.4% through Lieutenant; no specialties.
- **Draft pools:** begin at rank minimum, cap at maximum (PFC 4–7, Corporal 8–17, Sergeant 18–31). Purchasing may stop below advertised rank (~7%/8%/13% respectively). Cards show rank/word skills, never points.

## Skill growth (confirmed November 24, 2026)

After every settled mission, deployed surviving company pilots (including injured/ejected/captured) roll skill gain checks regardless of outcome; never practice, dead or enemy pilots. A 1d6 succeeds below the skill rating; Legendary checks are lost. Bank at most one success/skill/mission, though multiple checks may roll. Thresholds from Untrained/Green/Regular/Veteran/Elite are 2/3/4/5/6 successes; advance then reset to zero.

- **Guaranteed check:** draw one skill by weighted use lottery. Gunnery: hits (salvo once). Piloting: checks and each 100 m travelled while side identifies an enemy. Sensors: first side identification and each 10 s solely identifying a friendly's aim target. Grit: nerve results ≥12. Weight each by inverse average mission frequency, split two-use skills equally; no use draws all four equally. [Tuning](combat-tuning.md#skill-gain-lottery) records measured weights; revisit when adding checks.
- **Extra checks:** Gunnery per kill; Piloting per passed check and leading a Take and Hold advance; Sensors per first-identified enemy later defeated; Grit per Panicked hold-on and once for finishing fighting/extracted after Stressed or worse.
- **Effects/display:** rank/salary follow gained points next quarter. Outcome shows progress/advancement only, no failures. Active roster/hangar skill bars show banked/threshold tooltip; none for Legendary, draft, hiring, memorial or combat cards.
- **Persistence/co-op:** save banked successes (legacy starts zero); leader rolls, battle state carries use, summaries agree.

## Service history (confirmed November 25, 2026)

Each company pilot retains dated career events, including in memoriam; dismissal removes the record. Only the rolodex History tab shows it, newest first, date plus one sentence, scrollable without filters/icons. Retain tab while flipping active/memorial cards; recruits have Record only.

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

Report data preserves kill enemy/weapon/manner, death cause, ejection during CT loss, mech destruction and other injury causes. Save entry kind and names captured at the time, formatting sentences on display; also save previous deployment's mech/lance. Legacy histories start empty with No service record before <first-load date> (e.g. 25 NOV 3025), never backfill. Leader records on settlement; all clients see identical histories.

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

<a id="movement-readouts-confirmed-november-11-2026"></a>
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

The phone flashes silently for unseen offers; opening marks all seen. Selection/seen state persist. The centred dispatch terminal reaches 1320 × 820 and compacts to 900 × 500.

- **Standing bar:** faction-coloured/emblemed cards with Tier Score and −100…+100 gauge; selected employer gold, opponent crimson.
- **Feed:** pin Current Mission above Available Offers. Filter All/Raid/Defense/Patrol/Hold; sort oldest (default), payment, total value, travel or peak relative threat without mutating board order. Cards show kind edge/tag, title, sides/emblems, Active/Negotiating/Closed badge, payment, salvage, days, threat.
- **Dossier:** no scroll at 1440 × 900, compact scroll with pinned actions. Header shows emblems/standings/base victory stakes; briefing/objective shows group/wave structure. Compensation shows payment/picks/insurance, proportional split, initial vs standing terms and disposition/patience. Opposition uses seven-segment [relative strength](#relative-strength-confirmed-december-1-2026) without revealing units/ranks/tonnage, beside biome/ambient/cooling/owner. Transit/schedule pairs location/route/days/cost/deadline with interactive sector radar (DropShip, nearby network, leg-day route, target, clickable board-offer pins).

One active single-mission contract; negotiate to accept, return to office, and confirm abandonment before taking another. [Quick Launch](#quick-launch-confirmed-november-9-2026) currently bypasses travel.

**Negotiation UI** (mechanics in [negotiation.md](negotiation.md)): Negotiate Terms opens an HPG console up to 1120 px wide, no scroll down to 900 × 500. Disable while holding a mission or after walking away; show Negotiating/Negotiations broken off and standing/initial terms as applicable.

- Header: employer accent, live/round/exhausted/broken/following status, kind/system/title, sides/emblems/standing, Back to offers.
- Term cards: gold payment, jade salvage, steel-blue insurance; initial/standing/proposed, range track/delta. C-bill steppers ±10k/±100k (Shift on fine step =100k), salvage ±1/±2; card wheel steps too. Changed money aligns to 10,000 (292,000→300,000/290,000), lower bound zero.
- Package Value: synchronized initial/standing/proposed split bars and initial hairline; Even Trades Pay→+1 Salv, Salv→+Pay, Ins→Pay, Pay→Ins restructure on the 10k grid at no extra demand (Certain). Reset restores standing.
- Liaison/risk: emblem/standing/proposal count, animated waveform, faction-voiced state quote, patience word/six-band meter; proposal class No Changes/Concession/Even Trade/Demand, acceptance/patience words and six-band meters, exhaustion warning; last result Accepted/Refused/None, value gained, flash and round ledger.
- Propose Terms stays open/reset to new standing; Walk Away confirms/returns; Accept Mission takes standing, never an unsubmitted proposal. Back/Escape/right-click pauses negotiation and returns. Accepting while other talks remain, or advancing time with open talks, confirms first.
- Only leader negotiates; others follow read-only with synced ledger, closing if the offer leaves.

**Board generation:** ten offers oldest first. Daily, even in transit/with an accepted mission, 50% chance removes the oldest (at most one), then refill to ten. Acceptance leaves nine until next day and protects the accepted mission; abandonment removes it permanently. No expiry dates, only posted dates. New offers are unseen/flash phone, never stop time.

**Offer fields:**

- Kind drawn first, 25% each Raid/Defense/Patrol/Take and Hold, then compatible [sides](#reputation-confirmed-november-5-2026). Names/briefings follow kind and system, name employer; raid/defense defeat defenders/attackers, patrol visits then extracts, Take and Hold captures then holds against waves.
- Fixed location within three jumps when posted (from current destination in transit), compatible with sides, plus its biome.
- Fixed opposition filled to [challenge rating](#challenge-rating-confirmed-november-13-2026): stock mechs with Light/Medium/Heavy/Assault weights 40/35/18/7 (lighter patrol odds), unnamed challenge-generated pilots. Briefings reveal only relative strength.
- Deadline = estimated travel (finish current jump first) +14 days after acceptance, fixed to a date on acceptance. It stops time but missing it currently has no effect.
- Reward budget = enemy tonnage weighted by pilot rank (Private .6, PFC .7, Corporal .8, Sergeant 1, Lieutenant 1.25, Captain 1.5) ×4,000 C-bills ±20%. Allocate at least 40% to payment, remainder randomly salvage/insurance. Salvage share ÷50,000 rounded, 0–12 picks; money terms round to 1,000. Negotiation changes terms; [settlement](#salvage-and-insurance-confirmed-november-17-2026) pays payment/covered damage.

`MissionTuning` owns numbers. Saved RNG state reproduces offers/removals after reload. Pre-v8 saves receive a new board and lose accepted missions; pre-kind raid flags migrate to Raid/Defense with opposition intact.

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

Practice battle entry, enemy generation and isolation are specified in [combat design](combat-design.md#simulation-entry-and-battlefield-setup); [Quick Launch](#quick-launch-confirmed-november-9-2026) applies mission consequences.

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

A company has one fixed lance per player slot (one in solo); each holds up to four mechs. Others are reserves. Pre-lance saves put their first four mechs in one lance. Only the player's own lance appears in force selection; reserves never deploy.

Hangar lance controls Move to reserves / Add to Lance 1 retain the pilot and disable adding to a full lance. The bottom-left group list shows each lance with player/count (*Lance 2 · Sam · 3/4*), then Reserves; empty groups are disabled. Below 1100 pixels the list moves to the foot of the left column. Open on the player's lance, or first nonempty group; switching selects its first mech, while moving the selected mech follows it to its new group.

Every campaign edit is a command from a player slot. [ADR 0003](adr/0003-cooperative-multiplayer.md#roles-and-ownership) defines leader powers and ownership. Any player recruits; dismissal requires an unassigned warrior or control of their mech. Transfers require control of both mechs, and a player may add only to their own lance.

## Co-op sessions (confirmed November 9, 2026)

[ADR 0003](adr/0003-cooperative-multiplayer.md) defines authority, protocol and shared resources.

- **Host Co-op:** name, UDP port (default 24525), new company for 2–8 players or Choose Save from co-op saves. Disable resume without saves; saved players determine seats. The lobby grows to eight seats and enables Start Campaign only when all are filled. Player counts require enough pilot candidates.
- **Addresses/UPnP:** hosting form/lobby show local addresses and the router-reported internet address with port, plus Copy address. Ask only the router (about 2 s), once per run, retrying on the next visit after failure; show asking/failure guidance. Opening the lobby requests UDP forwarding; report opening/success/failure and advise manual forwarding when needed. Leaving removes it; a crash may leave it behind.
- **Join Co-op:** enter name/address/port, then Take seat. Reject full games or mismatched builds with a reason and both versions on mismatch. Export versions match across platforms; development builds match only themselves. Resumed seats show saved names until claimed.
- **Draft:** simultaneous, one lance/player. Leader names the company; others see Draft your lance. Confirm Lance locks choices until everyone confirms; establish paired assignments and enter the office together.
- **Sync:** leader applies/validates commands; refusals show Not possible. Broadcast changing campaign at most 5 Hz, retaining pending hangar changes that remain valid. Players browse independently. Other lances are read-only.
- **Leader-only UI:** Snooze explains ownership; events remain readable. Accept/Abandon disabled; the phone follows the board. If the viewed offer leaves, show Offer withdrawn with its name and return/focus the first offer on Back to offers; other removals simply redraw. Nonleaders cannot plot/embark/cancel travel or save/load. Bills show Waiting for leader and close on resolution; events reach everyone.
- **Saves:** leader saves co-op slots with player names. Loading mid-game confirms, ends the session and reopens the host lobby with the same name/port and loaded seats; show Ending the previous game… until notifications finish. Others rejoin. Local simulated deployments remain available on each player's own lance.
- **Leaving/reconnecting:** see [Co-op disconnects](#co-op-disconnects-confirmed-november-9-2026). Leaving via main menu/draft confirms; the leader leaving ends the game for everyone.

## Co-op missions (confirmed November 9, 2026)

- Scale the mission board to all lance mechs; regenerate it when the company forms. Reward follows opposition difficulty.
- Only the leader may Quick Launch, requiring an accepted mission, no bill due and every player connected (plus normal launch checks). Pull everyone through the hangar into force selection. Each chooses 1–4 own-lance mechs and Ready locks them until Not Ready; show everyone's readiness. Only the leader controls terrain seed/Back to hangar (closes for all), and launches once the others are ready.
- Hold campaign commands until results close. Only the leader withdraws, chooses salvage and settles; everyone sees the same results/settlement and returns to the hangar when the leader continues (others see Waiting for leader).
- Autosave on the leader at launch and settlement to the session's resumed/last-saved co-op slot, retaining its name; new sessions create a company-named slot on first autosave.
- Disconnecting in force selection clears readiness; in battle it pauses. A returning player retakes their seat and rejoins the current selection/battle. See [combat sync](combat-design.md#co-op-battles-confirmed-november-9-2026) and [disconnects](#co-op-disconnects-confirmed-november-9-2026).

## Co-op disconnects (confirmed November 9, 2026)

Quitting, window close and connection loss all count; detect a dropped connection within ten seconds.

- Outside missions, tell everyone and block time/launch until reconnection; other actions stay available.
- Force selection/battle shows Waiting for <player> to reconnect…; a missing player pauses battle.
- Leader's Stop Waiting confirms and ends the session for all. Resume the mission-start autosave via Host Co-op to retry; tell others why the game ended.
- Rejoin reconnects to the same leader/name and retakes the seat when free, restoring the current campaign/selection/battle. Join Co-op/Take seat also works.
- Leader departure returns others to the main menu with The leader left the game; connection failure instead says The connection to the leader was lost. Neither offers Rejoin nor retains a local campaign copy.
