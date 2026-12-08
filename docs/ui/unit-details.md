# Unit details

Presentation contract.

## Movement and damage in the first slice

- **To-hit tooltip:** live itemized target number from the same calculation as the roll. Title names weapon, target and range; rear weapons use their own target, untargeted ones may use Aim preview. Always show Gunnery, base aim, range/max and stationary shooter; show applicable stress, minimum range, vegetation/spotter, indirect fire, heat, interference, weapon/sensor/actuator damage, moving/reversing/jumping shooter and target evasiveness. Show speed for movement, at most one decimal, suppress optional rounded-zero modifiers; exact totals may differ slightly from rounded lines. Finish with Needs 8.9 = 29% (per missile for racks), <1%, or cannot hit. Impossible shots show only the reason (range, blocked, arc, ammo, unavailable), no contact the usual status. Cooldown, heat limit and orders do not hide valid calculations.

## Heat buildup and dissipation

**UI:** friendly callsign/stress over condition and thinner heat bars; dolls/cards follow [heat gauges](#heat-and-jump-fuel-bars). Card tooltip retains exact heat/band/limit, speed/aim effects, cooling/ambient. Sidebar handle edits the whole selection including shutdown, Mixed for differing limits. Friendly weapons held by heat say Too Hot!; enemies never disclose their limit/heat-based hold reason, and exact heat requires Detailed contact.

## Heat and jump-fuel bars

Paperdolls use bottom-filling outlined vertical tracks with icons: jump charge left (pale-blue drop), heat right (thermometer). Charge empties at takeoff, refills after landing, full when ready; it is not a fuel resource or an indication of other refusal causes. No jets leaves a blank aligned slot. Heat fills at shutdown 60, with ticks at 20/40 and yellow/orange/red bands. Even shut-down/disabled/destroyed mechs show actual values; Detailed enemies show heat only.

On active friendly sidebar dolls, a white line/right pointer controls the whole selection's heat limit by click/drag, integer 0–60, also paused. Hover shows Heat limit N, drag shows N; cards/enemies have no limit control. Sidebar numbers below rear view show armor/structure %, heat/limit, speed/desired, shots and jet charge; enemies omit limit/desired/shots/jets. Cards print whole heat with exact tooltip values. [Paperdoll sizes/colours](paperdolls.md#shared-paperdoll) are shared.

## Speed gauge and desired speed

Pinned below the sidebar doll, a horizontal gauge/sprinting icon fills by absolute actual speed to 150 km/h: green forward, dark green reverse. Small ticks every 20 km/h; tall white walk/run notches reflect heat/leg/critical damage, not shutdown/fall.

Active-friendly click/drag sets whole-selection desired speed in integer km/h, including paused, snapping to walk/run, clamped 10 to current run speed; show value during drag. Actual speed caps at desired/current run, reverse at desired/current walk. Start at walk, never save; X/C and Alt/Ctrl+right-click select current walk/run. Running heat/aim uses actual speed above unheated walk, target difficulty uses actual speed/evasiveness. Tooltip gives gait, actual/desired, negative reverse; inspected enemies omit desired/pointer. Group readout is Speed: N or Mixed. No sidebar Move buttons: use shortcuts/command strip.

Unit cards show speed then ammo under the compact doll at under half sidebar size, same styling but display-only/no tooltip; clicks select. Desired/economy pointers remain except on defeated mechs. Show even for other lances/drop phase; no ammo leaves an aligned blank row. Omit both rows when too short to preserve the doll schematic.

## Ammo economy

A pinned yellow gauge/three-shell icon below speed shows intact-bin remaining shots over stock (lost bins reduce fill). Ticks/pointer set whole-selection economy by click/drag, including paused, for selected ammo users only; left unrestricted, right optimal shots. Use primary mech's fill/tooltip/pointer, or first ammo user if primary has none; hide if none. Enemy gauge has no pointer; enemy information restrictions are specified under [Ammunition](../combat/weapons.md#ammunition).

Tooltips: No restriction · 140/150 shots; Economy 4 · fires at +6 or better · 140/150 shots; Optimal shots only · 140/150 shots. Group readout gives economy or Mixed across ammo users, omitted if none. Full-walk reversing has +2 shooter penalty, proportionally less when slower; target modifier uses speed, reversing heat stays walking.

## Signature scope

Below the selected friendly's status line, a "Signature" label and a phosphor oscilloscope trace show its primary mech's [detection signature](../combat/targeting.md#sensors-and-pilot-budgets), styled after the negotiation liaison's waveform. The trace spans the signature's full range evenly by ratio, from ×²⁄₉ to ×9: a larger signature draws a taller, faster, more jagged wave, shading from green through amber to red. The trace never shows a number; hovering it shows the share as a tooltip, such as "Signature 140%". It updates with the other details, follows the primary mech of a multiple selection, and hides while an enemy is inspected and for mechs not on the battlefield (inbound, awaiting their drop, extracted or fled).

## Order shortcuts and condition displays

Hovering a location of the sidebar paperdoll lists every weapon, component and ammunition bin installed there. Front and rear torso regions list the same location. Identical systems in the same condition are grouped as a count, such as "3 x Medium Laser", and rear-mounted weapons are grouped separately. Each line is coloured by condition only: green when operational, yellow when damaged and red when destroyed. Everything in a lost location is red. Empty ammunition and weapons that are intact but cannot fire stay green. An inspected enemy shows the tooltip only at Detailed contact tier, when its paperdoll is visible.

Each friendly unit card carries a compact paperdoll of its mech's current armor and structure, with no labels or tooltip, beneath a single line naming the pilot's callsign and the mech's chassis without its model ("Kestrel · Locust"). Destroyed and disabled mechs keep theirs.

- **Card layout (confirmed November 26, 2026).** Unit cards sit a fixed gap apart: 2% of the window width, rounded to whole pixels. The row is left-justified, with the same gap between the window's left edge and the first card. Cards grow only up to 260 pixels wide, and the row ends at least one gap short of the details panel's column, whether or not the panel is shown, so selecting never resizes the cards. A narrow window shrinks them below 260 pixels, keeping the same gap.

- **Details panel height.** The details panel runs from 8 pixels below the window's top edge down to the minimap, or to the window's bottom edge where there is no minimap (changed December 1, 2026).

- **Card readouts (December 1, 2026).** Each card shows its hotkey in the top left corner. Beside the doll, cards at least 200 pixels wide show the mech's order (with the distance to go and the orders waiting), its priority target (◎) or current target, and its heat and condition in percent. A card flashes red for three seconds when an alert concerns its mech.

- **Status glyph (confirmed November 24, 2026).** Beside the hotkey at the card's top left, a tinted glyph shows the mech's most pressing state, mirroring the stress face in the top right corner: Destroyed, then Disabled, Surrendered, Fled, Extracted, Fleeing, Shutdown and Prone. An active mech on its feet shows none. The card's tooltip keeps the full model, status, prone countdown and Fleeing text, with stress and heat.
