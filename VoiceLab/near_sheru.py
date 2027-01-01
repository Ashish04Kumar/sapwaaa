"""How near is a voice to the measured manner of Sheru? Same measuring as in the browser. python near_sheru.py file.wav ..."""
import subprocess, sys, numpy as np
GOAL_HZ = [115, 140, 160, 179, 188]; GOAL_CLEAN = 7.5
GOAL = np.array([4.3,7.8,18.9,16.1,8.5,17.9,16.1,13,7.1,.7,1.2,1.3,1.4,-.1,1.7,2.4,-18.4,-10.2,-18.5,-20.7,-22.8,-27.7])
C = 100 * 2 ** (np.arange(22) / 3)
def look(f):
    x = np.frombuffer(subprocess.run(["ffmpeg","-v","error","-i",f,"-ar","48000","-ac","1","-f","f32le","-"],capture_output=True,check=True).stdout, np.float32).astype(float)
    y = x[:len(x)//4*4].reshape(-1,4).mean(1); W, L0, L1 = 480, 26, 190; hz, cl, db, at = [], [], [], []
    for p in range(0, len(y)-W-L1-2, 128):
        r = y[p:p+W+L1+2]; a = r[:W]; e0 = a@a; db.append(10*np.log10(e0/W+1e-10)); at.append(p*4)
        z = np.array([a@r[d:d+W]/np.sqrt(e0*(r[d:d+W]@r[d:d+W])+1e-14) for d in range(L0,L1+1)]); b = z.max(); h = c = 0
        for i in range(1,len(z)-1):
            if z[i] > .88*b and z[i] >= z[i-1] and z[i] >= z[i+1]: h, c = 12000/(i+L0), z[i]; break
        hz.append(h); cl.append(c)
    hz, cl, db = map(np.array, (hz, cl, db)); ok = (cl > .7) & (db > db.max()-24) & (hz > 0)
    m = []
    for p in np.array(at)[(cl > .6) & (db > db.max()-24)][::4]:
        s = np.abs(np.fft.rfft(x[p:p+4096]*np.blackman(4096), 4096))**2 if p+4096 <= len(x) else None
        if s is None: continue
        v = [10*np.log10(s[max(1,round(c*2**(-1/6)*4096/48000)):max(max(1,round(c*2**(-1/6)*4096/48000))+1,round(c*2**(1/6)*4096/48000))].mean()+1e-14) for c in C]
        m.append(np.array(v)-np.mean(v))
    k = np.minimum(cl[ok], .9999)
    return np.percentile(hz[ok],[10,25,50,75,90]).round(), np.median(10*np.log10(k/(1-k))), np.mean(m,0)
if __name__ == "__main__":
    for f in sys.argv[1:]:
        h, c, m = look(f); d = (m-GOAL)[1:16]; print(f.split("/")[-1][:14], h.astype(int), f"clean {c:.1f}  timbre off {np.sqrt(np.mean((d-d.mean())**2)):.1f} dB")
