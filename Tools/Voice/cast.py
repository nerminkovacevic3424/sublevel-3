import os,json,sys; os.environ.setdefault('HF_HOME','D:/VoiceTools/hf'); os.environ['TORCH_HOME']='D:/VoiceTools/hf/torch'
import torch,torchaudio,librosa,soundfile as sf,numpy as np
from scipy.signal import butter,sosfiltfilt
from transformers import pipeline
kind=sys.argv[1]; os.makedirs('cast',exist_ok=True)
SPK=['p226','p227','p243','p256','p258','p259','p273','p274']
def ref(s):
    p=f'cast/ref_{s}.wav'
    if not os.path.exists(p):
        o=[]
        for n in sorted(json.load(open(f'vctk/{s}/meta.json'))['text']):
            y,sr=librosa.load(f'vctk/{s}/{n}.wav',sr=24000); y,_=librosa.effects.trim(y,top_db=32); y=sosfiltfilt(butter(4,70,'high',fs=sr,output='sos'),y); f=240; y[:f]*=np.linspace(0,1,f); y[-f:]*=np.linspace(1,0,f); o+=[y,np.zeros(int(.28*sr))]
            if sum(map(len,o))/sr>14: break
        y=np.concatenate(o); sf.write(p,y/np.abs(y).max()*.8,24000)
    return p
L=[("Where... where am I? Oh God. My head.",.8),("Tom? Tom! Oh my God, you're alive! Where are you?",.9),("No, no, no. Stay back! Stay away from me!",1.0),("I can hear it breathing. It's right behind the door.",.7)]
if kind=='base':
    from chatterbox.tts import ChatterboxTTS as M
    gen=lambda m,t,e,r:m.generate(t,audio_prompt_path=r,exaggeration=e,cfg_weight=.35,temperature=.8)
else:
    from chatterbox.tts_turbo import ChatterboxTurboTTS as M
    gen=lambda m,t,e,r:m.generate(t,audio_prompt_path=r,temperature=.8)
m=M.from_pretrained(device='cuda'); sq=torchaudio.pipelines.SQUIM_SUBJECTIVE.get_model().cuda().eval()
clean=torch.tensor(librosa.load('vctk/p226/03.wav',sr=16000)[0])[None].cuda()
def mos(w,sr):
    x=torch.tensor(librosa.resample(w,orig_sr=sr,target_sr=16000))[None].cuda().float()
    with torch.no_grad(): return float(sq(x,clean))
asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0)
def stats(w,sr):
    f,v,_=librosa.pyin(w,fmin=60,fmax=450,sr=sr,frame_length=1024); f=f[v]; return np.median(f),np.std(12*np.log2(f/np.median(f)))
if kind=='base':
    for s in ['ref_dan']: 
        for i,(t,e) in enumerate(L):
            torch.manual_seed(11); w=gen(m,t,e,'out/ref_dan.wav').squeeze().cpu().numpy(); print('OLD',i,'mos %.2f pitch %.0f spread %.1f'%(mos(w,m.sr),*stats(w,m.sr)),flush=True)
for s in SPK:
    r=ref(s); a=[]; h=[]
    for i,(t,e) in enumerate(L):
        torch.manual_seed(11); w=gen(m,t,e,r).squeeze().cpu().numpy(); sf.write(f'cast/{kind}_{s}_{i}.wav',w,m.sr); a.append((mos(w,m.sr),*stats(w,m.sr),len(w)/m.sr)); h.append(asr({'raw':librosa.resample(w,orig_sr=m.sr,target_sr=16000),'sampling_rate':16000})['text'][:40])
    print(kind,s,'mos %.2f pitch %.0f spread %.1f len %.1f'%tuple(np.mean(a,0)),[round(x[0],1) for x in a],h,flush=True)
