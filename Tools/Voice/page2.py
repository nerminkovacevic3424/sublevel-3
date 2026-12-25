import soundfile as sf,numpy as np,base64,io,json,librosa
from scipy.signal import butter,sosfiltfilt
R=json.load(open('fear/base_1069.json')); SR=24000
def load(f):
    y,_=librosa.load(f,sr=SR); return y
def dress(y,l=.1):
    y=sosfiltfilt(butter(3,70,'high',fs=SR,output='sos'),y); y=y/np.sqrt((y**2).mean()); y=np.tanh(y*.5)/.5; y*=l/np.sqrt((y**2).mean()); return y*min(1,.97/np.abs(y).max())
B='D:/HorrorShooter/Horror/My project/Assets/_Project/Audio/Recorded/Source/Horror/Breath_Scared_%s.wav'
br=[dress(load(B%n)[:int(1.5*SR)],.035)*np.r_[np.ones(int(1.2*SR)),np.linspace(1,0,SR)][:len(load(B%n)[:int(1.5*SR)])] for n in ['02','06','10','13']]
h='''<!DOCTYPE html><meta charset=utf-8><title>Dan's voice - scared</title><style>body{font:17px system-ui;background:#111;color:#ddd;max-width:640px;margin:40px auto;padding:0 20px}h1{font-size:24px}section{margin:18px 0;padding:14px 18px;background:#1c1c1c;border-radius:8px}h2{margin:0 0 8px;font-size:19px}audio{width:100%}p{color:#aaa}</style><h1>Dan, frightened: which voice?</h1><p>American speakers, recorded while acting terrified. The same four lines each time: alone in the forest, hearing Tom, being attacked, hiding behind a door.</p>'''
for n,a in zip('ABCDEF',['1069','1086','1044','251','1023','1059']):
    o=[br[0]]
    for i in range(4):
        r=min((r for r in R if r['a']==a and r['i']==i),key=lambda r:(r['err']>.12,-r['spread'])); o+=[dress(load(r['p'])),np.zeros(int(.25*SR)),br[i],np.zeros(int(.2*SR))]
    y=np.concatenate(o).astype('f4'); b=io.BytesIO(); sf.write(b,y,SR,format='MP3')
    h+=f'<section><h2>Voice {n}</h2><audio controls src="data:audio/mpeg;base64,{base64.b64encode(b.getvalue()).decode()}"></audio></section>'; print(n,a,round(len(y)/SR,1),'s')
open('D:/HorrorShooter/VoiceSamples/Dan_scared.html','w',encoding='utf-8').write(h); print(len(h)//1024,'KB')
