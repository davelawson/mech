# Runtime

Audio routing and playback.

## Battlefield sound

- Every weapon fires with a sound by kind at its muzzle, and each shell, PPC bolt, missile and machine-gun round sounds where it lands, timed with its effect. Laser hits, destroyed locations, destroyed mechs, critical hits and ammunition explosions sound at the struck location.

- Mechs plant each foot audibly, heavier chassis lower and louder. Jump jets roar for the whole flight and land with a thud. A knockdown crashes when the mech hits the ground, and servos whine as it rises.

- Combat vehicles run their engines while crewed and active: a diesel on tracked vehicles, a lighter engine on wheeled ones and a turbine on hovercraft. Heavier vehicles sound deeper. The engine's pitch and level climb with the vehicle's speed, and tracks clank or tyres rumble louder as it gets moving. A stunned crew, a killed or departed crew, or a wreck falls silent.

- Sounds are positional around the camera's focus and quieter when zoomed out. Undetected enemies make no sound. An alarm repeats every 2 s while any of the player's own active mechs has heat at or above 40 and the battle is running; that mech's card flashes with it. Other players' mechs never sound it.

- Cue files are listed under [Battlefield](#battlefield), playback caps under [Voice limits](#voice-limits), and attribution under [audio sources](../assets/sources.md#sources-and-licences).

## Audio

Every sound plays through a **cue**, a name in `Cue` (`Scripts/Sound.cs`). Call sites name the cue; `SoundBank.Cues` maps it to files, a bus, a base level, random pitch spread, a voice cap and a cooldown. To change a sound, change its files in that table. No other code changes. A cue with several files picks one at random on each play.

## Interface

- Every button in the app, office hotspots included, ticks on mouse hover while enabled and clicks when pressed. `CommandApp` connects each button as it enters the tree, so new buttons need no wiring.

- `Ui.Sound(button, cue)` replaces a button's press sound; `Ui.Silent(button)` removes it.
  - **Confirm:** Establish Company / Confirm Lance, Apply, Quick Launch, Accept Mission, Launch, Start Campaign.
  - **Back:** Back and Close buttons, Cancel Journey, Cancel Repair, and dialog actions named Close, Cancel or Back.

- Right-click and Escape back gestures play the back sound when they close something.

- **UiError** sounds when time cannot advance in co-op.

## Battlefield

Battlefield sounds are positional. They play in the battlefield's own 3D world, heard by a listener that hangs above the camera's ground focus, higher as the view zooms out. Distant fights are quieter and pan left or right with the camera. A joined co-op player hears the replicated battle the same way.

Sounds follow what the player can see. An undetected enemy's shots, steps and jets are silent, as their effects are.

| Moment | Cue | Notes |
| --- | --- | --- |
| Laser, PPC, flamer, autocannon or missile rack fires | `FireSmallLaser`, `FireLargeLaser`, `FirePpc`, `FireFlamer`, `FireAutocannon`, `FireMissiles` | At the muzzle. Pitch falls with caliber: AC/20 lowest, AC/2 highest; LRM-20 lower than LRM-5. One launch sound per salvo |
| Machine gun round | `FireMachineGun` | Per tracer round, capped |
| Laser hits | `LaserHit` | At the struck location |
| Shell lands (hit or ground) | `ShellExplosion` | When its fireball appears, pitched by caliber |
| PPC bolt lands | `PpcBurst` | When its burst appears |
| Missile lands (hit or ground) | `MissileExplosion` | Per missile, capped |
| Machine gun round lands | `BulletHit` / `ImpactGround` | Hit or miss |
| Location destroyed | `LocationDestroyed` | Per destroyed location |
| Mech destroyed | `MechDestroyed` | Replaces the location sounds of the killing shot |
| Critical hit / ammunition explosion | `CriticalHit` / `AmmoExplosion` | At the critical location |
| Foot planted | `Footstep` | Each foot as its swing ends (`MechModel.Footfalls`). Heavier mechs thud lower and louder |
| Jumping | `JumpJets` | Loops from the mech while airborne; `Landing` on touchdown |
| Vehicle running | `EngineTracked` + `Tracks`, `EngineWheeled` + `Wheels`, `EngineHover` | Loops from the vehicle while it is seen and `Active` (`CombatAudio.Engine`). Pace is its speed over its undamaged running speed, eased over 0.4 s, frozen while paused. Engine pitch is 0.8–1.25× of 1.15 (10 t) to 0.85 (100 t), rising 5 dB with pace; the rolling loop fades in by 55% pace. Each vehicle has its own ±6% pitch |
| Knockdown | `Knockdown` | When the fallen mech hits the ground; `StandUp` as it starts to rise |
| Heat at or above 40 | `HeatWarning` | Flat alarm every 2 s while any of the player's own active mechs is that hot and the battle runs |

Looping players (`SoundPlayer.Loop`, `FlatLoop`) play a looping copy of an Ogg stream, so loops have no gap, while one-shot cues sharing the file still end. The [model viewer](../ui/model-viewer.md#animations) plays vehicle loops flat, including `Rotor` for a flying VTOL.

## Music

The opening scene plays *First Light* once on the Music bus with the saved audio settings. The drop uses the Sfx bus for the jets, incoming fire, explosions, landings and footfalls. Stressed pilot recordings on the Ui bus cover the initial contact, target acknowledgement, ammo explosion, takedown, new contact and call to pull back. Skipping the scene stops the score, effects and radio. The following tracks start with the main menu.

| Context | When | Track |
| --- | --- | --- |
| Menu | Main menu, Audio, lobby and draft | *Menu Music* |
| Strategy | Office, star map, hangar and the other strategic screens | *Another space background track* |
| Combat | A battle in progress | *Battle Theme A* |

Tracks loop. A change of context crossfades over 1.5 s, and the playing context never restarts.

## Voice limits

Each cue has a voice cap (for example 6 for shell explosions and 8 for footsteps) and a minimum gap between plays. A missile salvo or a long exchange therefore never stacks dozens of copies. The interface has 24 flat voices; each battlefield world has 48 positional ones. `SoundPlayer.Recent` records the cues actually played, which lets tests check sound routing in headless runs.

## Buses and settings

- Buses: **Master**, with **Music**, **Sfx** (battlefield) and **Ui** (interface) sending to it. `SoundBank.EnsureBuses` creates them at startup, so the project needs no bus-layout resource.

- Main menu **Audio** sets Master, Music, Effects and Interface levels from 0 to 100 in steps of 5, plus **Mute all sound**.
  - A level of 0 mutes its bus.
  - Changes apply and save at once to `user://settings.cfg` (`CommandApp.SettingsPath`), outside every save slot.
  - Defaults: 80, with music at 60.
  - Right-click, Escape and **Back** close the panel.

- In battle, the Combat menu's **Audio** opens the same panel over the battlefield.
  - The battle stays paused while it is open. Opening the Combat menu already set your pause; in co-op, that pauses everyone.
  - The battle theme keeps playing, so music levels can be judged against it.
  - Right-click, Escape and **Back** return to the Combat menu with **Resume** focused; they do not resume the battle.
  - It is not offered on the opponent and force selection screens or on the results.

## Pilot voices

Each MechWarrior speaks in one of the voices in `PilotVoices.All` (`Scripts/PilotVoices.cs`), saved as the voice's id (`af_kore`) on the MechWarrior; see [Voices](../ui/personnel.md#voices) for how they are given and changed. A voice speaks each line in `PilotVoices.Lines` calm and stressed, from `Assets/Audio/voice/<line>/<voice>_<level>.ogg`.

- The game finds a clip by that path, never by listing the folder, which an exported game cannot do reliably. A new voice therefore needs its id added to `PilotVoices.All`, and a new line its folder added to `PilotVoices.Lines`, as well as its clips rendered. The `audio` tests check that every voice has every line at both levels.

- Voice clips play flat on the **Ui** bus, on a player of their own outside the cue table. `SoundPlayer.PlayVoice` plays one at once, cutting off the clip playing and any waiting: the rolodex uses it to preview a voice saying *Reporting for duty, sir!* (`reporting-for-duty`, calm). `SoundPlayer.QueueVoice` lets a radio call wait for the one playing, up to `VoiceQueueLimit` (3) waiting; battles use it for [contact calls](../ui/battle-feedback.md#alerts), which `CombatAlertWatch` attaches to the new contact's alert (`CombatAlert.Voice`) when one of the player's own mechs spotted it. `SoundPlayer.TryVoice` plays a clip only while no voice plays or waits, and otherwise drops it: battles use it for [order answers](../ui/combat-controls.md#battlefield-controls), *On the way.* (`movement-ack`) and *Target acquired.* (`target-ack`), which would be stale by the time a queue let them play. [Pilot, target and battle reports](../ui/battle-feedback.md#alerts) ride on alerts too, or on a `Radio` alert, which is only a call and never a feed line; the minor ones (`CombatAlert.Chatter`: systems damaged, weapon dry, component destroyed) use `TryVoice`, the rest `QueueVoice`. `PilotVoices.Clip(unit, line)` picks a mech's MechWarrior's clip, stressed once they are Stressed or Panicked.
