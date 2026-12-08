# Combat controls

Presentation contract.

## Orders, firing, and pacing

- **Time panel:** translucent, top-centre elapsed `mm:ss` (`h:mm:ss` after an hour), above Pause/Play/Fast-forward cassette icons with Space/`,`/`.` tooltips. Play/4x pick speed and release the player's pause; retain speed while paused. Gold marks the player's pick. Hotkeys work globally except under modals.

- **Flashing:** Pause alternates its background with bright yellow/dark icon every 0.4 s while paused for any reason. Fast-forward flashes likewise while running at 1x if anyone picked 4x. Neither flashes in drop phase, after outcome, or under a modal.

## Battlefield controls

- Left-click selects, drag selection selects multiple friendly mechs, right-click ground issues Move, right-click an enemy sets the priority target, and right-click a friendly issues Follow. Shift+right-click [queues](../combat/movement.md#queued-orders) a Move or Follow.

- **Order answers (December 4, 2026).** One MechWarrior of the selection answers an order over the radio in their [voice](personnel.md#voices): *On the way.* to a Move, Follow or Jump, queued or not, and *Target acquired.* to a priority target. The first selected mech still in the fight that takes the order answers: for a Jump, the first that can jump, and for a queued order, the first whose queue has room, so an order every queue refuses goes unanswered. Clearing the priority target, Stop, Walk, Run and the other settings are not answered. A Stressed or Panicked MechWarrior answers stressed, otherwise calm. Only the player who gave the order hears it. An answer plays only while the radio is quiet: with a [contact call](battle-feedback.md#alerts) or another answer playing, or a call waiting, it is dropped rather than waiting, so a burst of orders brings one answer.

- Every direct mech click uses the same padded envelope of the mech's visible model geometry, including gaps between limbs, scaled with the model and zoom. Overlaps resolve to the frontmost envelope regardless of allegiance; hills and rocks block hidden portions. Drag selection retains its center-point rule.

- Hover previews that same mech with a thicker, lighter [silhouette outline](mech-presentation.md#preparing-models): its team colour mixed halfway toward white, with width defined in [interaction defaults](../tuning/interaction.md#interaction-defaults), still at half opacity where terrain hides it. It preserves the selected unit's gold ground ring and never changes selection, inspection, or orders. UI overlays, menus, camera gestures and loss of enemy detection suppress hover. A mech out of the fight shows no outline, even when hovered.

- Right-clicking an enemy sets the priority target and issues no order, so an active Move or Follow carries on. The **✕** beside the priority target in the sidebar removes it.

- Escape opens the combat menu: **Resume**, **Mission Details**, **Audio** (the audio settings, `docs/audio.md`), and **End Simulation** or **Withdraw**, in a box sized to what it holds. It also has the [auto-pause](battle-feedback.md#alerts) boxes.

- **Mission Details** replaces the menu over the still-paused battle. Its MISSION section gives a mission's briefing, objective and contract terms (employer, opponent, contract kind, patrol, posting date, payment, salvage, insurance, location, biome and expected opposition, whose [relative strength](../campaign/missions.md#relative-strength) stays as it was at launch), worded as on the mission board but without reputation, travel or deadline. A practice battle names its opponent type instead and notes that it has no campaign consequences. Its BATTLEFIELD section gives the biome and description, ambient temperature and cooling efficiency, counts of hills, terrain patches, lakes, rivers and buildings, whether there is a sea, the length of road and the number of bridges, patrol points visited (on a patrol) and combat time, and offers the terrain seed in a read-only box for copying; the seed is no longer shown on the menu itself. **Back**, Escape or right-click return to the Combat menu without resuming. Every co-op player can open it.

- Combat explicitly overrides the existing office/subscreen right-click-back behavior: right-click remains a battlefield command while in combat.

- Provide a friendly-unit selection bar and selected-unit panel showing orders, movement mode, firing setting, preferred engagement distance, weapon readiness, and armor/internal structure by location.

## Queued orders

- **Display.** A selected mech's queue is drawn as a faint line on from its current order, with a ring at each point; a queued Follow leads to where its leader stands.

## Order shortcuts and condition displays

Z stops the selected mechs, clearing Move, Follow and queued orders while keeping priority targets; a mech maintaining range then resumes it. X and C set the desired speed to the current walking and running speed, and F turns Hold fire on or off. They work while paused, skip defeated units, and do nothing while a modal is open. The Hold fire checkbox, the command strip and the controls panel show the keys. 5 selects every mech of the player's lance still in the fight, and M shows or hides the minimap.

Alt+right-click and Ctrl+right-click issue the ordinary right-click action (Move, priority target or Follow) after setting the selected mechs' desired speed to their walking or running speed respectively. The setting persists, just as after X or C, so a mech maintaining range closes on a Ctrl+right-clicked enemy at a run. A modified right-drag still orbits. Some Linux window managers reserve Alt+click for themselves, in which case Alt+right-click never reaches the game.

Holding Shift pans the camera with WASD or the arrows at five times the normal speed. Rotation, zoom and mouse panning are unchanged.

## Jump targeting

Jump is an explicit order, not a movement mode. J arms jump targeting; the next right-click on the ground sends every selected mech able to jump on one ballistic jump toward that point, and disarms it. Right-clicking a mech keeps targeting armed. Escape or selecting other mechs cancels it, and it lapses once no selected mech can jump. When J is refused, or armed targeting lapses, the notice strip shows why for three seconds (for example "Cannot jump: Hawk: Recharging") and the error cue sounds. The fuel bar shows only the recharge, so a prone or shut-down mech or lost jets can refuse a jump while it reads full. Heat never refuses one. While armed, the battlefield draws each able mech's range circle and its landing point under the pointer.
