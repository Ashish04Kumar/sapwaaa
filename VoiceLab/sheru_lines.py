#!/usr/bin/env python3
"""All of Sheru's lines in voice 3 of sheru_round1.json (kept by the user on 31 December 2026). Same way as sapuwa_lines.py.
  ~/.local/opt/gamedev/voice/venv/bin/python sheru_lines.py [speak | cut | check]      -> takes/sheru/<id>.wav; the project is not touched"""
import base64, difflib, glob, json, sys, wave
import numpy as np
import make_samples as m, gemini_voice as g, sapuwa_lines as s
FINAL = json.loads((m.HERE / "sheru_final.json").read_text()); OUT = m.TAKES / "sheru"
# 31 December 2026, evening: the user wants no stretched words. "grand and slow" (takes/sheru_slow) drew them out.
HARD = "hardcore macho tough guy, blunt and firm, short clipped words, normal brisk talking speed, never stretching or drawling a word, deadpan swagger"
MODEL = "gemini-3.8-flash-tts"      # same voice; the lite model had no free requests left that day
GROUPS = [
 (["SHR_VIL_001", "SHR_VIL_002", "SHR_VIL_010", "SHR_VIL_020", "SHR_VIL_030", "SHR_M04_050"], HARD),
 (["SHR_M04_030", "SHR_M04_040", "SHR_VIL_050"], HARD + ", a little annoyed"),
 (["SHR_M04_001", "SHR_M04_002", "SHR_M04_010", "SHR_M04_041"], HARD),
 (["SHR_VIL_040", "SHR_VIL_011", "SHR_M04_051", "SHR_M04_020"], HARD)]
SPANS = {"SHR_VIL_002": (4.47, 8.14)}      # places found by hand, where the automatic cut is wrong: id -> (from, to)
def lines():
    return {k: v for f in sorted(glob.glob(str(s.DATA / "*.json"))) for k, v in json.load(open(f, encoding="utf-8"))["lines"].items() if v["who"] == "Sheru"}
def raws(stored=True):
    L, keys = lines(), m.read_keys(); assert sorted(L) == sorted(k for ids, _ in GROUPS for k in ids)
    return m.run_all(lambda n: (n, g.speak(FINAL["voice"], s.speech(L, GROUPS[n][0]), GROUPS[n][1], keys, stored, MODEL)), range(len(GROUPS)))   # they come back in any order
def treat(raw, out, tape, eq):
    m.ffmpeg("-i", raw, "-af", f"volume=-8dB,aresample=48000,asetrate={int(48000 * tape)},aresample=48000" + (f",firequalizer={eq}" if eq else ""), "-ac", 1, "-ar", 48000, "-c:a", "pcm_s16le", out)
LONGEST = .32                    # a silence inside a line is shortened to this; the voice itself is not changed
KEEP_PAUSES = {"SHR_M04_020"}    # the countdown before the race
def tighten(wav):
    """Shorten silences, and drop clicks and breaths that stand alone between two silences."""
    with wave.open(str(wav)) as w: rate, x = w.getframerate(), np.frombuffer(w.readframes(w.getnframes()), np.int16)
    h = rate // 100; f = x[:len(x) // h * h].reshape(-1, h).astype(float); loud = 20 * np.log10(np.sqrt((f ** 2).mean(1)) / 32768 + 1e-9) > -40
    e = np.flatnonzero(np.diff(np.r_[0, loud.astype(int), 0])).reshape(-1, 2).tolist()
    e = [(a, b) for i, (a, b) in enumerate(e) if b - a >= 12 or not ((i == 0 or a - e[i - 1][1] >= 25) and (i == len(e) - 1 or e[i + 1][0] - b >= 25))]
    out, half = [], int(LONGEST * 50)
    for i, (a, b) in enumerate(e):
        left = 6 if i == 0 else min(half, (a - e[i - 1][1] + 1) // 2); right = 14 if i == len(e) - 1 else min(half, (e[i + 1][0] - b) // 2)
        y = x[max(0, a - left) * h:(b + right) * h].astype(float); n = min(240, len(y) // 2); r = np.linspace(0, 1, n); y[:n] *= r; y[-n:] *= r[::-1]; out.append(y)
    with wave.open(str(wav), "wb") as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(rate); w.writeframes(np.concatenate(out).astype(np.int16).tobytes())
def make():
    L = lines(); OUT.mkdir(parents=True, exist_ok=True); done, bad = raws()
    for n, raw in sorted(done):
        ids = GROUPS[n][0]; whole = OUT / f"_group{n}.wav"; treat(raw, whole, FINAL["tape"], FINAL["eq"])
        spans, gap = s.cut(whole, [L[k]["say"] for k in ids]); print(f"group {n}: shortest pause {gap:.2f} s")
        for k, (a, b) in zip(ids, spans):
            a, b = SPANS.get(k, (a, b))
            part = OUT / "_part.wav"; m.ffmpeg("-i", whole, "-ss", a, "-to", b, "-af", "afade=t=in:d=0.01", "-c:a", "pcm_s16le", part)
            if k not in KEEP_PAUSES: tighten(part)
            i = m.finish([part], [0], s.LOUD, OUT / f"{k}.wav"); part.unlink()
            print(f"{k:13}{i['seconds']:5.2f} s {i['lufs']:6.1f} LUFS {m.median_pitch(OUT / f'{k}.wav'):4} Hz")
if __name__ == "__main__":
    what = (sys.argv[1:] or ["cut"])[0]
    try:
        if what == "speak": d, bad = raws(False); print(d); m.report(bad)
        elif what == "check": s.OUT, s.lines = OUT, lines; s.check()
        else: make()
    except m.Problem as e: sys.exit(f"PROBLEM: {e}")
