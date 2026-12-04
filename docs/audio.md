# Audio

Every sound plays through a **cue**, a name in `Cue` (`Scripts/Sound.cs`). Call sites name the cue; `SoundBank.Cues` maps it to files, a bus, a base level, random pitch spread, a voice cap and a cooldown. To change a sound, change its files in that table. No other code changes. A cue with several files picks one at random on each play.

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
| Knockdown | `Knockdown` | When the fallen mech hits the ground; `StandUp` as it starts to rise |
| Heat at or above 40 | `HeatWarning` | Flat alarm every 2 s while any of the player's own active mechs is that hot and the battle runs |

## Music

| Context | When | Track |
| --- | --- | --- |
| Menu | Main menu, Audio, lobby and draft | *Menu Music* |
| Strategy | Office, star map, hangar and the other strategic screens | *Another space background track* |
| Combat | A battle in progress | *Battle Theme A* |

Tracks loop. A change of context crossfades over 1.5 s, and the playing context never restarts.

## Voice limits

Each cue has a voice cap (for example 6 for shell explosions and 8 for footsteps) and a minimum gap between plays. A missile salvo or a long exchange therefore never stacks dozens of copies. The interface has 24 flat voices; each battlefield world has 48 positional ones. `SoundPlayer.Recent` records the cues actually played, which lets tests check sound routing in headless runs.

## Pilot voices

Each MechWarrior speaks in one of the voices in `PilotVoices.All` (`Scripts/PilotVoices.cs`), saved as the voice's id (`af_kore`) on the MechWarrior; see [Voices](design.md#voices-confirmed-december-4-2026) for how they are given and changed. A voice speaks each line in `PilotVoices.Lines` calm and stressed, from `Assets/Audio/voice/<line>/<voice>_<level>.ogg`.

