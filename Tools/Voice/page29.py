# One page to compare voices for Dan: the same four lines by each man.
import base64,io,json,numpy as np,soundfile as sf
src=open('speakdan.py',encoding='utf-8').read(); sr=24000
from scipy.signal import butter,sosfilt,sosfiltfilt,fftconvolve
from scipy.ndimage import minimum_filter1d,uniform_filter1d
a,b=src.index('def loud('),src.index('def room('); exec(src[a:b])
T=["I should be dead. I don't... I don't have a scratch.","No. No, why did it stop? Why did it stop? Tom!","You're cold. You've been here for days. Oh, Tom.","The guard's hut. By the gate. All right."]
h='<!DOCTYPE html><meta charset="utf-8"><title>Voices for Dan</title><style>body{background:#121314;color:#ddd;font:16px/1.5 system-ui;max-width:900px;margin:30px auto;padding:0 16px}h2{margin:28px 0 6px;color:#e0b070}table{width:100%}td{padding:4px}audio{width:320px;height:34px}</style><h1>Voices for Dan</h1><p>A is in the game now. If you like another one more, tell Claude its letter.</p>'
for c,(n,d) in zip('ABCDEF',(('ClassicWizard','in the game'),('Allen','deeper'),('Nick','a bit rougher'),('MrHat','very expressive'),('Lake','higher, younger'),('Lucas','calmer'))):
    h+=f'<h2>{c} <small>({d})</small></h2><table>'
    for i,t in enumerate(T):
        y=loud(sf.read(f'aud/{n}_mix_{i}.wav')[0],.13); o=io.BytesIO(); sf.write(o,y,sr,format='MP3'); h+=f'<tr><td>{t}<td><audio controls preload="none" src="data:audio/mpeg;base64,{base64.b64encode(o.getvalue()).decode()}"></audio>'
    h+='</table>'
open('D:/HorrorShooter/VoiceSamples/Dan_new.html','w',encoding='utf-8').write(h); print(len(h)//1024,'KB')
