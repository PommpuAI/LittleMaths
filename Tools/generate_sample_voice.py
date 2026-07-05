"""
generate_sample_voice.py — Generate ONE sample to preview the voice.

Setup:  pip install edge-tts
Run:    ./venv_voices/bin/python Tools/generate_sample_voice.py
Listen: afplay Tools/sample_voice_output.mp3
"""

import asyncio, sys
from pathlib import Path

VOICE       = "en-US-AriaNeural"
RATE        = "-5%"
PITCH       = "+5Hz"
SAMPLE_TEXT = "Tap all the monkeys!"
OUTPUT_PATH = str(Path(__file__).resolve().parent / "sample_voice_output.mp3")

async def generate():
    try:
        import edge_tts
    except ImportError:
        print("Run:  pip install edge-tts"); sys.exit(1)

    print(f"Voice: {VOICE}  rate={RATE}  pitch={PITCH}")
    print(f"Text:  {SAMPLE_TEXT}")

    communicate = edge_tts.Communicate(SAMPLE_TEXT, VOICE, rate=RATE, pitch=PITCH)
    await communicate.save(OUTPUT_PATH)

    print(f"Done! Listen:  afplay \"{OUTPUT_PATH}\"")

if __name__ == "__main__":
    asyncio.run(generate())
