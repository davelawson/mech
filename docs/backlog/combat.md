# Combat

Unimplemented ideas and known issues.

## Unit AI

- Long route searches on hilly maps still take 20–250 ms each. The per-step budget caps how many run, but one long search can still cost a frame. Consider caching routes, a coarser search grid, or spreading a search over several steps.

- Firing-position searches take about 20 ms each when a mech's target is hidden, and repeat every second for each mech that can't see its target. On hilly maps this dominates long battles: in one probe, 80 s of a 94 s run. Cache the result while neither mech has moved far, or cap the candidates checked.

- Enemy tactics to tune later: twisting the torso to show healthy armour, jump jets to break line of sight or cross obstacles, and cover-seeking.

- Enemies in a standard battle that lose contact settle in their lane and wait, so a battle can stall if the company doesn't come to them (seen in the 4-v-4 terrain engagement). Have them search the last known positions.

- A mech that pulled back keeps pulling back once its group loses contact, because pull-backs are only reconsidered in contact. A Panicked pilot can stand at its pull-back spot, heat limit 12, for the rest of the battle.

- The scout threshold of 97 km/h only admits lights that walk 7 or 8 (Jenner, Locust, Spider). The Firestarter and Flea run at 90 km/h and count as line. Consider 90 km/h.

- Scout ranging and fire-support trailing apply only to a standard battle's advance. Patrols and Take and Hold waves could use them too.

- Fire support's push-back can move a firing position out of the sight it was chosen for, and the pushed goal isn't snapped to reachable ground.

- Supporting forces fighting alongside the company could use the enemy tactics layer, which is written for any AI-controlled side.

- Enemies don't weigh the target's speed when choosing targets or deciding to run; they could favour slow targets.

- An enemy whose surrender was refused while armed, and which then loses its last weapon, neither surrenders again nor flees.

- A mech whose only working weapons are LRMs doesn't back away when its target is inside their minimum range. In the Lunar catapult engagement (`TerrainEngagements` test) this stalls the battle.

- Mechs' preferred range is a third of each weapon's reach, weighted by full damage. It ignores laser damage falloff and LRMs' freedom from the range penalty, so LRM boats could stand further off and laser mechs could close in.

## Balance

- Whole-mech salvage cost goes by weight class (6/9/12/15 picks); consider scaling it with tonnage or the mech's value, so a 20-ton and a 35-ton Light don't cost the same.

- Give the remaining weapons (autocannons, PPCs, SRMs, machine guns, flamers) their own maximum-range penalties instead of the shared +4; lasers and LRMs already have theirs.

- Sight is checked from 5.25 m up for every chassis, about waist height on a Griffin, so a tall mech can't see or fire over cover its head clears; consider scaling it with the mech's height.  Consider calculating it for each weapon individually from their mount points. The firing arc fill's sight field (`BattlefieldTerrain.SightField`) uses the same eye height and would need the same change.

## Main Tactical View

- opponent pilots should have more reasonable skill setups

- bonuses to hit from behind

- cancel maintain range when a movement order is given

- improved the mech details panel for selections
  - show minimum and maximum range on the sidebar's weapon rows

- destroyed components should remain, but with a shitty texture

- animation for mech falling over

- Improve terrain features

- animate flowing water: moving river surfaces, ripples and foam

- make it more visible while capturing objectives

- damage to the terrain should accumulate for a while, resulting in the battlefield looking scarred after long fights

- jumping over rocks makes weird

- enemy pilots should tend to be better in bigger mechs

- enhanced cooling while in water

- Withdrawing during the three-second wind-down of a won battle still fails the mission.

- add an evasiveness indicator in the mech details, with tooltips breaking EV into EVS and EVJ

- piloting updates
  - make piloting checks when landing from a jump
  - make piloting checks every X amount of time with a difficulty based on jankiness
  - piloting acts as a multiplier to jankiness
  - piloting allows speed to be slightly higher

- A fled enemy's "? Last seen" marker stays on the battlefield for the rest of the battle; remove it once the mech has fled.

- Backtick with nothing selected still fits the view to mechs that have left the battlefield.

- Allow removing a single queued order, and queuing jumps.

- Enemy torso facing (rear-armor exposure) is now visible only on a selected enemy; consider a way to show facing lines for all mechs at a glance, such as while holding a key or as a combat option.

- Shoulder view: show on each sight line whether the enemy is in weapon range and firing arc, and the distance.

- Shoulder view: trees and other mechs can block the camera; fade whatever stands between it and the followed mech.

- Shoulder view: with a rock or wall right behind the mech, the camera rises over it and loses it from the picture.

- The shot preview breaks ties between weapons with equal hit chance by full damage rather than damage at the current range.

- Flamer fire could linger: a hit leaves the target briefly burning, and a miss leaves a short ground fire or scorch mark, like a laser's burn mark.

- Each flamer shot creates 80 meshes, so a Firestarter firing all four flamers makes 320. If big fights lose frame rate, reuse the meshes or switch to GPU particles.

- Firing arc fill: LRMs can fire indirectly through a spotter, but the fill shows only the mech's own sight. Consider a fainter tint for ground a friendly can see inside an LRM wedge.

- Firing arc fill ignores minimum range. Consider leaving ground inside a weapon's minimum range unfilled or lighter.

- Firing arc fill tints a wedge shared by several weapon classes only in the first class's colour.

## Mech Details Panel

- The speed gauge reads 0 km/h while a mech is jumping; show the jump's ground speed, which the to-hit tooltip already does.

- An inspected enemy's ammo gauge shows its shots, though the rules say enemy ammunition is never known.

## Debriefing Screen

- Get rid of a ton of noise

- Spacebar shouldn't press buttons

## Tactical UI

- A clearer PAUSED cue than the flashing pause button.

- Alert lines can hide behind the drop, surrender and waiting banners.

- The drop phase's opening view doesn't allow for the sidebar.

<a id="tactical-layer"></a>

<a id="top-bar"></a>

<a id="mech-cards"></a>
