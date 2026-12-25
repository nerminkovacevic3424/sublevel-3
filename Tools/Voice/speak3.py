# Records every line of lines.json that has no file yet (phase 28 cast). usage: speak3.py part parts outdir
# A text with "|" is spliced: each fragment is cut out of the voice's own longer lines (Tom: out of his letter) or recorded once, and then always the same.
import os,sys,json,re,time,zlib; os.environ['HF_HOME']='D:/VoiceTools/hf'
import torch,soundfile as sf,librosa,numpy as np,glob
from scipy.signal import butter,sosfilt,sosfiltfilt,fftconvolve
from chatterbox.tts import ChatterboxTTS
from transformers import pipeline
part,parts,out=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3]
V='D:/HorrorShooter/Horror/My project/Assets/_Project/Audio/Voice/'
#      speaker, semitones the throat is made longer (-) or shorter (+), liveliness
CAST={'dan':('1069',0,.8),'tom':('6930',0,.6),'core':('6930',0,.8),'letter':('6930',0,.65),'tomclear':('6930',0,.45),'echo':('1069',0,.7),'army':('1272',0,.7),'hale':('251',0,.7),
 'krall':('908',-3.2,.4),'ilse':('7976',0,.6),'ana':('260',0,.6),'peter':('5694',0,.8),'marko':('2428',0,.95),
 'ilse_tape':('7976',0,.55),'peter_tape':('5694',0,.65),'emil_tape':('2803',0,.8),'miner_tape':('1320',0,.85),'emil':('2803',0,.85),
 'soldier':('174',0,.85),'medic':('5639',0,.8),'listener':('1089',-1.5,.3),'boy':('7976',5.5,.6),'boytom':('7976',3,.9),'interviewer':('7976',-2,.4),'many':('5694',0,.4)}
os.makedirs(out,exist_ok=True); os.makedirs('frag',exist_ok=True)
ALL=json.load(open('lines.json',encoding='utf-8-sig'))['lines']; have=lambda f:os.path.exists(f'{out}/{f}.wav') or os.path.exists(V+f+'.wav')
todo=[l for l in ALL if not have(l['file'])]
# one voice stays in one part: its fragments are recorded once
names=sorted({l['voice'] for l in todo}); weight={v:sum(30+len(l['text']) for l in todo if l['voice']==v) for v in names}; load=[0]*parts; mine=set()
for v in sorted(names,key=lambda v:-weight[v]):
    i=load.index(min(load)); load[i]+=weight[v]
    if i==part: mine.add(v)
L=[l for l in todo if l['voice'] in mine]
def fnv(s):
    h=2166136261
    for b in s.encode('utf-8'): h=((h^b)*16777619)&0xffffffff
    return '%08x'%h
def ref(a):
    p=f'fear/ref_{a}.wav'
    if not os.path.exists(p):
        o=[]
        for f in sorted(glob.glob(f'libri/{a}/*.wav'))[:7]:
            y,sr=librosa.load(f,sr=24000); y=sosfiltfilt(butter(4,75,'high',fs=sr,output='sos'),y); y,_=librosa.effects.trim(y,top_db=30)
            y[:240]*=np.linspace(0,1,240); y[-240:]*=np.linspace(1,0,240); y*=.08/np.sqrt((y**2).mean()); o+=[y,np.zeros(int(.12*sr))]
        sf.write(p,np.clip(np.concatenate(o),-1,1).astype('f4'),24000)
    return p
m=ChatterboxTTS.from_pretrained(device='cuda'); sr=m.sr
asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0)
nm=lambda s:re.sub(r"[^a-z' ]",'',s.lower().replace('-',' ').replace('\u2019',"'")).split()
def err(a,b):
    a,b=nm(a),nm(b); d=np.arange(len(b)+1)
    for i,x in enumerate(a,1):
        p,d[0]=d[0],i
        for j,y in enumerate(b,1): p,d[j]=d[j],min(d[j]+1,d[j-1]+1,p+(x!=y))
    return d[-1]/max(1,len(a))
hear=lambda w:asr({'raw':librosa.resample(w.astype('f4'),orig_sr=sr,target_sr=16000),'sampling_rate':16000})['text']
def throat(w,semi):  # slower or faster playback moves pitch and throat together, then the tempo is put back
    if semi==0: return w
    r=2**(semi/12); y=librosa.resample(w,orig_sr=sr*r,target_sr=sr) if semi<0 else librosa.resample(w,orig_sr=int(sr*r),target_sr=sr); return librosa.effects.time_stretch(y,rate=1/r*(.93 if semi<-3 else 1))
