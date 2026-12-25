import json,os,sys,glob,numpy as np,soundfile as sf
V='D:/HorrorShooter/Horror/My project/Assets/_Project/Audio/Voice/'; D=sys.argv[1]; L=json.load(open('lines.json',encoding='utf-8-sig'))['lines']; A=[];n=0;miss=[]
for l in L:
    if l['voice'] not in('dan','echo'): continue
    p=f"{D}/{l['file']}.wav"
    if not os.path.exists(p): miss.append(l['file']); continue
    n+=1; y,sr=sf.read(p); o,_=sf.read(V+l['file']+'.wav') if os.path.exists(V+l['file']+'.wav') else (y,0); c=lambda y:20*np.log10(np.abs(y).max()/np.sqrt((y[np.abs(y)>.03*np.abs(y).max()]**2).mean())); r=lambda y:np.sqrt((y[np.abs(y)>.03*np.abs(y).max()]**2).mean())
    w=len(l['text'].split()); s=len(y)/sr; A.append((s,len(o)/sr,c(y),c(o),r(y),r(o),np.abs(y).max()))
    if s/w>1.0 and w>2 or s/w<.16 or s>1.7*len(o)/sr+1: print('LOOK',l['file'],'%.1f s (was %.1f)'%(s,len(o)/sr),l['text'])
print(n,'files, missing',len(miss)); print('sec %.1f/%.1f crest %.1f/%.1f rms %.3f/%.3f peak max %.2f'%tuple(np.array(A).mean(0)[:6].tolist()+[max(a[6] for a in A)]))
