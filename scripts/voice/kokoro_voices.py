# Renders one sample per Kokoro English voice into voice-references/, to audition and use as Chatterbox reference clips.
from pathlib import Path

import numpy as np
import soundfile as sf
from kokoro import KPipeline

TEXT = ("Contact, two o'clock, eight hundred metres. Looks like a heavy. "
        "I'm moving to engage. Keep my flank covered and watch your heat.")

VOICES = {
    "a": ["am_adam", "am_echo", "am_eric", "am_fenrir", "am_liam", "am_michael", "am_onyx", "am_puck",
          "af_alloy", "af_aoede", "af_bella", "af_heart", "af_jessica", "af_kore", "af_nova",
          "af_river", "af_sarah", "af_sky"],
    "b": ["bm_daniel", "bm_fable", "bm_george", "bm_lewis", "bf_alice", "bf_emma", "bf_isabella", "bf_lily"],
}

out = Path(__file__).resolve().parent / "voice-references"
out.mkdir(exist_ok=True)
for lang, names in VOICES.items():
    pipeline = KPipeline(lang_code=lang, repo_id="hexgrad/Kokoro-82M")
    for voice in names:
        audio = np.concatenate([np.asarray(result.audio) for result in pipeline(TEXT, voice=voice)])
        sf.write(out / f"{voice}.wav", audio, 24000)
        print(f"{voice}: {len(audio) / 24000:.1f} s")
