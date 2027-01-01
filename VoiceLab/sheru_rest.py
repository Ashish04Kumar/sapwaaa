#!/usr/bin/env python3
"""Sheru's last 38 lines with Gemini: same voice, same model and same manner as sheru_lines.py and sheru_missions.py. -> takes/sheru_rest/<id>.wav
  ~/.local/opt/gamedev/voice/venv/bin/python sheru_rest.py speak     sends 6 requests to Gemini with the saved key; what is already spoken is not asked again
  ~/.local/opt/gamedev/voice/venv/bin/python sheru_rest.py cut       cuts them into lines; needs no key"""
import sys
import make_samples as m, gemini_voice as g, sapuwa_lines as s, sheru_lines as q
ids = lambda mission, text: [f"SHR_{mission}_{n:03}" for n in map(int, text.split())]
q.GROUPS = [
 (ids("M07", "40 41 42 50 60 61 70 71"), q.HARD + ", making excuses"),      # as planned in sheru_missions.py
 (ids("M09", "1 2 3 4 5") + ids("M11", "1 2"), q.HARD),
 (ids("M12", "1 2 3 4 5 10 11"), q.HARD),
 (ids("M12", "20 21 22 23 30"), q.HARD),
 (ids("ASK", "1 2 3 4 10 11 12 13"), q.HARD),
 (["SHR_M05_003", "SHR_VIL_040", "SHR_M07_031"], q.HARD)]                   # spoken once already, but drawn out
# places found by hand, where the automatic cut was wrong: a pause inside a line was as long as one between two lines
q.SPANS = {"SHR_M07_042": (5.17, 6.68), "SHR_M07_050": (6.70, 11.06), "SHR_M07_060": (11.69, 16.08),
           "SHR_M12_020": (0, 5.42), "SHR_M12_021": (5.96, 7.42), "SHR_M12_022": (7.82, 10.47)}
q.KEEP_PAUSES = {"SHR_M12_021"}      # its first word is so short that it was taken for a click
q.OUT = m.TAKES / "sheru_rest"; old = q.lines
WANT = [k for group, _ in q.GROUPS for k in group]
def lines():
    L = {k: dict(v) for k, v in old().items() if k in WANT}
    for v in L.values(): v["say"] = v["say"].replace("...", ",")           # dots make the voice linger; the words stay the same
    return L
q.lines = lines
plain = q.treat
def treat(raw, out, tape, eq):       # the same level for every group, because tighten() goes by loudness
    import numpy as np
    plain(raw, out, tape, eq); x = np.array(m.samples(out), float); h = 480
    gain = -19 - np.percentile(20 * np.log10(np.sqrt((x[:len(x) // h * h].reshape(-1, h) ** 2).mean(1)) / 32768 + 1e-9), 95)
    tmp = out.with_suffix(".tmp.wav"); m.ffmpeg("-i", out, "-af", f"volume={gain:.2f}dB,alimiter=limit=0.95:level=0", "-c:a", "pcm_s16le", tmp); tmp.replace(out)
q.treat = treat
def raws(keys, stored):
    L = lines(); assert sorted(L) == sorted(WANT)
    done, bad = m.run_all(lambda n: (n, g.speak(q.FINAL["voice"], s.speech(L, q.GROUPS[n][0]), q.GROUPS[n][1], keys, stored, q.MODEL)), range(len(q.GROUPS)))
    return [(n, r) for n, r in done if r], bad
if __name__ == "__main__":
    try:
        if sys.argv[1:] == ["speak"]:
            done, bad = raws(m.read_keys(), False); m.report(bad)
            print(f"\n{len(done)} of {len(q.GROUPS)} groups are spoken." + ("" if len(done) == len(q.GROUPS) else " Run the same command again later for the rest; nothing is asked twice."))
        elif sys.argv[1:] == ["cut"]:
            q.raws = lambda: raws({}, True); print("spoken groups:", sorted(n for n, _ in q.raws()[0])); q.make()
        else: print(__doc__)
    except m.Problem as e: sys.exit(f"PROBLEM: {e}")
