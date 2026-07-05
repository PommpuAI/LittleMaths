#!/usr/bin/env python3
"""Builds prompts.json: one entry per sprite the curriculum references.
Size variants (bear_small/medium/large) reuse one generated master image,
scaled in post — keeps the character identical and cuts API cost."""
import json, os, collections

ROOT = os.path.dirname(os.path.abspath(__file__))
CURRICULUM = os.path.join(ROOT, '../../Assets/StreamingAssets/curriculum.json')

STYLE = ("adorable cartoon {subject}, children's picture book illustration, "
         "big glossy expressive eyes, soft airbrush shading, smooth gradients, "
         "clean thick outlines, friendly smiling, full body, centered, "
         "isolated on transparent background, no text, no watermark, sticker style")

GEO_STYLE = ("glossy cartoon {subject}, soft 3D look with gentle highlight and shadow, "
             "clean thick outline, vibrant flat color, centered, "
             "isolated on transparent background, no text, sticker style")

# Picture-book finish without faces — for vehicles, food, places, props.
OBJ_STYLE = ("cute cartoon {subject}, children's picture book illustration, "
             "soft airbrush shading, smooth gradients, clean thick outlines, "
             "bright cheerful colors, centered, "
             "isolated on transparent background, no text, no watermark, sticker style")

INANIMATE = {
    'airplane', 'bicycle', 'boat', 'bus', 'rocket', 'ship', 'taxi', 'train',
    'cake', 'cookie', 'cupcake', 'donut', 'egg', 'muffin', 'honeycomb',
    'anchor', 'asteroid', 'comet', 'planet', 'castle', 'house', 'lighthouse',
    'door', 'window', 'cone', 'treasure', 'wave', 'open_box', 'shell',
}

SUBJECTS = {
    # animals & creatures
    'elephant': 'baby elephant sitting', 'monkey': 'baby monkey sitting', 'zebra': 'baby zebra sitting',
    'lion': 'baby lion cub sitting', 'tiger': 'baby tiger cub sitting', 'giraffe': 'baby giraffe sitting',
    'owl': 'baby owl perched', 'parrot': 'colorful baby parrot perched', 'chicken': 'baby chick standing',
    'cow': 'baby cow sitting', 'pig': 'baby piglet sitting', 'fox': 'baby fox sitting',
    'deer': 'baby deer fawn sitting', 'rabbit': 'baby bunny rabbit sitting', 'squirrel': 'baby squirrel with fluffy tail',
    'seal': 'baby seal pup', 'fish': 'cute goldfish swimming', 'whale': 'baby blue whale',
    'dolphin': 'baby dolphin jumping', 'shark': 'friendly baby shark', 'octopus': 'purple baby octopus',
    'jellyfish': 'pink baby jellyfish', 'crab': 'red baby crab with claws', 'starfish': 'orange smiling starfish',
    'shell': 'pink seashell', 'snail': 'cute snail with orange spiral shell', 'bee': 'chubby bumblebee flying',
    'butterfly': 'butterfly with purple and pink wings', 'ladybug': 'red ladybug with black dots',
    'cat': 'gray and white kitten sitting', 'dog': 'brown and white puppy sitting',
    'bear': 'brown teddy bear cub sitting', 'mouse': 'gray baby mouse sitting',
    # dinos & fantasy creatures
    'trex': 'baby green T-rex dinosaur', 'stegosaurus': 'baby stegosaurus with orange back plates',
    'triceratops': 'baby triceratops dinosaur', 'brachiosaurus': 'baby brachiosaurus long neck dinosaur',
    'pterodactyl': 'baby pterodactyl flying dinosaur', 'dragon': 'baby green dragon with tiny wings',
    'frog': 'cute green frog sitting',
    # vehicles
    'airplane': 'cartoon passenger airplane', 'bicycle': 'red kids bicycle', 'boat': 'small sailboat with red sail',
    'bus': 'yellow school bus', 'rocket': 'red and white space rocket', 'ship': 'cartoon cruise ship',
    'taxi': 'yellow taxi cab', 'train': 'blue toy train engine',
    # food
    'cake': 'pink birthday cake with candle', 'cookie': 'chocolate chip cookie', 'cupcake': 'cupcake with pink frosting and cherry',
    'donut': 'donut with pink frosting and sprinkles', 'egg': 'white egg', 'muffin': 'chocolate chip muffin',
    'honeycomb': 'golden honeycomb piece',
    # people
    'acrobat': 'happy circus acrobat kid with arms up', 'clown': 'friendly circus clown with red nose',
    'juggler': 'circus juggler juggling three colorful balls', 'knight': 'brave little knight in silver armor',
    'pirate': 'friendly kid pirate with red bandana and eyepatch', 'princess': 'little princess with golden crown',
    'wizard': 'friendly wizard with purple pointed hat and white beard',
    # things & places
    'anchor': 'navy blue ship anchor', 'asteroid': 'gray space asteroid with craters',
    'comet': 'golden comet with glowing tail', 'planet': 'purple planet with golden ring',
    'castle': 'fairy tale castle with red roofs', 'house': 'cozy little house with red roof',
    'lighthouse': 'red and white striped lighthouse', 'door': 'wooden door with golden knob',
    'window': 'wooden window frame with blue sky', 'cone': 'orange traffic cone',
    'treasure': 'open treasure chest full of gold coins', 'wave': 'ocean wave curling',
    'open_box': 'open empty cardboard box seen from front',
    # variant bases
    'ball': '{color} bouncy ball with highlight', 'block': '{color} toy building block cube',
    'flower': '{color} flower with green stem', 'gem': 'sparkling {color} gemstone crystal',
    'heart': 'glossy {color} heart', 'star': 'glossy {color} star with smiling face',
}

