# Battle feedback

Presentation contract.

## Tactical shortcuts and battle history

Number keys 1–4 replace the friendly selection with the corresponding deployment slot. Shift+number toggles that slot in the selection, including removing its last member. Slots remain fixed after losses; disabled and destroyed mechs remain selectable for inspection, matching card clicks, but mechs that [left the battlefield](../combat/movement.md#leaving-the-battlefield) do not. These shortcuts clear enemy inspection and respect combat modals.

Backtick resets yaw, pitch and zoom to the starting combat view, centers the selected group's bounds in the part of the battlefield no panel covers, and widens zoom only as needed to fit its full models there with a margin. If nothing is selected, use all friendly units without changing the actual selection. Home retains the existing arena overview, centred in the same uncovered part. Hovering a detected enemy shows the [shot preview](tactical-hud.md#hud-upgrades): a dashed line from every selected friendly, blue with a shot and red without, and a box of ranges and best shots. It follows the existing hover, terrain and UI-occlusion guards.

Shift+backtick toggles an initially hidden left panel floating over the battlefield, below the contact cards and objective; the battlefield keeps its size. It contains Combat and Debug tabs. Roughly twelve ordinary entries fit at the default window size; long entries wrap and smaller windows show fewer. Both tabs retain the entire current battle with newest events at the bottom. Wheel input over the log scrolls history without zooming the camera. Each tab retains its own scroll position and follows new events only while at the bottom. Hiding the log preserves both tabs and their history. A new battle begins hidden, with empty history and Combat selected.

Record one immutable event per weapon discharge, including misses and whole missile salvos. Entries contain time, side/slot identity, shooter and target names, weapon and mount, firing heat contribution and shooter exchange-end total, range, percentage chance and actual random draw, HIT/MISS, nominal delivered damage, actual front/rear armor and internal-structure losses per location, lost components/systems, and newly disabled/destroyed targets. Place heat between weapon and range. Successful flamers also report added target heat and target exchange-end heat. Keep the existing probability comparison and random-number sequence; lower draws hit. Damage attribution is captured during application, including transfers and attached-arm losses, before subsequent shots can alter condition. Exchange-end heat includes simultaneous incoming flamer heat. Individual component criticals remain deferred.

Debug exposes every event and all recorded fields. Combat captures sensor visibility when the shot happens: friendly information is always detailed; Identified enemies expose chassis and slot, while exact weapon identity, variant, condition, system losses, heat and enemy attack percentages require Detailed contact. Friendly shots and detected enemy shots appear. Hits on friendly units from hidden enemies appear as Unknown attacker, without enemy identity, source range or hidden details; hidden misses are omitted. Later detection never reveals old hidden information. Stable F1–F4 and E1–E4 labels distinguish mirrored names.

## Alerts

- **Feed:** between time/details panels, newest first, max six lines (three in short windows). Lifetime 9 real seconds, urgent 14, fade final second; click focuses mech/last-known position. Warning/urgent flashes its card red 3 s.

- **Own-lance urgent:** location loss, CT ≤½ structure, shutdown, panic, defeat. Warnings: weapon loss, ammo-kind empty, heat ≥40 (rearm after <35), knockdown, Stressed. Defeat emits one loss alert suppressing preceding losses; other lances report defeat only.

- **Enemy/objective:** first contact once/battle, surrender, fleeing and destroyed/disabled/taken; never undetected activity. Objective progress has no mech.

- **Radio:** use the speaker's saved voice, stressed only at Stressed/Panicked, heard only by that mech's player. Nonminor calls queue up to three, later ones drop; minor chatter plays only on an idle radio. No call from defeated units except death/ejection on their loss event, nothing afterwards. Reports without feed alerts are audio-only. See [audio routing](../audio/runtime.md#pilot-voices).

- **Contact call:** first company detection, closest observer on ties, by weight class (Light/Medium/Heavy/Assault mech spotted). No repeat on reacquisition or for contacts already present on rejoin; other players get feed only.

- **Pilot reports:** at most one/mech per 0.1 s alert scan, priority: death (No! No! NOOO! AAAAAHHHH!), ejection (Punching out!), ammo explosion (My ammo's been hit!), location loss (Component lost!), shutdown (Shutting down!), panic (We need to pull back!), system critical (Systems damaged!), weapon empty (Weapon's dry!). Last two are minor. Ammo/system reports are audio-only; surviving destruction/disablement says nothing.

- **Target reports:** last company hitter, else nearest fighting/on-field company mech. Death: I don't think they'll be walking away from that!; destruction/disablement: Target down! (no separate automatic CT ejection); intact ejection: They're ejecting!; no acceptance call. Short of defeat, once/scan: Their ammo is cooking off! by triggering shooter, else Component destroyed! (minor).

- **Battle reports:** nearest own-lance survivor says Lancemate down!; nearest company mech reports enemy starting/leaving flight (They're making a run for it! / They got away!), surrender (Sir, are we taking prisoners?), company capture start/complete (We're claiming an objective. / The objective is ours.), enemy capture (They're taking the objective! / They've claimed it!), patrol visit (Objective reached.). Hidden enemies raise none.

- **Auto-pause:** three Combat-menu boxes, default off, machine-saved beside audio: first battle contact; own mech's first location loss/defeat; own pilot panic. Co-op sets only the local pause toggle, which pauses everyone.

## Stress, surrender and ejection

**Display:** friendly-only stress face on card (top-right), after overhead callsign and above sidebar doll (tooltip gives effect/Grit); sidebar also shows penalty. Calm cigarette/pale green, Steady normal/green, Excited wide eyes/open mouth/yellow, Stressed clenched/orange, Panicked scream/red; no face when defeated. Never expose enemy stress outside Debug. Combat logs friendly changes/roll/modifiers and all surrender/refusal/ejection/flight/departure; Debug logs every nerve roll, unchanged included. Ejection fires a smoky seat/sound; surrender powers down. Labels append Fleeing or Ejected on intact abandoned mechs, ordinary wreck label after CT destruction; results say Ejected/Taken hostage. Co-op snapshots carry state, waiting offers and new events. [Tuning](../tuning/heat-stress.md#stress-and-nerve-checks) owns numbers.

## Critical hits

**Reporting:** shot log lists location/item/damaged-or-destroyed, system levels/max and explosion damage. Tooltip colours: damaged yellow, critical orange, destroyed red. Co-op carries condition/hits; lost-location items return destroyed, other hits persist for repairs. Visible/friendly result effects follow location centre: damage flash/sparks; destruction/critical max adds fireball/sparks/grey puff; ammo explosion adds damage-sized white/cook-off flashes, red bloom, fragments/embers/trailing smoke. Freeze all with simulation pause. [Tuning](../tuning/damage.md#critical-hits) owns numbers/effect sizes.

## Knockdowns

**Display.** The hit's log entry ends with the check: "Piloting check · 7+ (dmg +2, gyro +3) · rolled 5 · KNOCKED DOWN" or "… keeps footing". Weapon statuses read Prone, the reason a jump is refused reads Prone, the readouts and the unit card's tooltip add "Prone · stands in 3s" and the card shows the Prone [status glyph](unit-details.md#order-shortcuts-and-condition-displays). The model topples forward about its feet, raises a dust cloud as it lands and lies face down. Over the last moments of its stand-up time it gets up through its joints: it braces its arms against the ground, pushes up onto its knees with its toes dug in, plants its feet in a crouch with its arms out, and straightens. Its feet stay where it fell, so it stands on its own position, and whatever part of it is lowest rests on the ground throughout. Chassis without a joint rig tip back upright in one piece. A mech destroyed while down stays face down. The animation follows simulation time, so it freezes on pause. Co-op states carry who is prone and for how long.

## Enemy tactics logging

- **Display.** Nothing new is shown. Roles, pull-backs, returns to the line, regrouping, joining another group, focus changes, covering a mate, heat limit and ammo economy changes and routs are noted only in the debug log; a rout's flight appears in the combat log as "flees", with the usual *· Fleeing* ground label and status glyph.