- The game finds a clip by that path, never by listing the folder, which an exported game cannot do reliably. A new voice therefore needs its id added to `PilotVoices.All`, and a new line its folder added to `PilotVoices.Lines`, as well as its clips rendered. The `audio` tests check that every voice has every line at both levels.
- Voice clips play flat on the **Ui** bus, on a player of their own outside the cue table. `SoundPlayer.PlayVoice` plays one at once, cutting off the clip playing and any waiting: the rolodex uses it to preview a voice saying *Reporting for duty, sir!* (`reporting-for-duty`, calm). `SoundPlayer.QueueVoice` lets a radio call wait for the one playing, up to `VoiceQueueLimit` (3) waiting; battles use it for [contact calls](combat-design.md#alerts-confirmed-december-1-2026), which `CombatAlertWatch` attaches to the new contact's alert (`CombatAlert.Voice`) when one of the player's own mechs spotted it. `SoundPlayer.TryVoice` plays a clip only while no voice plays or waits, and otherwise drops it: battles use it for [order answers](combat-design.md#battlefield-controls), *On the way.* (`movement-ack`) and *Target acquired.* (`target-ack`), which would be stale by the time a queue let them play. [Pilot, target and battle reports](combat-design.md#alerts-confirmed-december-1-2026) ride on alerts too, or on a `Radio` alert, which is only a call and never a feed line; the minor ones (`CombatAlert.Chatter`: systems damaged, weapon dry, component destroyed) use `TryVoice`, the rest `QueueVoice`. `PilotVoices.Clip(unit, line)` picks a mech's MechWarrior's clip, stressed once they are Stressed or Panicked.

## Voice tools

Pilot voice lines are rendered offline with text-to-speech by the tools in `scripts/voice/`. The game never runs them. Export presets leave out `scripts/*`, and `scripts/voice/.gdignore` stops Godot importing the WAVs there.

- **Setup:** install `uv`, `ffmpeg` (built with the `rubberband` filter) and `espeak-ng`, then run `uv sync` in `scripts/voice/`. `pyproject.toml` and `uv.lock` pin the environment: Python 3.11, Chatterbox, Kokoro, and `setuptools` below 81, because Chatterbox's watermarker still imports `pkg_resources`. Chatterbox wants an NVIDIA GPU (`device="cuda"`). The first run downloads the model weights, a few GB, into the Hugging Face cache outside the project.
- **Run** a tool from that folder with `uv run python <script>.py`:
  - `kokoro_voices.py` renders one sample sentence in each of Kokoro's English voices into `voice-references/`, for auditioning. It leaves out `af_nicole`, who speaks too slowly for radio calls.
  - `generate-assets.py` has every American Kokoro voice in `voice-references/` (`am_*` and `af_*`) speak each line in its `LINES` table, cloned with Chatterbox at two stress levels, calm and stressed, then uses ffmpeg to add grit and a radio band. The lines are every pilot line under Audio in `IDEAS.md` (contact calls, order acknowledgements and battle reports) plus reporting for duty; a line's id, its folder, is named after the event it reports, such as `target-destroyed`. A line renders before the game plays it: only the lines in `PilotVoices.Lines` are checked for and used. Male voices (`am_*`) are pitched down about two semitones first; female voices (`af_*`) keep their pitch. It encodes each clip as Ogg Vorbis (quality 4) straight into the game's assets, `Assets/Audio/voice/<line>/<voice>_<level>.ogg`. It renders a clip when it is missing or when anything that shapes it has changed since it was rendered: the text, its level's exaggeration and `cfg_weight`, its filters and encoding, or its reference clip. `scripts/voice/manifest.json` records a fingerprint of those for each clip, and is committed with the clips, so a fresh checkout does not render them all again. Other clips are left alone, and when every clip is current the model is not loaded. Delete a clip to get a new take.
- **Reference clips:** Chatterbox copies the voice of a 5 to 10 second reference clip, given as `audio_prompt_path`. The clips in `voice-references/` are kept in the repo so pilot voices can be reproduced.
- **Output:** `generate-assets.py` writes the shipped clips to `Assets/Audio/voice/`, where the export includes them like any other sound. Audition them there, delete any bad take and run it again, and commit the clips, their `.import` files and `manifest.json` once a batch is settled: git keeps every version of a binary file, so a re-render committed again grows the repository.
- Chatterbox adds an inaudible watermark to everything it renders.

## Sources and licences

Every sound and track except the pilot voices is **CC0** (public domain); crediting is optional, but they are listed here. Files keep their original names under `Assets/Audio/<pack>/`. The pilot voices in `voice/` are made for this project by the [voice tools](#voice-tools); the models that render them are licensed as shown.

| Folder | Source | Author | Licence |
| --- | --- | --- | --- |
| `kenney-interface/` | [Interface Sounds](https://opengameart.org/content/interface-sounds) (also [kenney.nl](https://kenney.nl/assets/interface-sounds)) | Kenney | CC0 (`License.txt`) |
| `kenney-scifi/` | [Sci-Fi Sounds](https://opengameart.org/content/sci-fi-sounds) (also [kenney.nl](https://kenney.nl/assets/sci-fi-sounds)) | Kenney | CC0 (`License.txt`) |
| `cc0-sfx/` | [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx) | rubberduck | CC0 |
| `music/menu-music.ogg` | [Menu Music](https://opengameart.org/content/menu-music) | mrpoly | CC0 |
| `music/observing-the-star.ogg` | [Another space background track](https://opengameart.org/content/another-space-background-track) | yd | CC0 |
| `music/battle-theme-a.mp3` | [Battle Theme A](https://opengameart.org/content/battle-theme-a) | cynicmusic | CC0 |
| `voice/` | Rendered by `scripts/voice/generate-assets.py`: [Chatterbox](https://huggingface.co/ResembleAI/chatterbox) cloning [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) voices | This project | Models: Chatterbox MIT, Kokoro-82M Apache 2.0 |
