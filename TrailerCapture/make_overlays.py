#!/usr/bin/env python3
"""Generate playful trailer overlays (transparent PNGs) for Math Safari.
ffmpeg here has no drawtext, so text is rendered in PIL and overlaid.
v2: exciting captions with a star icon, celebration burst words, stronger
end card, plus the bouncing-monkey mascot passthrough."""
import os, math
from PIL import Image, ImageDraw, ImageFont

W, H = 1920, 1080
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "overlays")
os.makedirs(OUT, exist_ok=True)

ART  = "/Users/prashantghatelwal/UnityProjects/Zeta/LittleMaths/Assets/MathSafari"
LOGO = f"{ART}/ZetaAssets/Sprites/HomeScreen/MathSafariTitle.png"
ICON = f"{ART}/Art/AppIcon/app_icon.png"
MONKEY = f"{ART}/Resources/Sprites/objects/monkey.png"
STAR = f"{ART}/Resources/Sprites/objects/star_yellow.png"
FONT = "/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf"

GREEN_DK = (46, 106, 24); GREEN = (124, 191, 58); YELLOW = (255, 205, 50)
WHITE = (255, 255, 255); ORANGE = (232, 100, 30); BLUE = (46, 155, 224)
RED = (224, 60, 60); PURPLE = (150, 70, 200)

def font(sz): return ImageFont.truetype(FONT, sz)

