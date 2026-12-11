- autoselect all mechs in deployment screen
- set in course in mission screen, once the mission has been accepted

# Outstanding ideas

Wishlist and known issues, not the next-task plan. Review only when game behavior changes, an idea is implemented, or an issue is found. Read the relevant section; preserve ideas unless their removal or rewording is approved.

## Platform and audio

### Lobby

Right click shouldn't go back a screen here (opt the Lobby out of right-click back, as the draft is).

### Main Menu

- Smaller updates: split the models into their own pack, separate the Linux pack from its executable, and download only files whose hash changed.

- Check for a newer version at launch, so the button can read "Update available".

- Show release notes in the Update dialog.

- Update on macOS: publish an archive and install it.

- Refuse to install an update while a second copy of the game is running from the same folder.

### File Menu

- Display wealth, funds, date, and company name for each save

### Networking

- Sporadic lag from Matt's end.  Can we add logging for events like that in multiplayer.

### Audio

- Flamers make no sound where the stream lands, unlike shells, bullets and missiles. Add a fire-roar cue, and check that the firing cue lasts as long as the one-second stream.

- Give pilot voices their own Voice bus and a slider in the Audio panel; they play on the Interface bus for now.

- Render the British voices (`bf_*`, `bm_*`; their reference clips are already in `scripts/voice/voice-references/`) and add them to `PilotVoices.All`.

- Vary order answers so repeated orders sound less samey: render a few takes of each line and pick one at random, or let the selected MechWarriors take turns answering instead of always the first selected.

- Let a MechWarrior's death and ejection reports cut in ahead of the radio calls waiting: one is dropped when three calls already wait (`SoundPlayer.VoiceQueueLimit`).

- In co-op, battle reports (surrender offers, capture calls, *Objective reached.*) are heard only by the player whose mech is nearest. Consider letting every player hear the ones about the whole company.

