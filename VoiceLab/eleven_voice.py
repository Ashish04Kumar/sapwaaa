#!/usr/bin/env python3
"""Voices for Sapuwa from a written description, with ElevenLabs Voice Design.
FREE ACCOUNT = TEST ONLY: its sound may not go into a game that is sold.
  python3 make_samples.py keys --service elevenlabs     type the key in (hidden)
  python3 eleven_voice.py                               one request = a few previews, page find_eleven.html
"""
import base64, json, sys
import make_samples as m
import find_voice

URL = "https://api.elevenlabs.io/v1"
MODEL = "eleven_ttv_v4"


def main():
    keys = m.read_keys()
    if not keys.get("ELEVENLABS_API_KEY"):
        raise m.Problem("the ElevenLabs key is missing")
    about, text = (m.HERE / "elevenlabs_design.txt").read_text(encoding="utf-8").split("TEXT TO SPEAK\n")
    about, text = about.replace("VOICE DESCRIPTION\n", "").strip(), text.strip()
    note = m.TAKES / "eleven_previews.json"
    if not note.exists():                               # credits are spent only once
        got = json.loads(m.send("ElevenLabs", f"{URL}/text-to-voice/design", {"xi-api-key": keys["ELEVENLABS_API_KEY"], "Content-Type": "application/json"},
                                json.dumps({"voice_description": about, "text": text, "model_id": MODEL}, ensure_ascii=False).encode()))
        m.RAW.mkdir(parents=True, exist_ok=True)
        ids = []
        for i, p in enumerate(got["previews"], 1):
            (m.RAW / f"eleven_{i}.mp3").write_bytes(base64.b64decode(p["audio_base_64"]))
            ids.append(p["generated_voice_id"])
        note.write_text(json.dumps({"model": MODEL, "description": about, "generated_voice_ids": ids}, indent=1))
    n, folder = len(json.loads(note.read_text())["generated_voice_ids"]), m.TAKES / "eleven_search"
    for i in range(1, n + 1):
        wav = m.RAW / f"eleven_{i}.wav"
        m.ffmpeg("-i", m.RAW / f"eleven_{i}.mp3", "-ac", 1, "-ar", m.RATE, wav)
        out = folder / f"{i:02}_A.wav"
        print(i, m.finish([wav], [0], -16, out), m.median_pitch(out), "Hz")
    print(find_voice.build_page("eleven", {"title": "Sapuwa: ElevenLabs", "intro": "Sirf test: free account ki awaaz bechne wale game mein nahi ja sakti.", "lines": ["A"],
          "voices": [{"group": "Sapuwa", "label": f"Awaaz {i}"} for i in range(1, n + 1)]}, {"A": {"say": text}}, folder))


if __name__ == "__main__":
    try:
        main()
    except m.Problem as e:
        sys.exit(f"PROBLEM: {e}")
