#!/usr/bin/env python3
"""Sheru's 50 lines of missions 5 to 8, same voice and manner as sheru_lines.py. -> takes/sheru_missions/<id>.wav
  ~/.local/opt/gamedev/voice/venv/bin/python sheru_missions.py speak 0 1 2 | cut 0 1 2      (numbers = groups; Gemini gives few free requests a day)"""
import sys
import make_samples as m, gemini_voice as g, sapuwa_lines as s, sheru_lines as q
ids = lambda mission, text: [f"SHR_{mission}_{n:03}" for n in map(int, text.split())]
q.GROUPS = [
 (ids("M05", "1 2 3 4 40 41 42"), q.HARD + ", upset about his lost sunglasses"),
 (ids("M06", "1 2 10 20 30 31 32 33 40 50"), q.HARD),
 (ids("M06", "51 60 61 62 65 66 70 71 75"), q.HARD + ", angry and loud"),
 (ids("M07", "1 2 3 10 20 30 31 32"), q.HARD + ", teasing"),
 (ids("M07", "40 41 42 50 60 61 70 71"), q.HARD + ", making excuses"),
 (ids("M08", "1 2 20 21 30 50 51 60"), q.HARD + ", alarmed but pretending to be brave")]
q.SPANS = {"SHR_M07_010": (9.95, 13.85), "SHR_M07_020": (14.1, 17.62)}   # "aa ja" belongs to the first
q.OUT = m.TAKES / "sheru_missions"; old = q.lines
q.lines = lambda: {k: v for k, v in old().items() if k[4:7] in ("M05", "M06", "M07", "M08")}
pick = [int(x) for x in sys.argv[2:]] or range(len(q.GROUPS))
def raws(stored=True):
    L, keys = q.lines(), m.read_keys(); assert sorted(L) == sorted(k for i, _ in q.GROUPS for k in i)
    return m.run_all(lambda n: (n, g.speak(q.FINAL["voice"], s.speech(L, q.GROUPS[n][0]), q.GROUPS[n][1], keys, stored, q.MODEL)), pick)
q.raws = raws
try:
    if sys.argv[1] == "speak": d, bad = raws(False); print("spoken:", sorted(n for n, r in d)); m.report(bad)
    else: q.make()
except m.Problem as e: sys.exit(f"PROBLEM: {e}")
