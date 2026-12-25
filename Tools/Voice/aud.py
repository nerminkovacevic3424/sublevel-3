# Audition: the acting (rhythm, melody) from a frightened performance, the voice itself from a clean donated recording. usage: aud.py part parts
import os,sys,re,json; os.environ['HF_HOME']='D:/VoiceTools/hf'
import torch,numpy as np,soundfile as sf,librosa
from chatterbox.tts import ChatterboxTTS
from transformers import pipeline
W=['Nick','Lake','ClassicWizard','Lucas','Allen','edd4','efeb','MrHat','Narrum','30c5']
T=[("I should be dead. I don't... I don't have a scratch.",.8),("No. No, why did it stop? Why did it stop? Tom!",1.1),("You're cold. You've been here for days. Oh, Tom. You've been here the whole time.",1.),("The guard's hut. By the gate. All right.",.6)]
m=ChatterboxTTS.from_pretrained(device='cuda'); sr=m.sr; asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0)
m.prepare_conditionals('fear/ref_1069.wav',.8); fear=m.conds; F={}
nm=lambda s:re.sub(r"[^a-z ]",'',s.lower()).split()
def err(a,b):
    a,b=nm(a),nm(b); d=np.arange(len(b)+1)
    for i,x in enumerate(a,1):
        p,d[0]=d[0],i
        for j,y in enumerate(b,1): p,d[j]=d[j],min(d[j]+1,d[j-1]+1,p+(x!=y))
    return d[-1]/max(1,len(a))
import copy; emb=lambda w:m.ve.embeds_from_wavs([librosa.resample(w,orig_sr=sr,target_sr=16000)],sample_rate=16000).mean(0)
rep=[]
for n in W:
    p=f'aud/ref_{n}.wav'; y,_=librosa.load(f'donated/{n}_enhanced.wav',sr=sr); y,_=librosa.effects.trim(y,top_db=35); y*=.08/np.sqrt((y**2).mean()); sf.write(p,np.clip(y,-1,1),sr)
    m.prepare_conditionals(p,.8); own=m.conds; own_e=emb(y); own_e/=np.linalg.norm(own_e)
    for mode in('own','mix'):
        for i,(t,mood) in enumerate(T):
            c=copy.copy(own)
            if mode=='mix': c.t3=copy.copy(fear.t3); c.t3.speaker_emb=.5*fear.t3.speaker_emb+.5*own.t3.speaker_emb
            m.conds=c; torch.manual_seed(7+i); w=m.generate(t,exaggeration=.55+mood*.3,cfg_weight=.35,temperature=.8).squeeze().cpu().numpy().astype('f4'); w,_=librosa.effects.trim(w,top_db=38)
            f=librosa.yin(w,fmin=70,fmax=450,sr=sr,frame_length=1024,hop_length=480); r=librosa.feature.rms(y=w,frame_length=1024,hop_length=480)[0]; k=min(len(f),len(r)); f=f[:k][r[:k]>r.max()*.15]
            e=emb(w); rep.append(dict(n=n,mode=mode,i=i,err=round(err(t,asr({'raw':librosa.resample(w,orig_sr=sr,target_sr=16000),'sampling_rate':16000})['text']),2),sec=round(len(w)/sr,1),pitch=float(np.median(f)),spread=float(np.std(12*np.log2(f/np.median(f)))),same=float(e@own_e/np.linalg.norm(e))))
            sf.write(f'aud/{n}_{mode}_{i}.wav',w/np.abs(w).max()*.8,sr)
    for mode in('own','mix'):
        R=[r for r in rep if r['n']==n and r['mode']==mode]; print(n,mode,'err %.2f pitch %.0f spread %.1f same %.2f'%tuple(np.mean([r[k] for r in R]) for k in('err','pitch','spread','same')),flush=True)
json.dump(rep,open('aud/rep.json','w'))
