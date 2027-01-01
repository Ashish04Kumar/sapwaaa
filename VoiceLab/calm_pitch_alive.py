import sys, os, subprocess, tempfile; sys.dont_write_bytecode=True
import numpy as np
W,L0,L1=540,24,170
def track(f, af=""):
    x=np.frombuffer(subprocess.run(["ffmpeg","-v","error","-i",f,*(["-af",af] if af else []),"-ac","1","-ar","48000","-f","f32le","-"],capture_output=True).stdout,np.float32).astype(float)
    x=x[:len(x)//4*4].reshape(-1,4).mean(1); out=[]
    for s in range(0,len(x)-W-L1-2,128):
        a=x[s:s+W]; e0=(a*a).sum(); w=np.lib.stride_tricks.sliding_window_view(x[s+L0:s+L1+W],W); fit=(w@a)/np.sqrt(e0*(w*w).sum(1)+1e-14); best=fit.max(); hz=c=0
        for i in range(1,len(fit)-1):
            if fit[i]>.88*best and fit[i]>=fit[i-1] and fit[i]>=fit[i+1]:
                p,q,g=fit[i-1:i+2]; hz=12000/(i+L0+(p-g)/(2*(p-2*q+g) or 1)); c=q; break
        out.append((hz,c,10*np.log10(e0/W+1e-10)))
    return np.array(out)
def summary(tr):
    U,H,wob,mov,shi=[],[],[],[],[]
    for t in tr:
        top=t[:,2].max(); ok=(t[:,1]>.6)&(t[:,2]>top-22)&(t[:,0]>0); s=np.where(ok,12*np.log2(np.maximum(t[:,0],1)/100),np.nan); U+=list(s[ok]); c=np.minimum(t[ok,1],.9999); H+=list(10*np.log10(c/(1-c)))
        for i in range(1,len(s)-1):
            if not np.isnan(s[i-1:i+2]).any() and abs(s[i]-s[i-1])<2 and abs(s[i+1]-s[i])<2:
                wob.append(abs(s[i-1]-2*s[i]+s[i+1])); mov.append(abs(s[i+1]-s[i-1])/2); shi.append(abs(t[i-1,2]-2*t[i,2]+t[i+1,2]))
    return dict(hz=round(100*2**(np.median(U)/12)),range=round(np.percentile(U,90)-np.percentile(U,10),1),movement=round(float(np.median(mov)),3),wobble=round(float(np.median(wob)),3),wobble90=round(float(np.percentile(wob,90)),2),shimmer=round(float(np.median(shi)),2),clean=round(float(np.median(H)),1))
def one(a): return a[0], summary([track(f,a[2]) for f in a[1]])
def show(J):
    from concurrent.futures import ProcessPoolExecutor
    print(f"{'video Sapwa':36} hz 245  range 10.6  movement 0.150  wobble 0.084/0.51  shimmer 0.53  clean 7.5")
    with ProcessPoolExecutor(6) as ex:
        for n,s in ex.map(one,J): print(f"{n:36} hz {s['hz']:3}  range {s['range']:4}  movement {s['movement']:.3f}  wobble {s['wobble']:.3f}/{s['wobble90']:.2f}  shimmer {s['shimmer']:.2f}  clean {s['clean']:.1f}")
if __name__=="__main__":
    import glob; L=sys.argv[1]; sys.path.insert(0,L); import make_samples as m
    keys=m.read_keys(); T=["बेइज़्ज़ती भी! काम भी!","सुबह से चार मटका ढोए हैं! और पैसा मिला है... दू रुपया!","एक तो इतनी गर्मी! ऊपर से ई बैल, हमरा दिमाग खा रहा है!"]
    V={"pitch knob 0, lively 1.0":(0.0,1.0,1.0),"pitch knob 0, lively 0.85":(0.0,.85,1.0),"pitch knob 0.5, lively 0.85":(.5,.85,1.0),"knob 0, slow for tape 1.25":(0.0,1.0,1.25),"knob 0, slow for tape 1.4":(0.0,1.0,1.4)}
    def get(k):
        n,i=k; p,t,r=V[n]; return k,str(m.fetch({"service":"sarvam","text":T[i],"language_code":"hi-IN","model":"bulbul:v3","speaker":"tarun","pitch":p,"pace":round(1.03/r,3),"temperature":t,"speech_sample_rate":48000,"output_audio_codec":"wav"},keys)[0])
    got,bad=m.run_all(get,[(n,i) for n in V for i in range(3)]); m.report(bad); G=dict(got)
    J=[]
    for n,(p,t,r) in V.items():
        fs=[G[(n,i)] for i in range(3) if (n,i) in G]; J.append((n+(" -> tape" if r>1 else ""),fs,f"asetrate={int(48000*r)},aresample=48000" if r>1 else ""))
        if n=="pitch knob 0, lively 1.0": J.append(("same + my studio pitch shift",fs,"rubberband=pitch=1.4:formant=preserved:pitchq=quality"))
    J+=[("number 3 the user heard",sorted(glob.glob(L+"/takes/sapuwa_gala_search/03_*")),""),("last page, clean version",sorted(glob.glob(L+"/takes/sapuwa_tarun_search/01_*")),"")]
    show(J)
