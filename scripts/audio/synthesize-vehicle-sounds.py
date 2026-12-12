#!/usr/bin/env python3
"""Synthesizes the combat vehicles' looping sounds into Assets/Audio/vehicle-sfx/ (docs/assets/sources.md#sources-and-licences).

Every sound is built from oscillators, filtered noise and short struck-metal bursts, using only the Python standard library; ffmpeg
(with libvorbis) encodes the result. Each file is a seamless loop of LOOP_SECONDS: tones complete whole cycles in that time, repeating
events wrap round its end, and noise beds are crossfaded into their own start. The game raises each loop's pitch with the vehicle's
speed, so the files hold the sound at a steady cruise.

Usage: python3 scripts/audio/synthesize-vehicle-sounds.py [--out DIR] [--seed N]
"""

from __future__ import annotations

import argparse
import math
import random
import shutil
import subprocess
import tempfile
import wave
from array import array
from pathlib import Path

RATE = 32000
LOOP_SECONDS = 4.0
N = int(RATE * LOOP_SECONDS)
# Noise beds render this much longer, then their tail is crossfaded into their start.
FADE = RATE // 4
# Every tone's frequency is a whole multiple of this, so it completes whole cycles in one loop.
STEP = 1 / LOOP_SECONDS
TAU = 2 * math.pi


def tone_check(freq: float) -> float:
    if abs(freq / STEP - round(freq / STEP)) > 1e-9:
        raise ValueError(f"{freq} Hz does not complete whole cycles in {LOOP_SECONDS} s")
    return freq


# ---------------------------------------------------------------- building blocks

def silence(n: int = N) -> list[float]:
    return [0.0] * n


def white(rng: random.Random, n: int) -> list[float]:
    return [rng.uniform(-1, 1) for _ in range(n)]


def biquad(x: list[float], kind: str, freq: float, q: float = .707) -> list[float]:
    """An RBJ cookbook filter: lowpass, highpass or bandpass (constant peak gain)."""
    w = TAU * freq / RATE
    cos, alpha = math.cos(w), math.sin(w) / (2 * q)
    if kind == "low":
        b = [(1 - cos) / 2, 1 - cos, (1 - cos) / 2]
    elif kind == "high":
        b = [(1 + cos) / 2, -(1 + cos), (1 + cos) / 2]
    elif kind == "band":
        b = [alpha, 0, -alpha]
    else:
        raise ValueError(kind)
    a0, a1, a2 = 1 + alpha, -2 * cos, 1 - alpha
    b0, b1, b2 = b[0] / a0, b[1] / a0, b[2] / a0
    a1, a2 = a1 / a0, a2 / a0
    out = [0.0] * len(x)
    x1 = x2 = y1 = y2 = 0.0
    for i, sample in enumerate(x):
        y = b0 * sample + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        out[i] = y
        x2, x1, y2, y1 = x1, sample, y1, y
    return out


def bed(rng: random.Random, filters: list[tuple[str, float, float]], gain: float = 1) -> list[float]:
    """Filtered noise as a seamless loop: rendered long, its tail crossfaded with equal power into its start."""
    warm = RATE // 2
    x = white(rng, warm + N + FADE)
    for kind, freq, q in filters:
        x = biquad(x, kind, freq, q)
    x = x[warm:]
    out = x[:N]
    for i in range(FADE):
        t = i / FADE
        out[i] = out[i] * math.sin(t * math.pi / 2) + x[N + i] * math.cos(t * math.pi / 2)
    peak = max(1e-9, rms(out))
    return [gain * v / peak for v in out]


def harmonics(f0: float, amplitudes: list[float], rng: random.Random, vibrato: tuple[float, float] = (0, 0)) -> list[float]:
    """A tone with the given harmonic amplitudes and random phases. A vibrato of (depth Hz, rate Hz) bends the fundamental."""
    tone_check(f0)
    depth, rate = vibrato
    if depth:
        tone_check(rate)
    phases = [rng.uniform(0, TAU) for _ in amplitudes]
    out = [0.0] * N
    for i in range(N):
        t = i / RATE
        # The vibrato's phase integrates to zero over each of its whole cycles, so the loop still closes.
        base = TAU * f0 * t + (depth / rate * (1 - math.cos(TAU * rate * t)) if depth else 0)
        out[i] = sum(a * math.sin((k + 1) * base + p) for k, (a, p) in enumerate(zip(amplitudes, phases)))
    return out


def periodic(freq: float, fn) -> list[float]:
    """fn(phase 0–1) sampled at a repeating frequency."""
    tone_check(freq)
    return [fn((i * freq / RATE) % 1) for i in range(N)]


def pulse(freq: float, decay: float, attack: float = .05) -> list[float]:
    """A repeating envelope that swells over the first part of each cycle and dies away, as each firing of an engine does."""
    return periodic(freq, lambda p: min(1, p / attack) * math.exp(-max(0, p - attack) * decay))


