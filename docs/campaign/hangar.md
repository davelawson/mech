# Hangar

Behavior owner for this topic. Related: [Hangar UI](../ui/hangar.md).

## Hangar blueprint and storage

At establishment, stock one spare per mounted weapon, bin, sink (including engine-held) and jump jet across all company mechs, enough to re-arm/re-sink them; jets are mass-classed. No armor or fixed-system spares. Later acquisitions add none.

## Hangar loadouts

A saved owned loadout = stock minus removals plus installations and changed location armor. All combat/readiness/summary calculations use it. Armor weighs 1 t/16 stock points relative to stock and is never stored.

- **Install:** mouse-drag Inventory/Market items to a location's first empty slots; items compact upward on removal. No new cross-location splits (existing stock splits remain). New items are operational, bins full, and obey ordinary condition/readiness rules. Show panels during drag, valid slots green/invalid red with reasons; Escape/right-click cancels only drag, invalid release does nothing. Zero-count lines cannot drag.

- **Restrictions:** location must retain structure and enough slots; weapons need a free class mount and face forward, with a model visual only where supported. Sinks must match single/double type. Jets cannot go in head/arms, must match mass class and cannot exceed stock walking MP. Ammo/sinks otherwise fit anywhere.

- **Market:** dragging creates a price-labelled pending purchase, reserving displayed stock without cash/storage changes; removal/reset/abandon cancels it. Right-click buys one directly into Inventory immediately, Shift buys up to five affordable/remaining; Reset never undoes these purchases.

- **Mount allocation:** each weapon takes one free same-class hardpoint regardless of size/drop slot. Excess stock weapons remain mountless; reinstalling needs a free mount. A nonweapon dropped on a mount covers it even if regular slots remain. Other slots (extra weapon slots, fixed/stock items) use regular space first, then cover Missile→Energy→Ballistic from the bottom. Save explicit drop mounts; recompute other coverage after edits. Free mounts = hardpoints minus weapon use and coverage.

- **Remove:** right-click weapons/bins/slotted sinks/jets, freeing all slots including stock splits. Fixed systems and engine-held sinks cannot be removed. Slot right-click never goes back. Tooltip says remove or scrap when destroyed. Removed damaged items become ordinary spares, destroyed items scrap, bins full; installations consume storage. All installed bins refill free after battle. Location/Inventory/Market bin labels show full-load shots (e.g. AC/10 Ammo (10), tooltip 10 shots).

- **Mass/cooling/jump:** stock mass is exactly rated; subtract removed/add installed mass. Each sink adds/removes its cooling, each jet one MP. First ten sinks weigh zero, others 1 t single/double: count engine sinks (`floor(rating/25)`) first, then slotted stock before installed in mount order. Removing one can make a later sink free. Atlas 300 has 12 internal (10 free) plus 8 weighted slotted; Flea's 4 internal+6 slotted are free; Blackjack 7 internal+first 3 slotted free. Engine slot shows internal HS count/free-vs-weighted tooltip; free slotted rows read Heat Sink (free), lighter blue `#a9d8f2`, with free/1 t tooltips.

- **Pending state:** independent per mech, gold • on buttons, reflected in panels/summary/tonnage/model mounts/storage. Available storage includes selected mech's own removals (reusable within its refit), excludes every mech's claimed spares, and excludes other mechs' removals until their refits complete. Removing a pending installation releases it immediately.

