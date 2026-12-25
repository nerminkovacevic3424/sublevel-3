import os,sys,json; os.environ.setdefault('HF_HOME','D:/VoiceTools/hf')
import torch,librosa,soundfile as sf,numpy as np
from chatterbox.tts_turbo import ChatterboxTurboTTS as M
from transformers import pipeline
n=M.norm_loudness; M.norm_loudness=lambda s,w,sr,*a,**k:np.asarray(n(s,w,sr,*a,**k),dtype=np.float32)
m=M.from_pretrained(device='cuda'); asr=pipeline('automatic-speech-recognition','openai/whisper-base.en',device=0)
L=["Where... where am I? [gasp] Oh God. My head.","Tom? Tom! Oh my God, you're alive! Where are you?","[gasp] No, no, no. Stay back! Stay away from me!","I can hear it breathing. [sigh] It's right behind the door."]
for s in sys.argv[1:]:
    h=[]
    for i,t in enumerate(L):
        torch.manual_seed(11); w=m.generate(t,audio_prompt_path=f'cast/ref_{s}.wav',temperature=.85).squeeze().cpu().numpy().astype(np.float32); sf.write(f'cast/turbo_{s}_{i}.wav',w,m.sr)
        f,v,_=librosa.pyin(w,fmin=60,fmax=450,sr=m.sr); f=f[v]
        h.append('%.1fs p%.0f sp%.1f %s'%(len(w)/m.sr,np.median(f),np.std(12*np.log2(f/np.median(f))),asr({'raw':librosa.resample(w,orig_sr=m.sr,target_sr=16000),'sampling_rate':16000})['text'][:60]))
    print('turbo',s,h,flush=True)