- A control zone capture that stalls and starts again (control falls back to the enemy's end, then the company pushes again) is called *We're claiming an objective.* again. Consider calling each side's capture once per zone.

- Combat vehicles are silent or play mech footsteps. Give tracked, wheeled and hover vehicles their own engine sounds.

## Campaign

### Drafting Interface

Starting mechs should be deducted from a budget

### Calendar Interface

- When the quarter ends, mech warriors lobby for pay increases

### Hangar Interface

- Add control for selling systems from inventory

- Add a per-mech history, like the MechWarriors' service history (pilots, kills, damage taken, battles fought)

- repair at the same time as refitting.  Maybe clicking on repair armour sets armour to be repaired, but still requires 'Apply'

- manually making and undoing a change on a mech still triggers a refitting job

- Weapon tooltips don't mention laser damage falloff or show cooldowns, so SRMs' faster fire isn't visible outside battle.

- Buy used or damaged mechs at a discount in the mech market.

- Weight the mech market's chassis draws to fit the setting: factory worlds favouring the chassis they build, rarer designs drawn less often, and the owning faction's designs more common.

- Limit the roster by DropShip mech bays, now that mechs can be bought without limit.

- In co-op, a joined player who buys a mech isn't shown it in the bay; the purchase arrives with the leader's next update, after the hangar has already returned to their selected mech.

- Armour/Rear armour

- Make ongoing work somehow more visible

- Be clear about number of hangars

- indicate which mechs can have jump jets, and how many.  Reserve slots?

- indicate number of volleys on ammo slots that are installed

### Roster Interface

- Specialist staff.  These are people that add specific one-off bonuses.
  - Diplomatic aide: grants some bonus in contract negotiation or procurement
  - System specialist: grants some kinda bonus related to a particular family of mech systems
  - Repair specialist: makes repair cheaper or faster
  - Armour specialist: reduces damage taken until armour is breached on a location
  - Cable management specialist: reduces likelihood of suffering critical hits when structure takes damage.
  - Financial Advisor: allows unspent funds to generate a modicum of income.
  - Doctor: reduces injury recovery time, and has a chance to recover a pilot that killed in action.
  - Navigation expert: Increases the distance that can be jumped in a single day
  - Munitions expert: Shot that miss don't consume munitions
  - Laser/Ballistics/Missile specialist: somehow improves those weapons
  - Engine enthusiast: Mech move a bit faster
  - etc.

- More service history events: top damage dealer in a mission, holding their nerve while Panicked, forcing an enemy surrender, kill milestones beyond the fifth

- Name enemy MechWarriors so histories (and rivalries) can say who was killed

- add pilot abilities that help their lance

- Hostages captured in battle should ransomed back to their employers

## Missions

### Briefing Interface

- While in the briefing, give access to view the battlefield in the actual 3d view, so the player can explore it and come up with ideas and strategies.  Some missions might prohibit this, and sometimes the map could be wrong.

- Relative strength ignores enemy pilot skill, which now rises with reputation, so a late force of Lieutenants reads the same as an early force of Corporals; consider weighting it by rank, as the reward already is.

### Mission Screen

- Missing an accepted mission's deadline has no effect; decide the consequence (e.g. the contract is lost, with the abandonment reputation change).

- Create a warning in the calendar that triggers when the company needs to head to the target system to undertake the mission, in order to avoid having it expire.

- Optional reputation effects of negotiating, such as a small loss with the employer when their patience is exhausted or when you walk away.

- if mission refreshes while someone is looking at it, it should tell them

- Enemy pilot quality follows reputation only; consider varying it by opponent, such as pirates below the average and Great House regulars above it.

- Relative strength ignores pilot rank on both sides, so a "close fought" rating can hide a big skill gap.

- The challenge rating counts mechs in lances but not their weight: two lights meet the same tonnage as two assaults.

- Every enemy is a combat vehicle at even odds (`MissionTuning.VehicleChance`) whoever the opponent. Consider varying the share by opponent, such as more vehicles for pirates and local forces.

- VTOLs (the Warrior and Igor models) and the SRM carriers are left out of the vehicle catalog: VTOLs need flight rules and the carriers' SRM-10 launchers aren't modelled. Bring them into the opposition.

### Salvage Screen

- Make the list reasonable

- I'm getting 0 picks a lot for some reason

- Spacebar shouldn't press buttons

- See mech conditions in the salvage screen

- Should you even get salvage if you left a patrol mission?

- Show how many picks claiming a mech whole would leave over, or how far over the allotment it goes, before you select it.

- Don't close the screen for everyone at once.  Each person closes it when they want.

### Take and Hold

- Dropship drops off reinforcements

- When you take the point, some npc units spawn and they infiltrate the buildings.  That's why you can't immediately lose control of the zone.

## Combat

### Unit AI

- Long route searches on hilly maps still take 20–250 ms each. The per-step budget caps how many run, but one long search can still cost a frame. Consider caching routes, a coarser search grid, or spreading a search over several steps.

- Firing-position searches take about 20 ms each when a mech's target is hidden, and repeat every second for each mech that can't see its target. On hilly maps this dominates long battles: in one probe, 80 s of a 94 s run. Cache the result while neither mech has moved far, or cap the candidates checked.

- Enemy tactics to tune later: twisting the torso to show healthy armour, jump jets to break line of sight or cross obstacles, and cover-seeking.

- Enemies in a standard battle that lose contact settle in their lane and wait, so a battle can stall if the company doesn't come to them (seen in the 4-v-4 terrain engagement). Have them search the last known positions.

- A mech that pulled back keeps pulling back once its group loses contact, because pull-backs are only reconsidered in contact. A Panicked pilot can stand at its pull-back spot, heat limit 12, for the rest of the battle.

- The scout threshold of 97 km/h only admits lights that walk 7 or 8 (Jenner, Locust, Spider). The Firestarter and Flea run at 90 km/h and count as line. Consider 90 km/h.

- Scout ranging and fire-support trailing apply only to a standard battle's advance. Patrols and Take and Hold waves could use them too.

- The AI ignores signature: scouts race ahead fully visible, no one waits in woods to ambush, and heat limits don't weigh being seen.

- Fire support's push-back can move a firing position out of the sight it was chosen for, and the pushed goal isn't snapped to reachable ground.

- Supporting forces fighting alongside the company could use the enemy tactics layer, which is written for any AI-controlled side.

- Enemies don't weigh the target's speed when choosing targets or deciding to run; they could favour slow targets.

- An enemy whose surrender was refused while armed, and which then loses its last weapon, neither surrenders again nor flees.

- A mech whose only working weapons are LRMs doesn't back away when its target is inside their minimum range. In the Lunar catapult engagement (`TerrainEngagements` test) this stalls the battle.

- Mechs' preferred range is a third of each weapon's reach, weighted by full damage. It ignores laser damage falloff and LRMs' freedom from the range penalty, so LRM boats could stand further off and laser mechs could close in.

- Combat vehicles use the mech tactics unchanged. Tanks don't keep their front armour toward the enemy, turretless vehicles such as the Hetzer don't aim with the hull deliberately, and hovercraft don't seek water routes the company can't follow.

### Balance

- Re-measure the skill-growth averages. The Sensors and Piloting weights were calibrated on November 24, 2026 under the old detection ranges, and Piloting checks became far more frequent with the December 2026 rolling knockdown window.

- Whole-mech salvage cost goes by weight class (6/9/12/15 picks); consider scaling it with tonnage or the mech's value, so a 20-ton and a 35-ton Light don't cost the same.

- Give the remaining weapons (autocannons, PPCs, SRMs, machine guns, flamers) their own maximum-range penalties instead of the shared +4; lasers and LRMs already have theirs.

- Sight is checked from 5.25 m up for every chassis, about waist height on a Griffin, so a tall mech can't see or fire over cover its head clears; consider scaling it with the mech's height.  Consider calculating it for each weapon individually from their mount points. The firing arc fill's sight field (`BattlefieldTerrain.SightField`) uses the same eye height and would need the same change.

### Main Tactical View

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

- A destroyed combat vehicle only settles at a tilt. Leave a burning, smoking wreck instead.

### Mech Details Panel

- The speed gauge reads 0 km/h while a mech is jumping; show the jump's ground speed, which the to-hit tooltip already does.

- An inspected enemy's ammo gauge shows its shots, though the rules say enemy ammunition is never known.

### Debriefing Screen

- Get rid of a ton of noise

- Spacebar shouldn't press buttons

### Tactical UI

- A clearer PAUSED cue than the flashing pause button.

- Alert lines can hide behind the drop, surrender and waiting banners.

- The drop phase's opening view doesn't allow for the sidebar.

## Terrain

### Map Generation

- It seems like roads going over bridges make for problems.  Don't have the road itself go over the bridge, but just meat it at either end, and give the bridge a speed boost equivalent to the road.

- Bridge decks are plain concrete with no road markings. Carry the asphalt and the yellow lines across them.

- Asphalt is the same in every biome. Consider a dustier tint in the desert and a paler one on the moon, keeping the markings.

- Cliff bands around the cleared drop zones and rendezvous follow those areas' straight edges, so from above they form rectangular rings. Vary the clear areas' edges so the cliffs around them look natural.

- Where a scarp is only a cell or two wide, faint streaks of grass colour show on the rock face.

- Weapons fire (missiles, autocannon, explosions) could knock trees down.

- Routes ignore woods on a clear straight line; consider making route straightening weigh trees so mechs skirt woods when a clearing is close.

- The ground and minimap woodland shade doesn't update as trees fall.

- Add a proper tree crack-and-crash sound (it currently reuses the ground-impact clips).

- Other flora besides trees (grass, low scrub) as additional vegetation. Shrubs, cacti and fungi are drawn as tree types, so each still counts as a full tree for cover, slowdown and felling.

- Felling looks the same for every tree type: dead snags and cacti burst leaves like a broadleaf.

- Ledges filled in as cliff still look like gentle ground. Tint them like steep ground so players can see they can't stand there.

- A little stranded ground is left (about 0.05% of passable ground: thin strips along the arena edge and narrow channels). Jumps no longer land there, but a mech sliding along a cliff could still walk in. Consider marking it impassable with a finer check.

- Scatter small boulders around larger rock formations.

- Generation guarantees routes between deployment zones only for mechs, so a deep unbridged river (over 2.5 m) can cut tracked and wheeled vehicles off from the company. Guarantee routes for them too, such as by bridging or fording rivers that cross the arena.

- The talus boulders at cliff feet still use the old lump model; draw them with the new boulder and boulder pile formations so they match.

- Gaps in a rock formation are solid to the simulation: under a hoodoo's cap, between a boulder pile's stones, along a split boulder's crack. Sight and fire stop at an invisible cylinder. Consider a per-part solid or a radius-by-height profile.

- Fins and slabs fill only part of their round footprint, so their solid reaches well beyond the visible rock to the sides. Consider an elongated, rotated footprint for them.

- Buildings on a slope stand on plain concrete foundations. Consider steps, retaining walls or stilts on the downhill side for designs that suit them.

- Buildings stand only along streets. Outbuildings in back lots, such as sheds behind farmhouses or tanks behind plant halls, would make farms and industrial sites look more natural.

- Where two settlement streets meet, their ribbons simply overlap. Give street junctions the clean joins roads have.

- The Urban overlay for populous systems could use the new settlements: larger towns with more side streets and more core buildings.

## Testing

- The missions check `a patrol whose opposition is not grouped by leg is rejected` sometimes passes by chance, since it builds the patrol from a randomly generated offer; seed it

- The combat-ui check `claiming settles the mission and the whole mech joins the reserves` failed once in several runs; find out why and make it robust

- The `combat-ui` check "model-only contact accepts an actual mouse priority target" fails intermittently.

- The multiplayer checks wait a fixed number of frames for the network, so a wait can run out under load (`the battle runs once both toggles are off` failed once in a full run); wait by time instead.

- `scripts/mech capture` crashes in the NVIDIA driver (615.71) at start-up, before any game code runs.

- The combat-ui check `rendered mechs stand at the simulation hill elevation` is unreliable in slow rendered runs.

- `TestSalvageUi` (combat-ui) fails when the random campaign offers no raid or defense whose lightest enemy can be claimed whole (`Sequence contains no matching element`). Seed the campaign or choose the offer robustly.

- **Needs re-verification: historical full-battle stall.** `generated-terrain engagement completes without entering impassable terrain` failed on main on December 3, 4 and 6, 2026: mech-1 and enemy-1 were still attacking after 1,200 simulated seconds without a result. Source inspection at `a816b37` shows [RunEngagements](Tests/TerrainChecks.cs) now runs a 500-step skirmish (25 simulated seconds), checking movement, passability and firing rather than battle completion. That replacement does not establish whether the original stall is fixed. Recreate the long-battle scenario before closing this report; it has not been rerun as part of the documentation cleanup.