def take(v,text,mood,spk=None,tries=5):
    a,semi,live=CAST[v]; a=spk or a; T=[]
    for k in range(tries):
        torch.manual_seed(301+k*17); w=m.generate(text,audio_prompt_path=ref(a),exaggeration=float(np.clip(live+(mood-.6)*.35+(0,.12,-.1,.2,-.15,.05,.1,0)[k%8],.25,1.15)),cfg_weight=.35,temperature=.8).squeeze().cpu().numpy().astype('f4')
        w,_=librosa.effects.trim(w,top_db=36); w=w[:28*sr]; sec=len(w)/sr; e=err(text,hear(w))
        if sec>1.4+len(text)*.12 or sec<.18+len(nm(text))*.09: e+=.5
        f,vo,_=librosa.pyin(w,fmin=65,fmax=600,sr=sr,frame_length=1024,hop_length=960); f=f[vo]; T.append((e,min(9,float(np.std(12*np.log2(f/np.median(f))))) if len(f)>4 else 0,w))
        if len([t for t in T if t[0]<=.1])>=(2 if tries<=5 else 3): break
    good=[t for t in T if t[0]<=max(.1,min(t[0] for t in T))]; return max(good,key=lambda t:t[1]*(1 if mood>.45 else -.3)-t[0]*10)[2]
def band(y,lo,hi,n=4): return sosfilt(butter(n,[lo,hi],'band',fs=sr,output='sos'),y)
def room(y,sec,wet,hi=4000,seed=1):
    r=np.random.default_rng(seed); k=r.normal(size=int(sec*sr))*np.exp(-np.arange(int(sec*sr))/(sec*sr/6.5)); k=sosfilt(butter(2,hi,'low',fs=sr,output='sos'),k); k/=np.sqrt((k**2).sum()); y=np.r_[y,np.zeros(int(sec*.7*sr))]; return y+wet*fftconvolve(y,k)[:len(y)]
def loud(y,l):
    y=sosfiltfilt(butter(3,70,'high',fs=sr,output='sos'),y); on=np.abs(y)>.03*np.abs(y).max(); y=y/np.sqrt((y[on]**2).mean()); y=np.tanh(y*.55)/.55; y*=l/np.sqrt((y[on]**2).mean()); pk=np.abs(y).max(); return y if pk<.96 else np.tanh(y/pk*1.5)*.96/np.tanh(1.5)
def radio(y,lo=280,hi=3800,drive=2): y=band(y,lo,hi); return np.tanh(y/np.abs(y).max()*drive)
def shape(y,v):
    if v=='core': low=librosa.effects.pitch_shift(y,sr=sr,n_steps=-5); y=radio(y*.75+np.roll(low,int(.018*sr))*.7)
    elif v=='letter': y=room(radio(y,180,5200,1.4),.25,.25)
    elif v=='army':
        y=radio(y,380,3000,2.5); k=np.zeros(int(.9*sr)); k[0]=1
        for d,g in((.21,.3),(.43,.17),(.71,.08)): k[int(d*sr)]=g
        y=fftconvolve(np.pad(y,(0,int(.8*sr))),k)[:len(y)+int(.8*sr)]
    elif v.endswith('_tape') or v=='interviewer':
        t=np.arange(len(y)); y=np.interp(t+sr*.0011*np.sin(t/sr*2*np.pi*.9)+sr*.00022*np.sin(t/sr*2*np.pi*7),t,y); y=radio(room(y,.35,.3),170,4600,1.6)
    elif v in('ilse','peter','ana','marko'):   # out of the chest of somebody else
        low=librosa.effects.pitch_shift(y,sr=sr,n_steps=-7); y=band(y,160,5200,2)+.22*band(low,70,900,2); y=room(y,.5,.35,2500)
    elif v=='krall': y=room(np.tanh(y/np.abs(y).max()*1.6),.4,.2,2500)
    elif v=='listener': y=room(radio(y,150,4200,1.8),.3,.25)
    elif v in('emil','boytom'): y=room(y,.9,.4,3000)
    elif v=='boy': y=room(y,.8,.3)
    elif v in('soldier','medic'): y=band(y,130,8000,2)
    return y
corpus={}
def words(v):   # the voice's own lines, and where each word is
    if v in corpus: return corpus[v]
    src='letter' if v=='tom' else v; o=[]
    for l in [l for l in ALL if l['voice']==src and '|' not in l['text']]:
        p=f"frag/raw_{l['file']}.wav"
        if not os.path.exists(p): sf.write(p,take(src,l['text'],l['mood'],tries=6),sr)
        w,_=sf.read(p); w=w.astype('f4'); r=asr({'raw':librosa.resample(w,orig_sr=sr,target_sr=16000),'sampling_rate':16000},return_timestamps='word')['chunks']
        o.append((w,[(''.join(nm(c['text'])),c['timestamp'][0],c['timestamp'][1] or len(w)/sr) for c in r]))
    corpus[v]=o; return o
def cut(v,ws):
    for w,c in words(v):
        t=[x[0] for x in c]
        for i in range(len(t)-len(ws)+1):
            if t[i:i+len(ws)]==ws:
                env=np.convolve(np.abs(w),np.ones(240)/240,'same')
                def quiet(at,lo,hi): a=max(0,int((at-lo)*sr)); b=min(len(w),int((at+hi)*sr)); return a+int(np.argmin(env[a:b])) if b>a else int(at*sr)
                a=quiet(c[i][1],.09,.05); b=quiet(c[i+len(ws)-1][2],.05,.12); y=w[a:b].copy(); f=int(.012*sr)
                if len(y)>4*f: y[:f]*=np.linspace(0,1,f); y[-f:]*=np.linspace(1,0,f); return y
