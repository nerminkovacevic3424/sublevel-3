import sys
src=open('fix28.py',encoding='utf-8').read(); a=src.index('# ---- the count'); b=src.index('# ---- single lines'); c=src.index("for v,t,c in ("); d=src.index('# ---- the voice of all')
exec(src[:a]+src[b:c])
byt={(l['voice'],l['text']):l for l in ALL}
for v,t,c in (('boytom',"I've got him, Dad.",None),('dan','Tom? Tom...',None),('emil_tape','Hello, hole! Anybody home?',None)):
    l=byt[(v,t)]; finish(v,best(v,t,carry=c,tries=24),.15,l['file'])
Y=[]
for s,q in (('5694',-2),('2428',0),('2803',-1),('1320',0),('7976',0),('908',-3),('6295',0)):
    for k in range(8):
        w=gen(s,'His name is Danny. Danny.',40+k*11,.4,q); w,_=librosa.effects.trim(w,top_db=34); r=runs(w,gap=.12)
        if len(r)>1 and .3<len(r[-1])/sr<.95 and 'dann' in hear(carrier(r[-1])).lower(): Y.append(r[-1]); break
# starts together, close in length, less room: the name has to be understood
n=int(np.median([len(y) for y in Y])*1.25); 
for spread,wet in ((.012,.3),(.004,.18)):
    y=np.zeros(n+int(.15*sr)); g=np.random.default_rng(3)
    for i,w in enumerate(Y): w=librosa.effects.time_stretch(w,rate=len(w)/n)[:n]; k=int(g.uniform(0,spread)*sr); y[k:k+len(w)]+=w/np.sqrt((w**2).mean())*(1.5 if i==0 else g.uniform(.5,.8))
    y=loud(room(y,1.1,wet,2600),.14); h=hear(y); print('many Danny',spread,'|',h,flush=True)
    sf.write(f"{F}/{byt[('many','Danny.')]['file']}.wav",y,sr,subtype='PCM_16')
    if 'dan' in h.lower(): break
