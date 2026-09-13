#!/usr/bin/env python3
"""Generate trailer voiceover clips with Microsoft Edge TTS (same voice as the
game: en-US-AriaNeural). Outputs vo/*.mp3."""
import asyncio, os
import edge_tts

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "vo")
os.makedirs(OUT, exist_ok=True)

VOICE = "en-US-AriaNeural"
RATE = "+6%"     # a touch upbeat for a promo narrator
PITCH = "+8Hz"

LINES = {
    "vo_intro":  "Welcome to Math Safari, where learning is a jungle adventure!",
    "vo_topics": "Count, add, match, and explore shapes, and so much more!",
    "vo_end":    "Build early math skills. Fun learning, every day!",
}
# excited kid cheer for the reward moment (child voice)
CHEER = {"vo_woohoo": ("Woo-hoo!", "en-US-AnaNeural", "+12%", "+12Hz")}

async def main():
    for key, text in LINES.items():
        c = edge_tts.Communicate(text, VOICE, rate=RATE, pitch=PITCH)
        await c.save(os.path.join(OUT, key + ".mp3")); print("wrote", key)
    for key, (text, v, r, p) in CHEER.items():
        c = edge_tts.Communicate(text, v, rate=r, pitch=p)
        await c.save(os.path.join(OUT, key + ".mp3")); print("wrote", key)

if __name__ == "__main__":
    asyncio.run(main())
