import os,json,sys,glob; os.environ['HF_HOME']='D:/VoiceTools/hf'
import torch,librosa,soundfile as sf,numpy as np,re
from scipy.signal import butter,sosfiltfilt
from transformers import pipeline
kind,ids=sys.argv[1],sys.argv[2:]; os.makedirs('fear',exist_ok=True)
def gate(y,sr):   # steady room noise out, softly
    S=librosa.stft(y,n_fft=1024,hop_length=256); m=np.abs(S); e=m.sum(0); n=m[:,e<=np.percentile(e,8)].mean(1,keepdims=True)
    g=np.clip((m-1.6*n)/(m+1e-9),.08,1); g=librosa.decompose.nn_filter(g,aggregate=np.median,k=5,width=3) if False else g
    return librosa.istft(S*g,hop_length=256,length=len(y))
def ref(a):
    p=f'fear/ref_{a}.wav'
    if not os.path.exists(p):
        o=[];d='crema' if os.path.isdir(f'crema/{a}') else 'libri'
        for f in sorted(glob.glob(f'{d}/{a}/*.wav'))[:6]:
            y,sr=librosa.load(f,sr=24000); y=y/np.abs(y).max()*.7; y=sosfiltfilt(butter(4,75,'high',fs=sr,output='sos'),y); y=gate(y,sr) if d=='crema' else y
            y,_=librosa.effects.trim(y,top_db=30); y[:240]*=np.linspace(0,1,240); y[-240:]*=np.linspace(1,0,240); y*=.08/np.sqrt((y**2).mean()); o+=[y,np.zeros(int(.12*sr))]
        sf.write(p,np.clip(np.concatenate(o),-1,1).astype('f4'),24000)
    return p
L=json.load(open('fear_lines.json'))
if kind=='base':
    from chatterbox.tts import ChatterboxTTS as M; m=M.from_pretrained(device='cuda')
    gen=lambda t,r,k:m.generate(t['base'],audio_prompt_path=r,exaggeration=[.75,.95,.6,1.1][k],cfg_weight=[.3,.3,.45,.25][k],temperature=[.8,.9,.85,.9][k])
else:
    from chatterbox.tts_turbo import ChatterboxTurboTTS as M; n=M.norm_loudness; M.norm_loudness=lambda s,w,sr,*a,**k:np.asarray(n(s,w,sr,*a,**k),dtype=np.float32); m=M.from_pretrained(device='cuda')
    gen=lambda t,r,k:m.generate(t['turbo'],audio_prompt_path=r,temperature=[.8,.95,1.0,1.1][k])
asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device='cpu')
nm=lambda s:re.sub(r'[^a-z ]','',re.sub(r'\[.*?\]','',s.lower()).replace('-',' ')).split()
def err(a,b):
    a,b=nm(a),nm(b); d=np.arange(len(b)+1)
    for i,x in enumerate(a,1):
        p,d[0]=d[0],i
        for j,y in enumerate(b,1): p,d[j]=d[j],min(d[j]+1,d[j-1]+1,p+(x!=y))
    return d[-1]/max(1,len(a))
out=[]
for a in ids:
    r=ref(a)
    for i,t in enumerate(L):
        for k in range(3):
            torch.manual_seed(31+k*13+i); w=gen(t,r,k).squeeze().cpu().numpy().astype('f4'); w,_=librosa.effects.trim(w,top_db=36)
            f,v,_=librosa.pyin(w,fmin=70,fmax=550,sr=m.sr,frame_length=1024,hop_length=960); f=f[v]
            h=asr({'raw':librosa.resample(w,orig_sr=m.sr,target_sr=16000),'sampling_rate':16000})['text']; p=f'fear/{kind}_{a}_{i}_{k}.wav'; sf.write(p,w,m.sr)
            out.append(dict(p=p,a=a,i=i,k=k,err=float(err(t['turbo'],h)),pitch=float(np.median(f)),spread=float(np.std(12*np.log2(f/np.median(f)))),sec=len(w)/m.sr))
    print(kind,a,'done',flush=True)
json.dump(out,open(f'fear/{kind}_{ids[0]}.json','w'))