def sine(freq: float, depth: float = 1, offset: float = 0) -> list[float]:
    return periodic(freq, lambda p: offset + depth * math.sin(TAU * p))


def burst(rng: random.Random, seconds: float, decay: float, resonances: list[tuple[float, float, float]],
          thump: tuple[float, float, float] | None = None, attack: float = .0008) -> list[float]:
    """One struck event: decaying noise rung through resonators (freq, q, gain), plus an optional low thump (freq, decay, gain)."""
    n = int(RATE * seconds)
    env = [min(1, i / (attack * RATE)) * math.exp(-i / (decay * RATE)) for i in range(n)]
    noise = [e * v for e, v in zip(env, white(rng, n))]
    out = [0.0] * n
    for freq, q, gain in resonances:
        rung = biquad(noise, "band", freq, q)
        out = [o + gain * r for o, r in zip(out, rung)]
    if thump:
        freq, tdecay, gain = thump
        for i in range(n):
            out[i] += gain * math.sin(TAU * freq * i / RATE) * math.exp(-i / (tdecay * RATE)) * min(1, i / (attack * RATE))
    peak = max(1e-9, max(abs(v) for v in out))
    return [v / peak for v in out]


def scatter(events: list[tuple[float, list[float], float]]) -> list[float]:
    """Places events (start seconds, samples, gain) on the loop, wrapping their tails round its end."""
    out = silence()
    for start, samples, gain in events:
        at = int(start * RATE)
        for i, v in enumerate(samples):
            out[(at + i) % N] += gain * v
    return out


def mix(*layers: tuple[float, list[float]]) -> list[float]:
    out = silence()
    for gain, layer in layers:
        for i in range(N):
            out[i] += gain * layer[i]
    return out


def times(a: list[float], b: list[float]) -> list[float]:
    return [x * y for x, y in zip(a, b)]


def rms(x: list[float]) -> float:
    return math.sqrt(sum(v * v for v in x) / len(x))


def master(x: list[float], level_db: float = -15) -> list[float]:
    """Removes any DC, sets the loudness and soft-limits the peaks."""
    mean = sum(x) / len(x)
    x = [v - mean for v in x]
    gain = 10 ** (level_db / 20) / max(1e-9, rms(x))
    return [math.tanh(1.2 * gain * v) / math.tanh(1.2) * .97 for v in x]


# ---------------------------------------------------------------- the sounds

def diesel(rng: random.Random) -> list[float]:
    """A tank's big diesel at cruise: a chugging exhaust beat with an uneven lope, valve clatter and a deep rumble."""
    f0 = 27.0
    body = harmonics(f0, [1 / (k ** .85) * (1.6 if k in (2, 3) else 1) for k in range(1, 26)], rng)
    firing = pulse(f0, 7)
    lope = sine(f0 / 2, .35, 1)
    exhaust = times(times(bed(rng, [("band", 320, .9), ("low", 900, .7)]), firing), lope)
    clatter = times(bed(rng, [("band", 2600, 2.5)]), pulse(f0 * 2, 14, .08))
    rumble = bed(rng, [("low", 90, .9), ("low", 120, .7)])
    return master(mix((.55, body), (.55, exhaust), (.12, clatter), (.45, rumble)), -14)


def tracks(rng: random.Random) -> list[float]:
    """Track links clanking over sprockets and road wheels, with roller squeal and ground rumble."""
    rate = 9.0
    variants = [burst(rng, .14, rng.uniform(.012, .022),
                      [(rng.choice([820, 1150, 1480]), 7, 1), (rng.choice([2100, 2650, 3300]), 10, .6), (rng.uniform(450, 600), 4, .5)],
                      thump=(rng.uniform(110, 150), .035, .9)) for _ in range(8)]
    count = int(rate * LOOP_SECONDS)
    events = [(i / rate + rng.uniform(-.012, .012), rng.choice(variants), rng.uniform(.55, 1)) for i in range(count)]
    # A second, softer clank from the far track, offset half a link.
    events += [((i + .5) / rate + rng.uniform(-.02, .02), rng.choice(variants), rng.uniform(.2, .4)) for i in range(count)]
    clanks = scatter(events)
    squeal = times(bed(rng, [("band", 1800, 6), ("band", 1800, 4)]), sine(.5, .5, .5))
    grind = bed(rng, [("band", 380, 1.2)])
    rumble = bed(rng, [("low", 110, .8)])
    return master(mix((1, clanks), (.06, squeal), (.18, grind), (.35, rumble)), -15)


