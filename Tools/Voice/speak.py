# Records the lines of lines.json that have no file yet. usage: speak.py part parts outdir
import os,sys,json,re,time; os.environ.setdefault('HF_HOME','D:/VoiceTools/hf')
import torch, soundfile as sf, librosa, numpy as np
from scipy.signal import butter,sosfilt,fftconvolve
from chatterbox.tts import ChatterboxTTS
from transformers import pipeline
part,parts,out=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3]
lines=[l for l in json.load(open('lines.json',encoding='utf-8-sig'))['lines'] if not os.path.exists(f"{out}/{l['file']}.wav")]
lines=lines[part::parts]; os.makedirs(out,exist_ok=True)
m=ChatterboxTTS.from_pretrained(device='cuda'); sr=m.sr
asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0)
REF={'dan':'ref_dan','tom':'ref_tom','core':'ref_tom','narrator':'ref_old','army':'ref_army'}
norm=lambda s:re.sub(r'[^a-z ]','',s.lower().replace('-',' ')).split()
def err(a,b):
    a,b=norm(a),norm(b); d=np.arange(len(b)+1)
    for i,x in enumerate(a,1):
        p,d[0]=d[0],i
        for j,y in enumerate(b,1): p,d[j]=d[j],min(d[j]+1,d[j-1]+1,p+(x!=y))
    return d[-1]/max(1,len(a))
def band(y,lo,hi): return sosfilt(butter(4,[lo,hi],'band',fs=sr,output='sos'),y)
def shape(y,v):
    if v in('tom','core'):
        if v=='core':
            low=librosa.effects.pitch_shift(y,sr=sr,n_steps=-5); y=y*.75+np.roll(low,int(.018*sr))*.7
        y=band(y,320,3300); y=np.tanh(y/np.abs(y).max()*2.6)*.6
        n=band(np.random.default_rng(1).normal(size=len(y)),500,3500); y=y+n/np.abs(n).max()*.05
    if v=='army':
        y=band(y,380,2800); y=np.tanh(y/np.abs(y).max()*3)*.6; k=np.zeros(int(.9*sr)); k[0]=1
        for d,g in((.21,.35),(.43,.2),(.71,.1)): k[int(d*sr)]=g
        y=fftconvolve(np.pad(y,(0,int(.8*sr))),k)[:len(y)+int(.8*sr)]
    return y
bad=0
for l in lines:
    best=None; gasp=l['mood']>=1.39
    text=l['text'].replace('SUBLEVEL','Sublevel')
    for take in range(4):
        torch.manual_seed(11+take*7)
        cfg=0.3 if l['mood']>=0.8 else 0.4
        w=m.generate(text,audio_prompt_path=f"out/{REF[l['voice']]}.wav",exaggeration=l['mood'],cfg_weight=cfg,temperature=0.8).squeeze().cpu().numpy()
        w,_=librosa.effects.trim(w,top_db=38)
        heard=asr({'raw':librosa.resample(w,orig_sr=sr,target_sr=16000),'sampling_rate':16000})['text']
        e=0 if gasp else err(text,heard)
        if len(w)/sr>2.5+len(text)*0.13: e+=.5   # rambles on
        if best is None or e<best[0]: best=(e,w,heard)
        if e<=0.08: break
    e,w,heard=best
    if e>0.25: bad+=1; print('CHECK',l['file'],round(e,2),'|',text,'|',heard,flush=True)
    y=shape(w,l['voice']); f=int(.01*sr); y[:f]*=np.linspace(0,1,f); y[-f:]*=np.linspace(1,0,f)
    y=np.pad(y,(int(.03*sr),int(.12*sr)))
    rms=np.sqrt(np.mean(y[np.abs(y)>.01*np.abs(y).max()]**2)); y=y*(0.13/rms); pk=np.abs(y).max(); y=y if pk<.95 else np.tanh(y/pk*1.6)*.95/np.tanh(1.6)
    sf.write(f"{out}/{l['file']}.wav",y,sr,subtype='PCM_16')
print('done part',part,len(lines),'lines',bad,'to check',flush=True)
