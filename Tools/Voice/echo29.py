# The Core's copies of Dan's lines: his new recordings, further away and a little lower. usage: echo29.py outdir
import sys,json,os; sys.argv=['x','ClassicWizard','0','1',sys.argv[1]]
import numpy as np,soundfile as sf,librosa
src=open('speakdan.py',encoding='utf-8').read(); sr=24000
from scipy.signal import butter,sosfilt,sosfiltfilt,fftconvolve
from scipy.ndimage import minimum_filter1d,uniform_filter1d
a,b=src.index('def loud('),src.index('rep=[]; t0='); exec(src[a:b]); out=sys.argv[4]; L=json.load(open('lines.json',encoding='utf-8-sig'))['lines']; D={l['text']:l for l in L if l['voice']=='dan'}; miss=[]
for l in L:
    if l['voice']!='echo': continue
    d=D.get(l['text']); p=f"{out}/{d['file']}.wav" if d else f"{out}/x_{l['file']}.wav"
    if not os.path.exists(p): miss.append((l['file'],l['text'])); continue
    y,_=sf.read(p); y=loud(room(band(librosa.effects.pitch_shift(y,sr=sr,n_steps=-.6),130,5200),.8,.28,2600),.13); f=192; y[:f]*=np.linspace(0,1,f); y[-f:]*=np.linspace(1,0,f); sf.write(f"{out}/{l['file']}.wav",y,sr,subtype='PCM_16')
print('missing',miss)
