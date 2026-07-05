#!/usr/bin/env python3
"""Extracts the 28 topic cards from the user's mockup sheets, removes baked
text/progress bars (Unity renders those), rounds corners with transparency,
and installs them at Resources/Sprites/topic_cards/<topicId>.png."""
import os
from PIL import Image, ImageDraw, ImageFilter

DL   = '/Users/prashantghatelwal/Downloads'
OUT  = '/Users/prashantghatelwal/UnityProjects/Zeta/LittleMaths/Assets/MathSafari/Resources/Sprites/topic_cards'
PREV = '/private/tmp/claude-501/-Users-prashantghatelwal-UnityProjects-Zeta-LittleMaths/e3cb104b-a2c8-4096-aafc-47d5e2a3dc83/scratchpad/cards_preview.png'

# sheet file -> 3x3 grid of topicIds (None = single card sheet)
SHEETS = [
    ('ChatGPT Image Jul 4, 2026 at 09_52_17 PM copy.png', [
        't01_counting_1_5', 't02_writing_1_5', 't03_counting_6_10',
        't04_writing_6_10', 't05_more_or_less', 't06_shapes_around_us',
        't07_sorting', 't08_numbers_11_15', 't09_numbers_16_20']),
    ('ChatGPT Image Jul 4, 2026 at 09_52_14 PM copy.png', [
        't10_number_order', 't11_number_line', 't12_match_numbers',
        't13_compare_to_20', 't14_shape_quiz', 't15_addition_5',
        't16_addition_10', 't17_subtraction_5', 't18_subtraction_10']),
    ('ChatGPT Image Jul 4, 2026 at 09_52_10 PM copy.png', [
        't19_numbers_21_30', 't20_numbers_31_40', 't21_numbers_41_50',
        't22_addition_15', 't23_addition_20', 't24_subtraction_15',
        't25_subtraction_20', 't26_patterns', 't27_big_review']),
    ('ChatGPT Image Jul 4, 2026 at 09_51_30 PM copy.png', ['t28_grand_quiz']),
]

def erase_text_components(card):
    """Connected-component text removal.
    Keep: components reaching the left art zone (mascot), and small clusters
    adjacent to the art (digits on held prop cards). Erase: everything else
    strong in the interior — titles, descriptions, bars, progress counts."""
    from collections import deque
    w, h = card.size
    px = card.load()
    ix0, ix1 = int(w * 0.26), int(w * 0.935)
    iy0, iy1 = int(h * 0.10), int(h * 0.90)

    def strong(x, y):
        r, g, b = px[x, y][:3]
        return (max(r, g, b) - min(r, g, b)) > 45 or max(r, g, b) < 160

    # label components over the interior (gap-bridge radius 2)
    labels = {}
    comps  = []
    for sy in range(iy0, iy1):
        for sx in range(ix0, ix1):
            if (sx, sy) in labels or not strong(sx, sy): continue
            cid = len(comps)
            q = deque([(sx, sy)])
            labels[(sx, sy)] = cid
            pts = []
            while q:
                x, y = q.popleft()
                pts.append((x, y))
                for dx in (-2, -1, 0, 1, 2):
                    for dy in (-2, -1, 0, 1, 2):
                        nx, ny = x + dx, y + dy
                        if ix0 <= nx < ix1 and iy0 <= ny < iy1 \
                           and (nx, ny) not in labels and strong(nx, ny):
                            labels[(nx, ny)] = cid
                            q.append((nx, ny))
            xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
            comps.append({'pts': pts, 'x0': min(xs), 'x1': max(xs),
                          'y0': min(ys), 'y1': max(ys)})

    art_right = int(w * 0.26)
    for c in comps:                       # pass 1: mascot art anchors
        c['keep'] = c['x0'] <= int(w * 0.27)
        if c['keep']: art_right = max(art_right, c['x1'])

    band = iy1 - iy0
    for c in comps:                       # pass 2: prop digits near the art
        if c['keep']: continue
        small = (c['x1'] - c['x0']) < w * 0.10 and (c['y1'] - c['y0']) < band * 0.5
        near  = c['x0'] < art_right + w * 0.05
        mid   = iy0 + band * 0.15 < (c['y0'] + c['y1']) / 2 < iy0 + band * 0.72
        c['keep'] = small and near and mid

    cream = median_cream(card, (int(w * 0.55), iy0, ix1, iy1))
    protect = set()
    for c in comps:
        if c['keep']:
            for (x, y) in c['pts']:
                for dx in (-3, 0, 3):
                    for dy in (-3, 0, 3):
                        protect.add((x + dx, y + dy))

    for c in comps:                       # erase text components
        if c['keep']: continue
        for (x, y) in c['pts']:
            if (x, y) not in protect:
                px[x, y] = (cream[0], cream[1], cream[2], 255)

    # cleanup: anti-aliased halos left behind (mildly tinted/dark pixels)
    for y in range(iy0, iy1):
        for x in range(max(ix0, art_right + int(w * 0.06)), ix1):
            if (x, y) in protect: continue
            r, g, b = px[x, y][:3]
            if (max(r, g, b) - min(r, g, b)) > 25 or max(r, g, b) < 205:
                px[x, y] = (cream[0], cream[1], cream[2], 255)
    return card

