import os; os.environ.setdefault('HF_HOME','D:/VoiceTools/hf')
import torch, soundfile as sf, librosa, numpy as np
from chatterbox.tts import ChatterboxTTS
m=ChatterboxTTS.from_pretrained(device='cuda')
txt="My name is on the board by the gate, next to my brother's. We have worked this mine for eleven years. I know every tunnel, and every sound it makes at night. When the lamps go out, you stand still, and you listen."
torch.manual_seed(3); a=m.generate(txt,exaggeration=0.35,cfg_weight=0.6,temperature=0.6).squeeze().cpu().numpy()
for name,semi in [('dan',-4),('tom',-6.5),('old',-8)]:
    # slower playback lowers pitch and formants together, then the tempo is put back
    r=2**(semi/12); y=librosa.resample(a,orig_sr=m.sr*r,target_sr=m.sr); y=librosa.effects.time_stretch(y,rate=1/ r*0.97)
    y=y/np.abs(y).max()*0.8; sf.write(f'out/ref_{name}.wav',y,m.sr)
tests={'dan':[("Hello? Is anybody there? Oh God. Oh God, please.",0.9,0.3),("Tom? Tom, it's me. Where are you? I can't see anything down here.",0.7,0.4),("No, no, no. Stay back! Stay away from me!",1.2,0.3)],
 'tom':[("Daniel. It's me. It's Tom. I'm down here, little brother. Come and get me.",0.5,0.5)],
 'old':[("I'm alive. Please tell me somebody else is.",0.8,0.35)]}
for n,ls in tests.items():
    for i,(t,e,c) in enumerate(ls):
        torch.manual_seed(5+i); w=m.generate(t,audio_prompt_path=f'out/ref_{n}.wav',exaggeration=e,cfg_weight=c,temperature=0.8)
        sf.write(f'out/v_{n}{i}.wav',w.squeeze().cpu().numpy(),m.sr)
