# An original little tune (E minor, 3/4), hummed: a buzzing throat behind closed lips, with breath, wavering pitch and slides between notes.
import numpy as np,soundfile as sf,sys
from scipy.signal import butter,sosfilt,fftconvolve
sr=24000; OUT=sys.argv[1]
T=[(64,1.5),(67,.5),(66,1),(64,2),(59,1),(64,1.5),(67,.5),(71,1),(69,3),(67,1.5),(66,.5),(64,1),(62,2),(59,1),(60,1),(62,1),(59,1),(64,3)]
def hum(shift,beat,seed,breathy=.05,wob=.18,lips=(260,900),slow=0,notes=T):
    r=np.random.default_rng(seed); f=[];a=[]
    for i,(n,d) in enumerate(notes):
        k=int(d*beat*sr*(1+r.normal()*.03)); f+=[np.full(k,n+shift+r.normal()*.12)]; e=np.ones(k); q=int(.07*sr); e[:q]=np.linspace(.35,1,q); e[-q*2:]*=np.linspace(1,.35,2*q)
        if i in(4,8,13): p=int(.3*sr); e[-p:]*=np.linspace(1,0,p); f+=[np.full(int(.45*sr),n+shift)]; e=np.r_[e,np.zeros(int(.45*sr))]
        a+=[e]
    f=np.concatenate(f); a=np.concatenate(a); w=np.hanning(int(.11*sr)); w/=w.sum(); f=np.convolve(np.pad(f,(len(w)//2,len(w)-len(w)//2-1),'edge'),w,'valid'); a=np.convolve(a,w[::3]/w[::3].sum(),'same')
    t=np.arange(len(f))/sr; drift=np.convolve(r.normal(size=len(f)//400+2),np.ones(9)/9,'same'); drift=np.interp(t*sr/400,np.arange(len(drift)),drift)
    f=f+wob*np.sin(2*np.pi*(5.1*t+.3*np.sin(t)))*np.clip(np.sin(t*1.7)+.4,0,1)+.35*drift; hz=440*2**((f-69)/12); ph=np.cumsum(hz)/sr*2*np.pi; y=np.zeros(len(f))
    for h in range(1,14):
        g=1/h**1.15/(1+(hz*h/lips[0])**2)**.55+.12*np.exp(-((hz*h-lips[1])/260)**2); y+=g*np.sin(h*ph+.2*h*drift)
    n=sosfilt(butter(2,[500,2600],'band',fs=sr,output='sos'),r.normal(size=len(f))); y=y*(1+.12*drift)*a+breathy*n*a
    return y
def save(n,y,room=.25,sec=.6,l=.1):
    r=np.random.default_rng(7); k=r.normal(size=int(sec*sr))*np.exp(-np.arange(int(sec*sr))/(sec*sr/6)); k=sosfilt(butter(2,2500,'low',fs=sr,output='sos'),k); k/=np.sqrt((k**2).sum()); y=np.r_[y,np.zeros(int(sec*.6*sr))]; y=y+room*fftconvolve(y,k)[:len(y)]
    y*=l/np.sqrt((y[np.abs(y)>.05*np.abs(y).max()]**2).mean()); f=int(.05*sr); y[:f]*=np.linspace(0,1,f); y[-f:]*=np.linspace(1,0,f); sf.write(f'{OUT}/hum_{n}.wav',np.clip(y,-.95,.95),sr,subtype='PCM_16'); print(n,round(len(y)/sr,1),'s')
save('dan',hum(-14,.62,1),.18)
save('child',hum(5,.7,2,.04,.1,(520,1500)),.5,1.4)
save('soldier',hum(-16,.72,3,.06,.12),.15)
save('own',hum(-14.6,.8,4,.08),.8,2,.09)
save('dan_short',np.r_[hum(-14,.62,1,notes=T[:7]),np.zeros(100)],.12)
