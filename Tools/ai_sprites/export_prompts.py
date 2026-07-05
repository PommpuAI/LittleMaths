#!/usr/bin/env python3
"""Writes PROMPTS.md — numbered, copy-paste-ready prompt list for manual generation."""
import json, os

ROOT = os.path.dirname(os.path.abspath(__file__))
m = json.load(open(os.path.join(ROOT, 'prompts.json')))
gen = [(rel, meta['prompt']) for rel, meta in sorted(m.items()) if 'prompt' in meta]

lines = [
    "# Little Math Stars — Sprite Prompts",
    "",
    "Generate each image (Google AI Studio is free in the browser), then save the",
    "download into `Tools/ai_sprites/incoming/` named with the NUMBER (e.g. `007.png`)",
    "or the sprite name with underscore (e.g. `objects_elephant.png`).",
    "Then run: `python3 intake.py` — it strips backgrounds, resizes, renames and",
    "files everything into Resources/Sprites, and builds the size variants.",
    "", "---",
]
cat = None
for i, (rel, prompt) in enumerate(gen, 1):
    c = rel.split('/')[0]
    if c != cat:
        cat = c
        lines.append(f"\n## {cat.upper()}\n")
    lines.append(f"**{i:03d} — `{rel}`**")
    lines.append("```")
    lines.append(prompt)
    lines.append("```")
    lines.append("")

open(os.path.join(ROOT, 'PROMPTS.md'), 'w').write('\n'.join(lines))
print(f"PROMPTS.md written: {len(gen)} prompts")
