import json,numpy as np,soundfile as sf,sys,pathlib
from scipy.signal import resample_poly
for key in sys.argv[1:]:
 j=json.load(open(key+'.json',encoding='utf8'))
 x,s=sf.read(j['file']); x=resample_poly(x.mean(axis=1),24000,s);s=24000
 sf.write(key+'low.wav',resample_poly(x,1,2),12000)
 r=np.sqrt(np.mean(x[:len(x)//240*240].reshape(-1,240)**2,axis=1))
 cuts=[0]
 for i,line in enumerate(j['lines'][:-1]):
  pos=int((line['end']+j['lines'][i+1]['start'])*50)
  p=np.arange(pos-72,pos+72)
  c=int(p[np.argmin(np.convolve(r,np.ones(23)/23,'same')[p]+abs(p-pos)*.00003)])
  if max(r[c-7:c+7])>.009:print('check',key,i,c)
  cuts.append(c)
 cuts.append(len(r))
 if key=="film":cuts[15]=7160
 out=pathlib.Path('Audio/Rescue');out.mkdir(parents=True,exist_ok=True)
 for i,(a,b) in enumerate(zip(cuts,cuts[1:])):
  v=np.where(r[a:b]>min(.003,max(r[a:b])*.06))[0]+a
  if not len(v):print('missing',key,i);continue
  y=x[max(a,v[0]-12)*240:min(b,v[-1]+22)*240].copy()
  y*=min(.92/max(abs(y)),.108/np.sqrt(np.mean(y*y)))
  y[:240]*=np.linspace(0,1,240);y[-720:]*=np.linspace(1,0,720)
  sf.write(out/(key+str(i)+'.wav'),y,s)
 print(key,cuts)

