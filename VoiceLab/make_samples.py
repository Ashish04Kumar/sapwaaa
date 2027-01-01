#!/usr/bin/env python3
"""Voice test for Sapuwa: 13 lines, two online services, one blind listening page.

  python3 make_samples.py keys       type the keys in (hidden); saved only in keys.env next to this file
  python3 make_samples.py plan       what would be made and what it costs; sends nothing
  python3 make_samples.py check      are the keys accepted?
  python3 make_samples.py audition   one sentence with every male Sarvam voice, with pitch measurement
  python3 make_samples.py make       the 13 lines  (--service sarvam|azure, --only ID,ID)
  python3 make_samples.py page       blind listening page listen.html

Needs only Python 3 and ffmpeg. Finished requests are kept in takes/raw and never paid for twice.
Nothing here touches the Unity project; its present voice files are only read for comparison.
"""
import argparse, array, base64, concurrent.futures as cf, getpass, hashlib, html, json, math, os, random, re
import subprocess, sys, tempfile, threading, time, urllib.error, urllib.request, wave
from pathlib import Path
from xml.sax.saxutils import escape

HERE = Path(__file__).resolve().parent
KEYS = HERE / "keys.env"
TAKES = HERE / "takes"
RAW = TAKES / "raw"
GAME_VOICE = HERE.parent / "SapuwaUnity/Assets/_Game/Audio/voice/generated"
RATE = 48000
MAX_CHARACTERS = 4000          # a run that would send more than this stops before it starts
SARVAM_URL = "https://api.sarvam.ai/text-to-speech"
AZURE_URL = "https://{region}.tts.speech.microsoft.com/cognitiveservices"
NAMES = ("SARVAM_API_KEY", "AZURE_SPEECH_KEY", "AZURE_SPEECH_REGION", "GEMINI_API_KEY", "ELEVENLABS_API_KEY")


class Problem(Exception):
    """Something the user has to know; the text never contains a key."""


# ---------------------------------------------------------------- keys

def read_keys():
    keys = dict.fromkeys(NAMES, "")
    if KEYS.exists():
        for row in KEYS.read_text(encoding="utf-8").splitlines():
            name, sep, value = row.partition("=")
            if sep and name.strip() in keys:
                keys[name.strip()] = value.strip().strip("'\"")
    keys["AZURE_SPEECH_REGION"] = tidy_region(keys["AZURE_SPEECH_REGION"])
    return keys


def tidy_region(text):
    return re.sub(r"[^a-z0-9]", "", text.lower())


def ask_keys(services):
    keys = read_keys()
    print("Paste each key and press Enter (Ctrl+Shift+V). Nothing appears while you paste: that is on purpose.")
    print("Enter alone keeps what is already saved.\n")
    for name, label in (("SARVAM_API_KEY", "Sarvam API key"), ("AZURE_SPEECH_KEY", "Azure Speech key (KEY 1)"), ("GEMINI_API_KEY", "Gemini API key"), ("ELEVENLABS_API_KEY", "ElevenLabs API key")):
        if name.split("_")[0].lower() not in services:
            continue
        typed = re.sub(r"\s", "", getpass.getpass(f"{label}: "))
        if typed:
            keys[name] = typed
        print("   saved" if typed else ("   kept" if keys[name] else "   still empty"))
    now = keys["AZURE_SPEECH_REGION"] or "centralindia"
    if "azure" in services:
        keys["AZURE_SPEECH_REGION"] = tidy_region(input(f"Azure region [{now}]: ")) or now
    part = KEYS.with_suffix(".part")
    part.unlink(missing_ok=True)
    with os.fdopen(os.open(part, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600), "w", encoding="utf-8") as f:
        f.write("# Private. Do not share, do not copy into the Unity project.\n")
        f.writelines(f"{n}={keys[n]}\n" for n in NAMES)
    part.replace(KEYS)
    print("\nDone. Now write in the chat: keys daal di")


# ---------------------------------------------------------------- requests

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **k):
        return None            # a key must never travel to another address


OPENER = urllib.request.build_opener(NoRedirect)
WAITS = (2, 5, 12, 25)
MEANING = {
    ("Sarvam", 401): "the key is not accepted", ("Sarvam", 403): "the key is not accepted",
    ("Sarvam", 402): "the credit is used up (add credit at https://indus.sarvam.ai/billing)",
    ("Azure", 401): "the key is not accepted, or it belongs to another region",
    ("Azure", 403): "the resource refuses this voice or its free allowance is used up",
}


