"""
generate_voices.py — Pre-bake all MathSafari voice audio using Microsoft Edge TTS.

Setup (inside venv_voices):
    pip install edge-tts

Run from project root:
    ./venv_voices/bin/python Tools/generate_voices.py

Output:
    Assets/MathSafari/Resources/Audio/Voice/<key>.mp3          — full clips
    Assets/MathSafari/Resources/Audio/Voice/Fragments/<key>.mp3 — stitch fragments

Stitchable patterns (handled at runtime by VoiceGuide — no full clip generated):
    "N + M = ?"  /  "N - M = ?"   →  num_N + sfx_plus/sfx_minus + num_M + sfx_equals
    "Tap all the X!"               →  pfx_tap_all_the + noun_X
    "Drag N X into the box!"       →  pfx_drag + num_N + noun_X + sfx_into_box

Full clip key algorithm (matches VoiceGuide.GetResourcesKey):
    slug = re.sub(r'[^a-z0-9]+', '_', text.lower()).strip('_')[:48]
    key  = f"{slug}_{len(text)}"
"""

import asyncio
import json
import re
import sys
from pathlib import Path

# ── Config ────────────────────────────────────────────────────────────────────

VOICE = "en-US-AriaNeural"
RATE  = "-5%"
PITCH = "+5Hz"

SCRIPT_DIR      = Path(__file__).parent
PROJECT_ROOT    = SCRIPT_DIR.parent
CURRICULUM_PATH = PROJECT_ROOT / "Assets/MathSafari/Resources/Data/curriculum.json"
OUTPUT_DIR      = PROJECT_ROOT / "Assets/MathSafari/Resources/Audio/Voice"
FRAG_DIR        = OUTPUT_DIR / "Fragments"

# ── Common phrases (must match VoiceGuide.cs) ─────────────────────────────────

CORRECT_PHRASES  = [
    "Nice job!", "You did it!", "Great thinking!", "You're a math star!",
    "High five!", "Fantastic work!", "You nailed it!", "Spot on!",
    "Math champion!", "Roar-some job!", "You found it!", "Brilliant counting!",
    "Incredible work!", "Safari success!", "You're shining like a star!",
]
WRONG_PHRASES    = [
    "Almost!", "Good try!", "Keep exploring!", "You're getting closer!",
    "One more try!", "Nearly there!", "You can do this!", "Let's try together!",
    "Take another look!", "You're learning!", "Almost solved!", "We're close!",
]
INACTIVE_PHRASES = [
    "Ready for the next challenge?", "Let's discover the answer!", "Can you spot it?",
    "Tap your answer!", "Time to explore!", "Let's solve this together!",
    "What should we choose?", "Can you figure it out?", "Your turn!",
    "I'm waiting for your answer!", "Look carefully!", "Find the answer!",
]
STREAK_PHRASES   = [
    "Awesome streak!", "You're on fire!", "Math superstar!",
    "Keep the streak going!", "You're unstoppable!", "What a smart explorer!",
    "Fantastic momentum!", "Brilliant work today!",
]
FAST_PHRASES     = [
    "Quick thinking!", "Speedy solving!", "That was fast!",
    "Lightning quick!", "Super speedy!", "Fast and smart!",
]
ENCOURAGE_PHRASES = [
    "Mistakes help us learn!", "Keep trying!", "Every try makes you stronger!",
    "You've got this!", "Practice makes progress!", "You're a great learner!",
    "Believe in yourself!", "You're doing wonderfully!",
]
HINT_PHRASE      = "Here's a clue!"
TUTORIAL_PHRASE  = "Follow along with me!"

# Screen greetings (MainMenuController, TopicListController, UnitMapController)
UI_PHRASES = [
    "Welcome to Math Safari!",
    "What should we play next?",
    "Ready for more math fun?",
    "Let's keep exploring!",
    "Which topic should we explore today?",
    "Pick a world to explore!",
]

