import json,glob,subprocess,os,sys
S=sys.argv[1]; g='Assets/_Game/Audio/voice/generated/'; L=[]
for m in ('m05','m06','m07','m08'):
    d=json.load(open(glob.glob(f'Assets/_Game/Data/dialogue/{m}*.json')[0]))
    L+=[g+k+'.ogg' for k in d['lines'] if os.path.exists(g+k+'.ogg')]
print(len(L)); a=['ffmpeg','-y','-v','error']
for f in L: a+=['-i',f]
n=len(L); fl=''.join(f'[{i}:a]aresample=24000,aformat=channel_layouts=mono,apad=pad_dur=0.55[a{i}];' for i in range(n))+''.join(f'[a{i}]' for i in range(n))+f'concat=n={n}:v=0:a=1[o]'
subprocess.run(a+['-filter_complex',fl,'-map','[o]','-b:a','80k','Docs/missions_5_to_8_lines.mp3'],check=True)