def send(service, url, headers, body=None):
    for attempt in range(len(WAITS) + 1):
        try:
            with OPENER.open(urllib.request.Request(url, data=body, headers=headers), timeout=60) as answer:
                return answer.read()
        except urllib.error.HTTPError as e:
            detail = re.sub(r"\s+", " ", e.read(600).decode("utf-8", "replace"))[:300]
            detail = re.sub(r"[\w\-]{20,}", "***", detail)       # anything that could be a key
            busy = (e.code == 429 and "per day" not in detail) or e.code >= 500      # a daily limit is not worth waiting for
            if busy and attempt < len(WAITS):
                after = e.headers.get("Retry-After", "")
                time.sleep(min(int(after), 60) if after.isdigit() else WAITS[attempt])
                continue
            raise Problem(f"{service} {e.code}: {MEANING.get((service, e.code), 'request refused')}. {detail}") from None
        except (urllib.error.URLError, TimeoutError, ConnectionError) as e:
            if attempt < len(WAITS):
                time.sleep(WAITS[attempt])
                continue
            raise Problem(f"{service}: no connection ({getattr(e, 'reason', e)})") from None


def ssml(voice, style, text):
    inner = escape(text)
    if style:
        inner = f'<mstts:express-as style="{style}">{inner}</mstts:express-as>'
    return ('<speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis" '
            'xmlns:mstts="https://www.w3.org/2001/mstts" xml:lang="hi-IN">'
            f'<voice name="{voice}">{inner}</voice></speak>')


def fetch(job, keys):
    """One spoken part -> raw file. A part that was made before is taken from the disk."""
    name = hashlib.sha256(json.dumps(job, sort_keys=True, ensure_ascii=False).encode()).hexdigest()[:20]
    path = RAW / f"{name}.wav"
    if path.exists():
        return path, False
    if job["service"] == "sarvam":
        body = {k: v for k, v in job.items() if k not in ("service", "take")}
        answer = json.loads(send("Sarvam", SARVAM_URL, {"api-subscription-key": keys["SARVAM_API_KEY"], "Content-Type": "application/json"},
                                 json.dumps(body, ensure_ascii=False).encode()))
        if not answer.get("audios"):
            raise Problem("Sarvam: the answer contains no sound")
        data = base64.b64decode("".join(answer["audios"]))
    else:
        data = send("Azure", AZURE_URL.format(region=keys["AZURE_SPEECH_REGION"]) + "/v1",
                    {"Ocp-Apim-Subscription-Key": keys["AZURE_SPEECH_KEY"], "Content-Type": "application/ssml+xml",
                     "X-Microsoft-OutputFormat": "riff-24khz-16bit-mono-pcm", "User-Agent": "voicetest"},
                    ssml(job["voice"], job["style"], job["text"]).encode())
    if len(data) < 2000:
        raise Problem(f"{job['service']}: the answer contains no sound")
    RAW.mkdir(parents=True, exist_ok=True)
    part = path.with_suffix(f".{threading.get_ident()}.part")
    part.write_bytes(data)
    part.replace(path)
    return path, True


# ---------------------------------------------------------------- sound

def ffmpeg(*args):
    run = subprocess.run(["ffmpeg", "-hide_banner", "-nostdin", "-y", *map(str, args)], capture_output=True, text=True)
    if run.returncode:
        raise Problem("ffmpeg: " + run.stderr.strip()[-300:])
    return run.stderr