def is_interior(p):
    # Near-white cream card interior — brighter than sky/garden backgrounds.
    r, g, b = p[:3]
    return (r + g + b) / 3 >= 225 and (max(r, g, b) - min(r, g, b)) < 45

def is_background(p):
    # Sheet backgrounds are garden greens / sky blues (color-dominant) or dark.
    r, g, b = p[:3]
    if (r + g + b) / 3 < 150: return True
    if g > r + 20 and g > b + 10: return True    # foliage
    if b > r + 30 and b > g + 15: return True    # sky
    return False

def grid_ranges(vals, expected, total):
    """Split an is-background profile into card ranges between gutter bands."""
    gutter = [v > 0.82 for v in vals]
    ranges, start = [], None
    for i, g in enumerate(gutter):
        if not g and start is None: start = i
        if g and start is not None:
            if i - start > total * 0.08: ranges.append((start, i - 1))
            start = None
    if start is not None and len(vals) - start > total * 0.08:
        ranges.append((start, len(vals) - 1))
    if len(ranges) != expected:   # fall back to even thirds
        step = len(vals) / expected
        ranges = [(int(i * step) + 2, int((i + 1) * step) - 3) for i in range(expected)]
    return ranges

def find_grid(sheet, rows_n, cols_n):
    """Card rects from full-sheet background gutters."""
    small = sheet.resize((sheet.width // 4, sheet.height // 4))
    px = small.load()
    w, h = small.size
    colprof = [sum(1 for y in range(h) if is_background(px[x, y])) / h for x in range(w)]
    rowprof = [sum(1 for x in range(w) if is_background(px[x, y])) / w for y in range(h)]
    xr = grid_ranges(colprof, cols_n, w)
    yr = grid_ranges(rowprof, rows_n, h)
    rects = []
    for (y0, y1) in yr:
        for (x0, x1) in xr:
            rects.append((x0 * 4, y0 * 4, (x1 + 1) * 4, (y1 + 1) * 4))
    return rects

def trim_card(card):
    """Scan in from each edge to the first mostly-non-background line.
    Clamped to 10% per side: card art (e.g. colorful digit stacks) can look
    'background-like' to the color rules and must never be trimmed away."""
    small = card.resize((max(1, card.width // 4), max(1, card.height // 4)))
    px = small.load()
    w, h = small.size
    def rowbg(y): return sum(1 for x in range(w) if is_background(px[x, y])) / w
    def colbg(x): return sum(1 for y in range(h) if is_background(px[x, y])) / h
    y0 = min(next((y for y in range(h) if rowbg(y) < 0.5), 0), int(h * 0.10))
    y1 = max(next((y for y in range(h - 1, -1, -1) if rowbg(y) < 0.5), h - 1), int(h * 0.90))
    x0 = min(next((x for x in range(w) if colbg(x) < 0.5), 0), int(w * 0.10))
    x1 = max(next((x for x in range(w - 1, -1, -1) if colbg(x) < 0.5), w - 1), int(w * 0.90))
    return card.crop((x0 * 4, y0 * 4, min(card.width, (x1 + 1) * 4), min(card.height, (y1 + 1) * 4)))

def median_cream(im, box):
    """Median of light, unsaturated pixels in a box — the card's interior color."""
    px = im.load()
    rs, gs, bs = [], [], []
    for y in range(box[1], box[3], 3):
        for x in range(box[0], box[2], 3):
            r, g, b = px[x, y][:3]
            if min(r, g, b) > 185 and max(r, g, b) - min(r, g, b) < 40:
                rs.append(r); gs.append(g); bs.append(b)
    if not rs: return (247, 243, 232)
    rs.sort(); gs.sort(); bs.sort()
    m = len(rs) // 2
    return (rs[m], gs[m], bs[m])

def erase_text(card, x0_frac):
    w, h = card.size
    x0, x1 = int(w * x0_frac), int(w * 0.93)
    y0, y1 = int(h * 0.12), int(h * 0.88)
    cream = median_cream(card, (x0, y0, x1, y1))
    px = card.load()

    # Text zone: flat fill — guarantees no text/bar remnants survive.
    for y in range(y0, y1):
        for x in range(x0, x1):
            px[x, y] = (cream[0], cream[1], cream[2], 255)

    # Bar strip left of the text zone (bars can start before x0): masked erase so
    # mascot feet/tails that dip into this band survive.
    bx0 = int(w * max(0.28, x0_frac - 0.10))
    for y in range(int(h * 0.70), int(h * 0.88)):
        for x in range(bx0, x0):
            r, g, b = px[x, y][:3]
            sat  = max(r, g, b) - min(r, g, b)
            dark = max(r, g, b) < 200
            if sat > 35 or dark:
                px[x, y] = (cream[0], cream[1], cream[2], 255)
    return card

# Erase rectangles per card (fractions of card size), measured from the sheets.
# Default layout: art left, text right -> one rect from x0=0.30.
# 'B' cards have a full-width title block over bottom-left art.
B_LAYOUT = [(0.03, 0.05, 0.935, 0.68), (0.36, 0.70, 0.935, 0.90)]
REGIONS = {
    't11_number_line':    B_LAYOUT,
    't15_addition_5':     B_LAYOUT,
    't17_subtraction_5':  B_LAYOUT,
    't23_addition_20':    B_LAYOUT,
    't25_subtraction_20': B_LAYOUT,
    't26_patterns':       B_LAYOUT,
    't27_big_review':     B_LAYOUT,
    # Titles sit higher and start left of the held props — split rects.
    't16_addition_10':     [(0.31, 0.10, 0.935, 0.48), (0.37, 0.48, 0.935, 0.90)],
    't18_subtraction_10':  [(0.31, 0.10, 0.935, 0.48), (0.35, 0.48, 0.935, 0.90)],
    't19_numbers_21_30':   [(0.30, 0.10, 0.935, 0.42), (0.325, 0.42, 0.935, 0.90)],
    't20_numbers_31_40':   [(0.30, 0.10, 0.935, 0.40), (0.34, 0.40, 0.935, 0.90)],
    't22_addition_15':     [(0.31, 0.10, 0.935, 0.90)],
    't24_subtraction_15':  [(0.31, 0.10, 0.935, 0.48), (0.34, 0.48, 0.935, 0.90)],
}

def erase_regions(card, rects):
    w, h = card.size
    px = card.load()
    cream = median_cream(card, (int(w * 0.55), int(h * 0.15), int(w * 0.93), int(h * 0.85)))
    for (fx0, fy0, fx1, fy1) in rects:
        for y in range(int(h * fy0), int(h * fy1)):
            for x in range(int(w * fx0), int(w * fx1)):
                px[x, y] = (cream[0], cream[1], cream[2], 255)
    return card

def round_corners(card, radius_frac=0.10):
    w, h = card.size
    r = int(h * radius_frac)
    mask = Image.new('L', (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, w - 1, h - 1], radius=r, fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(1))
    card.putalpha(mask)
    return card

def main():
    os.makedirs(OUT, exist_ok=True)
    results = []
    for fname, ids in SHEETS:
        sheet = Image.open(os.path.join(DL, fname)).convert('RGBA')
        rects = [(0, 0, sheet.width, sheet.height)] if len(ids) == 1 \
                else find_grid(sheet, 3, 3)
        for tid, rect in zip(ids, rects):
            card = trim_card(sheet.crop(rect))
            card = erase_regions(card, REGIONS.get(tid, [(0.30, 0.10, 0.935, 0.90)]))
            card = round_corners(card)
            if card.width > 1024:
                card = card.resize((1024, int(card.height * 1024 / card.width)), Image.LANCZOS)
            card.save(os.path.join(OUT, tid + '.png'))
            results.append(tid)
            print(f"  {tid}  {card.width}x{card.height}")

    # preview sheet
    cols, cw, ch = 4, 300, 140
    rows = (len(results) + cols - 1) // cols
    prev = Image.new('RGBA', (cols * (cw + 8), rows * (ch + 8)), (58, 62, 78, 255))
    for i, tid in enumerate(sorted(results)):
        im = Image.open(os.path.join(OUT, tid + '.png'))
        im.thumbnail((cw, ch), Image.LANCZOS)
        prev.paste(im, ((i % cols) * (cw + 8) + 4, (i // cols) * (ch + 8) + 4), im)
    prev.save(PREV)
    print(f"\n{len(results)} cards installed -> {OUT}")

if __name__ == '__main__':
    main()
