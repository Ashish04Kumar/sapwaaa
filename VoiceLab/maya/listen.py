"""On Colab: Whisper writes down what it hears in every take."""
import json, pathlib
from faster_whisper import WhisperModel
w = WhisperModel("large-v3", device="cuda", compute_type="float16"); heard = {}
for f in sorted(pathlib.Path("takes").glob("*.wav")):
    s, _ = w.transcribe(str(f), language="hi", beam_size=5, condition_on_previous_text=False)
    heard[f.stem] = " ".join(x.text.strip() for x in s)
json.dump(heard, open("takes/heard.json", "w"), ensure_ascii=False); print("heard", len(heard), flush=True)
