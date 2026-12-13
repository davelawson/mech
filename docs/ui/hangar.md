# Hangar

Presentation contract.

## Roster and initial draft interface

The right porthole opens the hangar: painted repair bay, selected 3D mech, roster strip, specifications and one-to-one pilot assignments. Assigning a warrior from another mech swaps pilots if the selected seat is occupied (Swap warriors), otherwise transfers them and leaves the previous seat empty (Transfer warrior), without confirmation. Assign a living warrior or unassign the current one. Draft columns pair Warriors I/II/III/Sergeants with Light/Medium/Heavy/Assault; drafted mechs start intact and supplied. Later edits and saves preserve assignments, including empty seats.

## Hangar blueprint and storage

The hangar uses a 1440 × 900 layout; below 1100 pixels its columns narrow, location panels form three columns and the blueprint scrolls.

- **Left column:** Inventory/Market, grouped Energy, Ballistic, Missile, Ammo, Equipment, with item-coloured outlined slot blocks and counts. Market also shows price, system/ratings, stock excluding all pending purchases, and pending purchase total; opening it stocks/rolls over the market. Show No market while in transit / No market on this world where appropriate. Complete mechs use the [Mechs tab](../campaign/markets.md#buying-and-selling-mechs).

- **Funds:** top-right of centre, live cash green if it covers the next projected quarterly bill, red otherwise. Use the bill due now while pending; include charge, debt, accrued transit and salaries, ignoring pending purchases/repairs. Tooltip gives amount and days until due (or due now). Centre the [tonnage warning](../campaign/hangar.md#tonnage-and-speed) beside it.

- **Blueprint:** actual model, front-on/cyan over a darkened bay and faint grid; damaged locations amber, destroyed ones hidden. Right-drag rotates 0.5°/pixel, easing to front over 0.3 s on release. A right-click moving at most 5 pixels still returns to the office.

- **Location panels:** positioned over body parts, mech-right on viewer-left. Show 12-pixel front armor, rear torso armor and grey structure bars, with dimmed colours under current/installed or current/maximum text (AR/RR/IS in narrow panels). Armor limit = twice stock structure, head nine stock points; front+rear share that limit. −/+ changes pending installed armor by one stock point, ten with Shift, hidden for destroyed locations. Added armor is intact; removing armor caps current at new installed amount, retaining remaining damage.

- **Critical slots:** six in head/legs, twelve elsewhere; fixed systems, weapons, sinks/jets, then ammo. A multi-slot item is one block; each sink/jet is separate. Weapon colours match hardpoint class. Damaged items amber, destroyed ones red/crossed out; hover gives mass, slots, condition. Stock oversized weapons may span adjacent locations (e.g. King Crab AC/20s).

- **Preview keys:** Space toggles panels even with button focus; reopen with panels visible. Tab cycles still/walk/run/knockdown recovery (fall, prone, rise, stand), regardless of button focus.

- **Right summary:** pilot portrait/name/callsign/skills and assignments; mech name, current/max tonnage, class, role, engine, status; movement in km/h/metres. Tonnage is yellow off-rating, red above the apply limit. Three 30-pixel bars show Armor/Structure current vs stock with full width at tonnage's maximum; red→orange→yellow→green remaining fraction, grey repair deficit, dimmed under text. Cooling = sink output/sec ÷ (all usable weapons at full cadence + running heat 2/10 s); jumping adds none. Show percent, full at 100%, ⚠ above 100%, rates in tooltip. With Thermodynamics, owned mechs show cold sink output and the tooltip also gives output at Hot. Repair buttons/status follow [repairs](../campaign/hangar.md#hangar-repairs).

- **Bottom strip:** chassis, designation/tonnage, gold • for pending changes and · Pool outside lances; Reset, Apply, Back to office, Simulate Deployment at right. Third line names worst damage: Internals Damaged, Systems Damaged (red 3-pixel border), then Armour Damaged (yellow); spent ammo is not damage. Orders replace the line with Under Repair/Repair Queued, retaining damage borders. Selection retains green fill; damage border replaces gold. Text is 12 pixels. [Lance selection](../campaign/co-op.md#lances-and-player-slots) controls which group appears.

## Hangar loadouts

- **Mount display:** empty slots list Ballistic/Energy/Missile first (pale yellow `#e6dc82`, cyan-green `#5fd3b0`, orange-red `#e07a5a`), then —; destroyed locations show none. Empty-slot tooltip names mount, free mounts and install instruction. Covered mounts add one 3-pixel coloured left bar/row plus Covering a … mount; labels remain under drag tint.

- **Weapon tooltips:** shared `DefinitionText.WeaponStats`/`WeaponDetails` lines show mass/slots, damage/heat, effective min–max metres and ammo kind/none in Inventory, Market, installed slots, roster Weapons and salvage. [Tonnage limits](../campaign/hangar.md#tonnage-and-speed) apply; no usable weapon means not operational.

- **Leave:** office Back/Escape/right-click warns with count of mechs holding changes, Stay in hangar / Abandon changes and leave. Personnel inspection and practice do not warn; practice uses pending loadouts and preserves them on return.

## Hangar repairs

The engine rating is read from the engine's name. The total time rounds up to whole days, at least one. The Repair All tooltip lists the work line by line (*Armor 3.4 t*, *Structure 1.2 t*, *Fusion Engine · 3 levels*, *PPC · 2 of 3 slots*, *AC/10 · replaced*, *Parts used: AC/10 ×1*, *Missing parts: AC/20 ×1*) above the days and C-bills.

**While ordered.** The mech cannot deploy (Quick Launch and Simulate Deployment list it as *Under repair* or *Repair queued*, or for a refit *Being refitted* or *Refit queued*) and its loadout cannot change. Pilot and lance changes are still allowed. The summary shows *Under repair · completes 14 JAN 3025*, or the order's place in the queue, with **Cancel Repair**.

## Lances and player slots

Hangar lance controls Move to reserves / Add to Lance 1 retain the pilot and disable adding to a full lance. The bottom-left group list shows each lance with player/count (*Lance 2 · Sam · 3/4*), then Reserves; empty groups are disabled. Below 1100 pixels the list moves to the foot of the left column. Open on the player's lance, or first nonempty group; switching selects its first mech, while moving the selected mech follows it to its new group.

## Equipment markets

<a id="movement-readouts-confirmed-november-11-2026"></a>
**Movement readouts** (confirmed November 11, 2026). Screens never show movement points. Walk and run show as km/h at 10 km/h per MP, the combat movement rate, run being 1.5 × walk, and jump as its range in metres (45 m per jump MP); a mech without jump jets shows no jump. The hangar lists them one per line, the roster's overview on one line ("Walk 40 km/h  ·  Run 60 km/h  ·  Jump 120 m"), and draft cards in compact form ("40/60 km/h · J 120 m", jump abbreviated to fit the card; its tooltip and record spell it out). Owned mechs show their refitted values and draft candidates stock ones. `CombatRules.MovementSummary` and `CompactMovement` produce all of them.

Roster art includes a maintenance-bay background, original warrior portraits, and 3D model previews for draft candidates. Unit detail includes classic stock 3025 loadouts, front/rear armor and internal structure by location, component condition, weapons and ammunition, movement and heat information.

## Buying and selling mechs

**Selling.** The hangar summary's **Sell Mech · 1,234,000 C-bills** button, under the repair buttons, sells the selected mech; its tooltip gives just the price, or why it cannot be sold: *Another player's lance*, *Mechs can only be sold in orbit*, *No buyers on this world* (an uninhabited one).

- **Confirmation.** Selling always asks first, titled *Sell Atlas AS7-D for 1,234,000 C-bills?*. The body works the price out (*Value 9,626,000 × 60% = 5,775,600*, *Repairs 343,000 × 2 = −686,000*, *Scrap floor 962,600 (10% of value)* when it applies, and *After Repair All: 5,775,600* for a damaged mech), then says what else the sale does: the MechWarrior unassigned, a repair or refit cancelled, unapplied loadout changes discarded, and that everything installed goes with the mech and the sale cannot be undone. **Cancel** or **Sell Mech**.

- **Lines.** Above the lines the tab names the market and its capacity (*Galatea mech market · 1 mech*, then *Developing*). Lines are grouped under LIGHT, MEDIUM, HEAVY and ASSAULT, lightest first, each reading *Locust LCT-1V · 20 t* over its price; hovering gives its class, role and speeds. In transit the tab says "No mech market while in transit", on an uninhabited world "No mech market on this world", on a Backwater world "No mechs are sold on this world", and when the market is bought out "No mechs for sale".

- **Viewing.** Clicking a line shows that mech, new and in its stock loadout, read-only in the bay: the blueprint, location panels (without armor buttons), tonnage, class, speeds and the condition bars, with *For sale · new · price* as its status. The pilot, lance, repair and sale controls give way to **Buy · 1,512,400 C-bills**; Apply and Reset are disabled and nothing can be installed or removed. Clicking a roster button, choosing a lance, or leaving the Mechs tab returns to the selected owned mech.

## Tonnage warning

- Off-rating loadouts show yellow ⚠ Over/Under Tonnage above the blueprint and matching tonnage text, red above +20%. Tooltip gives tons/percent difference, changed vs normal walk speed and any limit; below 0.5% reads less than 1%. Disabled Apply names the maximum allowed mass. No confirmation is required.
