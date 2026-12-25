import os,json,re; os.environ['HF_HOME']='D:/VoiceTools/hf'
import librosa,numpy as np
from transformers import pipeline
a=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0); n=lambda s:re.sub(r"[^a-z ]",'',s.lower().replace('-',' ')).split()
bad=0;N=0
for l in json.load(open('lines.json',encoding='utf-8-sig'))['lines']:
    if l['voice'] not in('dan','echo') or l['mood']>1.39: continue
    y,_=librosa.load(f"dan29p/{l['file']}.wav",sr=16000); h=a({'raw':np.r_[np.zeros(3000),y].astype('f4'),'sampling_rate':16000})['text']; x,z=n(l['text']),n(h); N+=1
    if sorted(x)!=sorted(z): bad+=1; print(l['file'],l['text'],'|',h)
print(N,'heard,',bad,'differ')
