# Locomotion

Runtime model contract.

## Shared locomotion

`Scripts/MechLocomotion.cs` uses a joint-position profile and gait profile per chassis. It articulates hips, knees and ankles beneath the existing leg damage roots, and shoulder pivots beneath arm roots. Upper-body weight transfer and torso twist use a waist pivot at the source `Torso_Twist` joint (kept on the centreline) without changing location ownership. The centre torso's `Pelvis` part (source geometry outside the `Torso_Twist` subtree) stays with the hip joints: it bobs and sways with the body but does not twist, lean or roll, so a twisting mech turns at the waist rather than at the hips. The same controller runs in combat and the hangar.

The grounded gait uses chassis-specific steps, overlapping stance phases, restrained shoulder movement and subtle body sway. Two-link leg articulation derives segment lengths and rest angles from each rig, lifts swing feet and keeps support feet at ground level. Cadence follows signed actual travel speed and model scale. Speeds above walking speed blend into the running stride; reversing plays walking backward. Stationary rotation produces alternating pivot steps. Stopping eases back to the neutral pose. Combat pause freezes the animation while leaving camera controls available.

Every prepared chassis has a weighted gait (confirmed November 27, 2026), replacing speed-proportional strides capped by nearly level hips, which made straight-legged source rigs step too frequently (see measurements below). `StrideSeconds` and level-hip reach remain fallback settings only. Combat supplies current walk/run speeds so heat/damage shorten strides.

Weighted gaits use these settings in `Data/mech-gaits.json`:

- `WalkCadence` and `RunCadence` are target footfalls per second. They set the stride amplitude to speed × stance ÷ cadence. The leg-reach cap still applies, so a chassis that cannot reach its target steps faster instead.

- `WalkStance` and `RunStance` are each foot's planted share of a stride, at least 0.5 so a foot is always down (except in a flight run). A shorter stance means fewer footfalls for the same stride. Walking defaults to 0.65 and running to 0.60.

- `WalkDip` and `RunDip` lower the hips, in model units, in the middle of double support, when the feet are furthest apart. The body rises again to vault over the planted leg in mid single support, so a nearly straight leg reaches further and the mech visibly shifts its weight. `Bob` is 0, because the old bob raised the hips as each foot landed.

- `FootRoll` is a pitch in radians. A landing foot touches down rocked back on its heel, settles flat by 20% of its stance, then rocks forward onto its toes from 55% to push off. It pivots about the heel's or toe's bottom corner, so that corner stays put and the foot never slides. The corners come from each foot's own mesh bounds, because source feet are not always mirror images (the Spider's left heel reaches 0.37 m behind its ankle, its right 0.26 m). A swinging foot is lifted wherever its rolled heel or toe would otherwise dip below the ground.

- `MaxRunCadence` caps running footfalls per second (4.5 for every chassis). A run whose grounded stride would step faster becomes a *flight run*: its stance drops to at most 0.5, and further (to no less than 0.25) until full running speed lands footfalls no faster than the cap, so both feet are off the ground for the rest of each step. A run under the cap stays grounded. Whether a run flies is settled from the unit's current running speed, so damage or heat can ground it.

- `FlightBounce`, in model units, is how far the body arcs up in a flight run's airborne phase, exaggerated beyond a true ballistic arc (millimetres at these speeds) so the airtime reads. It sinks half as far at mid-stance, while each foot lands and pushes off with the hips held down by `RunDip`. The airtime fades in through the walk-to-run blend as the stance shortens.

The reach caps are found numerically: the longest stride amplitude for which every planted pose of each foot, with full dip and roll, stays within thigh plus shin. The walk, the grounded run and the flight run each have their own hip profile and cap. When a stride uses less than its reach, the dip and roll shrink in proportion.

`scripts/generate-mech-rigs.py` gives every chassis its weighted settings from the `weighted` block of `Data/mech-gaits.json`. Stance, cadence targets, dips and foot roll are interpolated by tonnage between its `from` (20 tons) and `to` (100 tons) ends: walking stance 0.58–0.60, cadence 2.0–1.2 walking and 2.7–1.6 running, walking dip 0.08–0.12, running dip 0.08–0.10 and foot roll 0.45–0.35. `fixed` adds `Bob` 0 and the 4.5 cap, and `FlightBounce` is 3% of the model's height (displayed height over the tonnage scale factor). A chassis's `tuned` or `default` settings override any of them. The Atlas, Jenner and Spider keep the values they were first tuned with, and the Jenner keeps a deeper crouch (`BodyDrop` 0.06, `RunDrop` 0.03).

At true BattleTech heights every chassis walks at 1.2–4.4 footfalls a second and runs at 1.6–4.5, with no foot ever below the ground:

| Chassis | Walk footfalls/s (before) | Run footfalls/s (before) | Run |
|---|---|---|---|
| Atlas | 1.2 (4.0) | 2.0 (4.8) | grounded |
| Marauder | 1.5 (1.6) | 2.0 (2.1) | grounded |
| Griffin | 2.5 (7.2) | 4.0 (8.7) | grounded |
| Wolverine | 2.7 (9.3) | 4.2 (10.5) | grounded |
| Jenner | 4.0 (14.6) | 4.5 (18.1) | 13% airborne |
| Spider | 4.0 (8.4) | 4.5 (10.3) | 8% airborne |
| Cicada | 4.4 (11.3) | 4.5 (12.1) | 13% airborne |
| Locust | 4.0 (7.2) | 4.5 (6.8) | 8% airborne |

Flight runs are the Locust, Commando, Spider, Jenner, Assassin and Cicada; the Commando and Assassin barely leave the ground. A few fast lights (Javelin, Firestarter) reach the cap's half stance without any airtime, running on one planted foot. Assault mechs walk slowest, at 1.2–1.6. The Cicada's walk, at 4.4, is the fastest; walks never leave the ground.

The Locust's running settings, from its earlier lighter, loping run, are a 0.50 running stance, a deeper landing compression (`RunDrop` 0.07), a higher foot recovery (`RunLift` 0.16) and more forward lean (0.05). Its `RunBounce` (the body lowest as each foot lands, rising through mid-stance) is retired in favour of its flight bounce; the setting remains for gaits that are not flight runs.

Reverse uses the walking stride. Stationary pivot-step lengths, foot lift, arm swing, sway, lean and body drop retain each chassis's settings in `Data/mech-gaits.json`. When importing another rig, rerun the generator and check that a support foot stays in contact and that no foot sinks below the ground.

Generic chassis receive the shared movement speed immediately and retain their static geometry until imported. New imported models inherit weighted gaits from the generator and their leg-reach caps through `BuildLocomotionRig` without a chassis-specific speed or stride exception.

Jump jet exhaust lives in `Scripts/JumpJets.cs`. No model has authored jet markers. `PlaceJumpJets` puts one nozzle per location holding jets in the installed loadout, measured from rest-pose bounds when the model is built. Torso nozzles sit on the back face (+Z) of the location's bounds, 30% up from its bottom, aimed 20° rearward of straight down. Leg nozzles hang from the ankle pivot at the sole, aimed straight down, so they follow the jump poses; generic models use the bottom of the leg's bounds. Nozzle radius grows with the square root of the location's jet count. Plume nodes (`JumpJet_<Location>`) are built on the first jetting and are left out of rest bounds, pick bounds and `LocationCenter`.
