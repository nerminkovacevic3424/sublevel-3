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
for lead in (1.6,2.6):
    y=np.zeros(n+int(.15*sr)); g=np.random.default_rng(3)
    for i,w in enumerate(Y): w=librosa.effects.time_stretch(w,rate=len(w)/n)[:n]; k=int(g.uniform(0,.02)*sr) if i else 0; y[k:k+len(w)]+=w/np.sqrt((w**2).mean())*(lead if i==0 else g.uniform(.5,.8))
    y=loud(room(y,.8,.12,6500),.14); h=hear(carrier(y)); print('many Danny',lead,'|',h,flush=True)
    sf.write(f"{F}/{byt[('many','Danny.')]['file']}.wav",y,sr,subtype='PCM_16')
    if 'dan' in h.lower(): break
