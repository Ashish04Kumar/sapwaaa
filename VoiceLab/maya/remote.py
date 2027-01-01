import subprocess, shutil
def go(c, must=True):
    print(">", c[:100], flush=True)
    p = subprocess.Popen(c, shell=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, cwd="/content")
    for l in p.stdout: print(l.rstrip()[:300], flush=True)
    if p.wait() and must: raise RuntimeError("failed: " + c[:100])
go("pip install -q uv && (test -d m || uv venv -q --python 3.12 m)")
go('uv pip install -q --python m/bin/python soundfile "maya3[server] @ git+https://github.com/MayaResearch/maya2-native@c6b376868e268551d065c4206193e96257bef4a1"')
go("HF_HUB_DISABLE_PROGRESS_BARS=1 m/bin/python speak.py", False)
shutil.make_archive("/content/takes", "zip", "/content/takes")
go("pip install -q faster-whisper", False)
go("HF_HUB_DISABLE_PROGRESS_BARS=1 python listen.py", False)
shutil.make_archive("/content/takes", "zip", "/content/takes")
print("ALL DONE", flush=True)
