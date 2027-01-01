"""Chooses for every line the take whose words are right and whose voice stays nearest to the approved one -> chosen/<id>.wav (-17 LUFS)."""
import json, sys, difflib
from pathlib import Path
import numpy as np
HERE = Path(__file__).resolve().parent; sys.path.insert(0, str(HERE.parent)); HERE = HERE.parent / "maya_missions"
import make_samples as m, sapuwa_lines as s
from calm_pitch_alive import track
WANT = 218                                     # Hz, the approved voice
def pitch(f):
    t = track(str(f)); ok = (t[:, 1] > .6) & (t[:, 0] > 0); return float(np.median(t[ok, 0])) if ok.sum() > 5 else 0.
def main():
    lines, T = json.load(open(HERE / "lines.json", encoding="utf-8")), HERE / "takes"
    n = int(sys.argv[1]); lines = dict(list(lines.items())[n::7])      # seven parts at the same time
    heard, like = json.load(open(T / "heard.json", encoding="utf-8")), json.load(open(T / "like.json"))
    out = HERE / "chosen"; out.mkdir(exist_ok=True); report = {}
    for k, text in lines.items():
        best = None
        for f in sorted(T.glob(f"{k}.*.wav")):
            words = difflib.SequenceMatcher(None, s.plain(text), s.plain(heard.get(f.stem, ""))).ratio()
            hz = pitch(f); off = abs(12 * np.log2(hz / WANT)) if hz else 24
            sec = len(m.samples(f)) / 48000; rate = len(s.plain(text)) / max(sec, .1)
            cost = 12 * max(0, .92 - words) + max(0, off - 1.5) * .25 + 3 * (1 - like.get(f.stem, 0)) + (2 if not 4 < rate < 22 else 0)
            if best is None or cost < best[0]: best = (cost, f, words, hz, like.get(f.stem, 0), sec)
        if best is None: print("NO TAKE", k); continue
        c, f, w, hz, l, sec = best
        i = m.finish([f], [0], s.LOUD, out / f"{k}.wav")
        report[k] = dict(take=f.stem, words=round(w, 2), hz=round(hz), like=l, seconds=round(sec, 2), heard=heard.get(f.stem))
    json.dump(report, open(HERE / f"chosen{n}.json", "w"), ensure_ascii=False, indent=1)
    hz = np.array([r["hz"] for r in report.values()]); print(len(report), "of", len(lines), "chosen; Hz", np.percentile(hz, [0, 10, 50, 90, 100]).round())
    for k, r in report.items():
        if r["words"] < .85 or not 165 < r["hz"] < 300: print("LOOK", k, r, "| script:", lines[k])
if __name__ == "__main__": main()
