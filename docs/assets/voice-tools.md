# Voice tools

Offline asset preparation and provenance.


Pilot voice lines are rendered offline with text-to-speech by the tools in `scripts/voice/`. The game never runs them. Export presets leave out `scripts/*`, and `scripts/voice/.gdignore` stops Godot importing the WAVs there.

- **Setup:** install `uv`, `ffmpeg` (built with the `rubberband` filter) and `espeak-ng`, then run `uv sync` in `scripts/voice/`. `pyproject.toml` and `uv.lock` pin the environment: Python 3.11, Chatterbox, Kokoro, and `setuptools` below 81, because Chatterbox's watermarker still imports `pkg_resources`. Chatterbox wants an NVIDIA GPU (`device="cuda"`). The first run downloads the model weights, a few GB, into the Hugging Face cache outside the project.

- **Run** a tool from that folder with `uv run python <script>.py`:
  - `kokoro_voices.py` renders one sample sentence in each of Kokoro's English voices into `voice-references/`, for auditioning. It leaves out `af_nicole`, who speaks too slowly for radio calls.
  - `generate-assets.py` has every American Kokoro voice in `voice-references/` (`am_*` and `af_*`) speak each line in its `LINES` table, cloned with Chatterbox at two stress levels, calm and stressed, then uses ffmpeg to add grit and a radio band. The lines are every pilot line under Audio in `IDEAS.md` (contact calls, order acknowledgements and battle reports) plus reporting for duty; a line's id, its folder, is named after the event it reports, such as `target-destroyed`. A line renders before the game plays it: only the lines in `PilotVoices.Lines` are checked for and used. Male voices (`am_*`) are pitched down about two semitones first; female voices (`af_*`) keep their pitch. It encodes each clip as Ogg Vorbis (quality 4) straight into the game's assets, `Assets/Audio/voice/<line>/<voice>_<level>.ogg`. It renders a clip when it is missing or when anything that shapes it has changed since it was rendered: the text, its level's exaggeration and `cfg_weight`, its filters and encoding, or its reference clip. `scripts/voice/manifest.json` records a fingerprint of those for each clip, and is committed with the clips, so a fresh checkout does not render them all again. Other clips are left alone, and when every clip is current the model is not loaded. Delete a clip to get a new take.

- **Reference clips:** Chatterbox copies the voice of a 5 to 10 second reference clip, given as `audio_prompt_path`. The clips in `voice-references/` are kept in the repo so pilot voices can be reproduced.

- **Output:** `generate-assets.py` writes the shipped clips to `Assets/Audio/voice/`, where the export includes them like any other sound. Audition them there, delete any bad take and run it again, and commit the clips, their `.import` files and `manifest.json` once a batch is settled: git keeps every version of a binary file, so a re-render committed again grows the repository.

- Chatterbox adds an inaudible watermark to everything it renders.
