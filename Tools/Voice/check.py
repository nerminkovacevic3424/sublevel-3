import sys,glob,os
os.environ.setdefault('HF_HOME','D:/VoiceTools/hf')
import librosa,numpy as np
from transformers import pipeline
asr=pipeline('automatic-speech-recognition',model='openai/whisper-base.en',device=0)
for f in sorted(sum((glob.glob(a) for a in sys.argv[1:]),[])):
    y,sr=librosa.load(f,sr=16000); f0,v,_=librosa.pyin(y,fmin=60,fmax=500,sr=sr)
    f0=f0[~np.isnan(f0)]
    print(os.path.basename(f),f'{len(y)/sr:.1f}s f0 med {np.median(f0) if len(f0) else 0:.0f} p10 {np.percentile(f0,10) if len(f0) else 0:.0f} p90 {np.percentile(f0,90) if len(f0) else 0:.0f} |',asr({'raw':y,'sampling_rate':sr})['text'])