ALL_COMMON = (
    CORRECT_PHRASES + WRONG_PHRASES + INACTIVE_PHRASES +
    STREAK_PHRASES + FAST_PHRASES + ENCOURAGE_PHRASES +
    UI_PHRASES + [HINT_PHRASE, TUTORIAL_PHRASE]
)

# ── Fragment definitions ──────────────────────────────────────────────────────
# key → TTS text.  Keys are verbatim filenames (clean identifiers).
# Typo keys (e.g. "noun_brachiosauruss") intentionally match curriculum data so
# VoiceGuide pattern matching finds them; TTS text uses correct pronunciation.

_NOUN_FRAGS = {
    # Shapes (Tap only)
    "noun_circles":        "Circles!",
    "noun_diamonds":       "Diamonds!",
    "noun_hearts":         "Hearts!",
    "noun_hexagons":       "Hexagons!",
    "noun_ovals":          "Ovals!",
    "noun_pentagons":      "Pentagons!",
    "noun_rectangles":     "Rectangles!",
    "noun_squares":        "Squares!",
    "noun_stars":          "Stars!",
    "noun_triangles":      "Triangles!",
    # Animals / objects (Tap + Drag)
    "noun_acrobats":       "acrobats!",
    "noun_anchors":        "anchors!",
    "noun_boats":          "boats!",
    "noun_brachiosauruss": "brachiosauruses!",
    "noun_castles":        "castles!",
    "noun_clowns":         "clowns!",
    "noun_crabs":          "crabs!",
    "noun_dolphins":       "dolphins!",
    "noun_dragons":        "dragons!",
    "noun_elephants":      "elephants!",
    "noun_giraffes":       "giraffes!",
    "noun_jellyfishs":     "jellyfish!",
    "noun_jugglers":       "jugglers!",
    "noun_lighthouses":    "lighthouses!",
    "noun_monkeys":        "monkeys!",
    "noun_octopuss":       "octopuses!",
    "noun_parrots":        "parrots!",
    "noun_pirates":        "pirates!",
    "noun_princesss":      "princesses!",
    "noun_pterodactyls":   "pterodactyls!",
    "noun_rockets":        "rockets!",
    "noun_seals":          "seals!",
    "noun_sharks":         "sharks!",
    "noun_shells":         "shells!",
    "noun_ships":          "ships!",
    "noun_starfishs":      "starfish!",
    "noun_stegosauruss":   "stegosaurs!",
    "noun_tigers":         "tigers!",
    "noun_treasures":      "treasure!",
    "noun_trexs":          "T-Rexes!",
    "noun_triceratopss":   "triceratops!",
    "noun_waves":          "waves!",
    "noun_wizards":        "wizards!",
    "noun_zebras":         "zebras!",
}

FRAGMENTS = {
    # Math operators
    "sfx_plus":        "plus",
    "sfx_minus":       "minus",
    "sfx_equals":      "equals?",
    # Answer-recap connectors ("5 is more than 2!", "2 plus 3 equals 5!")
    "sfx_is_more_than": "is more than",
    "sfx_is_less_than": "is less than",
    "sfx_equals_stmt":  "equals",
    # Tap prefix
    "pfx_tap_all_the": "Tap all the",
    # Drag prefix / suffix
    "pfx_drag":        "Drag",
    "sfx_into_box":    "into the box!",
    # Numbers 0-50 (math uses 0-20, drag uses 1-50, ranges overlap)
    **{f"num_{i}": str(i) for i in range(51)},
    # Noun fragments
    **_NOUN_FRAGS,
}

# ── Stitchable pattern check (mirrors VoiceGuide.TryGetFragments) ─────────────

_MATH_RE = re.compile(r"^\d+ [+\-] \d+ = \?$")
_TAP_RE  = re.compile(r"^Tap all the .+!$")
_DRAG_RE = re.compile(r"^Drag \d+ .+ into the box!$")

def is_stitchable(text):
    return bool(_MATH_RE.match(text) or _TAP_RE.match(text) or _DRAG_RE.match(text))

