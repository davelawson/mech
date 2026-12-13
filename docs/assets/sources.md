# Sources

Offline asset preparation and provenance.

## Artwork

The retained runtime artwork is `Assets/dropship-office-missions.png`, `Assets/inner-sphere-3025-starscape.jpg`, and the mech illustrations, personnel portraits and hangar background in `Assets/Roster/`. The active GLBs and their required companion textures live in `Assets/Models/`. Unused office/map iterations, Trellis experiments and the standalone Awesome reference were removed on October 26, 2026. [Historical prompts](office-art.md) describe provenance; their intermediate images are no longer retained. Models are rebuilt from external MW5 exports; see [mech models](mech-preparation.md#preparing-models), [vehicle models](vehicle-preparation.md) and [DropShip models](dropship-preparation.md).

## Faction emblems

`Assets/Factions/{davion,kurita,liao,marik,steiner,comstar,pirates,local-forces}.png` are 256 × 256 transparent RGBA PNG emblems displayed in the mission offers panel (`MissionsPanel`) for the five Great Houses, ComStar, pirates and local forces.

- **Sources (retrieved December 8, 2026 from Sarna.net):**
  - `davion.png`: `File:Federated_Suns_Logo.png`
  - `kurita.png`: `File:Draccombine.gif`
  - `liao.png`: `File:Capellan_Confederation_logo.png`
  - `marik.png`: `File:Free_Worlds_League_logo.png`
  - `steiner.png`: `File:House_Steiner_Logo.jpg`
  - `comstar.png`: `File:WOT_Comstar_icon_COLOR_clear.png`
  - `pirates.png`: `File:Tortugan_Phalanx_logo.png`
  - `local-forces.png`: `File:Periphery_March_Militia_-Brigade_logo.png`

- Each source image was trimmed of empty alpha padding and downscaled cleanly with Lanczos resampling into a 256 × 256 transparent square with lossless Godot import and mipmaps.

- Third-party BattleTech faction artwork retains its original rights; this project does not assert ownership or a new license over it.

## Sources and licences

Every sound and track except *First Light*, the pilot voices and vehicle loops is **CC0** (public domain); crediting is optional, but they are listed here. Files keep their original names under `Assets/Audio/<pack>/`. The pilot voices in `voice/` are made for this project by the [voice tools](voice-tools.md#voice-tools); the models that render them are licensed as shown.

| Folder | Source | Author | Licence |
| --- | --- | --- | --- |
| `kenney-interface/` | [Interface Sounds](https://opengameart.org/content/interface-sounds) (also [kenney.nl](https://kenney.nl/assets/interface-sounds)) | Kenney | CC0 (`License.txt`) |
| `kenney-scifi/` | [Sci-Fi Sounds](https://opengameart.org/content/sci-fi-sounds) (also [kenney.nl](https://kenney.nl/assets/sci-fi-sounds)) | Kenney | CC0 (`License.txt`) |
| `cc0-sfx/` | [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx) | rubberduck | CC0 |
| `music/first-light.ogg` | Original launch score synthesized with `python3 scripts/audio/first-light.py` and encoded by ffmpeg/libvorbis | This project | Made for this project |
| `music/menu-music.ogg` | [Menu Music](https://opengameart.org/content/menu-music) | mrpoly | CC0 |
| `music/observing-the-star.ogg` | [Another space background track](https://opengameart.org/content/another-space-background-track) | yd | CC0 |
| `music/battle-theme-a.mp3` | [Battle Theme A](https://opengameart.org/content/battle-theme-a) | cynicmusic | CC0 |
| `vehicle-sfx/` | Synthesized by `scripts/audio/synthesize-vehicle-sounds.py` (Python standard library, encoded by ffmpeg/libvorbis): engines, tracks, wheels and rotor as seamless 4 s loops. Rerun it after changing a sound | This project | Made for this project |
| `voice/` | Rendered by `scripts/voice/generate-assets.py`: [Chatterbox](https://huggingface.co/ResembleAI/chatterbox) cloning [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) voices | This project | Models: Chatterbox MIT, Kokoro-82M Apache 2.0 |
