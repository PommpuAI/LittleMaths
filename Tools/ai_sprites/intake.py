#!/usr/bin/env python3
"""Files manually generated images into Resources/Sprites.

Drop downloads into Tools/ai_sprites/incoming/ named either:
    007.png                (the number from PROMPTS.md)
    objects_elephant.png   (sprite name, '/' replaced by '_')
Any extra text after the number is fine ("007 (1).png" works).

Each file is background-stripped (white flood fill), resized to 512, and saved
to Assets/MathSafari/Resources/Sprites/<rel>.png. Size variants (bear_small etc.)
are rebuilt automatically from their masters. Rerun any time; processed files
move to incoming/done/.
"""
import json, os, re, shutil, sys
from PIL import Image
from generate import remove_white_bg, scaled_copy, OUT, SIZE

ROOT     = os.path.dirname(os.path.abspath(__file__))
INCOMING = os.path.join(ROOT, 'incoming')
DONE     = os.path.join(INCOMING, 'done')

def main():
    manifest = json.load(open(os.path.join(ROOT, 'prompts.json')))
    gen_rels = [rel for rel, meta in sorted(manifest.items()) if 'prompt' in meta]
    by_num  = {i + 1: rel for i, rel in enumerate(gen_rels)}
    by_name = {rel.replace('/', '_'): rel for rel in gen_rels}

    os.makedirs(DONE, exist_ok=True)
    files = [f for f in os.listdir(INCOMING)
             if f.lower().endswith(('.png', '.jpg', '.jpeg', '.webp'))]
    if not files:
        print("incoming/ is empty — nothing to do.")

    placed, unknown = 0, []
    for f in sorted(files):
        stem = os.path.splitext(f)[0].strip().lower()
        rel = None
        mnum = re.match(r'^(\d{1,3})\b', stem)
        if mnum and int(mnum.group(1)) in by_num:
            rel = by_num[int(mnum.group(1))]
        else:
            key = re.sub(r'[\s()-]+\d*$', '', stem)   # strip " (1)" suffixes
            rel = by_name.get(key) or by_name.get(stem)
        if rel is None:
            unknown.append(f); continue

        im = Image.open(os.path.join(INCOMING, f))
        im = remove_white_bg(im)
        im.thumbnail((SIZE, SIZE), Image.LANCZOS)
        dst = os.path.join(OUT, rel + '.png')
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        im.save(dst)
        shutil.move(os.path.join(INCOMING, f), os.path.join(DONE, f))
        placed += 1
        print(f"  {f}  ->  {rel}.png")

    # rebuild size-variant copies whose master now exists
    copies = 0
    for rel, meta in manifest.items():
        if 'copyFrom' in meta and os.path.exists(os.path.join(OUT, meta['copyFrom'] + '.png')):
            src_w = Image.open(os.path.join(OUT, meta['copyFrom'] + '.png')).width
            if src_w >= SIZE:   # only from AI-quality masters
                scaled_copy(meta['copyFrom'], rel, meta['scale'])
                copies += 1

    # progress report
    remaining = [rel for rel in gen_rels
                 if not os.path.exists(os.path.join(OUT, rel + '.png'))
                 or Image.open(os.path.join(OUT, rel + '.png')).width < SIZE]
    print(f"\nfiled {placed} images, refreshed {copies} size variants")
    if unknown:
        print(f"unrecognized names (rename to number or sprite name): {unknown}")
    print(f"remaining to generate: {len(remaining)} of {len(gen_rels)}")
    if remaining[:8]:
        nums = {rel: i+1 for i, rel in enumerate(gen_rels)}
        print("next up:", ', '.join(f"{nums[r]:03d} {r}" for r in remaining[:8]))
    if not remaining:
        print("ALL DONE - in Unity run: Little Math Stars -> Setup -> 9. Reimport All Sprites")

if __name__ == '__main__':
    main()
