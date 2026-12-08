# Interaction

Numerical defaults.

## Interaction defaults

Sources: [CombatViewport](../../Scripts/CombatViewport.cs), [outline constants](../../Scripts/BattlefieldOutline.cs), [command handling](../../Scripts/CombatScreen.cs).

- Enter a terrain seed or use New terrain before launching; the chosen seed reproduces terrain only.

- Preselect the current eligible hangar mech, otherwise the first eligible mech. Choose one to four; unavailable entries explain why. Assignments remain in the hangar.

- Click / drag selects friendlies; Shift adds or removes selection. Right-click ground moves, a detected enemy becomes the priority target, or a friendly becomes the Follow leader. Orders issue on release only if the pointer stays within five screen pixels of its press position; small accidental movements still count as a click. Last-known markers are stationary ground destinations.

- Every mech click and hover shares one camera ray against the visible animated model bounds, padded by 0.08 local units. These envelopes include limb gaps, follow facing and zoom, and shrink with lost limbs. The nearest envelope wins overlaps regardless of allegiance, with terrain blocking hidden portions. Hover changes the team outline from 2 to 4 window pixels and blends its color halfway to white, while retaining the gold selection ring. UI overlays, menus, drags and lost contacts suppress hover.

- Follow uses normal pathfinding to keep about 90 metres from its leader, choosing nearby free space when another follower occupies its approach. It waits when close enough and resumes when the leader moves. The clicked leader keeps its own order if selected; defeated leaders end Follow and advance the queue, or Hold if none remains (see [orders](../combat/overview.md#orders-firing-and-pacing)). Movement, firing settings and priority targets are retained.

- Priority targets and movement use the ordinary [right-click controls](../ui/combat-controls.md#battlefield-controls); clearing an order does not clear priority.

- Alt+right-click sets the walking and Ctrl+right-click the running speed as the desired speed before issuing the ordinary order; Ctrl wins if both are held. X/C set the walking/running speed and F toggles Hold fire, for active selected units, with battlefield focus only.

- Group order, movement, firing, priority and distance edits affect active selected units. Weapon controls and the paperdoll show the primary unit. Unselected mode buttons indicate mixed settings; mixed distances have a tooltip.

- Space pauses with battlefield focus; the pause button always works. WASD/arrows pan across the ground relative to camera facing, starting and stopping immediately with normalized diagonal speed. Speed is half the orthographic zoom size in metres per second, five times that while Shift is held. Middle-drag also pans; wheel zoom and Q/E or Shift-middle yaw rotation remain available. Camera controls work paused with battlefield focus, but not while a menu or text field has focus.

- Right-drag orbits the center-view ground intersection. Rotation starts only after moving more than twelve screen pixels from the press position; threshold movement is discarded to avoid a jump. A drag never issues an order, even if it returns to its start. Sensitivity is 0.25° per screen pixel without smoothing: upward drag raises the camera, rightward drag orbits clockwise from above. Elevation is limited to 15°–85° downward. WASD can translate the orbit point during rotation; the point stays within the arena bounds.

- Shoulder view (T) has a 65° vertical field of view and looks 6° down. From a point at 95% of the mech's height, the camera stands 1.25 mech heights behind, 0.45 to the right and 0.15 up. The wheel scales the distance behind from 0.7 to 4 times. The view closes on the torso's heading at a rate of 5 per second, paused or not. Right-drag looks around at the same 0.25° per pixel, from 35° up to 60° down. The camera keeps 2 m from ground, rocks and buildings, rising by up to 45% of the mech's height as it is pulled in. Sight lines use the sight check's 5.25 m eye height plus any jump altitude.

- The cursor is hidden and captured during right-drag, allowing continuous rotation at window edges. Release restores its mode and press position. Menus, loss of window or battlefield focus, and leaving battle cancel the gesture and release capture. Home restores arena center, default elevation (~49°), zero yaw and orthographic size 6,600 metres; zoom ranges from 42 to 8,400 (`CombatViewport.MinimumZoom` is 180 × `CombatRules.BodyScale`). A new deployment starts at ground focus (0, 1,320), default elevation, zero yaw and size 1,500.

- Escape suspends combat. Resume restores the preceding running/paused state. End Simulation shows an ended damage summary; results return to the original hangar selection and tab.

- Enemy inspection at full range reveals only the chassis model. Within half range it also shows exact armor, rear armor, internals and effective equipment condition/availability. The side shares its best current observation; live details disappear when all close observers lose them. Physical damage remains visible.

- Inspection retains the friendly command selection and draws separate unions of target-specific identification (blue) and detailed-status (gold) ranges for all selected active mechs. Otherwise show the union of 100-ton identification ranges and label the 20–100-ton detection span. Only exposed outlines are drawn: no fill or internal overlap arcs; separated regions and uncovered holes remain. Disabled/destroyed mechs contribute no ranges. Multiple active contributors use “Selected mechs” with minimum–maximum ranges for each displayed tier; one active contributor keeps the single-mech readout. Terrain can block contacts within these boundaries; detection remains shared by the entire side independently of selection.

- Pilot skills are rated 2–7, from Legendary to Untrained. Since November 24, 2026 MechWarriors are generated, buying skills from Untrained with rolled points (see [Generated MechWarriors](../campaign/personnel.md#generated-mechwarriors)), so any MechWarrior may have Untrained skills. Every formula takes a 7 as one step worse than 6; detection radius extends past 6 up to Untrained plus the panic penalty. No allocation screen is added; skills [grow with use](../campaign/personnel.md#skill-growth) after missions.

- Prepared mech models have lance colours, facing indicators, selection/priority rings, order lines and shot/hit effects. Selected mechs show team-colored ground lines for leg facing and longer gold lines with tip dots for torso facing; unselected mechs show no facing lines. Weapon arcs and incoming torso armor use those simulation headings.