# ── Full clip filename key (mirrors VoiceGuide.GetResourcesKey) ───────────────

def text_to_key(text):
    slug = re.sub(r"[^a-z0-9]+", "_", text.lower()).strip("_")[:48]
    return f"{slug}_{len(text)}"

# ── Curriculum question collector ─────────────────────────────────────────────

def collect_questions():
    with open(CURRICULUM_PATH, encoding="utf-8") as f:
        data = json.load(f)

    questions = set()
    for unit in data["curriculum"]["units"]:
        for act in unit.get("activities", []):
            td = act.get("templateData", {})
            if isinstance(td, str):
                try:    td = json.loads(td)
                except: td = {}

            q = td.get("question")
            if q:
                questions.add(q)

            sv = td.get("successVO")
            if sv:
                questions.add(sv)

            nw = td.get("numberWord")
            if nw:
                questions.add(f"The number {nw}!")
                # Reinforcement VO played after the opening intro line while the
                # big digit pulses (see NumberIntroTemplate.OnQuestionVoiceDone).
                questions.add(f"This is number {nw}!")

            for qq in td.get("questions", []):
                if isinstance(qq, dict):
                    qt = qq.get("questionText")
                    if qt:
                        questions.add(qt)

    return sorted(questions)

# ── Answer-recap collector ────────────────────────────────────────────────────
# Templates speak the child's answer back on success (see BaseTemplate.CompleteWithRecap).
# These strings are computed at runtime, so we mirror each template's logic here
# and pre-bake full clips — stitched fragments are only the fallback.

# Curriculum nouns keep their typos (key must match runtime text) but TTS speaks
# the correct word, same trick as _NOUN_FRAGS.
_NOUN_TTS = {k[len("noun_"):]: v.rstrip("!") for k, v in _NOUN_FRAGS.items()}

def collect_recaps():
    with open(CURRICULUM_PATH, encoding="utf-8") as f:
        data = json.load(f)

    recaps = {}  # literal runtime text -> TTS text to speak

    def add(literal, tts=None):
        recaps[literal] = tts or literal

    for unit in data["curriculum"]["units"]:
        for act in unit.get("activities", []):
            t  = act.get("templateType")
            td = act.get("templateData", {})
            if isinstance(td, str):
                try:    td = json.loads(td)
                except: td = {}

            if t == "COMPARE_GROUPS":
                a = td.get("groupA", {}).get("count")
                b = td.get("groupB", {}).get("count")
                corr = td.get("correctAnswer")
                if a is None or b is None or a == b:
                    continue
                chosen, other = (a, b) if corr == "A" else (b, a)
                word = "more" if chosen > other else "less"
                add(f"{chosen} is {word} than {other}!")

            elif t == "NUMBER_ORDER":
                nums = td.get("numbers") or []
                if len(nums) > 1:
                    ordered = sorted(nums, reverse=td.get("type") != "ascending")
                    add(", ".join(map(str, ordered)) + "!")

            elif t == "FILL_IN_THE_BLANK":
                seq = td.get("sequence") or []
                if len(seq) > 1:
                    parts = [str(v if v is not None else td.get("correctAnswer")) for v in seq]
                    add(", ".join(parts) + "!")

            elif t == "ADDITION_VISUAL":
                src = td.get("equation") or td.get("question") or ""
                m = re.match(r"^(\d+)\s*([+\-−])\s*(\d+)", src)
                if m:
                    word = "plus" if m.group(2) == "+" else "minus"
                    add(f"{m.group(1)} {word} {m.group(3)} equals {td.get('correctAnswer')}!")

            elif t == "DRAG_TO_COUNT":
                m = re.match(r"^Drag (\d+) (.+) into the box!$", td.get("question") or "")
                if m:
                    noun = m.group(2)
                    n    = td.get("targetCount")
                    add(f"{n} {noun}!", f"{n} {_NOUN_TTS.get(noun, noun)}!")

            elif t == "SORT_AND_CLASSIFY":
                # Bucket name spoken on every correct drop: "Circles!", "Red!"…
                for bucket in td.get("buckets", []):
                    if bucket.get("label"):
                        add(bucket["label"] + "!")

            elif t == "SHAPE_INTRO":
                # Mirrors ShapeIntroTemplate.GetVoicePrompt — spoken per shape page.
                for shape in td.get("shapes", []):
                    name = shape.get("name") or ""
                    article = "an" if name[:1].lower() in "aeiou" else "a"
                    sides = shape.get("sides", 0)
                    sides_line = f"It has {sides} sides" if sides > 0 else "It has no corners"
                    add(f"This is {article} {name}! {sides_line}. {shape.get('description')}")

    return recaps