def text_layer(text, size, fill=WHITE, outline=GREEN_DK, ow=None, shadow=(0,0,0,120), pad=64):
    ow = ow if ow is not None else max(5, size // 8)
    f = font(size)
    d = ImageDraw.Draw(Image.new("RGBA", (10, 10)))
    box = d.textbbox((0, 0), text, font=f, stroke_width=ow)
    tw, th = box[2]-box[0], box[3]-box[1]
    img = Image.new("RGBA", (tw+pad*2, th+pad*2), (0,0,0,0))
    d = ImageDraw.Draw(img)
    x, y = pad-box[0], pad-box[1]
    d.text((x, y+9), text, font=f, fill=shadow, stroke_width=ow, stroke_fill=shadow)
    d.text((x, y), text, font=f, fill=fill, stroke_width=ow, stroke_fill=outline)
    return img

def star_icon(size):
    return Image.open(STAR).convert("RGBA").resize((size, size))

def save(img, name):
    img.save(os.path.join(OUT, name)); print(" ", name, img.size)

def icon_pill(text, size, fill_rgb, outline_rgb, pill_rgb, border_rgb=(255,255,255)):
    """A rounded pill with a star icon on the left and text after it (no overlap)."""
    layer = text_layer(text, size, fill=fill_rgb, outline=outline_rgb, pad=max(10, size//7))
    tw, th = layer.size
    icon_sz = int(th * 0.86)
    icon = star_icon(icon_sz)
    padx, pady, gap = 46, 14, 22
    bw = padx*2 + icon_sz + gap + tw
    bh = th + pady*2
    bar = Image.new("RGBA", (bw, bh), (0,0,0,0))
    d = ImageDraw.Draw(bar)
    d.rounded_rectangle([0,0,bw-1,bh-1], radius=bh//2, fill=pill_rgb,
                        outline=border_rgb, width=9)
    bar.alpha_composite(icon, (padx, (bh-icon_sz)//2))
    bar.alpha_composite(layer, (padx+icon_sz+gap, (bh-th)//2))
    return bar

def caption_bar(text, size=70):
    return icon_pill(text, size, WHITE, GREEN_DK, (46,106,24,240), (255,205,50,255))

def burst_word(text, fill, size=210):
    """Big celebration word, bubble style."""
    return text_layer(text, size, fill=fill, outline=WHITE, ow=size//7,
                      shadow=(0,0,0,150), pad=80)

def make_title():
    card = Image.new("RGBA", (W, H), (0,0,0,0))
    logo = Image.open(LOGO).convert("RGBA")
    sc = 1000/logo.width; logo = logo.resize((1000, int(logo.height*sc)))
    card.alpha_composite(logo, ((W-logo.width)//2, 240))
    s = 130; star = Image.open(STAR).convert("RGBA").resize((s, s))
    for x, y in [(W//2-s-40,150),(W//2-s//2,110),(W//2+40,150)]:
        card.alpha_composite(star, (x, y))
    tag = text_layer("Learning is an ADVENTURE!", 82, fill=YELLOW, outline=GREEN_DK)
    card.alpha_composite(tag, ((W-tag.width)//2, 650))
    save(card, "title.png")

def make_endcard():
    card = Image.new("RGBA", (W, H), (0,0,0,0))
    logo = Image.open(LOGO).convert("RGBA")
    sc = 760/logo.width; logo = logo.resize((760, int(logo.height*sc)))
    card.alpha_composite(logo, ((W-logo.width)//2, 150))
    top = text_layer("Learn Math  •  Play Every Day", 72, fill=WHITE, outline=BLUE)
    card.alpha_composite(top, ((W-top.width)//2, 150+logo.height-10))
    sub = text_layer("Perfect for Preschool Kids", 58, fill=YELLOW, outline=GREEN_DK)
    card.alpha_composite(sub, ((W-sub.width)//2, 150+logo.height+90))
    badge = icon_pill("Download Now", 72, WHITE, ORANGE, (232,100,30,255), (255,255,255,255))
    card.alpha_composite(badge, ((W-badge.width)//2, 860))
    save(card, "endcard.png")

def arrow_img(size=70):
    """A chunky right-pointing arrow (drawn, not a glyph)."""
    img = Image.new("RGBA", (size, size), (0,0,0,0))
    d = ImageDraw.Draw(img)
    s = size
    pts = [(s*0.05,s*0.34),(s*0.55,s*0.34),(s*0.55,s*0.16),(s*0.95,s*0.5),
           (s*0.55,s*0.84),(s*0.55,s*0.66),(s*0.05,s*0.66)]
    d.polygon(pts, fill=YELLOW, outline=GREEN_DK, width=max(3, s//22))
    return img

def make_progression():
    """A quick learning-journey card: Count -> Match -> Shapes -> Win!"""
    card = Image.new("RGBA", (W, H), (0,0,0,0))
    title = text_layer("A Fun Learning Journey!", 76, fill=YELLOW, outline=GREEN_DK)
    card.alpha_composite(title, ((W-title.width)//2, 175))
    steps = [("Count", BLUE), ("Match", GREEN), ("Shapes", ORANGE), ("Win!", PURPLE)]
    chips = [icon_pill(t, 52, WHITE, c, (c[0],c[1],c[2],255)) for t, c in steps]
    arw = arrow_img(72); agap = 14
    row_w = sum(ch.width for ch in chips) + (arw.width + agap*2)*(len(chips)-1)
    row_h = max(ch.height for ch in chips)
    row = Image.new("RGBA", (row_w, row_h), (0,0,0,0))
    x = 0
    for i, ch in enumerate(chips):
        row.alpha_composite(ch, (x, (row_h-ch.height)//2)); x += ch.width
        if i < len(chips)-1:
            x += agap; row.alpha_composite(arw, (x, (row_h-arw.height)//2)); x += arw.width + agap
    maxw = 1760                       # scale the whole row to fit with margins
    if row_w > maxw:
        row = row.resize((maxw, int(row_h*maxw/row_w)))
    card.alpha_composite(row, ((W-row.width)//2, 560 - row.height//2))
    save(card, "progression.png")

CAPTIONS = {
    "cap_home":  "Learn While Playing!",
    "cap_topics":"So Many Fun Games!",
    "t_intro":   "Meet the Numbers!",
    "t_count":   "Count with Monkey!",
    "t_drag":    "Drag & Count!",
    "t_match":   "Let's Match!",
    "t_compare": "More or Less?",
    "t_order":   "Put Them in Order!",
    "t_line":    "Hop & Count!",
    "t_add":     "Add It Up!",
    "t_fill":    "Fill the Blank!",
    "t_quiz":    "Tap the Answer!",
    "t_shape":   "Discover Shapes!",
    "t_find":    "Can You Find It?",
    "t_sort":    "Sort the Shapes!",
    "cap_win":   "You're a Math Star!",
}

BURSTS = {
    "b_great":  ("GREAT JOB!", ORANGE),
    "b_awesome":("AWESOME!",   BLUE),
    "b_perfect":("PERFECT!",   PURPLE),
    "b_woohoo": ("WOO-HOO!",   RED),
}

def main():
    print("cards:"); make_title(); make_endcard(); make_progression()
    print("captions:")
    for k, t in CAPTIONS.items(): save(caption_bar(t), k+".png")
    print("bursts:")
    for k,(t,c) in BURSTS.items(): save(burst_word(t, c), k+".png")

if __name__ == "__main__":
    main()
