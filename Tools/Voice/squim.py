import os,sys,glob; os.environ['TORCH_HOME']='D:/VoiceTools/hf/torch'
import torch,librosa,numpy as np,torchaudio
from torchaudio.pipelines import SQUIM_OBJECTIVE as O, SQUIM_SUBJECTIVE as S
o=O.get_model().cuda().eval(); s=S.get_model().cuda().eval(); L=lambda p:torch.tensor(librosa.load(p,sr=16000)[0]*1.)[None].float().cuda()
nmr=L('donated/ClassicWizard_enhanced.wav')
for g in sys.argv[1:]:
    r=[]
    for p in sorted(glob.glob(g))[:24]:
        y=L(p); y=y/y.abs().max()*.7
        if y.shape[1]<16000: continue
        with torch.no_grad(): a=[float(x) for x in o(y)]; r.append(a+[float(s(y,nmr))])
    if r: print(g[-30:],len(r),'SI-SDR %.1f PESQ %.2f STOI %.3f MOS %.2f'%tuple(np.mean(r,0)),flush=True)
