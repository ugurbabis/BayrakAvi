"""Makes the game's sound effects (Resources/Raw/sounds/*.wav) as 8-bit style chip sounds.

All sounds use the same small set of voices, like an old game console: pulse waves (band-limited,
so they do not alias into a harsh hiss), a triangle bass and a noise channel. Every sound gets a short
fade in and out (no clicks), a gentle low-pass and the same loudness, so none of them jumps out.
Timings follow the lid animations: the rattle is 6 frames of 70 ms, the opening 12 frames of 30 ms.

Usage: python Tools/make_sounds.py   (needs numpy)
"""
from pathlib import Path
import wave

import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parent.parent / "Resources" / "Raw" / "sounds"
rng = np.random.default_rng(205)   # fixed seed: the same files every run


def note(name: str) -> float:
    """Frequency of a note such as 'C5' or 'F#4'."""
    names = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "B": 11}
    semitone = names[name[:-1]] + 12 * (int(name[-1]) + 1)
    return 440.0 * 2 ** ((semitone - 69) / 12)


def times(seconds: float) -> np.ndarray:
    return np.arange(int(seconds * RATE)) / RATE


def poly_blep(phase: np.ndarray, step: np.ndarray) -> np.ndarray:
    """Smooths a saw/pulse edge over one sample, which removes most aliasing."""
    out = np.zeros_like(phase)
    a = phase < step
    t = phase[a] / step[a]
    out[a] = t + t - t * t - 1
    b = phase > 1 - step
    t = (phase[b] - 1) / step[b]
    out[b] = t * t + t + t + 1
    return out


def pulse(freq, seconds: float, duty: float = 0.25) -> np.ndarray:
    """Pulse wave; freq may be a number or an array (for slides and vibrato)."""
    n = int(seconds * RATE)
    step = np.broadcast_to(np.asarray(freq, float) / RATE, (n,)).copy()
    phase = np.cumsum(step) % 1.0
    wave_ = np.where(phase < duty, 1.0, -1.0)
    wave_ += poly_blep(phase, step)
    wave_ -= poly_blep((phase - duty) % 1.0, step)
    return wave_ - wave_.mean()


def triangle(freq, seconds: float) -> np.ndarray:
    n = int(seconds * RATE)
    step = np.broadcast_to(np.asarray(freq, float) / RATE, (n,))
    phase = np.cumsum(step) % 1.0
    return 4 * np.abs(phase - 0.5) - 1


