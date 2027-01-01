#!/usr/bin/env python3
"""All of Sapuwa's lines in the voice the user approved on 30 December 2026 (version 2 = calm_pitch.py b).

  ~/.local/opt/gamedev/voice/venv/bin/python sapuwa_lines.py            speak (free limit: 10 requests a day), treat, cut -> takes/sapuwa/<id>.wav
  ... sapuwa_lines.py --check                                           Google writes down what it hears; compared with the script
Several lines of one mood are spoken in one request with long pauses between them, then cut apart. Nothing is written into the Unity project.
"""
import base64, difflib, glob, json, re, subprocess, sys
from pathlib import Path
import numpy as np
import make_samples as m, gemini_voice as g
from calm_pitch_alive import track

DATA = m.HERE.parent / "SapuwaUnity/Assets/_Game/Data/dialogue"
OUT = m.TAKES / "sapuwa"
FINAL = json.loads((m.HERE / "voice_final.json").read_text())
VOICE, SPEAKER = FINAL["voice"], "gemini-3.8-flash-lite-tts"
TAPE, CALM, LIMIT = FINAL["tape"], FINAL["calm"], 1.5
STYLE = "cheeky, playful, light relaxed voice, slow pace"
MOOD = {"grin": "happy", "laugh": "happy", "smug": "teasing", "neutral": "teasing", "shocked": "surprised", "angry": "annoyed", "sad": "sulking", "scared": "sulking"}
MOST = 8


def lines():
    out = {}
    for f in sorted(glob.glob(str(DATA / "*.json"))):
        for k, v in json.load(open(f, encoding="utf-8"))["lines"].items():
            if v["who"] == "Sapuwa":
                out[k] = v
    return out


