# Records every line of lines.json with the frightened American voices. usage: speak2.py part parts outdir [dan]
import os,sys,json,re,time,zlib; os.environ['HF_HOME']='D:/VoiceTools/hf'
import torch,soundfile as sf,librosa,numpy as np,glob
from scipy.signal import butter,sosfilt,sosfiltfilt,fftconvolve
from chatterbox.tts import ChatterboxTTS
from transformers import pipeline
part,parts,out=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3]; dan=sys.argv[4] if len(sys.argv)>4 else '1069'
CAST={'dan':dan,'tom':'6930','core':'6930','narrator':'3752','army':'1272','hale':'251'}
os.makedirs(out,exist_ok=True); L=json.load(open('lines.json',encoding='utf-8-sig'))['lines'][part::parts]
L=[l for l in L if not os.path.exists(f"{out}/{l['file']}.wav")]
def ref(a):
    p=f'fear/ref_{a}.wav'
    if not os.path.exists(p):
        o=[]
        for f in sorted(glob.glob(f'libri/{a}/*.wav'))[:7]:
            y,sr=librosa.load(f,sr=24000); y=sosfiltfilt(butter(4,75,'high',fs=sr,output='sos'),y); y,_=librosa.effects.trim(y,top_db=30)
            y[:240]*=np.linspace(0,1,240); y[-240:]*=np.linspace(1,0,240); y*=.08/np.sqrt((y**2).mean()); o+=[y,np.zeros(int(.12*sr))]
        sf.write(p,np.clip(np.concatenate(o),-1,1).astype('f4'),24000)
    return p
refs={v:ref(a) for v,a in CAST.items()}
m=ChatterboxTTS.from_pretrained(device='cuda'); sr=m.sr
asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0)
nm=lambda s:re.sub(r'[^a-z ]','',s.lower().replace('-',' ')).split()
def err(a,b):
    a,b=nm(a),nm(b); d=np.arange(len(b)+1)
    for i,x in enumerate(a,1):
        p,d[0]=d[0],i
        for j,y in enumerate(b,1): p,d[j]=d[j],min(d[j]+1,d[j-1]+1,p+(x!=y))
    return d[-1]/max(1,len(a))
def band(y,lo,hi): return sosfilt(butter(4,[lo,hi],'band',fs=sr,output='sos'),y)
def shape(y,v):
    if v in('tom','core'):
        if v=='core': low=librosa.effects.pitch_shift(y,sr=sr,n_steps=-5); y=y*.75+np.roll(low,int(.018*sr))*.7
        y=band(y,280,3800); y=np.tanh(y/np.abs(y).max()*2)
    if v=='army':
        y=band(y,380,3000); y=np.tanh(y/np.abs(y).max()*2.5); k=np.zeros(int(.9*sr)); k[0]=1
        for d,g in((.21,.3),(.43,.17),(.71,.08)): k[int(d*sr)]=g
        y=fftconvolve(np.pad(y,(0,int(.8*sr))),k)[:len(y)+int(.8*sr)]
    return y
def loud(y,l):   # evens out quiet words, then the level
    y=sosfiltfilt(butter(3,70,'high',fs=sr,output='sos'),y); on=np.abs(y)>.03*np.abs(y).max(); y=y/np.sqrt((y[on]**2).mean()); y=np.tanh(y*.55)/.55; y*=l/np.sqrt((y[on]**2).mean()); pk=np.abs(y).max(); return y if pk<.96 else np.tanh(y/pk*1.5)*.96/np.tanh(1.5)
B='D:/HorrorShooter/Horror/My project/Assets/_Project/Audio/Recorded/Source/Horror/Breath_Scared_%s.wav'
def breath(h,sec):
    y,_=librosa.load(B%['02','06','10','13'][h%4],sr=sr); y=y[:int(sec*sr)]; f=int(.35*sr); y[-f:]*=np.linspace(1,0,f); return loud(y,.05)
rep=[]; t0=time.time()
for l in L:
    v,text,mood=l['voice'],l['text'].replace('SUBLEVEL','Sublevel'),l['mood']; yell=mood>=1.39; h=zlib.crc32(l['file'].encode()); T=[]
    for k in range(6 if yell else 5):
        torch.manual_seed(101+k*17)
        if v=='dan': ex=(.65,.9,.75,.6,1.0)[k%5]+(.15 if mood>=1 else 0); cfg=(.35,.3,.3,.45,.3)[k%5]; te=(.8,.9,.85,.8,.85)[k%5]
        else: ex={'tom':.75,'core':.8,'narrator':.6,'army':.7,'hale':.7}[v]+(0,.15,-.1,.1,-.15)[k%5]; cfg=.35; te=.8
        w=m.generate(text,audio_prompt_path=refs[v],exaggeration=ex,cfg_weight=cfg,temperature=te).squeeze().cpu().numpy().astype('f4'); w,_=librosa.effects.trim(w,top_db=36)
        if yell:   # only the first cry: what follows is made up
            iv=librosa.effects.split(w,top_db=28); n=max(1,len(re.findall(r'[A-Za-z]+',text))); end=iv[0][1]
            for a,b in iv[1:n]: end=b if a-end<.35*sr else end
            w=w[iv[0][0]:min(end+int(.05*sr),int(1.8*sr))]
        w=w[:28*sr]; sec=len(w)/sr
        f,vo,_=librosa.pyin(w,fmin=65,fmax=600,sr=sr,frame_length=1024,hop_length=960); f=f[vo]; sp=float(np.std(12*np.log2(f/np.median(f)))) if len(f)>4 else 0; pi=float(np.median(f)) if len(f) else 0
        heard=asr({'raw':librosa.resample(w,orig_sr=sr,target_sr=16000),'sampling_rate':16000})['text']; e=0 if yell else err(text,heard)
        if sec>1.6+len(text)*.11 or sec<.25: e+=.5
        T.append((e,sp,pi,w,heard,sec))
        if len([t for t in T if t[0]<=.1])>=3: break
    # among the takes that say the words, the liveliest; wild jumps (over 9) are usually faults
    good=[t for t in T if t[0]<=max(.1,min(t[0] for t in T))]
    e,sp,pi,w,heard,sec=max(good,key=lambda t:(min(t[1],9)-(3 if t[1]>9 else 0))+(t[2]/60 if yell else 0)-t[0]*10)
    y=shape(w,v); f=int(.008*sr); y[:f]*=np.linspace(0,1,f); y[-f:]*=np.linspace(1,0,f); y=loud(y,.17 if mood>=1 else .15)
    if v=='dan' and .75<=mood<1.35 and len(text)>12:   # a real frightened breath before or after some of the lines
        if h%3==0: y=np.r_[breath(h>>4,.8),y]
        elif h%3==1: y=np.r_[y,breath(h>>4,1.2)]
    y=np.r_[np.zeros(int(.02*sr)),y,np.zeros(int(.12*sr))]
    sf.write(f"{out}/{l['file']}.wav",y,sr,subtype='PCM_16'); rep.append(dict(file=l['file'],voice=v,err=e,spread=sp,pitch=pi,sec=sec,text=text,heard=heard))
    if e>.2: print('CHECK',l['file'],round(e,2),'|',text,'|',heard,flush=True)
json.dump(rep,open(f'{out}/report{part}.json','w')); print('part',part,len(L),'lines',round(time.time()-t0),'s',flush=True)
for v in CAST:
    r=[x for x in rep if x['voice']==v]
    if r: print(v,'err %.3f spread %.1f pitch %.0f'%tuple(np.mean([x[k] for x in r]) for k in('err','spread','pitch')),flush=True)