def noise(seconds: float, rate_hz: float = 12000) -> np.ndarray:
    """Console-style noise: random levels held at rate_hz, so lower rates sound duller."""
    n = int(seconds * RATE)
    hold = max(1, int(RATE / rate_hz))
    values = rng.choice([-1.0, 1.0], size=n // hold + 1)
    return np.repeat(values, hold)[:n]


def envelope(n: int, attack: float = 0.003, decay: float | None = None, release: float = 0.01) -> np.ndarray:
    """Fast attack, optional exponential decay (time constant in seconds), short release to zero."""
    t = np.arange(n) / RATE
    env = np.ones(n)
    a = int(attack * RATE)
    if a:
        env[:a] = np.linspace(0, 1, a)
    if decay:
        env *= np.exp(-t / decay)
    r = min(n, int(release * RATE))
    if r:
        env[-r:] *= np.linspace(1, 0, r)
    return env


def lowpass(x: np.ndarray, cutoff: float) -> np.ndarray:
    """Two passes of a one-pole low-pass: takes the edge off without sounding muffled."""
    k = 1 - np.exp(-2 * np.pi * cutoff / RATE)
    for _ in range(2):
        y = np.empty_like(x)
        acc = 0.0
        for i, v in enumerate(x):
            acc += k * (v - acc)
            y[i] = acc
        x = y
    return x


def highpass(x: np.ndarray, cutoff: float) -> np.ndarray:
    return x - lowpass(x, cutoff)


def place(track: np.ndarray, sound: np.ndarray, at: float, gain: float = 1.0) -> None:
    start = int(at * RATE)
    end = min(len(track), start + len(sound))
    track[start:end] += gain * sound[: end - start]


def tone(kind: str, freq, seconds: float, duty: float = 0.25, decay: float | None = None) -> np.ndarray:
    raw = pulse(freq, seconds, duty) if kind == "pulse" else triangle(freq, seconds)
    return raw * envelope(len(raw), decay=decay)


# ---------- the sounds ----------

def shuffle() -> np.ndarray:
    """Six lid rattles, one per rattle frame (70 ms apart): a metal tick on a low knock."""
    track = np.zeros(int(0.5 * RATE))
    for i in range(6):
        tick = highpass(noise(0.03, 9000 + 1500 * (i % 2)), 1500) * envelope(int(0.03 * RATE), decay=0.008)
        knock_freq = (150 if i % 2 else 120) * np.exp(-times(0.05) * 25)
        knock = tone("triangle", knock_freq, 0.05, decay=0.015)
        place(track, tick, 0.07 * i, 0.5)
        place(track, knock, 0.07 * i, 0.7)
    return track


def open_() -> np.ndarray:
    """The iron lid: a short creak sliding up while it swings, then a clank as it lands open."""
    track = np.zeros(int(0.42 * RATE))
    t = times(0.2)
    creak = pulse(260 + 220 * t / t[-1] + 12 * np.sin(2 * np.pi * 38 * t), 0.2, duty=0.125)
    place(track, creak * envelope(len(creak), attack=0.02, release=0.04), 0.0, 0.25)
    clank = highpass(noise(0.12, 7000), 900) * envelope(int(0.12 * RATE), decay=0.025)
    thud = tone("triangle", 95 * np.exp(-times(0.18) * 8), 0.18, decay=0.06)
    place(track, clank, 0.2, 0.45)
    place(track, thud, 0.2, 0.9)
    return track


def empty() -> np.ndarray:
    """Nothing here: a soft puff of dust and two notes stepping down."""
    track = np.zeros(int(0.42 * RATE))
    dust = lowpass(noise(0.3, 4000), 1800) * envelope(int(0.3 * RATE), attack=0.01, decay=0.08)
    place(track, dust, 0.0, 0.8)
    place(track, tone("pulse", note("A4"), 0.1, duty=0.5, decay=0.08), 0.03, 0.3)
    place(track, tone("pulse", note("E4"), 0.22, duty=0.5, decay=0.1), 0.13, 0.3)
    return track


def found() -> np.ndarray:
    """Found it: a quick rising arpeggio that rings out on the top note, over a bass note."""
    track = np.zeros(int(0.7 * RATE))
    for i, name in enumerate(["C5", "E5", "G5"]):
        place(track, tone("pulse", note(name), 0.07, decay=0.12), 0.06 * i, 0.4)
    t = times(0.45)
    top = pulse(note("C6") * (1 + 0.006 * np.sin(2 * np.pi * 6 * t) * (t > 0.12)), 0.45)
    place(track, top * envelope(len(top), decay=0.22, release=0.05), 0.18, 0.4)
    place(track, tone("triangle", note("C4"), 0.55, decay=0.3), 0.0, 0.6)
    return track


def record() -> np.ndarray:
    """New record: a short fanfare in two voices with a held, slightly shaking last chord."""
    track = np.zeros(int(1.35 * RATE))
    melody = [("G4", 0.09), ("C5", 0.09), ("E5", 0.09), ("G5", 0.16), ("E5", 0.09)]
    harmony = [("E4", 0.09), ("G4", 0.09), ("C5", 0.09), ("E5", 0.16), ("C5", 0.09)]
    at = 0.0
    for (m, length), (h, _) in zip(melody, harmony):
        place(track, tone("pulse", note(m), length, decay=0.2), at, 0.38)
        place(track, tone("pulse", note(h), length, duty=0.125, decay=0.2), at, 0.22)
        at += length + 0.02
    t = times(0.75)
    shake = 1 + 0.008 * np.sin(2 * np.pi * 5.5 * t) * np.clip((t - 0.1) * 5, 0, 1)
    for name, duty, gain in [("G5", 0.25, 0.38), ("E5", 0.125, 0.22)]:
        held = pulse(note(name) * shake, 0.75, duty)
        place(track, held * envelope(len(held), decay=0.5, release=0.15), at, gain)
    for name, start, length in [("C3", 0.0, 0.3), ("G3", 0.3, 0.25), ("C4", at, 0.75)]:
        place(track, tone("triangle", note(name), length, decay=0.4), start, 0.55)
    return track


def badge() -> np.ndarray:
    """Achievement unlocked: two bright chime notes with a soft echo."""
    track = np.zeros(int(0.6 * RATE))
    for gain, delay in [(1.0, 0.0), (0.3, 0.14)]:
        place(track, tone("pulse", note("B5"), 0.12, duty=0.5, decay=0.08), delay, 0.32 * gain)
        place(track, tone("pulse", note("E6"), 0.3, duty=0.5, decay=0.12), delay + 0.09, 0.32 * gain)
    return track


SOUNDS = {"shuffle": shuffle, "open": open_, "empty": empty, "found": found, "record": record, "badge": badge}

TARGET_RMS = 0.075    # same loudness for all sounds (measured over the part that is not silent)
MAX_PEAK = 0.6


def finish(x: np.ndarray) -> np.ndarray:
    x = lowpass(x, 7500)
    x = x * envelope(len(x), attack=0.001, release=0.01)   # always start and end at zero
    loud = np.abs(x) > 0.02 * np.abs(x).max()
    rms = np.sqrt(np.mean(x[loud] ** 2))
    x = x * TARGET_RMS / rms
    peak = np.abs(x).max()
    return x * MAX_PEAK / peak if peak > MAX_PEAK else x


def save(name: str, x: np.ndarray) -> None:
    data = (np.clip(x, -1, 1) * 32767).astype("<i2")
    with wave.open(str(OUT / f"{name}.wav"), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(data.tobytes())


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for sound_name, make in SOUNDS.items():
        save(sound_name, finish(make()))
        print("wrote", sound_name)