def samples(path, rate=RATE):
    run = subprocess.run(["ffmpeg", "-v", "error", "-nostdin", "-i", str(path), "-ac", "1", "-ar", str(rate), "-f", "s16le", "-"], capture_output=True)
    if run.returncode or not run.stdout:
        raise Problem(f"{Path(path).name}: not a readable sound file")
    return array.array("h", run.stdout[: len(run.stdout) // 2 * 2])


def write_wav(path, data):
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(data.tobytes())


def trim(data, before=0.03, after=0.12):
    """Cut the silence at both ends, measured against the loudest moment so that whispers survive."""
    step = RATE // 100
    level = [math.sqrt(sum(x * x for x in data[i:i + step:4]) / max(1, len(data[i:i + step:4]))) for i in range(0, len(data), step)]
    if not level or max(level) < 30:
        raise Problem("the sound is silent")
    loud = [i for i, v in enumerate(level) if v > max(level) * 0.012]
    a = max(0, int((loud[0] - before * 100) * step))
    b = min(len(data), int((loud[-1] + 1 + after * 100) * step))
    cut, fade = data[a:b], RATE // 200
    for i in range(min(fade, len(cut) // 2)):
        cut[i] = cut[i] * i // fade
        cut[-1 - i] = cut[-1 - i] * i // fade
    return cut


def loudness(path):
    text = ffmpeg("-i", path, "-af", "apad=pad_dur=0.5,ebur128=peak=true", "-f", "null", "-").rsplit("Summary:", 1)[-1]
    return float(re.search(r"I:\s+(-?[\d.]+|-inf) LUFS", text)[1]), float(re.search(r"Peak:\s+(-?[\d.]+|-inf) dBFS", text)[1])


def finish(raws, gaps, target, out, pitch=0.0, tempo=1.0, extra=""):
    """Join the parts, apply the character's fixed treatment, set the loudness, keep peaks under -1.5 dB."""
    whole = array.array("h")
    for i, raw in enumerate(raws):
        whole.extend(trim(samples(raw)))
        if i + 1 < len(raws):
            whole.extend(array.array("h", bytes(2 * int(max(0, gaps[i] - 0.15) * RATE))))   # 0.15 s are already left by the trimming
    out.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        a, b = Path(tmp) / "a.wav", Path(tmp) / "b.wav"
        write_wav(a, whole)
        if pitch or tempo != 1.0:
            ffmpeg("-i", a, "-af", f"rubberband=pitch={2 ** (pitch / 12):.5f}:tempo={tempo}:formant=shifted:pitchq=quality", "-ar", RATE, b)
        else:
            b = a
        if extra:                                      # a character's fixed colour, as an ffmpeg filter
            c = Path(tmp) / "c.wav"
            ffmpeg("-i", b, "-af", extra, "-ar", RATE, c)
            b = c
        gain = target - loudness(b)[0]
        for _ in range(3):     # the limiter takes a little away from shouts: correct it
            ffmpeg("-i", b, "-af", f"volume={gain:.2f}dB,aresample=192000,alimiter=limit=0.8:attack=2:release=60:level=false,aresample={RATE}",
                   "-ac", 1, "-c:a", "pcm_s16le", out)
            now, peak = loudness(out)
            if abs(target - now) < 0.3:
                break
            gain += target - now
    return {"seconds": round(len(samples(out)) / RATE, 2), "lufs": round(now, 1), "peak": round(peak, 1)}


def median_pitch(path):
    """Middle pitch in Hz of the voiced moments; only to sort voices from deep to high."""
    rate, x = 8000, samples(path, 8000)
    size, found = 320, []
    top = max(map(abs, x)) or 1
    for s in range(0, len(x) - 2 * size, 200):
        w = x[s:s + size]
        energy = sum(v * v for v in w)
        if energy < (0.06 * top) ** 2 * size:
            continue
        fit = []
        for d in range(20, 134):                       # 400 .. 60 Hz
            y = x[s + d:s + d + size]
            fit.append(sum(p * q for p, q in zip(w, y)) / math.sqrt(energy * (sum(v * v for v in y) or 1)))
        best = max(fit)
        if best > 0.6:                                 # the first clear peak; later ones are only its multiples
            i = next(i for i, c in enumerate(fit) if c > 0.88 * best and c >= max(fit[max(0, i - 2):i + 3]))
            found.append(rate / (i + 20))
    return round(sorted(found)[len(found) // 2]) if found else 0


# ---------------------------------------------------------------- what to make

def load(name):
    return json.loads((HERE / name).read_text(encoding="utf-8"))


def clips(services, only=()):
    """Every clip: its jobs (one per part) and its finishing."""
    cast, lines = load("cloud_casting.json"), load("test_lines.json")["lines"]
    unknown = set(only) - {l["id"] for l in lines}
    if unknown:
        raise Problem("no such line: " + ", ".join(sorted(unknown)))
    for line in lines:
        if only and line["id"] not in only:
            continue
        for service in services:
            for n, v in enumerate(cast[service]["voices"][line["who"]], 1):
                parts, jobs = cast["directions"][line["id"]][service], []
                for p in parts:
                    if service == "sarvam":
                        jobs.append({"service": service, "text": p["say"], "language_code": "hi-IN", "model": cast[service]["model"],
                                     "speaker": v["speaker"], "pitch": v["pitch"], "pace": round(v["pace"] * p["pace"], 3),
                                     "temperature": p["temperature"], "speech_sample_rate": 48000, "output_audio_codec": "wav"})
                    else:
                        style = next((s for s in p["styles"] if s in cast[service]["styles"][v["voice"]]), "")
                        jobs.append({"service": service, "text": p["say"], "voice": f"{v['voice']}:{cast[service]['model']}", "style": style})
                yield {"line": line, "service": service, "voice": v.get("speaker") or v["voice"][6:], "jobs": jobs,
                       "gaps": [p.get("gap", 0.3) for p in parts], "target": cast["loudness_lufs"][line["volume"]],
                       "pitch": v["pitch"] if service == "azure" else 0.0, "tempo": v.get("tempo", 1.0),
                       "out": TAKES / line["who"] / f"{line['id']}_{service}_{n}.wav"}


def cost(todo):
    cast, out = load("cloud_casting.json"), {}
    for c in todo:
        n = sum(len(j["text"]) for j in c["jobs"])
        out[c["service"]] = out.get(c["service"], 0) + n
    return {s: (n, n / 1000 * cast[s]["rupees_per_1000_characters"]) for s, n in out.items()}


def need(keys, services):
    missing = [n for n in NAMES if not keys[n] and n.split("_")[0].lower() in services]
    if missing:
        raise Problem("not filled in yet: " + ", ".join(missing) + "  (run: make_samples.py keys)")


def run_all(work, items):
    done, problems = [], {}
    with cf.ThreadPoolExecutor(4) as pool:             # gentle to the laptop and to the services' limits
        waiting = {pool.submit(work, i): i for i in items}
        for f in cf.as_completed(waiting):
            try:
                done.append(f.result())
            except Problem as e:
                problems.setdefault(str(e), []).append(waiting[f])
    return done, problems


# ---------------------------------------------------------------- commands

def plan(services, only):
    todo = list(clips(services, only))
    for c in todo:
        how = " + ".join(j.get("style") or f"pace {j['pace']}" if "voice" in j else f"pace {j['pace']}/lively {j['temperature']}" for j in c["jobs"])
        print(f"{c['line']['id']:14}{c['service']:8}{c['voice']:10}{how}")
    print(f"\n{len(todo)} clips")
    for s, (n, r) in cost(todo).items():
        print(f"{s}: {n} characters, about Rs {r:.2f} at list price")


def check(services, keys):
    need(keys, services)
    good = True
    for s in services:
        try:
            if s == "azure":
                voices = json.loads(send("Azure", AZURE_URL.format(region=keys["AZURE_SPEECH_REGION"]) + "/voices/list",
                                         {"Ocp-Apim-Subscription-Key": keys["AZURE_SPEECH_KEY"], "User-Agent": "voicetest"}))
                names = {v.get("ShortName", "") for v in voices}
                want = {f"{v}:MAI-Voice-2.1" for v in load("cloud_casting.json")["azure"]["styles"]}
                print(f"Azure: key accepted, {len(names)} voices; test voices in the list: {len(want & names)} of {len(want)}")
            else:
                fetch({"service": "sarvam", "text": "नमस्ते।", "language_code": "hi-IN", "model": "bulbul:v3", "speaker": "shubh"}, keys)
                print("Sarvam: key accepted")
        except Problem as e:
            good = False
            print(e)
    return good


def audition(keys):
    need(keys, ["sarvam"])
    a = load("cloud_casting.json")["sarvam"]["audition"]

    def one(speaker):
        raw, _ = fetch({"service": "sarvam", "text": a["text"], "language_code": "hi-IN", "model": "bulbul:v3", "speaker": speaker,
                        "temperature": 0.7, "speech_sample_rate": 48000, "output_audio_codec": "wav"}, keys)
        out = TAKES / "audition" / f"{speaker}.wav"
        m = finish([raw], [0], -17, out)
        return median_pitch(out), speaker, m["seconds"]
    done, problems = run_all(one, a["speakers"])
    for hz, speaker, seconds in sorted(done):
        print(f"{speaker:10}{hz:4} Hz  {seconds:.1f} s")
    return report(problems)


def report(problems):
    for text, items in problems.items():
        print(f"PROBLEM ({len(items)}x): {text}")
    return not problems


def make(services, only, keys):
    need(keys, services)
    todo = list(clips(services, only))
    total = sum(n for n, _ in cost(todo).values())
    if total > MAX_CHARACTERS:
        raise Problem(f"{total} characters is more than the safety limit of {MAX_CHARACTERS}; choose lines with --only")

    def one(c):
        got = [fetch(j, keys) for j in c["jobs"]]
        m = finish([p for p, _ in got], c["gaps"], c["target"], c["out"], c["pitch"], c["tempo"])
        return c["out"].stem, m, abs(m["lufs"] - c["target"]) > 1 or m["peak"] > -1.0, sum(len(j["text"]) for j, (_, new) in zip(c["jobs"], got) if new)
    start = time.time()
    done, problems = run_all(one, todo)
    for name, m, odd, _ in sorted(done, key=lambda d: d[0]):
        print(f"{name:26}{m['seconds']:5.2f} s  {m['lufs']:6.1f} LUFS  peak {m['peak']:5.1f} dB{'   <-- look at this' if odd else ''}")
    print(f"\n{len(done)} of {len(todo)} clips ready, {sum(d[3] for d in done)} characters newly paid, {time.time() - start:.0f} s")
    return report(problems)


def page(out=HERE / "listen.html"):
    lines, who = load("test_lines.json")["lines"], {"sapuwa": "Sapuwa", "villain": "Villain", "dadaji": "Dadaji"}
    rng, blocks, key = random.Random(20261230), [], {}
    with tempfile.TemporaryDirectory() as tmp:
        for line in lines:
            found = [(f"{c['service'].capitalize()} {c['voice']}", c["out"]) for c in clips(["sarvam", "azure"], [line["id"]]) if c["out"].exists()]
            if not found:
                continue
            now = GAME_VOICE / f"{line['id']}.ogg"
            if now.exists():
                found.append(("Abhi game mein", now))
            rng.shuffle(found)
            rows = []
            for i, (label, path) in enumerate(found):
                target, small = load("cloud_casting.json")["loudness_lufs"][line["volume"]], Path(tmp) / f"{line['id']}{i}.mp3"
                source = path
                if path == now:                        # same loudness as the others, otherwise louder sounds better
                    source = Path(tmp) / "now.wav"
                    finish([path], [0], target, source)
                ffmpeg("-i", source, "-map_metadata", -1, "-c:a", "libmp3lame", "-b:a", "160k", small)
                cid = f"{line['id']}-{i}"
                key[cid] = [line["who"], label]
                stars = "".join(f'<label><input type="radio" name="{cid}" value="{n}"><span>{n}</span></label>' for n in range(1, 6))
                rows.append(f'<div class="clip"><b>{"ABCDEFG"[i]}</b><audio controls preload="none" src="data:audio/mpeg;base64,{base64.b64encode(small.read_bytes()).decode()}"></audio>'
                            f'<fieldset><legend class="sr">{line["id"]} {"ABCDEFG"[i]}: 1 se 5</legend>{stars}</fieldset><em data-for="{cid}"></em></div>')
            tag = " <small>sirf test ke liye</small>" if line.get("new") else ""
            blocks.append((line["who"], f'<section><p class="say" lang="hi">{html.escape(line["say"])}</p><p class="how">{html.escape(line["scene"])} '
                                        f'<i>{html.escape(line["feels"])}</i>{tag}</p>{"".join(rows)}</section>'))
    if not blocks:
        raise Problem("no finished clips yet (run: make_samples.py make)")
    body = "".join(f"<h2>{who[w]}</h2>" + "".join(b for x, b in blocks if x == w) for w in who if any(x == w for x, _ in blocks))
    hidden = base64.b64encode(json.dumps(key).encode()).decode()
    out.write_text((HERE / "listen_template.html").read_text(encoding="utf-8").replace("{{BODY}}", body).replace("{{KEY}}", hidden), encoding="utf-8")
    print(f"{out}  ({len(key)} clips, {out.stat().st_size / 1e6:.1f} MB)")


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("command", choices=["keys", "plan", "check", "audition", "make", "page"])
    p.add_argument("--service", choices=["sarvam", "azure", "gemini", "elevenlabs"])
    p.add_argument("--only", default="")
    a = p.parse_args()
    services, only = [a.service] if a.service else ["sarvam", "azure"], [i for i in a.only.split(",") if i]
    try:
        if a.command == "keys":
            ask_keys(services)
        elif a.command == "plan":
            plan(services, only)
        elif a.command == "page":
            page()
        else:
            keys = read_keys()
            ok = check(services, keys) if a.command == "check" else audition(keys) if a.command == "audition" else make(services, only, keys)
            sys.exit(0 if ok else 1)
    except Problem as e:
        sys.exit(f"PROBLEM: {e}")
    except (KeyboardInterrupt, EOFError):
        sys.exit("\nStopped, nothing saved." if a.command == "keys" else "\nStopped.")


if __name__ == "__main__":
    main()