def pieces(v,ws):   # the longest runs of words that can be cut out
    o=[]; i=0
    while i<len(ws):
        for n in range(len(ws)-i,0,-1):
            y=cut(v,ws[i:i+n])
            if y is not None: o.append(y); i+=n; break
        else: return None
        if len(o)>3: return None
    return o
def fragment(v,text):
    p=f"frag/{v}_{fnv(text)}.wav"
    if not os.path.exists(p):
        c=pieces(v,nm(text)); y=None
        if c: y=np.concatenate([x for q in c for x in (q,np.zeros(int(.05*sr)))])
        if y is not None and err(text,hear(np.r_[np.zeros(4000),y,np.zeros(4000)]))>.34: print('cut is unclear, recorded:',text,'|',hear(y),flush=True); y=None
        if y is None: y=take('letter' if v=='tom' else v,text,.5,tries=8)
        sf.write(p,loud(y,.15),sr)
    return sf.read(p)[0].astype('f4')
def spliced(v,text,seed):
    r=np.random.default_rng(seed); o=[]
    for i,t in enumerate(text.split('|')):
        y=fragment(v,t.strip()); h=zlib.crc32(t.encode()); q=np.random.default_rng(h)
        gap=int((.05 if t[-1] not in '.!?' else .34)*sr); y=np.r_[np.zeros(int(.03*sr)),y,np.zeros(gap)]
        # every fragment brings the night it was recorded in: hiss, hum or a drip, always the same for the same words
        n=q.normal(size=len(y)); lo=float(q.choice([300,700,1400])); n=band(n,lo,lo*2.6,2); n/=np.sqrt((n**2).mean()); tm=np.arange(len(y))/sr; hum=np.sin(2*np.pi*float(q.choice([50,60,100,118]))*3*tm)
        y=radio(y,float(q.choice([260,330,420])),float(q.choice([2800,3400,4000])),2)*.6 if v=='tom' else y
        o.append(y/np.sqrt((y**2).mean()+1e-9)*.13+n*float(q.choice([.003,.006,.009]))+hum*float(q.choice([0,.003,.005])))
    y=np.concatenate(o); return y if v=='tom' else shape(y,v)
rep=[]; t0=time.time(); print('part',part,sorted(mine),len(L),flush=True)
for l in L:
    v,text,mood=l['voice'],l['text'].replace('SUBLEVEL','Sublevel'),l['mood']
    if v=='tom' or '|' in text: y=spliced(v,text,1); lv=.13
    elif v=='echo':
        d='dan_'+fnv('dan|%.2f|%s'%(mood,text)); p=next((q for q in (f'{out}/{d}.wav',V+d+'.wav') if os.path.exists(q)),None)
        y=sf.read(p)[0].astype('f4') if p else take('dan',text,mood); y=librosa.resample(y,orig_sr=sr,target_sr=sr) ; y=room(band(librosa.effects.pitch_shift(y,sr=sr,n_steps=-.6),140,3600,2),1.1,.55,2600); lv=.12
    elif v=='many':
        Y=[throat(take(v,text,mood,spk=s),q) for s,q in (('5694',-2),('2428',0),('2803',-1),('1320',0),('7976',0),('908',-3),('6295',0))]; n=int(np.median([len(y) for y in Y])); y=np.zeros(n+int(.15*sr)); r=np.random.default_rng(3)
        for w in Y: w=librosa.effects.time_stretch(w,rate=len(w)/n)[:n]; k=int(r.uniform(0,.05)*sr); y[k:k+len(w)]+=w/np.sqrt((w**2).mean())*r.uniform(.7,1)
        y=room(y,1.6,.6,2600); lv=.14
    else:
        p=f"frag/raw_{l['file']}.wav"; y=sf.read(p)[0].astype('f4') if os.path.exists(p) else take(v,text,mood); y=throat(y,CAST[v][1]); y=shape(y,v); lv=.15 if mood<1 else .17
        if v in('ilse','ana','peter'): lv=.12
    y=loud(y,lv); f=int(.008*sr); y[:f]*=np.linspace(0,1,f); y[-f:]*=np.linspace(1,0,f); y=np.r_[np.zeros(int(.02*sr)),y,np.zeros(int(.12*sr))]
    sf.write(f"{out}/{l['file']}.wav",y,sr,subtype='PCM_16'); h=hear(y); e=err(text.replace('|',' '),h); rep.append(dict(file=l['file'],voice=v,err=e,sec=len(y)/sr,text=text,heard=h))
    if e>.25: print('CHECK',l['file'],round(e,2),'|',text,'|',h,flush=True)
json.dump(rep,open(f'{out}/report{part}.json','w')); print('part',part,'done',len(L),'lines',round(time.time()-t0),'s',flush=True)
