# Markets

Behavior owner for this topic. Related: [Hangar UI](../ui/hangar.md).

## Equipment markets

[Quartermasters](../../specialists.md#quartermaster) with Wholesale Agreements give 10% off each group of two or more identical items bought together for storage or in one refit. Repairs and insurance retain base prices. Speculator forecasts tomorrow’s stock from a copy of the current market using tomorrow’s rollover seed. Gold rows flag expected sellouts, assuming no more purchases.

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

**Saves and co-op.** Markets that have been viewed are saved in the campaign with their stock and date, and stock is drawn from a saved seed. Markets are shared by every player: any player opening the Market tab asks the leader to bring that market up to date, and the result reaches everyone with the campaign.

## Buying and selling mechs

Complete BattleMechs are bought and sold in the hangar while the DropShip orbits an inhabited world.

**Value.** A mech's value is its canon construction cost for its installed loadout. Its fixed parts are priced by the BattleTech construction rules: cockpit 200,000; life support 50,000; sensors, musculature and internal structure 2,000, 2,000 and 400 per ton of rated tonnage; actuators per ton (upper arm 100, lower arm 50, hand 80, upper leg 150, lower leg 80, foot 120); the engine 5,000 × rating × tonnage ÷ 75; the gyro 300,000 per ton (the rating ÷ 100, rounded up); and armor 10,000 per installed ton. Weapons, ammunition bins, jump jets and heat sinks beyond the free ten are priced at their [market base prices](#equipment-markets). The total is multiplied by (1 + tonnage ÷ 100), so stock prices match canon: a Locust LCT-1V is worth 1,512,400 C-bills and an Atlas AS7-D 9,626,000. Refits change the value. The numbers live in `MechValueTuning`.

- **Price.** 60% of the value, less twice the cost of a full repair, but never below a scrap floor of 10% of the value. The repair cost is what Repair All would cost with every destroyed weapon, bin, heat sink and jump jet priced at market price plus installation, whether or not storage holds a spare, as [insurance](settlement.md#salvage-and-insurance) prices them; spent ammunition does not count. So repairing a mech before selling it always pays when a bay is free, and a wreck fetches its scrap floor.

- **What goes.** The mech leaves the game with everything installed on it, and never joins the mech market. Its MechWarrior is unassigned and stays with the company. Its unapplied loadout changes and pending purchases are discarded. A repair or refit order is cancelled as **Cancel Repair** would: queued orders cost nothing, a started repair's payment is forfeited, and parts and reserved spares return to Inventory.

- Selling the last deployable mech, or every mech, is allowed. A company with no mechs opens the hangar on the **Mechs** tab with an empty bay (*No BattleMechs*), and Quick Launch and Simulate Deployment are disabled.

**Mech markets.** Every inhabited system has a mech market, shown on the hangar's third left-column tab, **Mechs**.

- **Count.** Each system's count of mechs for sale wanders between 50% (rounded up) and 200% of a base set by its Industrial Capacity: Backwater 0 (no mechs), Developing 1–2 (base 1), Industrial 1–4 (2), Major Industrial 2–6 (3), Factory World 3–10 (5).

- **Stocking.** The first time the Mechs tab is opened in a system, its market is stocked with a count drawn evenly from its range, each mech drawn evenly from the whole catalog, duplicates allowed, whatever its introduction year. Prices are the mech's value, the same in every market.

- **Days passing.** Each later view brings it up to today one day at a time: each listed mech has a 5% chance a day of selling elsewhere, never taking the count below the minimum, and a new mech arrives with a chance of 5% × the base a day (a Factory World 25%), never taking it above the maximum. The count settles around the base and the line-up turns over at about 5% a day. Purchases can take the count below the minimum, even to none, and arrivals refill it. A market unseen for more than 50 days is stocked afresh instead. A second view on the same day changes nothing. The numbers live in `MarketTuning`.

- **Buying.** **Buy** is disabled with *Not enough C-bills*, or *Already sold* once the mech has gone (another player bought it first); otherwise its tooltip says where the mech goes. It asks first (*Buy Locust LCT-1V?*, then the price and where it goes), offering **Cancel** or **Buy Mech**. The price is paid at once. The mech joins the buyer's lance, or the reserves when that lance holds four, new, intact, with its stock loadout, full ammunition and no MechWarrior; it adds no spares to Inventory. The bay then shows it.

**Mech ids.** Owned mechs are numbered in the order they join, and a sold mech's number is never reused, so a MechWarrior's last mech is never mistaken for a newer one.

**Saves and co-op.** Mech markets that have been viewed are saved with their mechs, date and next offer number, drawn from the campaign's market seed on a stream separate from the equipment markets'. Any player may open the Mechs tab, which asks the leader to bring the market up to date, buy into their own lance (or the reserves), and sell mechs in their own lance or the reserves; all of it is paid from, and into, the company's cash.

Save compatibility: [migration reference](../migrations/saves.md#markets); read only when working on older saves.
