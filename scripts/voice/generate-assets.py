# Renders gravelly pilot lines over the radio: Chatterbox clones each American Kokoro voice (am_* and af_*
# in voice-references/) speaking each line in LINES at each stress level, then ffmpeg adds grit and a cockpit
# radio band and encodes the result as Ogg Vorbis.
# Output: Assets/Audio/voice/<line>/<voice>_<level>.ogg, the game's own voice assets. A clip is rendered when it is
# missing, or when anything that shapes it (its text, its level's settings, its filters and encoding, or its
# reference clip) has changed since it was rendered; manifest.json, beside this script, records what each clip was
# rendered from. Delete a clip to render a new take.
import hashlib
import json
import subprocess
import tempfile
from pathlib import Path

import torchaudio as ta
from chatterbox.tts import ChatterboxTTS

# Line id (its output folder) and what the pilot says. The transcripts are in IDEAS.md, under Audio. The game finds clips by
# path, so add a new line's id to PilotVoices.Lines, and a new voice's to PilotVoices.All, in Scripts/PilotVoices.cs.
LINES = {
    "reporting-for-duty": "Reporting for duty, sir!",
    # Contact calls.
    "light-mech-spotted": "Light mech spotted!",
    "medium-mech-spotted": "Medium mech spotted!",
    "heavy-mech-spotted": "Heavy mech spotted!",
    "assault-mech-spotted": "Assault mech spotted!",
    # Acknowledging orders.
    "movement-ack": "On the way.",
    "target-ack": "Target acquired.",
    # Reports on the pilot's own mech.
    "panic": "We need to pull back!",
    "suffered-crit": "Systems damaged!",
    "suffered-component-loss": "Component lost!",
    "suffered-ammo-explosion": "My ammo's been hit!",
    "suffered-ejection": "Punching out!",
    "ammo-exhausted": "Weapon's dry!",
    "shutdown": "Shutting down!",
    "suffered-death": "No! No! NOOO! AAAAAHHHH!",
    # Reports on the pilot's target.
    "target-destroyed": "Target down!",
    "target-component-destroyed": "Component destroyed!",
    "enemy-ammo-explosion": "Their ammo is cooking off!",
    "target-ejected": "They're ejecting!",
    "target-pilot-killed": "I don't think they'll be walking away from that!",
    # Reports on the battle.
    "friendly-mech-destroyed": "Lancemate down!",
    "enemy-fleeing": "They're making a run for it!",
    "friendly-capture-begun": "We're claiming an objective.",
    "friendly-capture-complete": "The objective is ours.",
    "enemy-capture-begun": "They're taking the objective!",
    "enemy-capture-complete": "They've claimed it!",
    "enemy-surrender": "Sir, are we taking prisoners?",
    "enemy-fled": "They got away!",
    "patrol-point-reached": "Objective reached.",
}

# (level, exaggeration, cfg_weight). Higher exaggeration is more emotional and speeds speech up;
# a higher cfg_weight slows the pacing back down.
LEVELS = [
    ("calm", 1.2, 0.25),
    ("stressed", 1.2, 1.5),
]

# Pitch shift by voice prefix: am_ (American male) voices drop about two semitones, af_ (American female) keep theirs.
PITCH = {"am_": 0.89, "af_": 1.0}

# Push the low mids, drive into a soft clipper for rasp, then narrow to a radio band with a little bit crushing.
RADIO = ("equalizer=f=160:t=q:w=1:g=4,equalizer=f=2500:t=q:w=1.5:g=2,"
         "volume=9dB,asoftclip=type=atan,volume=-7dB,"
         "highpass=f=300,lowpass=f=3400,acrusher=bits=10:mix=0.3")

# Ogg Vorbis at quality 4, as the game's other sounds use: about a sixth of the WAV's size.
ENCODE = ["-c:a", "libvorbis", "-q:a", "4"]


def chain(ref: str) -> str:
    """The ffmpeg filter chain for a voice: its pitch shift, if any, ahead of the radio chain."""
    pitch = PITCH[ref[:3]]
    return RADIO if pitch == 1.0 else f"rubberband=pitch={pitch},{RADIO}"


def fingerprint(text: str, reference: Path, exaggeration: float, cfg_weight: float, filters: str) -> str:
    """A hash of everything that shapes one clip, so a change to any of it marks the clip for rendering again."""
    settings = {"text": text, "exaggeration": exaggeration, "cfg_weight": cfg_weight, "filters": filters,
                "encode": ENCODE, "reference": hashlib.sha256(reference.read_bytes()).hexdigest()}
    return hashlib.sha256(json.dumps(settings, sort_keys=True).encode()).hexdigest()


here = Path(__file__).resolve().parent
references_dir = here / "voice-references"
out = here.parent.parent / "Assets" / "Audio" / "voice"
manifest_path = here / "manifest.json"
manifest = json.loads(manifest_path.read_text()) if manifest_path.exists() else {}
references = sorted(path.stem for prefix in PITCH for path in references_dir.glob(f"{prefix}*.wav"))

# Work out what needs rendering first, so nothing loads the model when every clip is current.
jobs = []
for line, text in LINES.items():
    for ref in references:
        for level, exaggeration, cfg_weight in LEVELS:
            name = f"{line}/{ref}_{level}.ogg"
            stamp = fingerprint(text, references_dir / f"{ref}.wav", exaggeration, cfg_weight, chain(ref))
            if (out / name).exists() and manifest.get(name) == stamp:
                print(f"{name}: current")
            else:
                jobs.append((text, ref, exaggeration, cfg_weight, name, stamp))

if not jobs:
    print("Every clip is current.")
    raise SystemExit

print(f"Rendering {len(jobs)} clips.")
model = ChatterboxTTS.from_pretrained(device="cuda")
with tempfile.TemporaryDirectory() as scratch:
    for text, ref, exaggeration, cfg_weight, name, stamp in jobs:
        reason = "changed" if (out / name).exists() else "new"
        wav = model.generate(text, audio_prompt_path=str(references_dir / f"{ref}.wav"),
                             exaggeration=exaggeration, cfg_weight=cfg_weight)
        clean = Path(scratch) / "clean.wav"
        ta.save(str(clean), wav, model.sr)
        (out / name).parent.mkdir(parents=True, exist_ok=True)
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(clean), "-af", chain(ref), *ENCODE,
                        str(out / name)], check=True)
        # Recorded after each clip, so an interrupted run keeps what it finished.
        manifest[name] = stamp
        manifest_path.write_text(json.dumps(manifest, indent=2, sort_keys=True) + "\n")
        print(f"{name}: rendered ({reason}), {wav.shape[-1] / model.sr:.1f} s")
