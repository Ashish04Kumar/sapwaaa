import json,subprocess,sys; import numpy as np; from alive import track,summary; from match2 import look,far
L=sys.argv[1]; S="/tmp/claude-1000/s/456095710021/scratchpad/voice"; raw=L+"/takes/raw/g_47cb5a150c2b1a7f7826.wav"
ex=json.load(open(L+"/gemini_final.json"))["voices"][0]["extra"]; eq=ex.split("firequalizer=",1)[1]
def make(name,r,k,lim=1.5):
    b=f"{S}/hv/_{name}.wav"; subprocess.run(["ffmpeg","-v","error","-y","-i",raw,"-af",f"volume=-8dB,aresample=48000,asetrate={int(48000*r)},aresample=48000","-ac","1",b],check=True); af=""
    if k:
        t=track(b); ok=(t[:,1]>.6)&(t[:,2]>t[:,2].max()-22)&(t[:,0]>0); st=12*np.log2(np.maximum(t[:,0],1)/100); x=np.arange(len(t)); m=np.median(st[ok]); s=np.interp(x,x[ok],np.clip(st[ok],m-10,m+10))
        w=np.hanning(47); w/=w.sum(); s=np.convolve(np.pad(s,23,"edge"),w,"valid")      # about half a second: only the big swings, no jumps
        sh=np.clip(-k*(s-m),-lim,lim); open(f"{S}/hv/{name}.cmd","w").write("".join(f"{i*128/12000:.3f} rubberband pitch {2**(sh[i]/12):.5f};\n" for i in range(0,len(t),3))); print(name,"largest step",round(float(np.abs(np.diff(sh[::3])).max()),3),"semitones, shift",round(sh.min(),2),round(sh.max(),2))
        af=f"asendcmd=f={S}/hv/{name}.cmd,rubberband=pitch=1:formant=preserved:pitchq=consistency,"
    o=f"{S}/hv/{name}.wav"; subprocess.run(["ffmpeg","-v","error","-y","-i",b,"-af",af+"firequalizer="+eq,"-ac","1",o],check=True)
    h,c,bb=look([o]); s=summary([track(o)]); print(name,"dB",round(far(bb),1),{q:float(s[q]) for q in("hz","range","movement","wobble","clean")})
make("b",1.24,.2); make("d",1.18,.3,2.2); make("e",1.18,.38,2.6); make("f",1.19,.45,3)
