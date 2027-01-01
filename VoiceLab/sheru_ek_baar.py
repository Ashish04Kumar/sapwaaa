#!/usr/bin/env python3
"""One go for the user: asks for the Gemini key (hidden), speaks Sheru's last 38 lines, cuts them. A refused key is asked for again.
What happened is written to takes/sheru_rest.status, never the key."""
import contextlib, io, sys
import make_samples as m
import sheru_rest as r
STATUS = m.TAKES / "sheru_rest.status"
def note(t): STATUS.write_text(t + "\n"); print(t)
def main():
    STATUS.unlink(missing_ok=True)
    print("\nGemini key paste karo (Ctrl+Shift+V), phir Enter. Paste karte waqt kuch nahi dikhega, yeh theek hai.\n")
    for _ in range(4):
        with contextlib.redirect_stdout(io.StringIO()): m.ask_keys(["gemini"])
        print("Sheru bol raha hai, 1-2 minute ruko ...")
        done, bad = r.raws(m.read_keys(), False); text = " | ".join(bad)
        if bad and "key is not accepted" in text: print("\nGoogle ne yeh key nahi maani. Poori key dobara copy karke paste karo.\n"); continue
        break
    if bad: return note(f"ADHOORA {len(done)} of {len(r.q.GROUPS)}: {text}")
    r.q.raws = lambda: r.raws({}, True); r.q.make(); note("HO GAYA")
if __name__ == "__main__":
    try: main()
    except m.Problem as e: note(f"PROBLEM: {e}")
    except (KeyboardInterrupt, EOFError): note("ROKA GAYA")
