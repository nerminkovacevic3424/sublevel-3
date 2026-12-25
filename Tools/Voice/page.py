import soundfile as sf,numpy as np,base64,io,librosa
C=[('A','turbo_p259','turbo'),('B','turbo_p227','turbo'),('C','turbo_p274','turbo'),('D','base_p227','base')]
h='''<!DOCTYPE html><meta charset=utf-8><title>Dan's voice</title><style>body{font:17px system-ui;background:#111;color:#ddd;max-width:640px;margin:40px auto;padding:0 20px}h1{font-size:24px}section{margin:22px 0;padding:14px 18px;background:#1c1c1c;border-radius:8px}h2{margin:0 0 8px;font-size:19px}audio{width:100%}p{color:#aaa}</style><h1>Which voice should Dan have?</h1><p>The same four lines each time: waking up, hearing Tom, being attacked, hiding.</p>'''
def add(t,fs):
    global h; o=[]
    for f in fs:
        y,sr=sf.read(f); y=y/np.sqrt((y**2).mean())*.09; o+=[np.clip(y,-1,1),np.zeros(int(.6*sr))]
    b=io.BytesIO(); sf.write(b,np.concatenate(o),sr,format='MP3'); h+=f'<section><h2>{t}</h2><audio controls src="data:audio/mpeg;base64,{base64.b64encode(b.getvalue()).decode()}"></audio></section>'
for n,p,_ in C: add('Voice '+n,[f'cast/{p}_{i}.wav' for i in range(4)])
add('For comparison: the old Dan',['out/v_dan0.wav','out/v_dan1.wav','out/v_dan2.wav'])
open('D:/HorrorShooter/VoiceSamples/Dan.html','w',encoding='utf-8').write(h); print(len(h)//1024,'KB')
