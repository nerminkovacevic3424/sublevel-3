import os,glob,json; os.environ['HF_HOME']='D:/VoiceTools/hf'
import librosa,numpy as np
from transformers import pipeline
p=pipeline('audio-classification','dima806/english_accents_classification',device=0)
def acc(fs):
    s={}
    for f in fs:
        y,_=librosa.load(f,sr=16000)
        for r in p(y[:16000*10],top_k=5): s[r['label']]=s.get(r['label'],0)+r['score']/len(fs)
    return {k:round(v,2) for k,v in sorted(s.items(),key=lambda x:-x[1])[:3]}
for s in ['p226','p227','p259','p274']: print('check',s,acc(sorted(glob.glob(f'vctk/{s}/0*.wav'))[:5]))
o=[]
for d in glob.glob('libri/*/'):
    fs=sorted(glob.glob(d+'*.wav')); F=[];sp=[];n=0
    for f in fs[:6]:
        y,sr=librosa.load(f,sr=16000); n+=len(y)/sr; a,v,_=librosa.pyin(y,fmin=60,fmax=420,sr=sr,frame_length=1024,hop_length=320); F.append(a[v])
    F=np.concatenate(F); o.append((np.std(12*np.log2(F/np.median(F))),np.median(F),n,os.path.basename(d[:-1]),acc(fs[:6])))
for x in sorted(o,reverse=True): print('%s spread %.1f pitch %.0f %.0fs %s'%(x[3],x[0],x[1],x[2],x[4]))
