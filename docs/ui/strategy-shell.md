# Strategy shell

Presentation contract.

## First interface slice

Godot/C# desktop game for Windows 11 x64, Linux x64 and macOS (Apple Silicon/Intel). Main menu: New Company, Load Game, [Model Viewer](model-viewer.md), [Update](#updates), Quit, and exported build version.

On launch, the Leopard flies over Galatea at sunrise and drops a lance under fire. All four mechs bombard an Atlas together for over five seconds. Its ammunition explodes. When it falls, a Warhammer, King Crab, Stalker and Marauder advance through the smoke. The radio calls have captions, and the film does not affect the campaign draft. The 36-second opening scene ends at the main menu and can be skipped immediately with [the launch controls](../../README.md#controls). It plays once per launch. Returning to the menu and running the windowless update installer bypass it.

The painted DropShip office has polygonal hotspots for the wall chart, calendar/post-it, safe, filing cabinet, rolodex, phone, hangar porthole and jacket (main menu). Hover/focus outlines each object in gold. Strategic screens have no header: date is on the calendar and location below the chart. The chart miniature always shows the full 3025 reference map, with no persistent marker; click or Tab then Enter/Space opens the separate map.

Layout: 1440 × 900 base/default, 900 × 500 minimum. Larger windows scale uniformly by the smaller dimension ratio and use extra space along the other axis; smaller ones retain full-size text with compact layouts. Resizing preserves image/hotspot alignment; 3D views render at window pixel density. Sound, buses and settings are specified in [audio](../audio/runtime.md#buses-and-settings).

## Calendar and persistence

- **Grid:** 3 × 3 per page, newest write first, with an empty slot first when saving and unreadable saves last. Show name, in-game date (`dd MMM yyyy`), balance, and company/write time in the tooltip. Hide paging controls on a single page. Escape/right-click closes the topmost prompt or grid.

- **Save:** clicking a slot prompts for a trimmed, nonblank name of at most 40 characters (default company name for a new slot, slot name for overwrite), identifies any replacement and offers Save/Cancel. Enter saves; keep the grid open with the slot moved to the top.

- **Load:** clicking loads immediately unless it would discard unsaved changes; then offer Cancel/Load Game. Failures leave the current campaign and dirty status intact.

## Upcoming events

Clicking the calendar stops time and opens a centred table of future events, soonest first: Days, Date (`dd MMM yyyy`), Event. Include the next projected quarterly bill; every remaining journey stop (number intermediate stops); dated, started repairs/refits (not queued jobs); injury recoveries; current mission deadline; and other scheduled events. Same-date order: payment, arrival, repair/refit, healing, deadline. Show about twelve rows, fewer in short windows, with scrolling.

Clicking a row closes the panel and advances day by day to its date, holding intermediate notices until time stops and presenting them in date order. Intermediate journey stops continue. A quarterly bill or any click interrupts the jump permanently; paying does not resume it. Next Day advances once while keeping the panel open and showing notices above it. Close/Escape/right-click closes.

The panel always opens, but disables rows/Next Day with the reason while a bill is due, the viewer is not the co-op leader, or a player is disconnected.

## Updates

Main menu **Update** checks for a newer version, and a Windows or Linux build installs it. It is on the menu of every build, and disabled during a co-op game, because a large download would compete with the game's traffic. Nothing is asked of any server until it is clicked.

- **Check.** The latest GitHub release's `update.json` holds the version and the Windows and Linux archives' names, sizes and SHA-256 hashes, signed with ECDSA P-256. A manifest not signed by the key whose public half is in `Scripts/UpdateKey.cs` is ignored. Only a higher version counts, compared by number; there is one release channel and no going back to an older version.

- **Builds that cannot install.** Development builds say the newer version's number and offer **Open download page**, as does a Windows or Linux build that is not laid out as its archive (a renamed `Mech.exe` or `Mech.x86_64`, say). macOS says the version is *not yet for macOS*.

- **Download.** A Windows or Linux build downloads the whole archive at once into `update` in its own folder, showing the versions, the progress and the size, over the main menu, with **Cancel**. First the folder must be writable and its drive have 2.5 times the archive free; nothing asks for administrator rights. An interrupted download continues the next time while that version is still the latest, and is discarded otherwise. Silence for 30 s counts as interrupted. A download whose hash is wrong is deleted.

- **Restart.** The verified archive is unpacked (a `.zip` on Windows; a `.tar.gz` on Linux, where permissions are kept and links are refused), and the player chooses **Restart now** or **Cancel**; after Cancel the next Update goes straight back to this choice unless a newer version has appeared. Restart now first asks about unsaved changes; keeping them returns to the menu. Then the unpacked new version starts without a window, and the game exits only once it says it is running. If it does not within 20 s it is stopped, and the game stays open with an error.

- **Install.** The new version waits up to 60 s for the old one to exit, copies itself, moves the game's files to `update/backup`, moves the copies in, and starts the installed game. The game's files are `Mech.exe`, `Mech.pck` and `data_Mech_windows_x86_64` on Windows, `Mech.x86_64` and `data_Mech_linuxbsd_x86_64` on Linux. Other files in the folder are left alone. The started version deletes the `update` folder; if files are still in use, the next start does.

- **Failure.** If any step of the install fails, the old files are put back and the old version starts and says why. Every failure message names the log (`update.log` in the per-user data folder) and, except on macOS, offers **Open download page**. An install cut off midway leaves the backup and a `README.txt` explaining how to restore it in `update`.

A development build takes another release address from `-- --update-url=<address>`; exported builds ignore it.

## Equipment markets

Opening roster interfaces pauses time. Escape from the hangar, map, or office rolodex returns to the office; Escape in the office opens the main menu. Clicking the jacket on the office wall opens it immediately. Escape or right-click in the main menu acts as **Resume** when it is available, and otherwise does nothing. The main menu offers **Resume** when an established, solvent company remains in memory, except while a battle is in progress. Resume restores the previous strategic screen, panels, selections and focus, preserving unsaved company state while leaving time paused. It retains the session only while the app is open and does not write a save. Starting or loading another company asks before replacing a live company only when it has unsaved changes, as described under Calendar and persistence.

## Back navigation and DropShip visibility

Outside tactical combat, right-click closes the topmost popup, confirmation, or subscreen and returns one level toward the office, except on the initial draft, where only Escape goes back. Tactical combat uses right-click for movement and attack commands, with Escape opening the combat menu. Reuse the existing cancel/back action, restore focus, and consume both press and release. Right-click in the unobstructed office stops time and opens the main menu; in the main menu it resumes the suspended screen, if any. Draft abandonment and bankruptcy retain their existing confirmation and dismissal rules. Personnel opened from the hangar returns to the same hangar selection; its visible Back action and Escape follow that parent too.

A fixed-size gold DropShip silhouette, dark backing, halo, and permanent location label identify the current orbit or interpolated position in transit on the chart. Offscreen position is indicated by a clickable direction arrow. The arrow and Find DropShip button center the current position at the existing zoom, within map bounds, without changing candidate or embarked journeys. Preserve the chosen camera view when reopening the chart. Keep the marker label and locator clear of the zoom controls and usable at 900 × 500.

## Star travel

**System owners** (confirmed November 5, 2026). Every system has the owner it had on 1 January 3025, from [`Data/system-factions.json`](../../Data/README.md#star-system-owners): a Great House, ComStar (Terra only), a Periphery state, an Independent world, or several claimants when contested. Abandoned and unsurveyed systems have no owner. The hover tooltip has a second line, "Owner: Lyran Commonwealth · Neutral 0", giving the owner and your [reputation](../campaign/reputation.md#reputation) with it. Contested systems and owners that aren't tracked factions are named without a reputation, and unowned systems show no owner line. A third line says whether a click plots a journey.

**System biomes** (confirmed November 4, 2026). Every system has a [biome](../combat/terrain.md#biomes) derived from its primary world's 3025 climate (`Data/system-climate.json`), and systems of 4 billion people or more are also **Urban**. The biome shows in the system's hover tooltip, in the location readout while in orbit ("In orbit · Galatea · Volcanic"), and as the destination's biome in candidate and embarked routes.

Find a system with the destination search as an alternative to clicking it. Drag to pan; scroll or use the + / − buttons to zoom. With the map focused, + / − zoom, arrow keys pan, and Home fits the complete chart. 100% zoom fits the whole chart; maximum zoom is 1200%. Resizing preserves the image aspect ratio, hotspot alignment, and map location. Return with “Back to office”, right-click, or Escape; map position survives navigation, and keyboard focus returns to the wall chart.
