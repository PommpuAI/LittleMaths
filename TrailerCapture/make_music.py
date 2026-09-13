#!/usr/bin/env python3
"""Synthesize a cheerful, bouncy kids-promo music bed (no external assets).
Marimba-ish pentatonic melody + soft bass + light kick/clap, C major.
Outputs music.wav (~32s) with fade in/out."""
import numpy as np, wave, struct, os

SR = 44100
BPM = 122
BEAT = 60.0 / BPM
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "music.wav")
rng = np.random.default_rng(7)

def note_freq(semi_from_a4):
    return 440.0 * 2 ** (semi_from_a4 / 12.0)

# semitone offsets from A4 for note names we use
N = {  # C major-ish
    "C3": -21, "D3": -19, "E3": -17, "F3": -16, "G3": -14, "A3": -12,
    "C4": -9, "D4": -7, "E4": -5, "F4": -4, "G4": -2, "A4": 0, "B4": 2,
    "C5": 3, "D5": 5, "E5": 7, "G5": 10, "A5": 12,
}

def env(n, attack=0.005, decay=0.28):
    a = int(SR * attack); d = n - a
    e = np.ones(n)
    if a > 0: e[:a] = np.linspace(0, 1, a)
    e[a:] = np.exp(-np.linspace(0, 1, d) / decay) if d > 0 else e[a:]
    return e

def marimba(freq, dur, amp=0.5):
    n = int(SR * dur); t = np.arange(n) / SR
    w = (np.sin(2*np.pi*freq*t)
         + 0.5*np.sin(2*np.pi*2*freq*t)
         + 0.25*np.sin(2*np.pi*3.01*freq*t))
    return amp * w * env(n, 0.004, 0.22)

def bass(freq, dur, amp=0.42):
    n = int(SR * dur); t = np.arange(n) / SR
    w = np.sin(2*np.pi*freq*t) + 0.3*np.sin(2*np.pi*2*freq*t)
    return amp * w * env(n, 0.006, 0.5)

def pad(freqs, dur, amp=0.16):
    n = int(SR*dur); t = np.arange(n)/SR
    w = sum(np.sin(2*np.pi*f*t) + 0.4*np.sin(2*np.pi*2*f*t) for f in freqs)/len(freqs)
    e = np.ones(n); a = int(SR*0.06); r = int(SR*0.12)
    e[:a] = np.linspace(0, 1, a); e[-r:] = np.linspace(1, 0, r)
    return amp * w * e

def kick(dur=0.16, amp=0.6):
    n = int(SR*dur); t = np.arange(n)/SR
    f = np.linspace(140, 45, n)
    return amp*np.sin(2*np.pi*np.cumsum(f)/SR)*np.exp(-t/0.09)

def clap(dur=0.12, amp=0.25):
    n = int(SR*dur); t = np.arange(n)/SR
    return amp*rng.standard_normal(n)*np.exp(-t/0.035)

TOTAL = 32.0
buf = np.zeros(int(SR*(TOTAL+1)))

def place(sig, at):
    i = int(SR*at); j = min(i+len(sig), len(buf))
    buf[i:j] += sig[:j-i]

# chord progression (root for bass), 2 beats each: C  G  Am  F
prog = ["C","G","A","F"]
root = {"C":N["C3"],"G":N["G3"],"A":N["A3"],"F":N["F3"]}
# triads (mid octave) for the warm sustained pad, per chord
triad = {
    "C": [note_freq(N["C4"]), note_freq(N["E4"]), note_freq(N["G4"])],
    "G": [note_freq(N["G3"]), note_freq(N["B4"]-12), note_freq(N["D4"])],
    "A": [note_freq(N["A3"]), note_freq(N["C5"]-12), note_freq(N["E4"])],
    "F": [note_freq(N["F3"]), note_freq(N["A4"]-12), note_freq(N["C5"]-12)],
}
pent = ["C4","D4","E4","G4","A4","C5","D5","E5","G5"]

beats_total = int(TOTAL / BEAT)
for b in range(beats_total):
    tb = b * BEAT
    chord = prog[(b // 2) % len(prog)]
    # sustained pad on each chord change (every 2 beats)
    if b % 2 == 0:
        place(pad(triad[chord], BEAT*2*0.98), tb)
    # bass on each beat (root, alt octave)
    place(bass(note_freq(root[chord] + (0 if b % 2 == 0 else 12)), BEAT*0.9), tb)
    # kick on beats, clap on off-beats (backbeat)
    place(kick(), tb)
    if b % 2 == 1:
        place(clap(), tb)
    # melody: two 8th notes per beat, bouncy pentatonic, mostly stepwise
    for k in range(2):
        if rng.random() < 0.15:   # occasional rest for groove
            continue
        nm = pent[rng.integers(2, len(pent))] if b % 4 in (0, 2) else pent[rng.integers(0, 6)]
        amp = 0.5 if k == 0 else 0.34
        place(marimba(note_freq(N[nm]), BEAT*0.5*0.95, amp), tb + k*BEAT*0.5)

# a sparkly high arpeggio flourish at the very start (title) and end
for i, nm in enumerate(["C5","E5","G5","C5"]):
    place(marimba(note_freq(N[nm]), 0.5, 0.4), 0.15 + i*0.13)

# normalize, soft-clip, stereo, fades
buf = buf[:int(SR*TOTAL)]
buf *= 0.9 / (np.max(np.abs(buf)) + 1e-6)
buf = np.tanh(buf * 1.1)
fade = int(SR*0.5)
buf[:fade] *= np.linspace(0, 1, fade)
buf[-int(SR*1.2):] *= np.linspace(1, 0, int(SR*1.2))
stereo = np.stack([buf, buf], axis=1)

data = (stereo * 32767).astype(np.int16)
with wave.open(OUT, "w") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes(data.tobytes())
print("wrote", OUT, f"{len(buf)/SR:.1f}s")
