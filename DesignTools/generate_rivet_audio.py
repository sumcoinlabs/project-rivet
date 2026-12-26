#!/usr/bin/env python3
"""Generate 44.1 kHz studio-style EV WAV assets. No chiptune oscillators as the lead voice."""
from __future__ import annotations

import os
import wave
import numpy as np

ROOT = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Rivet", "Resources", "RivetAudio")
HZ = 44100


def write_wav(name, samples):
    os.makedirs(ROOT, exist_ok=True)
    peak = np.max(np.abs(samples)) + 1e-9
    samples = np.clip(samples / peak * 0.86, -1.0, 1.0)
    pcm = (samples * 32767.0).astype(np.int16)
    path = os.path.join(ROOT, name)
    with wave.open(path, "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(HZ)
        wf.writeframes(pcm.tobytes())
    print("wrote", name, len(samples) / HZ, "s")


def env(n, attack=0.01, release=0.12):
    t = np.arange(n) / HZ
    dur = n / HZ
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    r = np.clip((dur - t) / max(release, 1e-4), 0, 1)
    return a * r


def noise(n, seed):
    rng = np.random.default_rng(seed)
    return rng.normal(0, 1, n).astype(np.float64)


def lowpass(x, cutoff):
    # one-pole
    rc = 1.0 / (2 * np.pi * cutoff)
    dt = 1.0 / HZ
    a = dt / (rc + dt)
    y = np.zeros_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += a * (v - acc)
        y[i] = acc
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def bandpass(x, lo, hi):
    return lowpass(highpass(x, lo), hi)


def reverb(x, decay=0.28, delays=(0.029, 0.047, 0.071, 0.097)):
    y = x.copy()
    for i, d in enumerate(delays):
        n = int(d * HZ)
        tap = np.zeros_like(x)
        tap[n:] = x[:-n] * (decay * (0.72 ** i))
        y += tap
    return y


def sine(n, freq, phase=0.0):
    t = np.arange(n) / HZ
    if np.isscalar(freq):
        return np.sin(2 * np.pi * freq * t + phase)
    return np.sin(2 * np.pi * np.cumsum(freq) / HZ + phase)


def flap():
    n = int(0.42 * HZ)
    whoosh = bandpass(noise(n, 11), 400, 2800) * env(n, 0.012, 0.22)
    servo = sine(n, np.linspace(180, 90, n)) * env(n, 0.02, 0.18) * 0.22
    turbine = sine(n, np.linspace(240, 310, n)) * env(n, 0.04, 0.2) * 0.16
    click = highpass(noise(n, 12), 2500) * env(n, 0.002, 0.03) * 0.18
    return reverb(whoosh * 0.7 + servo + turbine + click, 0.22)


def launch():
    n = int(0.48 * HZ)
    whoosh = bandpass(noise(n, 21), 180, 2200) * env(n, 0.008, 0.26)
    inverter = sine(n, np.linspace(420, 780, n)) * env(n, 0.03, 0.2) * 0.12
    torque = lowpass(noise(n, 22), 180) * env(n, 0.01, 0.18) * 0.45
    return reverb(whoosh * 0.65 + inverter + torque, 0.2)


def bounce():
    n = int(0.32 * HZ)
    thud = sine(n, np.linspace(92, 48, n)) * env(n, 0.004, 0.2) * 0.8
    rubber = lowpass(noise(n, 31), 220) * env(n, 0.003, 0.12) * 0.55
    chassis = bandpass(noise(n, 32), 80, 400) * env(n, 0.006, 0.16) * 0.25
    return reverb(thud + rubber + chassis, 0.18)


def spring():
    n = int(0.38 * HZ)
    body = sine(n, np.linspace(140, 260, n)) * env(n, 0.006, 0.22) * 0.35
    air = bandpass(noise(n, 41), 300, 1800) * env(n, 0.01, 0.2) * 0.4
    thud = bounce()
    mixed = body + air
    mixed[: min(n, len(thud))] += thud[: min(n, len(thud))] * 0.5
    return reverb(mixed, 0.2)


def bumper():
    n = int(0.28 * HZ)
    ping = sine(n, 620) * env(n, 0.003, 0.16) * 0.18
    thud = bounce()[:n] * 0.7
    return reverb(ping + thud, 0.16)


def click():
    n = int(0.16 * HZ)
    metal = highpass(noise(n, 51), 1800) * env(n, 0.001, 0.04) * 0.45
    relay = sine(n, 980) * env(n, 0.002, 0.05) * 0.12
    slide = bandpass(noise(n, 52), 600, 2400) * env(n, 0.01, 0.08) * 0.2
    return reverb(metal + relay + slide, 0.12)


def gate():
    n = int(0.42 * HZ)
    slide = bandpass(noise(n, 61), 250, 1600) * env(n, 0.02, 0.24) * 0.45
    latch = click()
    out = np.zeros(n)
    out[: len(latch)] += latch * 0.7
    out += slide
    chime = sine(n, 523.25) * env(n, 0.02, 0.28) * 0.12
    chime += sine(n, 659.25) * env(n, 0.04, 0.26) * 0.08
    return reverb(out + chime, 0.24)


def coin():
    n = int(0.28 * HZ)
    a = sine(n, 1318.5) * env(n, 0.004, 0.18) * 0.28
    b = sine(n, 1760.0) * env(n, 0.01, 0.16) * 0.16
    glass = highpass(noise(n, 71), 4000) * env(n, 0.002, 0.05) * 0.08
    return reverb(a + b + glass, 0.2)


def plug():
    n = int(0.85 * HZ)
    latch = click()
    out = np.zeros(n)
    out[: len(latch)] += latch
    rise = sine(n, np.linspace(220, 440, n)) * env(n, 0.08, 0.4) * 0.18
    harm = sine(n, np.linspace(330, 660, n)) * env(n, 0.12, 0.38) * 0.1
    warm = sine(n, 277.18) * env(n, 0.1, 0.45) * 0.08
    hum = lowpass(noise(n, 81), 140) * env(n, 0.05, 0.4) * 0.12
    return reverb(out + rise + harm + warm + hum, 0.3)


def victory():
    n = int(1.35 * HZ)
    # luxury cabin chime: overlapping soft partials, not a stepped 8-bit arpeggio
    notes = [392.00, 493.88, 587.33, 783.99]
    out = np.zeros(n)
    for i, f in enumerate(notes):
        start = int(i * 0.16 * HZ)
        length = n - start
        tone = sine(length, f) * env(length, 0.03, 0.55) * 0.22
        tone += sine(length, f * 2) * env(length, 0.04, 0.4) * 0.05
        out[start:] += tone
    return reverb(out, 0.34)


def fail():
    n = int(0.5 * HZ)
    body = sine(n, np.linspace(110, 62, n)) * env(n, 0.01, 0.32) * 0.45
    rubber = lowpass(noise(n, 91), 160) * env(n, 0.008, 0.22) * 0.35
    return reverb(body + rubber, 0.22)


def ui():
    n = int(0.12 * HZ)
    tick = highpass(noise(n, 101), 3500) * env(n, 0.001, 0.03) * 0.28
    glass = sine(n, 1480) * env(n, 0.002, 0.06) * 0.1
    return reverb(tick + glass, 0.1)


def main():
    write_wav("flap.wav", flap())
    write_wav("launch.wav", launch())
    write_wav("bounce.wav", bounce())
    write_wav("spring.wav", spring())
    write_wav("bumper.wav", bumper())
    write_wav("click.wav", click())
    write_wav("gate.wav", gate())
    write_wav("coin.wav", coin())
    write_wav("plug.wav", plug())
    write_wav("victory.wav", victory())
    write_wav("fail.wav", fail())
    write_wav("ui.wav", ui())


if __name__ == "__main__":
    main()
