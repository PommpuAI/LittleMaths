#!/usr/bin/env python3
"""Batch-generate high-quality sprites via Google Gemini (or OpenAI) image APIs.

Usage:
    export GEMINI_API_KEY=...          # or OPENAI_API_KEY for gpt-image-1
    python3 generate.py                # all missing sprites
    python3 generate.py objects/cat_large   # specific sprite(s), regenerates
    python3 generate.py --force        # regenerate everything

Gemini has no transparent output, so images are generated on pure white and
the background is removed by flood-fill from the borders (keeps white areas
inside the subject). Output: Assets/MathSafari/Resources/Sprites/<rel>.png @512.
"""
import json, os, sys, time, base64, io, urllib.request
from collections import deque
from PIL import Image, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
OUT  = os.path.join(ROOT, '../../Assets/MathSafari/Resources/Sprites')
SIZE = 512
GEMINI_MODEL = os.environ.get('GEMINI_IMAGE_MODEL', 'gemini-2.5-flash-image')

# ── providers ──────────────────────────────────────────────────────────
def call_gemini(prompt, api_key):
    prompt = prompt.replace('isolated on transparent background',
                            'on a plain solid pure white background, no drop shadow')
    body = json.dumps({"contents": [{"parts": [{"text": prompt}]}]}).encode()
    url = f"https://generativelanguage.googleapis.com/v1beta/models/{GEMINI_MODEL}:generateContent"
    req = urllib.request.Request(url, data=body, headers={
        "Content-Type": "application/json", "x-goog-api-key": api_key})
    with urllib.request.urlopen(req, timeout=180) as r:
        data = json.load(r)
    for part in data["candidates"][0]["content"]["parts"]:
        inline = part.get("inlineData") or part.get("inline_data")
        if inline:
            return base64.b64decode(inline["data"]), True   # needs bg removal
    raise RuntimeError("no image in response")

def call_openai(prompt, api_key):
    body = json.dumps({"model": "gpt-image-1", "prompt": prompt, "size": "1024x1024",
                       "quality": "medium", "background": "transparent", "n": 1}).encode()
    req = urllib.request.Request("https://api.openai.com/v1/images/generations", data=body,
        headers={"Content-Type": "application/json", "Authorization": f"Bearer {api_key}"})
    with urllib.request.urlopen(req, timeout=180) as r:
        data = json.load(r)
    return base64.b64decode(data["data"][0]["b64_json"]), False

# ── white-background removal (border flood fill) ───────────────────────
def remove_white_bg(im):
    im = im.convert('RGBA')
    w, h = im.size
    px = im.load()

    def is_bg(p):
        r, g, b = p[0], p[1], p[2]
        return min(r, g, b) >= 205 and (max(r, g, b) - min(r, g, b)) <= 22

    mask = bytearray(w * h)          # 1 = background
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if is_bg(px[x, y]) and not mask[y*w + x]:
                mask[y*w + x] = 1; q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if is_bg(px[x, y]) and not mask[y*w + x]:
                mask[y*w + x] = 1; q.append((x, y))
    while q:
        x, y = q.popleft()
        for nx, ny in ((x+1,y), (x-1,y), (x,y+1), (x,y-1)):
            if 0 <= nx < w and 0 <= ny < h and not mask[ny*w + nx] and is_bg(px[nx, ny]):
                mask[ny*w + nx] = 1
                q.append((nx, ny))

    alpha = Image.frombytes('L', (w, h), bytes(255 - m * 255 for m in mask))
    alpha = alpha.filter(ImageFilter.MinFilter(3))       # eat 1px white fringe
    alpha = alpha.filter(ImageFilter.GaussianBlur(1.2))  # soft edge
    im.putalpha(alpha)
    return im

def save_png(raw, rel, strip_bg):
    im = Image.open(io.BytesIO(raw))
    if strip_bg:
        im = remove_white_bg(im)
    else:
        im = im.convert('RGBA')
    im.thumbnail((SIZE, SIZE), Image.LANCZOS)
    path = os.path.join(OUT, rel + '.png')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)

def scaled_copy(src_rel, dst_rel, scale):
    src = os.path.join(OUT, src_rel + '.png')
    if not os.path.exists(src):
        return False
    im = Image.open(src).convert('RGBA')
    ns = int(im.width * scale)
    small = im.resize((ns, int(im.height * scale)), Image.LANCZOS)
    canvas = Image.new('RGBA', im.size, (0, 0, 0, 0))
    canvas.paste(small, ((im.width - ns) // 2, im.height - small.height), small)
    dst = os.path.join(OUT, dst_rel + '.png')
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    canvas.save(dst)
    return True

# ── main ───────────────────────────────────────────────────────────────
def main():
    gem_key = os.environ.get('GEMINI_API_KEY')
    oai_key = os.environ.get('OPENAI_API_KEY')
    call = (lambda p: call_gemini(p, gem_key)) if gem_key else \
           (lambda p: call_openai(p, oai_key)) if oai_key else None

    args  = [a for a in sys.argv[1:] if not a.startswith('--')]
    force = '--force' in sys.argv

    manifest = json.load(open(os.path.join(ROOT, 'prompts.json')))
    targets = args if args else sorted(manifest.keys())

    gen_jobs  = [(t, manifest[t]) for t in targets if t in manifest and 'prompt' in manifest[t]]
    copy_jobs = [(t, manifest[t]) for t in targets if t in manifest and 'copyFrom' in manifest[t]]

    if call is None and gen_jobs:
        sys.exit("Set GEMINI_API_KEY or OPENAI_API_KEY first.")

    done = skip = fail = 0
    for i, (rel, meta) in enumerate(gen_jobs):
        path = os.path.join(OUT, rel + '.png')
        if os.path.exists(path) and not force and not args:
            # placeholder sprites are 256px; AI ones are 512 — regenerate placeholders
            if Image.open(path).width >= SIZE:
                skip += 1; continue
        for attempt in range(3):
            try:
                raw, strip = call(meta['prompt'])
                save_png(raw, rel, strip)
                done += 1
                print(f"[{i+1}/{len(gen_jobs)}] {rel}", flush=True)
                break
            except Exception as e:
                wait = 10 * (attempt + 1)
                print(f"  retry {rel} in {wait}s: {e}", flush=True)
                time.sleep(wait)
        else:
            fail += 1
            print(f"  FAILED: {rel}", flush=True)
        time.sleep(1.0)

    for rel, meta in copy_jobs:
        path = os.path.join(OUT, rel + '.png')
        if os.path.exists(path) and not force and not args and Image.open(path).width >= int(SIZE * meta['scale']) - 2:
            continue
        if not scaled_copy(meta['copyFrom'], rel, meta['scale']):
            print(f"  copy source missing for {rel}", flush=True)

    print(f"\ngenerated {done}, skipped {skip}, failed {fail}, copies {len(copy_jobs)}", flush=True)
    print("In Unity: Little Math Stars -> Setup -> 9. Reimport All Sprites", flush=True)

if __name__ == '__main__':
    main()
