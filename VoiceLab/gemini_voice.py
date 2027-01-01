#!/usr/bin/env python3
"""New voices for Sapuwa from a written description, with Google's Gemini 3.8 Flash TTS (Voice design).

  python3 make_samples.py keys --service gemini     type the key in (hidden)
  python3 gemini_voice.py --stored                  only what is already made: no new clips, page again
  python3 gemini_voice.py --stored gemini_young     the same for the round in gemini_young.json
  python3 gemini_voice.py                           design the voices of gemini_designs.json, speak the lines, write find_gemini.html

The free tier allows 10 clips a day (seen 30 December 2026); Google's own sample of a designed voice does not count, so it comes first on the page.
A designed voice is kept in takes/gemini_voices.json and used again; no sound of anybody else is sent.
"""
import base64, hashlib, json, sys
import make_samples as m
import find_voice

URL = "https://generativelanguage.googleapis.com/v1beta"
MODEL = "gemini-3.8-flash-tts"
m.MEANING.update({("Gemini", 400): "the request or the key is not accepted", ("Gemini", 401): "the key is not accepted",
                  ("Gemini", 403): "the key is not accepted, or the project may not use this yet", ("Gemini", 404): "this model or voice is not found",
                  ("Gemini", 429): "the free limit is reached; try again later"})


def ask(path, body, keys):
    return json.loads(m.send("Gemini", URL + path, {"x-goog-api-key": keys["GEMINI_API_KEY"], "Content-Type": "application/json"},
                             json.dumps(body, ensure_ascii=False).encode()))


def design(v, keys, book):
    if v.get("voice_id"):                                  # already chosen
        return v["voice_id"]
    k = hashlib.sha256(json.dumps([MODEL, v["description"], v["language_code"], v.get("take", 0)]).encode()).hexdigest()[:16]
    if k not in book:
        got = ask("/voices", {"store": True, "voice": {"model": MODEL, "type": "prompted", "display_name": v["label"][:60], "gender": "male",
                                                       "language_code": v["language_code"], "prompted": {"input": v["description"]}}}, keys)
        got = got.get("voice", got)
        if not got.get("id"):
            raise m.Problem("Gemini: the answer contains no voice")
        book[k] = got["id"]
        (m.TAKES / "gemini_voices.json").write_text(json.dumps(dict(book), indent=1))     # at once: a stop loses nothing
    return book[k]


def sample(voice, keys):
    """Google's own preview of a designed voice; it speaks words of its own."""
    path = m.RAW / f"s_{voice}.wav"
    if not path.exists():
        got = json.loads(m.send("Gemini", f"{URL}/voices/{voice}", {"x-goog-api-key": keys["GEMINI_API_KEY"]}))
        got = got.get("voice", got).get("sample_audio", {}).get("data")
        if not got:
            raise m.Problem("Gemini: this voice has no sample")
        save(path, got)
    return path


def save(path, sound):
    m.RAW.mkdir(parents=True, exist_ok=True)
    part = path.with_suffix(".part")
    part.write_bytes(base64.b64decode(sound))
    part.replace(path)


def speak(voice, text, style, keys, stored=False, model=MODEL):
    name = hashlib.sha256(json.dumps([model, voice, text, style], ensure_ascii=False).encode()).hexdigest()[:20]
    path = m.RAW / f"g_{name}.wav"
    if not path.exists():
        if stored:
            return None
        got = ask("/interactions", {"model": model, "input": [{"type": "user_input", "content": [{"type": "text", "text": text,
                  "annotations": [{"type": "speech_metadata", "style": style}]}]}], "response_format": {"type": "audio"},
                  "generation_config": {"speech_config": [{"voice": voice}]}}, keys)
        sound = [c["data"] for s in got.get("steps", []) if s.get("type") == "model_output" for c in s.get("content", []) if c.get("type") == "audio" and c.get("data")]
        if not sound:
            raise m.Problem("Gemini: the answer contains no sound")
        save(path, sound[-1])
    return path


def main(stored=False, who="gemini"):
    """who: gemini = gemini_designs.json, anything else = <who>.json (another round)."""
    plan, keys = m.load("gemini_designs.json" if who == "gemini" else f"{who}.json"), m.read_keys()
    m.need(keys, ["gemini"])
    lines, folder, shelf = plan["directions"], m.TAKES / f"{who}_search", m.TAKES / "gemini_voices.json"
    book = json.loads(shelf.read_text()) if shelf.exists() else {}
    m.TAKES.mkdir(exist_ok=True)
    numbers = range(1, len(plan["voices"]) + 1)
    made, problems = m.run_all(lambda n: (n, design(plan["voices"][n - 1], keys, book)), numbers)
    ids = dict(made)

    def one(item):
        n, lid = item
        out = folder / f"{n:02}_{lid}.wav"
        v = plan["voices"][n - 1]
        raw = sample(ids[n], keys) if lid == "SAMPLE" else speak(ids[n], lines[lid]["say"], lines[lid]["style"], keys, stored, v.get("speak_model", MODEL))
        if raw is None:
            return None
        info = m.finish([raw], [0], plan["loudness"].get(lid, -16), out, extra="atrim=0:20,afade=t=out:st=19.5:d=0.5" if lid == "SAMPLE" else v.get("extra", ""))
        return n, lid, info, m.median_pitch(out)
    done, more = m.run_all(one, [(n, lid) for lid in plan["lines"] for n in sorted(ids)])   # every voice gets its first line first
    for n, lid, info, hz in sorted((d for d in done if d), key=lambda d: d[:2]):
        print(f"{n:2} {lid:16}{info['seconds']:5.2f} s {info['lufs']:6.1f} LUFS peak {info['peak']:5.1f} dB {hz:4} Hz")
    ok = m.report({**problems, **more})
    if done:
        print(find_voice.build_page(who, plan, lines, folder))
    return ok


if __name__ == "__main__":
    try:
        sys.exit(0 if main("--stored" in sys.argv, *[a for a in sys.argv[1:] if a != "--stored"][:1]) else 1)
    except m.Problem as e:
        sys.exit(f"PROBLEM: {e}")
