# Dan's lines (phase 29), and the Core's copies of them. usage: speakdan.py voice part parts outdir
# The acting comes from the frightened performance (T3 follows CREMA-D 1069), the voice from a clean CC0 recording somebody
# donated for voice cloning (S3Gen follows it). No waveshaper: levels are evened out slowly, so nothing sounds squeezed.
import os,sys,json,re,time,copy,zlib; os.environ['HF_HOME']='D:/VoiceTools/hf'
import torch,numpy as np,soundfile as sf,librosa
from scipy.signal import butter,sosfilt,sosfiltfilt,fftconvolve
from scipy.ndimage import minimum_filter1d,uniform_filter1d
from chatterbox.tts import ChatterboxTTS
from transformers import pipeline
who,part,parts,out=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4]; os.makedirs(out,exist_ok=True)
mine=os.environ.get('MIX','.5')
ALL=json.load(open('lines.json',encoding='utf-8-sig'))['lines']; L=[l for l in ALL if l['voice']=='dan']; said={l['text'] for l in L}
L+=[dict(l,file='x_'+l['file']) for l in ALL if l['voice']=='echo' and l['text'] not in said]   # only the Core says these
L=[l for l in L[part::parts] if not os.path.exists(f"{out}/{l['file']}.wav")]
m=ChatterboxTTS.from_pretrained(device='cuda'); sr=m.sr; asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0)
m.prepare_conditionals('fear/ref_1069.wav',.8); fear=m.conds; m.prepare_conditionals(f'aud/ref_{who}.wav',.8); own=m.conds; k=float(mine)
C=copy.copy(own); C.t3=copy.copy(fear.t3); C.t3.speaker_emb=k*fear.t3.speaker_emb+(1-k)*own.t3.speaker_emb; m.conds=C
emb=lambda w:(lambda e:e/np.linalg.norm(e))(m.ve.embeds_from_wavs([librosa.resample(w,orig_sr=sr,target_sr=16000)],sample_rate=16000).mean(0))
me=emb(librosa.load(f'aud/ref_{who}.wav',sr=sr)[0])
nm=lambda s:re.sub(r"[^a-z ]",'',s.lower().replace('-',' ')).split()
def err(a,b):
    a,b=nm(a),nm(b); d=np.arange(len(b)+1)
    for i,x in enumerate(a,1):
        p,d[0]=d[0],i
        for j,y in enumerate(b,1): p,d[j]=d[j],min(d[j]+1,d[j-1]+1,p+(x!=y))
    return d[-1]/max(1,len(a))
def hear(w): return asr({'raw':librosa.resample(np.r_[np.zeros(4000),w,np.zeros(4000)].astype('f4'),orig_sr=sr,target_sr=16000),'sampling_rate':16000})['text']
def loud(y,l):
    y=sosfiltfilt(butter(2,65,'high',fs=sr,output='sos'),y); e=np.sqrt(uniform_filter1d(y**2,int(.25*sr)))+1e-6; ref=np.sqrt((y[e>.1*e.max()]**2).mean()); g=np.clip((ref/np.maximum(e,.12*e.max()))**.35,.6,1.7); y=y*uniform_filter1d(g,int(.12*sr))
    a=np.abs(y); y=y*l/np.sqrt((y[a>.03*a.max()]**2).mean()); need=np.minimum(1,.93/np.maximum(np.abs(y),1e-6)); n=int(.006*sr); return y*uniform_filter1d(minimum_filter1d(need,2*n+1),n)   # looks ahead: turns down, never clips
def room(y,sec,wet,hi=4000,seed=1):
    r=np.random.default_rng(seed); q=r.normal(size=int(sec*sr))*np.exp(-np.arange(int(sec*sr))/(sec*sr/6.5)); q=sosfilt(butter(2,hi,'low',fs=sr,output='sos'),q); q/=np.sqrt((q**2).sum()); y=np.r_[y,np.zeros(int(sec*.7*sr))]; return y+wet*fftconvolve(y,q)[:len(y)]
def band(y,lo,hi,n=2): return sosfilt(butter(n,[lo,hi],'band',fs=sr,output='sos'),y)
rep=[]; t0=time.time(); LIMIT=[1000]; infer=m.t3.inference
def short_infer(**k): k['max_new_tokens']=LIMIT[0]; return infer(**k)
m.t3.inference=short_infer   # 25 tokens a second: a runaway take ends early
for l in L:
    torch.cuda.empty_cache(); text,mood=l['text'],l['mood']; yell=mood>=1.39; LIMIT[0]=int((3+len(text)*.2)*25); short=len(nm(text))<=3; T=[]
    for i in range(8 if yell or short else 6):
        torch.manual_seed(501+i*19+zlib.crc32(text.encode())%997)
        w=m.generate(text,exaggeration=float(np.clip(.45+mood*.38+(0,.1,-.1,.18,-.05,.05,.12,0)[i],.4,1.1)),cfg_weight=(.35,.3,.4,.3,.45,.35,.3,.4)[i],temperature=(.8,.85,.75,.85,.7,.8,.9,.75)[i]).squeeze().cpu().numpy().astype('f4')
        w,_=librosa.effects.trim(w,top_db=38,frame_length=1024,hop_length=128)
        w=w[:int((3+len(text)*.2)*sr)]   # now and then one never stops talking
        if yell:
            iv=librosa.effects.split(w,top_db=28); n=max(1,len(re.findall(r'[A-Za-z]+',text))); end=iv[0][1]
            for a,b in iv[1:n]: end=b if a-end<.35*sr else end
            w=w[iv[0][0]:min(end+int(.06*sr),int(1.8*sr))]
        s=len(w)/sr; h=hear(w); e=0 if yell else err(text,h); e+=.5*(s>1.6+len(text)*.12 or s<.22+len(nm(text))*.09)
        f=librosa.yin(w,fmin=70,fmax=500,sr=sr,frame_length=1024,hop_length=480); r=librosa.feature.rms(y=w,frame_length=1024,hop_length=480)[0]; n=min(len(f),len(r)); f=f[:n][r[:n]>r.max()*.15]; sp=min(8,float(np.std(12*np.log2(f/np.median(f))))) if len(f)>4 else 0
        T.append((e,sp,float(emb(w)@me) if s>.6 else .7,w,h))
        if not yell and len([t for t in T if t[0]<=.05])>=3: break
    ok=[t for t in T if t[0]<=max(.05,min(t[0] for t in T))]; e,sp,same,w,h=max(ok,key=lambda t:t[1]*(.25 if mood>.65 else .1)+t[2]*6)
    y=loud(w,.12 if mood<.7 else .135 if mood<1.15 else .15); f=int(.006*sr); y[:f]*=np.linspace(0,1,f); y[-4*f:]*=np.linspace(1,0,4*f)
    sf.write(f"{out}/{l['file']}.wav",np.r_[np.zeros(int(.02*sr)),y,np.zeros(int(.12*sr))],sr,subtype='PCM_16'); rep.append(dict(file=l['file'],err=e,spread=sp,same=same,sec=len(y)/sr,text=text,heard=h))
    if e>.1: print('CHECK',l['file'],round(e,2),'|',text,'|',h,flush=True)
json.dump(rep,open(f'{out}/report{part}.json','w')); print('part',part,'done',len(L),'lines',round(time.time()-t0),'s; same %.2f spread %.1f'%(np.mean([r['same'] for r in rep]),np.mean([r['spread'] for r in rep])),flush=True)
