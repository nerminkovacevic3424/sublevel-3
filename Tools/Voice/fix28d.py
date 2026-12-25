import sys
src=open('fix28.py',encoding='utf-8').read(); a=src.index('# ---- the count'); b=src.index('# ---- single lines'); c=src.index("for v,t,c in ("); d=src.index('# ---- the voice of all')
exec(src[:a]+src[b:c])
byt={(l['voice'],l['text']):l for l in ALL}
Y=[]
for s,q in (('5694',-2),('2428',0),('2803',-1),('1320',0),('7976',0),('908',-3),('6295',0)):
    for k in range(8):
        w=gen(s,'His name is Danny. Danny.',40+k*11,.4,q); w,_=librosa.effects.trim(w,top_db=34); r=runs(w,gap=.12)
        if len(r)>1 and .3<len(r[-1])/sr<.95 and 'dann' in hear(carrier(r[-1])).lower(): Y.append(r[-1]); break
for i,w in enumerate(Y): print(i,'%.2f'%(len(w)/sr),hear(carrier(w)))
Y.sort(key=lambda w:'danny' not in hear(carrier(w)).lower()); n=int(np.median([len(y) for y in Y])*1.15)
y=np.zeros(int(2.4*sr))
for i,w in enumerate(Y): k=int((0 if i==0 else .42+.2*(i-1))*sr); w=w[:len(y)-k]; y[k:k+len(w)]+=w/np.sqrt((w**2).mean())*(1.2 if i==0 else .8-.05*i)
y=loud(room(y,.9,.2,5200),.14); print('many staggered',len(y)/sr,'|',hear(carrier(y))[:120]); sf.write(f"{F}/{byt[('many','Danny.')]['file']}.wav",y,sr,subtype='PCM_16')
