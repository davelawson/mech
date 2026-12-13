#!/usr/bin/env python3
"""Render the 36-second launch score. Requires Python 3 and ffmpeg with libvorbis."""

from array import array
from math import exp, pi, sin, tanh
from pathlib import Path
from random import Random
import subprocess

RATE = 32000
DURATION = 36
LENGTH = RATE * DURATION
OUTPUT = Path(__file__).resolve().parents[2] / 'Assets/Audio/music/first-light.ogg'


def channel(side):
    rng = Random(3025 + side)
    mix = [0.0] * LENGTH

    def note(start, pitch, volume, attack, decay, bend=0):
        # A short downward bend gives the low notes a percussive attack.
        phase = rng.random() * 2 * pi if pitch > 100 else 0
        begin = round(start * RATE)
        step = 2 * pi * pitch / RATE
        for i in range(begin, min(LENGTH, begin + round(7 * decay * RATE))):
            t = (i - begin) / RATE
            envelope = (1 - exp(-t / attack)) * exp(-t / decay)
            mix[i] += volume * envelope * sin(phase + step * (i - begin) + bend * (1 - exp(-18 * t)))

    # A slow open fifth, then a three-note beacon with glassy, slightly out-of-tune partials.
    for pitch, gain in [(36.71, .24), (73.42, .17), (110, .13), (146.83, .08), (220, .044)]:
        note(0, pitch, gain, .6, 6)
        note(0, pitch * (1 + side * .004), gain * .65, 1.7, 6)
    for start, pitch in [(.63, 440), (1.48, 659.25), (2.33, 587.33), (32.36, 293.66), (33.21, 440), (34.06, 587.33)]:
        note(start, pitch, .067, .008, 1.2)
        note(start, pitch * 2.006, .019, .003, .65)
        note(start, pitch * 3.98, .008, .002, .24)
        note(start + .31 + side * .03, pitch * .998, .022, .07, 1.5)

    # During the drop the beacon becomes a pulsing low string figure under the impact cues.
    for i in range(16):
        start = 7.1 + i * .5125
        pitch = [73.42, 110, 146.83, 110, 87.31, 130.81, 174.61, 130.81][i % 8]
        for harmonic, gain in [(1, .14), (2, .045), (3, .025), (5, .013)]:
            note(start, pitch * harmonic * (1 + side * .002), gain, .036, .29)
        if i % 2 == 0:
            note(start, 36.71, .20, .022, .48, 11)
    for pitch in [146.83, 220, 293.66]:
        note(11.1, pitch * (1 + side * .004), .072, 1.7, 3.6)

    # A low brass answer to the contact call, then double time beneath the flight through the salvo.
    for pitch in [36.71, 55, 73.42, 110, 138.59]:
        note(15.3, pitch, .10, .15, 1.8)
    for i in range(30):
        start = 17.1 + .208 * i
        pitch = [73.42, 110, 146.83, 174.61, 82.41, 123.47, 164.81, 220][i % 8]
        note(start, pitch, .16, .02, .18)
        note(start, pitch * (2 + side * .005), .064, .026, .12)
        if not i % 4:
            note(start, 55, .28, .018, .4, 18)
    for pitch in [73.42, 110, 146.83]:
        note(24.15, pitch, .12, .07, .69, 12)

    # A deceptive pause after the fall. Low, dissonant brass and a slow tread rise through the ash.
    for i in range(7):
        start = 27.35 + .68 * i
        note(start, 32.7, .25 + i * .021, .016, .45, 17)
        note(start, 65.4, .12, .05, .38, 7)
    for pitch in [32.7, 49, 65.4, 98, 130.81, 138.59]:
        for partial, gain in [(1, .125), (2, .034), (3, .021)]:
            note(27.6, pitch * partial * (1 + side * .003), gain, 1.9, 4.2)
    for pitch in [138.59, 207.65, 277.18]:
        note(30.5, pitch * (1 + side * .005), .059, .6, .9)

    # The close pass at the camera cut and the wider chord on the title.
    for start in [4.59, 7.12, 15.3, 24.15, 32.3]:
        note(start, 36.71, .45, .012, 1.12, 29)
        note(start, 73.42, .22, .019, .8, 15)
    for pitch in [73.42, 110, 146.83, 174.61, 220, 329.63]:
        for partial, gain in [(1, .17), (2, .049), (3, .022)]:
            note(32.3, pitch * partial * (1 + side * .002), gain, .22, 2.1)

    # Turbine swell with a Doppler shift and a stereo wash of filtered noise.
    rumble = rush = phase = 0
    for i in range(LENGTH):
        t = i / RATE
        d = t - 4.6 - side * .08
        wind = exp(-abs(d) * (1.23 if d < 0 else 1.8))
        wind += .45 * exp(-abs(t - 20.96 + side * .24) * 2.5)
        phase += 2 * pi * (152 - 44 * tanh(d * 3)) / RATE
        noise = rng.uniform(-1, 1)
        rumble += .024 * (noise - rumble)
        rush += .21 * (noise - rush)
        mix[i] += wind * (2.6 * rumble + .42 * rush + .08 * sin(phase) + .035 * sin(phase * 3))
        mix[i] *= min(1, (DURATION - t) / 1.3, t * 3)
    return mix


left, right = channel(-1), channel(1)
samples = array('h', (int(26400 * tanh(v)) for pair in zip(left, right) for v in pair))
subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-f', 's16le', '-ar', str(RATE), '-ac', '2',
                '-i', '-', '-c:a', 'libvorbis', '-q:a', '6', OUTPUT], input=samples.tobytes(), check=True)
