"""All of Sheru's lines on one page -> sheru_awaazein.html: play one, play all, tick what is bad and copy the list."""
import base64, glob, html, json, subprocess, sys
from pathlib import Path
H = Path(__file__).resolve().parent
sys.path.insert(0, str(H))
import sheru_lines as q
D = H.parent / "SapuwaUnity/Assets/_Game/Data/dialogue"
NAME = {"m01_bholu_ki_pyaas": "Mission 1: Bholu ki pyaas", "m02_matka_express": "Mission 2: Matka express", "ludo": "Mission 3: Ludo", "m04_sher_ki_race": "Mission 4: Sher ki race", "sheru": "Sheru se baatein", "shop": "Dukaan", "village": "Gaon"}
body, n = "", 0
def mp3(f): return base64.b64encode(subprocess.run(["ffmpeg", "-v", "error", "-i", str(f), "-b:a", "128k", "-f", "mp3", "-"], capture_output=True, check=True).stdout).decode()
for f in sorted(D.glob("*.json"), key=lambda f: (list(NAME).index(f.stem) if f.stem in NAME else 99)):
    rows = ""
    for k, v in json.load(open(f, encoding="utf-8"))["lines"].items():
        w = H / "takes/sheru" / f"{k}.wav"
        if v["who"] != "Sheru" or not w.exists(): continue
        n += 1
        rows += f'<li id="{k}"><p lang="hi"><b>{n}.</b> {html.escape(v["say"])}</p><div><audio controls preload="none" src="data:audio/mpeg;base64,{mp3(w)}"></audio><label><input type="checkbox" value="{n}"> Theek nahi</label></div></li>'
    if rows: body += f"<h2>{html.escape(NAME.get(f.stem, f.stem))}</h2><ol>{rows}</ol>"
import hashlib
R = json.load(open(H / "sheru_round1.json"))["directions"]["SHERU"]; old = H / "takes/raw" / ("g_" + hashlib.sha256(json.dumps([q.s.SPEAKER, q.FINAL["voice"], R["say"], R["style"]], ensure_ascii=False).encode()).hexdigest()[:20] + ".wav")
ref = mp3(old)
(H / "sheru_awaazein.html").write_text(f'''<!DOCTYPE html><html lang="hi"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Sheru ki awaazein</title>
<style>body{{font:17px/1.5 system-ui,"Noto Sans Devanagari",sans-serif;max-width:760px;margin:0 auto;padding:16px 16px 60px;background:#fff;color:#222}}h1{{font-size:26px;margin:8px 0}}h2{{font-size:20px;margin:32px 0 4px}}ol{{list-style:none;padding:0;margin:0}}li{{border-top:1px solid #ddd;padding:10px 6px}}li.on{{background:#eaf6e6}}p{{margin:0 0 6px}}li div{{display:flex;gap:14px;align-items:center;flex-wrap:wrap}}audio{{flex:1 1 280px;height:40px}}label{{white-space:nowrap;padding:8px 0}}input{{width:18px;height:18px;vertical-align:-3px}}
.bar{{position:sticky;top:0;background:#fff;border-bottom:1px solid #bbb;padding:10px 0;display:flex;gap:12px;align-items:center;flex-wrap:wrap;z-index:1}}button{{font:inherit;padding:8px 16px;border:1px solid #2c6e1f;border-radius:6px;background:#2c6e1f;color:#fff;cursor:pointer}}button.b{{background:#fff;color:#2c6e1f}}</style>
<h1>Sheru bhai ki {n} awaazein (kadak andaaz)</h1><p>Jo line achhi na lage, us par "Theek nahi" lagao. Aakhir mein list copy karke chat mein bhej do.</p>
<p>Aapki pasand, number 3 (isi se milao):</p><audio controls preload="none" src="data:audio/mpeg;base64,{ref}"></audio>
<div class="bar"><button id="all">Sab ek saath chalao</button><button class="b" id="copy">List copy karo</button><span id="say" role="status"></span></div>{body}
<script>const A=[...document.querySelectorAll("li audio")],say=document.getElementById("say"),all=document.getElementById("all");let run=false;
const text=()=>{{const x=[...document.querySelectorAll("input:checked")].map(i=>i.value);return x.length?"Ye theek nahi: "+x.join(", "):"Sab theek hain"}};
A.forEach((a,i)=>{{a.onplay=()=>{{document.querySelectorAll("audio").forEach(o=>o!==a&&o.pause());a.closest("li").classList.add("on")}};a.onpause=()=>a.closest("li").classList.remove("on");a.onended=()=>{{if(run&&A[i+1]){{A[i+1].play();A[i+1].closest("li").scrollIntoView({{block:"center"}})}}else{{run=false;all.textContent="Sab ek saath chalao"}}}}}});
all.onclick=()=>{{const p=A.find(a=>!a.paused);if(run){{run=false;p&&p.pause();all.textContent="Sab ek saath chalao"}}else{{run=true;all.textContent="Roko";const s=p||A.find(a=>a.currentTime>0&&!a.ended)||A[0];s.play();s.closest("li").scrollIntoView({{block:"center"}})}}}};
document.onchange=()=>say.textContent=text();document.getElementById("copy").onclick=async()=>{{try{{await navigator.clipboard.writeText(text());say.textContent="Copy ho gaya: "+text()}}catch(e){{say.textContent=text()}}}};</script></html>''', encoding="utf-8")
print(n, "lines", (H / "sheru_awaazein.html").stat().st_size // 1024, "KB")
