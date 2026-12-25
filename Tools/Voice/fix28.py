# Short lines come out badly on their own: they are cut out of longer sentences and every cut is heard again. Writes to voice28fix/.
import sys; sys.argv=['speak3.py','0','1','voice28']
src=open('speak3.py',encoding='utf-8').read(); exec(src[:src.index('rep=[]; t0=')])
W='zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen'.split(); D={str(i):w for i,w in enumerate(W)}
say=lambda s:[D.get(x,x) for x in re.sub(r"[^a-z0-9' ]",' ',s.lower().replace('-',' ')).split()]
F='voice28fix'; os.makedirs(F,exist_ok=True); byt={(l['voice'],l['text']):l for l in ALL}
def runs(w,db=34,gap=.16):
    iv=librosa.effects.split(w,top_db=db,frame_length=1024,hop_length=128); o=[]
    for a,b in iv:
        if o and a-o[-1][1]<gap*sr: o[-1][1]=b
        else: o.append([a,b])
    return [w[max(0,a-int(.03*sr)):b+int(.05*sr)] for a,b in o if b-a>.12*sr]
def gen(spk,text,seed,live,semi=0):
    torch.manual_seed(seed); w=m.generate(text,audio_prompt_path=ref(spk),exaggeration=live,cfg_weight=.35,temperature=.75).squeeze().cpu().numpy().astype('f4'); return throat(w,semi)
def finish(v,y,lv,name):
    y=loud(shape(y,v),lv); f=int(.008*sr); y[:f]*=np.linspace(0,1,f); y[-f:]*=np.linspace(1,0,f); y=np.r_[np.zeros(int(.02*sr)),y,np.zeros(int(.12*sr))]; sf.write(f'{F}/{name}.wav',y,sr,subtype='PCM_16'); return y
carrier=lambda w:np.r_[np.zeros(sr//3),w/np.abs(w).max()*.6,np.zeros(sr//3)]
# ---- the count
N={}
for block in ((1,2,3,4,5,6),(7,8,9,10,11,12),(12,13,14,15,16,17),(14,15,16,17)):
    want=[W[i] for i in block]; text='. '.join(x.capitalize() for x in want)+'.'
    for k in range(12):
        if all(x in N for x in want): break
        w=gen('908',text,50+k*7,.35+.05*(k%3),-3.2); r=runs(w)
        if len(r)!=len(want): continue
        heard=say(hear(w)); ok=heard==want
        for x,c in zip(want,r):
            if x not in N and (ok or say(hear(carrier(c)))[:1]==[x]) and .25<len(c)/sr<1.6: N[x]=c
        print(text,k,len(r),heard,'have',len(N),flush=True)
print('missing',[x for x in W[1:] if x not in N],flush=True)
pause=np.zeros(int(.62*sr))
def count(names): return np.concatenate([z for i,x in enumerate(names) for z in ((pause,N[x]) if i else (N[x],))])
for l in ALL:
    if l['voice']!='krall': continue
    ws=say(l['text'])
    if ws and all(x in N for x in ws): y=finish('krall',count(ws),.15,l['file']); print(l['text'],'|',hear(y),flush=True)
allof=np.concatenate([z for x in W[1:] if x in N for z in (N[x],pause)]); print('all of them:',hear(allof),flush=True)
# ---- single lines, many tries; the best by ear
def best(v,text,name=None,tries=16,carry=None,**kw):
    a,semi,live=CAST[v]; B=None
    for k in range(tries):
        w=gen(a,(carry or text),900+k*13,float(np.clip(live+(0,.1,-.1,.2)[k%4],.25,1.1)),semi); w,_=librosa.effects.trim(w,top_db=34)
        if carry:
            r=runs(w,gap=.12); w=r[-1] if len(r)>1 else w
        e=err(text,hear(carrier(w))); s=len(w)/sr
        if s<.25 or s>1.2+len(text)*.13: e+=.5
        if B is None or e<B[0]: B=(e,w)
        if e<=.01: break
    print(v,text,'%.2f'%B[0],'|',hear(carrier(B[1])),flush=True); return B[1]
for v,t,c in (('krall',"Bed's made. If you want it.",None),('dan',"Danny, it's Tom.",None),('dan',"It's done.",None),('dan','Tom? Tom...',None),('boytom',"I've got him, Dad.",None),('emil',"Tomas! Hold your brother's hand!",None),('ilse',"He's stopped counting.",None),('emil_tape','Hello, hole! Anybody home?',None),('boy','Danny.','My name is Danny. Danny.')):
    l=byt[(v,t)]; y=finish(v,best(v,t,carry=c),.12 if v=='ilse' else .15,l['file'])
    if v=='dan' and ('echo',t) in byt: e=room(band(librosa.effects.pitch_shift(y,sr=sr,n_steps=-.6),140,3600,2),1.1,.55,2600); e=loud(e,.12); sf.write(f"{F}/{byt[('echo',t)]['file']}.wav",e,sr,subtype='PCM_16')
# ---- the voice of all of them
Y=[]
for s,q in (('5694',-2),('2428',0),('2803',-1),('1320',0),('7976',0),('908',-3),('6295',0)):
    for k in range(8):
        w=gen(s,'His name is Danny. Danny.',40+k*11,.4,q); w,_=librosa.effects.trim(w,top_db=34); r=runs(w,gap=.12)
        if len(r)>1 and .3<len(r[-1])/sr<.95 and 'dann' in hear(carrier(r[-1])).lower(): Y.append(r[-1]); break
print('many: ',len(Y),'voices',flush=True)
n=int(np.median([len(y) for y in Y])*1.25); y=np.zeros(n+int(.15*sr)); g=np.random.default_rng(3)
for w in Y: w=librosa.effects.time_stretch(w,rate=len(w)/n)[:n]; k=int(g.uniform(0,.05)*sr); y[k:k+len(w)]+=w/np.sqrt((w**2).mean())*g.uniform(.7,1)
y=loud(room(y,1.6,.6,2600),.14); sf.write(f"{F}/{byt[('many','Danny.')]['file']}.wav",y,sr,subtype='PCM_16'); print('many Danny |',hear(y),flush=True)