SHAPE_COLORS = {'circle': 'red', 'oval': 'purple', 'square': 'blue', 'rectangle': 'green',
                'triangle': 'yellow', 'diamond': 'pink', 'pentagon': 'orange',
                'hexagon': 'purple', 'star': 'yellow', 'heart': 'red'}

def main():
    refs = set()
    d = json.load(open(CURRICULUM))
    def walk(o):
        if isinstance(o, dict):
            for v in o.values(): walk(v)
        elif isinstance(o, list):
            for v in o: walk(v)
        elif isinstance(o, str) and o.startswith('sprites/'):
            refs.add(o[len('sprites/'):].removesuffix('.png'))
    walk(d)

    entries = {}   # rel -> {prompt} or {copyFrom, scale}
    for rel in sorted(refs):
        folder, name = rel.split('/')
        if folder == 'shapes':
            base, _, suffix = name.partition('_')
            if suffix == 'small':
                entries[rel] = {'copyFrom': f'shapes/{base}', 'scale': 0.8}
            elif suffix:   # color variant
                entries[rel] = {'prompt': GEO_STYLE.format(subject=f'{suffix} {base} geometric shape')}
            else:
                entries[rel] = {'prompt': GEO_STYLE.format(subject=f'{SHAPE_COLORS[base]} {base} geometric shape')}
        elif folder == 'buckets':
            kind = name.removesuffix('_bucket')
            if kind in ('small', 'medium', 'large'):
                scale = {'small': 0.55, 'medium': 0.78, 'large': 1.0}[kind]
                if kind == 'large':
                    entries[rel] = {'prompt': GEO_STYLE.format(subject='gray toy bucket basket')}
                else:
                    entries[rel] = {'copyFrom': 'buckets/large_bucket', 'scale': scale}
            elif kind in SHAPE_COLORS or kind in ('star', 'heart', 'oval', 'diamond', 'pentagon', 'hexagon'):
                entries[rel] = {'prompt': GEO_STYLE.format(
                    subject=f'gray toy bucket with a white {kind} symbol printed on the front')}
            else:  # color bucket
                entries[rel] = {'prompt': GEO_STYLE.format(subject=f'{kind} toy bucket basket')}
        else:  # objects, characters, bg
            parts = name.rsplit('_', 1)
            base, suffix = (parts[0], parts[1]) if len(parts) == 2 else (name, '')
            if suffix in ('small', 'medium', 'large') and base in SUBJECTS:
                scale = {'small': 0.55, 'medium': 0.78, 'large': 1.0}[suffix]
                master = f'{folder}/{base}_large'
                if suffix == 'large':
                    entries[rel] = {'prompt': STYLE.format(subject=SUBJECTS[base])}
                else:
                    entries[rel] = {'copyFrom': master, 'scale': scale}
            elif base in SUBJECTS and suffix and '{color}' in SUBJECTS[base]:
                # Inanimate variants (ball/block/gem/heart/flower) get the geometric
                # finish — no faces. The star keeps its smiley face.
                tpl = STYLE if base == 'star' else GEO_STYLE
                entries[rel] = {'prompt': tpl.format(subject=SUBJECTS[base].format(color=suffix))}
            elif name in SUBJECTS:
                tpl = OBJ_STYLE if name in INANIMATE else STYLE
                entries[rel] = {'prompt': tpl.format(subject=SUBJECTS[name])}
            else:
                tpl = OBJ_STYLE if name in INANIMATE else STYLE
                entries[rel] = {'prompt': tpl.format(subject=f'cute {name.replace("_", " ")}')}

    gen  = sum(1 for e in entries.values() if 'prompt' in e)
    copy = len(entries) - gen
    json.dump(entries, open(os.path.join(ROOT, 'prompts.json'), 'w'), indent=2)
    print(f"manifest: {len(entries)} sprites -> {gen} API generations + {copy} scaled copies")

if __name__ == '__main__':
    main()
