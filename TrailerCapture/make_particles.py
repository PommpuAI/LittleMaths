#!/usr/bin/env python3
"""Render a transparent star-burst PNG sequence (stars flying outward + glitter)
for the reward moment. Frames: parts/burst_%03d.png at 1920x1080, 30fps."""
import os, math
from PIL import Image
import numpy as np

W, H, FPS, DUR = 1920, 1080, 30, 1.7
N = int(FPS*DUR)
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "parts"); os.makedirs(OUT, exist_ok=True)
ART = "/Users/prashantghatelwal/UnityProjects/Zeta/LittleMaths/Assets/MathSafari"
STAR = f"{ART}/Resources/Sprites/objects/star_yellow.png"
GLIT = f"{ART}/ZetaAssets/Sprites/HomeScreen/GlitterStar.png"

rng = np.random.default_rng(11)
star = Image.open(STAR).convert("RGBA")
glit = Image.open(GLIT).convert("RGBA")

cx, cy = W/2, H*0.44
P = 90
parts = []
for i in range(P):
    ang = rng.uniform(0, 2*math.pi)
    spd = rng.uniform(560, 1350)
    parts.append(dict(
        ang=ang, spd=spd,
        sprite=star if i % 3 else glit,
        size=rng.integers(44, 132),
        spin=rng.uniform(-340, 340),
        delay=rng.uniform(0, 0.25),   # staggered so bursts keep coming
    ))

def rotal(im, deg, alpha):
    r = im.rotate(deg, expand=True, resample=Image.BICUBIC)
    if alpha < 1.0:
        a = r.split()[3].point(lambda p: int(p*alpha)); r.putalpha(a)
    return r

for f in range(N):
    t = f/FPS
    canvas = Image.new("RGBA", (W, H), (0,0,0,0))
    for p in parts:
        tt = t - p["delay"]
        if tt < 0: continue
        # ease-out outward motion + gravity droop
        d = p["spd"]*(1-math.exp(-tt*3.0))
        x = cx + math.cos(p["ang"])*d
        y = cy + math.sin(p["ang"])*d + 240*tt*tt
        life = min(1.0, tt/DUR)
        alpha = max(0.0, 1.0 - life*1.05)
        if alpha <= 0: continue
        sc = 1.0 + 0.4*math.sin(tt*8)  # twinkle scale
        s = max(8, int(p["size"]*sc))
        spr = p["sprite"].resize((s, s))
        spr = rotal(spr, p["spin"]*tt, alpha)
        canvas.alpha_composite(spr, (int(x-spr.width/2), int(y-spr.height/2)))
    canvas.save(os.path.join(OUT, f"burst_{f:03d}.png"))
print(f"wrote {N} burst frames")
