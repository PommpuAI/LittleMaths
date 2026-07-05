#!/usr/bin/env python3
"""Generates the 28 topic-card background PNGs (mascot + border, NO text) and
writes each topic's accent color into topics.json so Unity text matches.

    export OPENAI_API_KEY=...
    python3 build_cards.py            # all missing
    python3 build_cards.py t01_counting_1_5   # regenerate specific card(s)
"""
import json, os, sys, time, io, base64, urllib.request
from PIL import Image

def call_openai_card(prompt, api_key):
    body = json.dumps({"model": "gpt-image-1", "prompt": prompt, "size": "1536x1024",
                       "quality": "medium", "background": "transparent", "n": 1}).encode()
    req = urllib.request.Request("https://api.openai.com/v1/images/generations", data=body,
        headers={"Content-Type": "application/json", "Authorization": f"Bearer {api_key}"})
    with urllib.request.urlopen(req, timeout=240) as r:
        data = json.load(r)
    return base64.b64decode(data["data"][0]["b64_json"])

ROOT   = os.path.dirname(os.path.abspath(__file__))
OUT    = os.path.join(ROOT, '../../Assets/MathSafari/Resources/Sprites/topic_cards')
TOPICS = os.path.join(ROOT, '../../Assets/MathSafari/Resources/Data/topics.json')

# topicId -> (mascot scene, border color name, accent hex for UI text)
CARDS = {
    't01_counting_1_5':   ('cute baby monkey waving with a banana', 'purple', '#8E44E0'),
    't02_writing_1_5':    ('big yellow pencil drawing a dotted line on paper', 'blue', '#2E7CD6'),
    't03_counting_6_10':  ('baby elephant holding a small number card showing 10', 'green', '#3DA43F'),
    't04_writing_6_10':   ('lion cub writing with a crayon on a notepad', 'orange', '#F07818'),
    't05_more_or_less':   ('two small baskets, one with red apples one with green apples', 'pink', '#E85D9E'),
    't06_shapes_around_us': ('smiling green circle, blue square and yellow triangle characters', 'purple', '#8E44E0'),
    't07_sorting':        ('colorful stacking rings toy with a red ball', 'teal', '#12A28F'),
    't08_numbers_11_15':  ('chunky colorful toy numbers 11 and 15', 'blue', '#2E7CD6'),
    't09_numbers_16_20':  ('chunky colorful toy numbers 16 and 20', 'orange', '#F07818'),
    't10_number_order':   ('baby monkey holding three small cards showing 1 2 3', 'purple', '#8E44E0'),
    't11_number_line':    ('happy green frog hopping across numbered stepping stones', 'blue', '#2E7CD6'),
    't12_match_numbers':  ('baby elephant with a card showing 3 above three red apples', 'green', '#3DA43F'),
    't13_compare_to_20':  ('lion cub holding a card showing 17 > 12', 'orange', '#F07818'),
    't14_shape_quiz':     ('blue square, green circle and yellow triangle characters with happy faces', 'pink', '#E85D9E'),
    't15_addition_5':     ('brown teddy bear with number blocks 2 + 3 = 5', 'teal', '#12A28F'),
    't16_addition_10':    ('gray koala holding a card showing 7 + 3 = 10', 'purple', '#8E44E0'),
    't17_subtraction_5':  ('baby squirrel holding an acorn', 'blue', '#2E7CD6'),
    't18_subtraction_10': ('baby fox holding a card showing 10 - 4 = 6', 'orange', '#F07818'),
    't19_numbers_21_30':  ('lion cub wearing a small golden crown with toy numbers 21 and 30', 'purple', '#8E44E0'),
    't20_numbers_31_40':  ('cute green turtle holding number cards 31 and 40', 'blue', '#2E7CD6'),
    't21_numbers_41_50':  ('baby elephant with number cards 41 and 50', 'green', '#3DA43F'),
    't22_addition_15':    ('baby fox holding a green plus sign block', 'orange', '#F07818'),
    't23_addition_20':    ('brown teddy bear with number blocks 1 2 3 and a green plus sign', 'pink', '#E85D9E'),
    't24_subtraction_15': ('cute baby penguin with a blue scarf holding a blue minus sign block', 'teal', '#12A28F'),
    't25_subtraction_20': ('gray koala holding a card showing 20', 'purple', '#8E44E0'),
    't26_patterns':       ('baby squirrel holding a small chart with a pattern of stars and triangles', 'blue', '#2E7CD6'),
    't27_big_review':     ('wise owl wearing a graduation cap and round glasses sitting on books', 'orange', '#F07818'),
    't28_grand_quiz':     ('shiny golden trophy with a star, colorful confetti around it', 'gold', '#E6A817'),
}

PROMPT = ("UI card background for a children's math app: a wide rounded-rectangle card "
          "with a thick glossy {color} border and a soft cream-white interior, filling "
          "the frame edge to edge. On the LEFT third of the card: {mascot}, cute glossy "
          "children's picture book style with soft airbrush shading, sitting on a soft "
          "{color} rounded backdrop. The RIGHT two-thirds of the card interior must be "
          "COMPLETELY BLANK plain cream color — this is strictly a background template, "
          "the title and description will be added later in software. Do NOT write any "
          "text, words, letters, labels, titles, headings, numbers, progress bars or "
          "icons in the blank area. The only digits allowed are ones physically painted "
          "on the mascot's held props. Isolated on transparent background.")

def save_card(raw, path):
    im = Image.open(io.BytesIO(raw)).convert('RGBA')
    bbox = im.getbbox()
    if bbox: im = im.crop(bbox)                    # trim transparent margins
    if im.width > 1024:
        im = im.resize((1024, int(im.height * 1024 / im.width)), Image.LANCZOS)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)

def main():
    api_key = os.environ.get('OPENAI_API_KEY')
    if not api_key:
        sys.exit("Set OPENAI_API_KEY first.")
    targets = sys.argv[1:] or list(CARDS.keys())

    # write accents into topics.json so Unity text colors match the borders
    tj = json.load(open(TOPICS))
    for t in tj['topics']:
        if t['topicId'] in CARDS:
            t['accent'] = CARDS[t['topicId']][2]
    json.dump(tj, open(TOPICS, 'w'), indent=2, ensure_ascii=False)
    print("topics.json: accent colors written")

    done = fail = 0
    for tid in targets:
        mascot, color, _ = CARDS[tid]
        path = os.path.join(OUT, tid + '.png')
        if os.path.exists(path) and not sys.argv[1:]:
            continue
        for attempt in range(3):
            try:
                raw = call_openai_card(PROMPT.format(mascot=mascot, color=color), api_key)
                save_card(raw, path)
                done += 1
                print(f"[{done}/{len(targets)}] {tid}", flush=True)
                break
            except Exception as e:
                print(f"  retry {tid}: {e}", flush=True)
                time.sleep(10 * (attempt + 1))
        else:
            fail += 1
            print(f"  FAILED {tid}", flush=True)
        time.sleep(1.0)
    print(f"\ncards done {done}, failed {fail}", flush=True)

if __name__ == '__main__':
    main()
