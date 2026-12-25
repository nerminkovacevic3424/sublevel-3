# Independent check of the finished files: words, loudness, hiss between words, liveliness.
import json,sys,os,re; os.environ['HF_HOME']='D:/VoiceTools/hf'
import librosa,numpy as np,soundfile as sf
from transformers import pipeline
from concurrent.futures import ThreadPoolExecutor
d=sys.argv[1]; L=[l for l in json.load(open('lines.json',encoding='utf-8-sig'))['lines'] if os.path.exists(f"{d}/{l['file']}.wav")]
import torch; asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0 if len(sys.argv)>2 else 'cpu')
nm=lambda s:re.sub(r'[^a-z ]','',s.lower().replace('-',' ')).split()
def err(a,b):
    a,b=nm(a),nm(b); D=np.arange(len(b)+1)
    for i,x in enumerate(a,1):
        p,D[0]=D[0],i
        for j,y in enumerate(b,1): p,D[j]=D[j],min(D[j]+1,D[j-1]+1,p+(x!=y))
    return D[-1]/max(1,len(a))
R={}
for l in L:
    y,sr=sf.read(f"{d}/{l['file']}.wav"); y=y.astype('f4'); h=asr({'raw':librosa.resample(y,orig_sr=sr,target_sr=16000),'sampling_rate':16000})['text']
    e=err(l['text'],h); r=librosa.feature.rms(y=y,frame_length=1024,hop_length=256)[0]; db=20*np.log10(r+1e-9); R.setdefault(l['voice'],[]).append((e,20*np.log10(np.sqrt((y**2).mean())),np.percentile(db,5),np.abs(y).max(),len(y)/sr))
    if e>.2 and l['mood']<1.39: print('CHECK',l['file'],round(e,2),'|',l['text'],'|',h)
for v,r in R.items(): print(v,len(r),'err %.3f rms %.1f dB floor %.0f dB peak %.2f sec %.1f'%tuple(np.mean(r,0)),'loudest/softest %.1f/%.1f'%(max(x[1] for x in r),min(x[1] for x in r)))
