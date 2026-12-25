import os,time
os.environ.setdefault('HF_HOME','D:/VoiceTools/hf')
import torch, soundfile as sf
from chatterbox.tts import ChatterboxTTS
t=time.time(); m=ChatterboxTTS.from_pretrained(device='cuda'); print('loaded',time.time()-t, m.sr)
for i,(txt,ex,cfg,temp) in enumerate([
 ("Hello? Is... is anybody there? Oh God. Oh God, please.",0.9,0.3,0.9),
 ("Tom? Tom, it's me. Where are you? I can't see anything down here.",0.7,0.4,0.8),
 ("No, no, no. Stay back! Stay away from me!",1.2,0.3,0.9)]):
    torch.manual_seed(7+i); w=m.generate(txt,exaggeration=ex,cfg_weight=cfg,temperature=temp)
    a=w.squeeze().cpu().numpy(); sf.write(f'out/try{i}.wav',a,m.sr); print(i,len(a)/m.sr,'s',time.time()-t)
