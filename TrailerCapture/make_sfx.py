#!/usr/bin/env python3
"""Synthesize simple SFX: transition whoosh + reward sparkle/ding."""
import numpy as np, wave, os
SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
SFX = os.path.join(HERE, "sfx"); os.makedirs(SFX, exist_ok=True)
rng = np.random.default_rng(3)

def save(sig, name):
    sig = sig / (np.max(np.abs(sig))+1e-6) * 0.85
    st = np.stack([sig, sig], 1)
    with wave.open(os.path.join(SFX, name), "w") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((st*32767).astype(np.int16).tobytes())
    print(" ", name, f"{len(sig)/SR:.2f}s")

def whoosh(dur=0.34):
    n = int(SR*dur); t = np.arange(n)/SR
    noise = rng.standard_normal(n)
    # sweeping band via simple one-pole tracking a rising then falling cutoff
    env = np.sin(np.pi*t/dur)**1.5
    # amplitude modata: rise-fall
    y = noise * env
    # crude lowpass that opens then closes (moving average with varying window)
    out = np.zeros(n); acc = 0.0
    cf = 0.02 + 0.25*env  # coefficient
    for i in range(n):
        acc = acc + cf[i]*(y[i]-acc); out[i] = acc
    out *= env
    return out

def sparkle(dur=0.7):
    n = int(SR*dur); t = np.arange(n)/SR
    out = np.zeros(n)
    # ascending bell partials (like a magic chime)
    freqs = [1568, 2093, 2637, 3136, 3520]  # G6 C7 E7 G7 A7
    for i, f in enumerate(freqs):
        start = int(SR*0.05*i)
        tt = np.arange(n-start)/SR
        tone = np.sin(2*np.pi*f*tt) * np.exp(-tt/0.18)
        out[start:] += tone*(0.9**i)
    return out

if __name__ == "__main__":
    save(whoosh(), "whoosh.wav")
    save(sparkle(), "sparkle.wav")