- **Apply/Reset:** enabled only with selected-mech changes. Apply orders a [refit](#refits), pays purchases immediately and marks campaign dirty without saving; old loadout remains until completion. Tooltip lists work/days/start-or-queue and purchases. Refuse insufficient cash/stock with explicit reasons, including co-op races. Reset drops changes/purchases free.

- **Suspect items:** weapons without any compatible bin and bins without any matching weapon show yellow ⚠ regardless of damage/location, with reason; Apply asks before accepting them.

## Tonnage and speed

Current loadout mass changes only through refits: damage, lost items and spent ammunition do not lighten it. Stock enemies and salvage start exactly at rated tonnage.

- Walk km/h = 10 × engine rating ÷ (current tons + overtonnage), or ÷ current tons below rating, with effective mass at least 80% of rated tonnage. Engine rating = stock walk MP × rated tons. Run, acceleration and turning follow [combat tuning](../tuning/space.md#space-and-time). A 160-rated Locust walks 80 km/h at 20 t, 66.7 at 22 t, 88.9 at 18 t.

- Undertonnage is unlimited, but speed bonus caps at +25% (20% under), and run at 150 km/h. Apply allows up to 20% over; heavier pending loadouts may be simulated but not applied.

- Other rules use rated tonnage/stock walk MP: jumping and its MP limit, detection, knockdowns, armor, jet class, repairs, salvage and AI.

## Hangar repairs

Assembly Line discounts the quoted days for a repair or refit when the most recently ordered outstanding job uses the same chassis. The game halves the days, rounds down and keeps a one-day minimum. Cost and parts are unchanged. The duration is fixed when ordered.

A destroyed enemy mech claimed through [Wreck Reclamation](settlement.md#salvage-and-insurance) adds 10,000 C-bills per rated ton to its first Repair All order. The quote lists this charge separately. The fee is due until the order starts in a bay, even if the specialist leaves. Canceling paid work and reordering never charges the fee twice. Armor repairs and refits leave the fee untouched.

Two buttons in the hangar summary, beneath the condition bars, order a repair of the selected mech:

- **Repair Armor** restores front and rear armor to the installed amount on every location that still has structure. A destroyed location needs **Repair All**.

- **Repair All** restores armor and internal structure everywhere, repairs every damaged item, and replaces every destroyed weapon, ammunition bin, heat sink and jump jet with a spare from Inventory, refilling the bins. Engines, gyros, actuators and cockpit systems are always repaired in place and never need parts.

**Damage levels.** Each item records the hits it has taken from [critical hits](../combat/damage.md#critical-hits): one for a damaged weapon or double heat sink, and one per damage level for a critical system, up to its maximum. An item lost with its location counts as fully hit: every critical slot of a weapon, bin, heat sink or jump jet, or every damage level of a critical system. Hangar slot tooltips and the roster read *Damaged*, *Critically damaged* (a critical system at its maximum level) or *Destroyed*, with a critical system's level count ("Damaged 1/3").

**Parts.** Destroyed weapons, bins, heat sinks and jump jets each take one matching spare from Inventory; spares claimed by any mech's pending loadout changes are not available. The parts leave storage when the order is placed and return to it if the order is cancelled, whether queued or started. A destroyed item with no spare is left destroyed and out of the days and cost; the tooltip lists it under *Missing parts*. When missing parts are all that is left to repair, Repair All is disabled with that list.

**Time and price.** The order's days and cost are fixed when it is placed. The numbers live in `RepairTuning` and are placeholders for tuning; repair times were tripled on November 21, 2026.

| Work | Time | Price |
| --- | --- | --- |
| Armor (16 stock points a ton) | ¾ day per ton | 10,000 C-bills a ton |
| Internal structure (a tenth of rated tonnage when whole) | 3 days per ton | 40,000 C-bills a ton |
| Damaged weapon, bin, heat sink or jump jet | 1½ days per hit slot | hit slots ÷ its slots × its [base price](markets.md#equipment-markets) |
| Destroyed weapon, bin, heat sink or jump jet (with a spare) | 1½ days per slot it takes | 10,000 C-bills per slot it takes |
| Engine (3 levels at most) | 3 days per level | rating ÷ 400 × 100,000 C-bills per level |
| Gyro (2 levels at most) | 3 days per level | tonnage ÷ 100 × 50,000 C-bills per level |
| Cockpit (1 level) | 1½ days per level | 30,000 C-bills per level |
| Sensors (2 levels) | 1½ days per level | 20,000 C-bills per level |
| Life Support (1 level) | 1½ days per level | 15,000 C-bills per level |
| Hip (1 level) | 1½ days per level | 20,000 C-bills per level |
| Shoulder (1 level) | 1½ days per level | 15,000 C-bills per level |
| Other actuators (1 level) | 1½ days per level | 10,000 C-bills per level |

**Bays.** Four repair bays work at once, one per mech hangar. Orders beyond four queue, first ordered first served. A bay takes an order on the day it is placed or the day a bay frees, and the order is paid for then; a queued order the company cannot afford waits until it can, holding up those behind it. An order can only be placed while its cost is affordable, the mech has no other order and no pending loadout changes, and the mech is in the player's lance or the reserves.

**Cancelling.** A queued order cancels at once at no cost. Cancelling work already started asks first: the payment is forfeited and the damage stays. Either way its parts return to Inventory. Either way the next queued order may take the bay.

**Completion.** On the completion date the mech is restored, a *Repair complete · <mech>* event stops the calendar like other events, and the freed bay takes the next queued order that day. Orders are saved with their mechs.

## Refits

Changing a mech's loadout takes bay time. **Apply** in the hangar places a **refit order**: the mech keeps its current loadout until the refit completes, then changes to the new one. Refits and repairs share the four repair bays and one queue, first ordered first served, and a mech holds one order at a time. A refit order can only be placed while the mech has no other order and the pending changes are at most 20% over tonnage, affordable and in stock.

| Work | Time |
| --- | --- |
| Installing a weapon, bin, heat sink or jump jet | 1½ days per slot it takes |
| Removing one | ¾ day per slot it takes |
| Armor put on or taken off, front or rear | ¾ day per ton |

The total rounds up to whole days, at least one. The numbers live in `RefitTuning` and are placeholders for tuning. There is no labor charge: a refit costs nothing beyond its purchases, which are paid for when Apply is pressed and join Inventory, so a refit never waits on cash. The spares it installs, bought or already stored, are reserved from Inventory when it is ordered, except spares taken from Inventory that items of the same kind the refit takes out can replace: moving a weapon to another location needs no spare. Bought items are always reserved.

While ordered the mech shows *Refitting · completes 14 JAN 3025* or *Refit queued*, with **Cancel Refit**; its roster button reads *Refitting* or *Refit Queued*. Cancelling a refit, queued or started, is free and asks nothing: the reserved spares return to Inventory, bought items stay there, and the mech keeps its old loadout. On the completion date the new loadout is fitted (items taken out join Inventory, destroyed ones are scrapped, as before), and a *Refit complete · <mech>* event stops the calendar.

Save compatibility: [migration reference](../migrations/saves.md#roster-and-loadouts); read only when working on older saves.
