# Which donated voices are American-sounding men, clean and lively? Facts only: accent guess, pitch, spread, what is said.
import os,glob,re,json; os.environ['HF_HOME']='D:/VoiceTools/hf'
import numpy as np,librosa,torch
from transformers import pipeline
ac=pipeline('audio-classification','dima806/english_accents_classification',device=0); asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0)
o=[]
for p in sorted(glob.glob('donated/*.wav')):
    try: y,sr=librosa.load(p,sr=16000)
    except Exception as e: print(p,e); continue
    y,_=librosa.effects.trim(y,top_db=35); f=librosa.yin(y,fmin=65,fmax=400,sr=sr,frame_length=1024,hop_length=320); r=librosa.feature.rms(y=y,frame_length=1024,hop_length=320)[0]; n=min(len(f),len(r)); f=f[:n][r[:n]>r.max()*.15]; med=float(np.median(f)) if len(f) else 0
    if not 75<med<165: continue
    a={x['label']:x['score'] for x in ac({'raw':y,'sampling_rate':sr})}; us=a.get('us',0)
    t=asr({'raw':y,'sampling_rate':sr})['text']
    o.append(dict(n=os.path.basename(p)[:-13],us=round(us,2),top=max(a,key=a.get),pitch=round(med),spread=round(float(np.std(12*np.log2(f/med))),1),text=t[:110]))
o.sort(key=lambda d:-d['us']); json.dump(o,open('meta/pick.json','w'))
for d in o[:60]: print(d)
print(len(o))
