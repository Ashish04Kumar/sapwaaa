"""Temporary voices and mouth timing for new lines of Assets/_Game/Data/dialogue/*.json.
    ~/.local/opt/gamedev/voice/venv/bin/python Tools/voice/make_lines.py [ID ...]      (from the project folder)
Without IDs only lines that have no voice yet are made; nothing that exists is overwritten. Afterwards: Sapuwa > 7 in Unity.
Runs on this computer only (Kokoro-82M, Apache 2.0). A recording in Audio/voice/custom/<ID>.wav always comes first."""
import sys, json, glob, os, re, subprocess, tempfile, wave
import numpy as np
from kokoro_onnx import Kokoro
from kokoro_onnx.tokenizer import Tokenizer

V = os.path.expanduser('~/.local/opt/gamedev/voice/')
G = 'Assets/_Game/'
# voice, speed, what makes it sound older: a little deeper, a trembling, less bass
OLD = 'asetrate=22560,aresample=24000,vibrato=f=5.6:d=.10,tremolo=f=6.5:d=.12,highpass=f=110,equalizer=f=2600:t=q:w=1.1:g=3,'
# deep and full: the voice the user heard in Sheru's test video
LION = 'asetrate=20160,atempo=1.14,aresample=24000,bass=g=5:f=140,'
WHO = {'Sapuwa': ('hm_omega', 1.04, ''), 'Chunni Dada': ('hm_psi', .92, OLD), 'Sheru': ('hm_psi', .98, LION)}
# Sarpanch Amma is only heard from the loudspeaker on the pole: no bass, no height, a little rough, and an echo from the houses
HORN = 'highpass=f=520,highpass=f=520,lowpass=f=3300,volume=9dB,asoftclip=type=tanh:threshold=.55,equalizer=f=1500:t=q:w=1.2:g=5,aecho=.85:.55:140|310:.26|.13,'
WHO['Sarpanch Amma'] = ('hf_beta', .97, 'asetrate=22800,atempo=1.05,aresample=24000,' + HORN)
FPS = 30
VOWEL = {'a': (1, 0, 0), 'ʌ': (.8, 0, 0), 'ə': (.55, .1, 0), 'ɐ': (.7, 0, 0), 'æ': (.9, .5, 0), 'ɑ': (1, 0, 0), 'e': (.5, .7, 0), 'ɛ': (.65, .55, 0),
         'i': (.28, 1, 0), 'ɪ': (.32, .75, 0), 'o': (.6, 0, .8), 'ɔ': (.8, 0, .5), 'u': (.28, 0, 1), 'ʊ': (.34, 0, .8)}


def sound(ch):
    if ch in VOWEL: return 1.0, VOWEL[ch]
    if ch in 'mbp': return .7, (0, 0, .1)
    if ch in 'fvʋw': return .6, (.10, .1, .15)
    if ch in 'nlrɾtdkɡgszhʃʂʈɖɳŋjcɟɲxɣzʒqβθð': return .55, (.22, .15, 0)


def speak(k, line, out):
    voice, speed, effect = WHO[line['who']]
    a, sr = k.create(line['say'], voice=voice, speed=speed, lang='hi')
    on = np.nonzero(np.abs(a) > .012)[0]
    a = a[max(on[0] - int(.03 * sr), 0):on[-1] + int(.12 * sr)]
    a = a / np.abs(a).max() * .84
    with tempfile.TemporaryDirectory() as d:
        raw = d + '/line.wav'
        with wave.open(raw, 'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes((a * 32767).astype('<i2').tobytes())
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', raw, '-af', effect + 'loudnorm=I=-17:TP=-1.5:LRA=7', '-ar', '32000', '-c:a', 'libvorbis', '-q:a', '4', out], check=True)


def track(t, line, voice, out):
    """jaw, width and rounding of the mouth 30 times a second, and when each word begins, measured on the finished file"""
    a = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', voice, '-ac', '1', '-ar', '24000', '-f', 'f32le', '-'], capture_output=True, check=True).stdout, np.float32)
    hop = 24000 // FPS; n = len(a) // hop + 1
    env = np.array([np.sqrt(np.mean(np.square(a[k * hop:(k + 1) * hop]))) if len(a[k * hop:(k + 1) * hop]) else 0 for k in range(n)])
    top = np.percentile(env, 95); on = env > top * .10; quiet = 0
    for k in range(n):                                   # a gap under 0.13 s is a consonant, not a pause
        if on[k]:
            if 0 < quiet <= 3 and k > quiet: on[k - quiet:k] = True
            quiet = 0
        else: quiet += 1
    said = line['say'].split(); units = []
    for wi, w in enumerate(said):
        for c in re.sub(r'[ˈˌ̃ʰʱ ]', '', t.phonemize(w, 'hi')):
            if c == 'ː' and units: units[-1][0] *= 1.5; continue
            s = sound(c)
            if s: units.append([s[0], s[1], wi])
    idx = np.nonzero(on)[0]; total = sum(u[0] for u in units); jaw, wide, nar = np.zeros(n), np.zeros(n), np.zeros(n); at = 0; first = {}
    for wt, (j, wd, na), wi in units:
        k0, k1 = idx[min(int(at / total * len(idx)), len(idx) - 1)], idx[min(int((at + wt) / total * len(idx)), len(idx) - 1)]
        at += wt; first.setdefault(wi, k0 / FPS); s = slice(k0, max(k1, k0 + 1)); jaw[s], wide[s], nar[s] = j, wd, na
    loud = np.clip(env / top, 0, 1) ** .6
    sm = lambda x: np.convolve(np.pad(x, 1, 'edge'), [.25, .5, .25], 'valid')
    jaw = sm(jaw * loud); wide = sm(sm(wide * on)); nar = sm(sm(nar * on)); jaw = np.r_[jaw[1:], 0]      # the mouth leads the sound a little
    json.dump(dict(voice='generated', seconds=round(len(a) / 24000, 3), fps=FPS, words=[round(first.get(k, 0), 2) for k in range(len(said))],
                   jaw=jaw.round(2).tolist(), wide=wide.round(2).tolist(), narrow=nar.round(2).tolist()), open(out, 'w'))
    return len(a) / 24000, len(said)


k = t = None
bad = 0
for f in sorted(glob.glob(G + 'Data/dialogue/*.json')):
    for i, l in json.load(open(f))['lines'].items():
        voice, mouth = f'{G}Audio/voice/generated/{i}.ogg', f'{G}Data/performance/{i}.json'
        if 'say' not in l or (sys.argv[1:] and i not in sys.argv[1:]) or (not sys.argv[1:] and os.path.exists(voice)): continue
        k = k or Kokoro(V + 'kokoro-v1.0.onnx', V + 'voices-v1.0.bin'); t = t or Tokenizer()
        speak(k, l, voice)
        s, words = track(t, l, voice, mouth)
        ok = words == len(l['text'].split()); bad += not ok
        print(i, f'{s:.2f} s', words, 'words' if ok else 'words, but the subtitle has another number!')
sys.exit(bool(bad))
