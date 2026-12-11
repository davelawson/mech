# Tactical HUD

Presentation contract.

## Maintain Range and priority targets

- **HUD:** full-window battlefield with 68%-black translucent floating panels, no title/status/bottom bars or Combat menu button (Escape opens it). Command strip sits above unit cards. No terrain legend/seed/range text in corners: seed/biome live in Mission Details, Sensors use rings.

- **Focus:** panels never take keyboard focus; all tactical hotkeys survive clicks. Modals (opponent/force selection, Combat menu/Audio, results) suppress them. Clicking an already sole-selected card without inspection/Shift focuses it over 0.4 s, easing to uncovered field centre without changing angle/zoom; manual camera actions cancel.

- **Contacts:** first-detection order, top-left, wrapping before the time panel. Card shows front silhouette (grey until Detailed, then front armor condition), size by weight, chassis, range from primary/nearest own mech, tonnage and ◎ if any own priority target. Lost contacts stay dim with age; defeated ones show status/glyph. Tooltip gives identified model. Click focuses/inspects without changing friendly selection; lost cards focus last-known position without inspection.

- **Objective/notices:** outlined gold below contacts, showing patrol progress or mission/practice objective. Red notices below time panel last 2.5 s then fade 0.5 s.

- **Controls reference:** ? toggles a nonmodal panel beside the right sidebar, below time panel, without resizing battle or blocking input. Escape cancels armed jump first, then closes help before opening the menu; ×, modals and new battle close it. Group all selection/order/fire/heat/speed/time/camera/panel controls, adding co-op V and individual pause/speed rules.

- **Sidebar:** right-edge overlay above cards, hidden without friendly selection/enemy inspection. Pin centred callsign/chassis/count and paperdoll; scroll remainder with 10 px padding. Friendly details: 40 px pilot portrait/name/stress (skills tooltip), Eject away from orders; model/tonnage/status/stance; order/distance/queue or mixed; priority with clear ✕ only when set; target/aim preview/range and sight/vegetation/spotter; firing controls; Maintain Range; weapons. Defeated units omit target lines, drop phase omits orders. Eight weapons fit at 1440 × 900. Omit cooling/ambient/interference/terrain lines, armor tables and marker legend. Enemy details omit pilot/orders, show tonnage/status/distance, each selection's best shot and Detailed weapons/range/losses. Buttons share widths/wrap even in a 280 px sidebar.

- **Weapon rows:** on/off, name/location, chance or short reason (Blocked/Out of arc/Too hot/No ammo), shots, reload bar green when ready; tooltip expands the reason. Co-op toggles reach the leader.

- **Maintain Range controls:** checkbox+label+distance over a full-width 0–1200 m slider, 100 m steps, mouse wheel ignored. Slider sets all selected ranges once on release and enables the checkbox; tick only if all maintain range. Mixed distances show Mixed with primary handle; unticked slider stays usable/dim. Start off; default loadout distance rounds/clamps to 200–1200 m. At 0 m close as far as collision allows.

## HUD upgrades

- **Casing.** Every ring, line, marker and label on the battlefield has a dark edge beneath it, so it reads on snow and sand as on grass. Range rings, orders and base rings are drawn firmer than before. Shot effects are not cased.

- **Framing.** Backtick, Home, card and alert focus, the end of the drop phase and the minimap bring their subject to the middle of the part of the battlefield the details panel, unit cards and command strip leave uncovered, as it stands at that moment. Opening or closing the panel never moves the camera.

- **Condition bars.** Over every friendly mech still in the fight, and every such enemy at Detailed contact, a bar shows its condition. Its length is the armour and structure left, over stock. Its colour is the worse of the head's and center torso's front armour and structure: green above three quarters, yellow above half, orange above a quarter, then red. A friendly's heat bar lies beneath it, half as tall. An enemy's condition is never shown before Detailed contact.

- **Labels.** Labels that would overlap are lifted clear of those nearer the bottom of the screen, with a thin line down to their mech once lifted far.

- **Evasiveness icons (confirmed December 2, 2026).** Beneath the bars, or the name where there are none, every mech still in the fight, friendly or enemy, shows a row of small cased icons for its [evasiveness](../evasiveness.md#display): a pale-blue sprinting figure per point of speed evasiveness, then an orange zigzag arrow per point of jank evasiveness, each rounded to the nearest whole point. A mech with less than half a point of both shows no row. The icons have no tooltip.

- **Icons.** When a pixel covers more than 2.6 m, an icon stands over each mech: an arrowhead along a friendly's heading, a diamond for an enemy, a grey cross for a defeated mech. A click within 11 pixels of an icon picks its mech when no model is under the cursor.

- **Edge markers.** An arrow at the edge of the uncovered battlefield points to each friendly and detected enemy still in the fight but off screen, outlined in gold when selected. None show in the shoulder view or the drop phase.

- **Shot preview.** While a detected enemy is under the cursor, a box beside it lists, for each selected mech, the distance and its best shot: the weapon with the highest [hit chance](../tuning/weapons.md#weapons-and-hit-rolls) now, the chance, and how many of its working, switched-on weapons have a shot ("PPC 62% · 2 of 3 weapons"). Cooldown, heat limit, ammo economy and firing orders don't count. With no shot it gives the obstacle nearest to being overcome: turning to the target, outside the firing arc, line of fire blocked, out of range. It reads the same calculation as the to-hit tooltip.

- **Minimap.** A north-up map of the whole arena sits in the bottom right corner, under the details panel: terrain, every mech the player can see, last known positions, the mission's zones and points, drop zones and sites, pings, and an outline of what is on screen. Clicking or dragging on it carries the camera there. M shows or hides it. In windows under 680 pixels tall it gives its place to the details panel while that is open.

- **Command strip.** A row of small buttons above the unit cards, each showing its hotkey: Stop, Walk, Run, Jump, the range overlay, View (the shoulder view), Log and Help (the controls). Walk or Run is gold while the whole selection has it, and Jump, View, Log and Help while they are on. Stop, Walk, Run and Jump are disabled with nothing to order.
