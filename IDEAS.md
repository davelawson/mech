# MECH GAME PROJECT OUTSTANDING IDEAS
This file serves as a repository for ideas that await implementation or further design at a later point.  This is not the plan for the next development task, but rather a wishlist of future features and a repository for issues that will require fixes.

## Lobby
Right click shouldn't go back a screen here.

## Strategy Layer
### Drafting Interface
Right clicking shouldn't go back

### Deployment Interface

### Calendar Interface

### Briefing Interface
- While in the briefing, give access to view the battlefield in the actual 3d view, so the player can explore it and come up with ideas and strategies.  Some missions might prohibit this, and sometimes the map could be wrong.
- Don't show exactly what mechs you're going up against.

### Hangar Interface
- Add control for selling systems from inventory
- swapping pilot from the mech hangar view shouldn't require a confirmation
- mouse over on ammo stacks should specify how many shots are contained within that slot/system
- buying and selling mechs
- Add a per-mech history, like the MechWarriors' service history (pilots, kills, damage taken, battles fought)
- repair at the same time as refitting.  Maybe clicking on repair armour sets armour to be repaired, but still requires 'Apply'
- manually making and undoing a change on a mech still triggers a refitting job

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

### Mission Screen
- Contract negotiation
- if mission refreshes while someone is looking at it, it should tell them

## Tactical Layer

### Map Generation
- It seems like roads going over bridges make for problems.  Don't have the road itself go over the bridge, but just meat it at either end, and give the bridge a speed boost equivalent to the road.
- roads in t-junctions are off.  the top of the T is great, but the stem doesn't seem to completely connect to the other road, leaving a small gap.
- Make the roads look more like asphalt than dirt.
- hills and slopes should be more visible, cliff-faces (impassable slopes) should be clearly indicated with a sharper contrast along the edges of the area.
- trees should be more spread out
- cover should be determined by # of tress in a corridor between the shooter and target, with trees closer to the target counting for more

### Take and Hold
- Dropship drops off reinforcements
- When you take the point, some npc units spawn and they infiltrate the buildings.  That's why you can't immediately lose control of the zone.

### Top Bar

### Unit AI
- Firing-position searches take about 20 ms each when a mech's target is hidden, and repeat every second for each mech that can't see its target. On hilly maps this dominates long battles: in one probe, 80 s of a 94 s run. Cache the result while neither mech has moved far, or cap the candidates checked.
- Enemy tactics to tune later: twisting the torso to show healthy armour, jump jets to break line of sight or cross obstacles, and cover-seeking.
- Enemies in a standard battle that lose contact settle in their lane and wait, so a battle can stall if the company doesn't come to them (seen in the 4-v-4 terrain engagement). Have them search the last known positions.
- A mech that pulled back keeps pulling back once its group loses contact, because pull-backs are only reconsidered in contact. A Panicked pilot can stand at its pull-back spot, heat limit 6, for the rest of the battle.
- The scout threshold of 97 km/h only admits lights that walk 7 or 8 (Jenner, Locust, Spider). The Firestarter and Flea run at 90 km/h and count as line. Consider 90 km/h.
- Scout ranging and fire-support trailing apply only to a standard battle's advance. Patrols and Take and Hold waves could use them too.
- Fire support's push-back can move a firing position out of the sight it was chosen for, and the pushed goal isn't snapped to reachable ground.
- Supporting forces fighting alongside the company could use the enemy tactics layer, which is written for any AI-controlled side.
- Enemies don't weigh the target's speed when choosing targets or deciding to run; they could favour slow targets.
- An enemy whose surrender was refused while armed, and which then loses its last weapon, neither surrenders again nor flees.

### Mech Cards

### Balance
- We should consider increasing the heat capacity for mechs.   Not the heat dissipation, but the amount that can be accrued before suffering for it.  This would hopefully lead to reducing the need to fully balance heat, and instead make it justifiable to overheat, even significantly to achieve a quick result.
- Give weapons their own maximum-range penalties instead of the shared +4, with some suffering much less at long range than others (i.e. lasers, LRMs).
- Weapons fire at any chance above zero. If mechs waste heat or ammunition on hopeless shots, add a minimum chance.

### Main Tactical View
- improved the mech details panel for selections
  - abbreviated systems list
    - show minimum and maximum range for each weapon
- destroyed components should remain, but with a shitty texture
- animation for mech falling over
- Improve terrain features
- animate flowing water: moving river surfaces, ripples and foam
- rivers that rise inside the map, from springs or lakes
- make it more visible while capturing objectives
- damage to the terrain should accumulate for a while, resulting in the battlefield looking scarred after long fights
- jumping over rocks makes weird
- enemy pilots should tend to be better in bigger mechs
- holding shift should allow Qing movement orders
- enhanced cooling while in water
- when a mech leaves the battlefield, they should become unselected, and their name and heat guage shouldn't be drawn
- when an enemy mech ejects or is otherwise defeated, friendly mechs should remove their focus on it
- Withdrawing during the three-second wind-down of a won battle still fails the mission.
- add a key that anchors the camera to a specific mech and shows a sort of 3rd person over the shoulder view for LOS visualization
- add a rolling window for evasiveness
- add an evasiveness indicator in the 3d view
- add an evasiveness indicator in the mech details with tooltips
- incorporate piloting checks as part of evasiveness

### Mech Details Panel
- The speed gauge reads 0 km/h while a mech is jumping; show the jump's ground speed, which the to-hit tooltip already does.
- Maintain range should begin disabled
- Maintain range slider should go down to 50.

### Salvage Screen
- Make the list reasonable
- I'm getting 0 picks a lot for some reason
- Spacebar shouldn't press buttons
- See mech conditions in the salvage screen
- Should you even get salvage if you left a patrol mission?

### Debriefing Screen
- Get rid of a ton of noise
- Spacebar shouldn't press buttons

### Tactical UI
- on pale terrain types (ie. desert) indicators aren't visible enough.  That means, selection circles, movement targets, box selection, etc.

## Video

## Audio

## File Menu
- Display wealth, funds, date, and company name for each save

## Testing
- The missions check `a patrol whose opposition is not grouped by leg is rejected` sometimes passes by chance, since it builds the patrol from a randomly generated offer; seed it
- The multiplayer check `a fast-forwarding battle's button stops flashing and names the other player` fails about one run in four, even run alone; make it robust to timing
- The combat-ui check `claiming settles the mission and the whole mech joins the reserves` failed once in several runs; find out why and make it robust
