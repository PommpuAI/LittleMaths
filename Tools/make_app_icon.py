"""Draw the Math Safari app icon: jungle-green sunburst, bold colorful 123, star."""
import math
from PIL import Image, ImageDraw, ImageFont, ImageFilter

S = 1024
im = Image.new('RGBA', (S, S))
d = ImageDraw.Draw(im)

# ── background: vertical jungle-green gradient ──────────────────────────
top = (76, 187, 91)     # fresh leaf green
bot = (27, 122, 62)     # deep jungle green
for y in range(S):
    t = y / S
    d.line([(0, y), (S, y)], fill=tuple(int(a + (b - a) * t) for a, b in zip(top, bot)))

# ── soft sunburst rays from center-top ──────────────────────────────────
rays = Image.new('RGBA', (S, S), (0, 0, 0, 0))
rd = ImageDraw.Draw(rays)
cx, cy = S // 2, int(S * 0.42)
for i in range(12):
    a0 = math.radians(i * 30 - 8)
    a1 = math.radians(i * 30 + 8)
    R = S * 1.2
    rd.polygon([(cx, cy),
                (cx + R * math.cos(a0), cy + R * math.sin(a0)),
                (cx + R * math.cos(a1), cy + R * math.sin(a1))],
               fill=(255, 255, 255, 26))
im = Image.alpha_composite(im, rays)

# ── sun disc behind the numbers ─────────────────────────────────────────
disc = Image.new('RGBA', (S, S), (0, 0, 0, 0))
dd = ImageDraw.Draw(disc)
dd.ellipse([cx - 340, cy - 340, cx + 340, cy + 340], fill=(255, 244, 179, 60))
dd.ellipse([cx - 270, cy - 270, cx + 270, cy + 270], fill=(255, 244, 179, 70))
im = Image.alpha_composite(im, disc)

# ── jungle leaves in the bottom corners ─────────────────────────────────
def leaf(size, color):
    L = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    ld = ImageDraw.Draw(L)
    ld.ellipse([size * 0.15, size * 0.30, size * 0.85, size * 0.70], fill=color)
    ld.line([(size * 0.18, size * 0.5), (size * 0.82, size * 0.5)],
            fill=(20, 90, 45, 255), width=max(4, size // 40))
    return L

dark = (23, 105, 52, 255)
mid  = (33, 134, 66, 255)
for (px, py, ang, sz, col) in [
    (-140, S - 360, 55,  520, dark), (-60,  S - 260, 30,  520, mid),
    (S - 380, S - 360, 125, 520, dark), (S - 460, S - 260, 150, 520, mid),
]:
    lf = leaf(sz, col).rotate(ang, expand=False, resample=Image.BICUBIC)
    im.alpha_composite(lf, (px, py))

d = ImageDraw.Draw(im)

# ── the big "123" ───────────────────────────────────────────────────────
font = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf', 430)
digits = [('1', (255, 205, 66)),    # sunny yellow
          ('2', (255, 122, 89)),    # coral orange
          ('3', (93, 197, 255))]    # sky blue

widths = [d.textbbox((0, 0), t, font=font)[2] - d.textbbox((0, 0), t, font=font)[0]
          for t, _ in digits]
gap = 8
total = sum(widths) + gap * 2
x = (S - total) / 2
baseline_y = cy - 215

# soft drop shadow layer
shadow = Image.new('RGBA', (S, S), (0, 0, 0, 0))
sd = ImageDraw.Draw(shadow)
sx = x
for (t, _), w in zip(digits, widths):
    sd.text((sx + 12, baseline_y + 18), t, font=font, fill=(0, 0, 0, 90),
            stroke_width=26, stroke_fill=(0, 0, 0, 90))
    sx += w + gap
im = Image.alpha_composite(im, shadow.filter(ImageFilter.GaussianBlur(10)))

d = ImageDraw.Draw(im)
tilts = [-6, 0, 6]
for (t, col), w, tilt in zip(digits, widths, tilts):
    layer = Image.new('RGBA', (600, 700), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    ld.text((85, 60), t, font=font, fill=col, stroke_width=26, stroke_fill=(255, 255, 255))
    layer = layer.rotate(tilt, expand=False, resample=Image.BICUBIC)
    im.alpha_composite(layer, (int(x) - 85, int(baseline_y) - 60))
    x += w + gap

# ── star badge ──────────────────────────────────────────────────────────
def star(cx, cy, r, color, outline, ow):
    pts = []
    for i in range(10):
        ang = math.radians(-90 + i * 36)
        rad = r if i % 2 == 0 else r * 0.45
        pts.append((cx + rad * math.cos(ang), cy + rad * math.sin(ang)))
    d.polygon(pts, fill=color, outline=outline, width=ow)

star(S * 0.79, S * 0.20, 105, (255, 213, 74), (255, 255, 255), 14)
star(S * 0.17, S * 0.24, 55,  (255, 227, 130), (255, 255, 255), 9)

# final square icon (Unity/OS apply their own corner masks)
import os
out = os.path.join(os.path.dirname(__file__), '../Assets/MathSafari/Art/AppIcon/app_icon.png')
im.convert('RGBA').save(out)
print('done')