def groups(L):
    """Lines of the same mood together, at most MOST in a request; small rests are joined."""
    order = ["happy", "teasing", "annoyed", "surprised", "sulking"]
    ids = sorted(L, key=lambda k: order.index(MOOD[L[k]["look"][0].split("@")[0]]))
    n = -(-len(ids) // MOST)
    return [[str(k) for k in part] for part in np.array_split(ids, n)]


def style(L, ids):
    moods = list(dict.fromkeys(MOOD[L[k]["look"][0].split("@")[0]] for k in ids))
    return f"{STYLE}, {' and '.join(moods)}"


def speech(L, ids):
    return " <long pause> ".join(L[k]["say"] for k in ids)


def treat(raw, out):
    """The approved sound, the same for every line."""
    eq = FINAL["eq"]
    a, cmd = out.with_suffix(".a.wav"), out.with_suffix(".cmd")
    m.ffmpeg("-i", raw, "-af", f"volume=-8dB,aresample=48000,asetrate={int(48000 * TAPE)},aresample=48000", "-ac", 1, a)
    t = track(str(a))
    ok = (t[:, 1] > .6) & (t[:, 2] > t[:, 2].max() - 22) & (t[:, 0] > 0)
    st, x = 12 * np.log2(np.maximum(t[:, 0], 1) / 100), np.arange(len(t))
    mid = np.median(st[ok])
    s = np.interp(x, x[ok], np.clip(st[ok], mid - 10, mid + 10))
    w = np.hanning(47); w /= w.sum()
    shift = np.clip(-CALM * (np.convolve(np.pad(s, 23, "edge"), w, "valid") - mid), -LIMIT, LIMIT)
    cmd.write_text("".join(f"{i * 128 / 12000:.3f} rubberband pitch {2 ** (shift[i] / 12):.5f};\n" for i in range(0, len(t), 3)))
    m.ffmpeg("-i", a, "-af", f"asendcmd=f={cmd},rubberband=pitch=1:formant=preserved:pitchq=consistency,firequalizer={eq}", "-ac", 1, "-ar", 48000, "-c:a", "pcm_s16le", out)
    a.unlink(); cmd.unlink()


def cut(wav, texts):
    """Places to cut: long silences that also fit how long each text should take. Returns [(from, to)] in seconds, and the shortest gap used."""
    x = np.array(m.samples(wav), float); hop = 480
    db = 20 * np.log10(np.sqrt((x[:len(x) // hop * hop].reshape(-1, hop) ** 2).mean(1)) + 1)
    loud = db > np.percentile(db, 95) - 32
    k = np.flatnonzero(loud); start, end = k[0], k[-1] + 1
    gaps, i = [], start
    while i < end:
        if not loud[i]:
            j = i
            while not loud[j]: j += 1
            if j - i >= 18: gaps.append((i, j))
            i = j
        i += 1
    n = len(texts); size = np.array([len(re.sub(r"\s", "", t)) + 4 for t in texts], float)
    if len(gaps) < n - 1:
        raise m.Problem(f"only {len(gaps)} pauses for {n} lines")
    talk = np.cumsum(np.r_[0, loud]); per = (talk[end] - talk[start]) / size.sum()
    pts = [(start, start)] + gaps + [(end, end)]
    best = {(0, 0): (0.0, None)}
    for a in range(1, n + 1):
        for q in range(a, len(pts)):
            if (a == n) != (q == len(pts) - 1): continue
            for p in range(a - 1, q):
                if (a - 1, p) not in best: continue
                want, got = size[a - 1] * per, talk[pts[q][0]] - talk[pts[p][1]]
                c = best[a - 1, p][0] + 3 * np.log(max(got, 1) / want) ** 2 - (0 if a == n else 1.2 * np.log((pts[q][1] - pts[q][0]) / 40))
                if (a, q) not in best or c < best[a, q][0]: best[a, q] = (c, p)
    way, q = [], len(pts) - 1
    for a in range(n, 0, -1): p = best[a, q][1]; way.append((pts[p][1], pts[q][0])); q = p
    way = way[::-1]
    return [(max(0, a - 8) / 100, (b + 14) / 100) for a, b in way], min([way[i + 1][0] - way[i][1] for i in range(n - 1)] or [999]) / 100


def main():
    keys = m.read_keys(); m.need(keys, ["gemini"]); L = lines(); OUT.mkdir(parents=True, exist_ok=True); ok = True
    for n, ids in enumerate(groups(L), 1):
        try:
            raw = g.speak(VOICE, speech(L, ids), style(L, ids), keys, model=SPEAKER)
            whole = OUT / f"_group{n}.wav"; treat(raw, whole)
            spans, gap = cut(whole, [L[k]["say"] for k in ids])
        except m.Problem as e:
            print(f"PROBLEM group {n}: {e}"); ok = False; continue
        for k, (a, b) in zip(ids, spans):
            part = OUT / "_part.wav"; m.ffmpeg("-i", whole, "-ss", a, "-to", b, "-af", "afade=t=in:d=0.01", "-c:a", "pcm_s16le", part)
            i = m.finish([part], [0], LOUD, OUT / f"{k}.wav")
            print(f"{n} {k:13}{i['seconds']:5.2f} s {i['lufs']:6.1f} LUFS {i['peak']:5.1f} dB {m.median_pitch(OUT / f'{k}.wav'):4} Hz")
            part.unlink()
        print(f"  shortest pause between lines {gap:.2f} s")
    print("all made" if ok else "not all made"); return ok


LOUD = -17                  # like the voices already in the game

def plain(t):
    return re.sub(r"[^\u0900-\u097f0-9a-zA-Z]", "", re.sub("[\u093c\u0901\u0902]", "", t))


def check():
    keys = m.read_keys(); L = lines(); bad = 0
    ids = [k for k in L if (OUT / f"{k}.wav").exists()]
    for s in range(0, len(ids), 13):
        part = ids[s:s + 13]; c = []
        for k in part:
            mp3 = OUT / "_c.mp3"; m.ffmpeg("-i", OUT / f"{k}.wav", "-b:a", "64k", mp3)
            c += [{"text": k}, {"inlineData": {"mimeType": "audio/mpeg", "data": base64.b64encode(mp3.read_bytes()).decode()}}]; mp3.unlink()
        c.append({"text": "Write down exactly what is said in each clip, in Devanagari, also half words and mistakes. Answer as JSON: {id: text}."})
        got = g.ask(f"/models/{LISTENER}:generateContent", {"contents": [{"parts": c}], "generationConfig": {"responseMimeType": "application/json"}}, keys)
        heard = json.loads("".join(p.get("text", "") for p in got["candidates"][0]["content"]["parts"]))
        for k in part:
            r = difflib.SequenceMatcher(None, plain(L[k]["say"]), plain(str(heard.get(k, "")))).ratio()
            if r < .85: bad += 1; print(f"{r:.2f} {k}\n   script {L[k]['say']}\n   heard  {heard.get(k)}")
    print(len(ids), "checked,", bad, "to look at")


LISTENER = "gemini-3.8-flash"

if __name__ == "__main__":
    try:
        check() if "--check" in sys.argv else sys.exit(0 if main() else 1)
    except m.Problem as e:
        sys.exit(f"PROBLEM: {e}")