# ── Edge-TTS generator ────────────────────────────────────────────────────────

async def generate_clip(text, out_path):
    import edge_tts
    try:
        comm = edge_tts.Communicate(text, VOICE, rate=RATE, pitch=PITCH)
        await comm.save(str(out_path))
        return True
    except Exception as e:
        print(f"  ERROR: {e}")
        return False

async def generate_batch(items, label):
    pending = [(txt, p) for txt, p in items if not p.exists()]
    print(f"\n{'='*60}")
    print(f"{label}: {len(items)} total, {len(items)-len(pending)} exist, {len(pending)} to generate")

    ok = failed = 0
    for i, (txt, path) in enumerate(pending, 1):
        print(f"  [{i}/{len(pending)}] {repr(txt)[:70]}")
        if await generate_clip(txt, path):
            ok += 1
        else:
            failed += 1
        if i % 20 == 0:
            print(f"  --- {i}/{len(pending)} done ---")

    print(f"  Generated: {ok}   Failed: {failed}")

# ── Main ──────────────────────────────────────────────────────────────────────

async def main_async():
    try:
        import edge_tts  # noqa
    except ImportError:
        print("ERROR: Missing dependency. Run:  pip install edge-tts")
        sys.exit(1)

    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    FRAG_DIR.mkdir(parents=True, exist_ok=True)

    # 1. Fragments
    await generate_batch(
        [(tts, FRAG_DIR / f"{key}.mp3") for key, tts in FRAGMENTS.items()],
        "FRAGMENTS"
    )

    # 2. Common phrases
    await generate_batch(
        [(text, OUTPUT_DIR / f"{text_to_key(text)}.mp3") for text in ALL_COMMON],
        "COMMON PHRASES"
    )

    # 3. Curriculum questions — full clips only for non-stitchable patterns
    print("\nCollecting curriculum questions...")
    questions    = collect_questions()
    non_stitch   = [q for q in questions if not is_stitchable(q)]
    stitch_count = len(questions) - len(non_stitch)
    print(f"  {len(questions)} unique, {stitch_count} stitchable (skipped), {len(non_stitch)} need full clips")

    await generate_batch(
        [(text, OUTPUT_DIR / f"{text_to_key(text)}.mp3") for text in non_stitch],
        "QUESTION FULL CLIPS"
    )

    # 4. Answer recaps — full clips keyed by the literal runtime text, spoken
    #    with corrected pronunciation where curriculum nouns have typos.
    recaps = collect_recaps()
    print(f"\nCollected {len(recaps)} unique answer recaps")
    await generate_batch(
        sorted((tts, OUTPUT_DIR / f"{text_to_key(lit)}.mp3") for lit, tts in recaps.items()),
        "ANSWER RECAP CLIPS"
    )

    frag_files = sum(1 for _ in FRAG_DIR.glob("*.mp3"))
    full_files = sum(1 for _ in OUTPUT_DIR.glob("*.mp3"))
    print(f"\n{'='*60}")
    print(f"Done!  {frag_files} fragments + {full_files} full clips = {frag_files+full_files} total files")
    print(f"\nRefresh the Unity Editor (focus it) to import the new audio files.")

def main():
    asyncio.run(main_async())

if __name__ == "__main__":
    main()