def petrol(rng: random.Random) -> list[float]:
    """A wheeled vehicle's smoother, quicker engine with a faint turbo whine."""
    f0 = 41.0
    body = harmonics(f0, [1 / (k ** 1.25) for k in range(1, 22)], rng)
    firing = pulse(f0, 9)
    exhaust = times(bed(rng, [("band", 420, 1.1), ("low", 1100, .7)]), firing)
    turbo = harmonics(1730.0, [1, .25], rng, vibrato=(9, .5))
    intake = bed(rng, [("band", 3200, 1.5)])
    rumble = bed(rng, [("low", 140, .8)])
    return master(mix((.6, body), (.35, exhaust), (.035, turbo), (.05, intake), (.3, rumble)), -15)


def wheels(rng: random.Random) -> list[float]:
    """Tyres rolling over rough ground: a road roar, gravel crackle and the odd suspension thump."""
    roar = times(bed(rng, [("low", 420, .8), ("band", 160, .9)]), sine(3.0, .15, 1))
    hiss = bed(rng, [("band", 1300, .8)])
    tick = [burst(rng, .02, .0025, [(rng.uniform(2500, 5200), 2, 1)]) for _ in range(6)]
    gravel = scatter([(rng.uniform(0, LOOP_SECONDS), rng.choice(tick), rng.uniform(.1, 1) ** 2) for _ in range(int(55 * LOOP_SECONDS))])
    thumps = scatter([(at, burst(rng, .25, .05, [(220, 1.5, .4)], thump=(rng.uniform(55, 75), .09, 1)), rng.uniform(.6, 1))
                      for at in (rng.uniform(.3, 1.6), rng.uniform(2.2, 3.6))])
    return master(mix((.9, roar), (.12, hiss), (.22, gravel), (.5, thumps)), -16)


def turbine(rng: random.Random) -> list[float]:
    """A hovercraft's gas turbine whine over the lift fans' thrum, the rush of air and the skirt's flutter."""
    whine = harmonics(1250.0, [1, .4, .12], rng, vibrato=(6, .75))
    compressor = harmonics(3720.0, [1], rng, vibrato=(10, .5))
    thrum = harmonics(62.0, [1, .6, .35, .2, .1], rng)
    air = bed(rng, [("band", 650, .6), ("low", 2400, .7)])
    swell = sine(.25, .2, 1)
    flutter = times(bed(rng, [("low", 300, .8)]), periodic(9.0, lambda p: .6 + .4 * math.cos(TAU * p) ** 2))
    return master(mix((.2, whine), (.06, compressor), (.35, thrum), (.65, times(air, swell)), (.4, flutter)), -15)


def rotor(rng: random.Random) -> list[float]:
    """A VTOL's main rotor beating the air, with its turbine whine and the tail rotor's buzz."""
    rate = 7.5
    count = int(rate * LOOP_SECONDS)
    slaps = [burst(rng, .2, .03, [(rng.uniform(380, 520), .9, 1), (rng.uniform(900, 1300), 1.2, .45)], thump=(55, .06, 1.1), attack=.004)
             for _ in range(4)]
    # The advancing blade slaps harder than the retreating one.
    beat = scatter([(i / rate + rng.uniform(-.003, .003), slaps[i % len(slaps)], 1 if i % 2 == 0 else .78) for i in range(count)])
    wash = times(bed(rng, [("low", 520, .8), ("low", 700, .7)]), periodic(rate, lambda p: .65 + .35 * math.cos(TAU * p)))
    whine = harmonics(2100.0, [1, .3], rng, vibrato=(5, .25))
    tail = harmonics(41.25, [.6, 1, .7, .4, .25, .15], rng)
    return master(mix((1, beat), (.5, wash), (.035, whine), (.12, tail)), -14)


SOUNDS = {
    "engine-tracked.ogg": diesel,
    "tracks.ogg": tracks,
    "engine-wheeled.ogg": petrol,
    "wheels.ogg": wheels,
    "engine-hover.ogg": turbine,
    "rotor.ogg": rotor,
}


def write_wav(path: Path, samples: list[float]) -> None:
    pcm = array("h", (int(max(-1, min(1, v)) * 32767) for v in samples))
    with wave.open(str(path), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(pcm.tobytes())


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--out", type=Path, default=Path(__file__).resolve().parents[2] / "Assets/Audio/vehicle-sfx")
    parser.add_argument("--seed", type=int, default=3025)
    args = parser.parse_args()
    if shutil.which("ffmpeg") is None:
        raise SystemExit("ffmpeg (with libvorbis) is needed to encode the sounds.")
    args.out.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as scratch:
        for index, (name, make) in enumerate(SOUNDS.items()):
            samples = make(random.Random(args.seed + index))
            wav = Path(scratch) / f"{Path(name).stem}.wav"
            write_wav(wav, samples)
            subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", str(wav), "-c:a", "libvorbis", "-q:a", "6", str(args.out / name)],
                           check=True)
            print(f"{args.out / name}  ({LOOP_SECONDS:g} s loop, peak {max(abs(v) for v in samples):.2f}, rms {rms(samples):.3f})")


if __name__ == "__main__":
    main()
