"""On Colab: every line several times in Sapuwa's voice (Maya 2, voice taken from reference.wav), and how like the reference each take is."""
import gc, json, pathlib, time, traceback
import numpy as np, soundfile as sf, torch
from maya3 import Maya3TTS
REFERENCE = "अरे का बताएँ भाई! सुबह से चार मटका ढोए हैं, और पैसा मिला है दू रुपया!"
SEEDS = [7, 11, 23, 42, 77, 101]
lines = json.load(open("lines.json", encoding="utf-8")); out = pathlib.Path("takes"); out.mkdir(exist_ok=True)
tts = Maya3TTS.from_pretrained("maya-research/maya2-native", max_seats=1)
bad, t = 0, time.time()
try:
    tts.register_voice("sapuwa", ref_audio="reference.wav", ref_text=REFERENCE, lang="hi")
    for n, seed in enumerate(SEEDS):           # one full round after the other: a stop still leaves whole sets
        for k, text in lines.items():
            f = out / f"{k}.{n}.wav"
            if f.exists(): continue
            try: sf.write(str(f), tts.generate(text, lang="hi", voice="sapuwa", normalize=True, seed=seed), 24000)
            except Exception as e: bad += 1; print("FAIL", k, seed, str(e)[:200], flush=True)
        print("round", n + 1, "of", len(SEEDS), round(time.time() - t), "s", flush=True)
finally:
    tts.close()
gc.collect(); torch.cuda.empty_cache()
from speechbrain.inference.speaker import EncoderClassifier
import torchaudio
enc = EncoderClassifier.from_hparams("speechbrain/spkrec-ecapa-voxceleb", savedir="ecapa")
def emb(f):
    x, r = sf.read(str(f), dtype="float32"); x = torchaudio.functional.resample(torch.tensor(x)[None], r, 16000)
    e = enc.encode_batch(x).flatten(); return e / e.norm()
ref = emb("reference.wav"); like = {f.stem: round(float(ref @ emb(f)), 3) for f in sorted(out.glob("*.wav"))}
json.dump(like, open("takes/like.json", "w")); print("takes", len(like), "failed", bad, flush=True)
