import glob,json,librosa,numpy as np
for d in sorted(glob.glob('vctk/*/')):
    try: meta=json.load(open(d+'meta.json'))
    except: continue
    f0=[];sn=[];rate=[]
    for n,t in meta['text'].items():
        y,sr=librosa.load(d+n+'.wav',sr=24000); y2,_=librosa.effects.trim(y,top_db=35); f,v,_=librosa.pyin(y2,fmin=60,fmax=300,sr=sr); f0.append(f[v]); r=librosa.feature.rms(y=y)[0]; sn.append(20*np.log10(np.percentile(r,95)/(np.percentile(r,3)+1e-7))); rate.append(len(t.split())/(len(y2)/sr))
    f=np.concatenate(f0); print(d,meta['age'],meta['gender'],meta['accent'],'pitch %.0f spread %.1f st  snr %.0f  words/s %.1f'%(np.median(f),np.std(12*np.log2(f/np.median(f))),np.mean(sn),np.mean(rate)))
