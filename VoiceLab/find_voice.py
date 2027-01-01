#!/usr/bin/env python3
"""One character, many voices: the same lines in every voice of voice_search.json, on one page to choose from.

  python3 find_voice.py sapuwa      makes what is missing (keys.env needed) and writes find_sapuwa.html
"""
import base64, html, json, math, sys, tempfile
from pathlib import Path
import make_samples as m


def build_page(who, plan, lines, folder):
    """One page with a numbered card per voice and a player per line."""
    style = (m.HERE / "listen_template.html").read_text(encoding="utf-8").split("<style>")[1].split("</style>")[0]
    cards, group = [], None
    with tempfile.TemporaryDirectory() as tmp:
        for n, v in enumerate(plan["voices"], 1):
            rows = ""
            for lid in plan["lines"]:
                wav = folder / f"{n:02}_{lid}.wav"
                if wav.exists():
                    small = Path(tmp) / "x.mp3"
                    m.ffmpeg("-i", wav, "-map_metadata", -1, "-c:a", "libmp3lame", "-b:a", "160k", small)
                    rows += (f'<p class="how" lang="hi">{html.escape(lines[lid]["say"])}</p><div class="clip" style="border:0;padding:0 0 8px"><audio controls preload="none" '
                             f'src="data:audio/mpeg;base64,{base64.b64encode(small.read_bytes()).decode()}"></audio></div>')
            if rows:
                if v["group"] != group:
                    group = v["group"]
                    cards.append(f"<h2>{html.escape(group)}</h2>")
                cards.append(f'<section><p class="say"><b>{n}</b> &nbsp;{html.escape(v["label"])}</p>{rows}</section>')
    page = m.HERE / f"find_{who}.html"
    page.write_text(f'<!DOCTYPE html><html lang="hi-Latn"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{plan["title"]}</title>'
                    f'<style>{style}</style></head><body><main><h1>{plan["title"]}</h1><p>{plan["intro"]}</p>{"".join(cards)}</main>'
                    '<script>document.addEventListener("play",e=>document.querySelectorAll("audio").forEach(a=>a!==e.target&&a.pause()),true)</script></body></html>', encoding="utf-8")
    return page


def main(who):
    plan, cast = m.load("voice_search.json")[who], m.load("cloud_casting.json")
    lines = {l["id"]: l for l in m.load("test_lines.json")["lines"] if l["id"] in plan["lines"]}
    lines.update(plan.get("directions", {}))               # a search may bring its own lines and directions
    keys = m.read_keys()
    m.need(keys, ["sarvam"])
    folder = m.TAKES / f"{who}_search"

    def parts(lid):
        return lines[lid].get("parts") or cast["directions"][lid]["sarvam"]

    def job(v, p):                                         # a part may carry its own chosen take
        out = {"service": "sarvam", "text": p["say"], "language_code": "hi-IN", "model": cast["sarvam"]["model"], "speaker": v["speaker"],
               "pitch": p.get("api_pitch", v.get("api_pitch", 0.0)), "pace": max(0.5, round(v["pace"] * p["pace"] / v.get("tape", 1.0), 3)),
               "temperature": min(p["temperature"], plan.get("temperature_max", 1.0)), "speech_sample_rate": 48000, "output_audio_codec": "wav"}
        return {**out, "take": p["take"]} if p.get("take") else out

    # 1. every different request once; run_all needs hashable items, so it gets text
    asked = {json.dumps(job(v, p), sort_keys=True) for v in plan["voices"] for lid in plan["lines"] for p in parts(lid)}
    got, problems = m.run_all(lambda j: (j, *m.fetch(json.loads(j), keys)), sorted(asked))
    print(f"{len(asked)} requests, {sum(len(json.loads(j)['text']) for j, _, new in got if new)} characters newly paid")
    raw = {j: path for j, path, _ in got}

    # 2. finish; a voice gets one shift for all its lines, so that it stays one voice
    def one(n):
        v, out = plan["voices"][n - 1], []
        have = {lid: [raw.get(json.dumps(job(v, p), sort_keys=True)) for p in parts(lid)] for lid in plan["lines"]}
        have = {lid: r for lid, r in have.items() if all(r)}
        extra, shift = v.get("filter", ""), v.get("semitones", 0.0)
        goal, body = v.get("target_hz", plan.get("target_hz")), v.get("body", 0.0)     # body: bigger (-) or smaller (+) throat, pitch apart
        if goal and have:
            hz = sorted(h for r in have.values() for x in r if (h := m.median_pitch(x)))
            up = max(-6.0, min(6.0, 12 * math.log2(goal / hz[len(hz) // 2]))) if hz else 0.0
            steps = [f"rubberband=pitch={2 ** (body / 12):.5f}:formant=shifted:pitchq=quality"] if body else []
            steps.append(f"rubberband=pitch={2 ** ((up - body) / 12):.5f}:formant=preserved:pitchq=quality")
            extra = ",".join(steps + ([extra] if extra else []))
        if v.get("tape"):                                  # spoken slower, played faster: higher voice without a robotic pitch shift
            extra = f"asetrate={int(m.RATE * v['tape'])},aresample={m.RATE}" + ("," + extra if extra else "")
        for lid, raws in have.items():
            path = folder / f"{n:02}_{lid}.wav"
            info = m.finish(raws, [p.get("gap", 0.3) for p in parts(lid)], cast["loudness_lufs"][lines[lid]["volume"]], path, shift, v.get("tempo", 1.0), extra)
            out.append((n, lid, info, m.median_pitch(path)))
        return out
    many, others = m.run_all(one, range(1, len(plan["voices"]) + 1))
    done = [x for o in many for x in o]
    for n, lid, info, hz in sorted(done, key=lambda d: d[:2]):
        print(f"{n:2} {plan['voices'][n - 1]['speaker']:9}{lid:14}{info['seconds']:5.2f} s {info['lufs']:6.1f} LUFS peak {info['peak']:5.1f} dB {hz:4} Hz")
    ok = m.report({**problems, **others})

    print(build_page(who, plan, lines, folder))
    return ok


if __name__ == "__main__":
    try:
        sys.exit(0 if main(sys.argv[1] if len(sys.argv) > 1 else "sapuwa") else 1)
    except m.Problem as e:
        sys.exit(f"PROBLEM: {e}")
