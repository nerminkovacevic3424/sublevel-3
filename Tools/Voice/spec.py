import sys,glob,numpy as np,soundfile as sf
def m(p):
    y,sr=sf.read(p); y=y if y.ndim==1 else y.mean(1); n=2048; F=np.array([np.abs(np.fft.rfft(y[i:i+n]*np.hanning(n)))**2 for i in range(0,max(1,len(y)-n),n//2) ]); e=F.sum(1); on=F[e>e.max()*.001].mean(0) if len(F) else F; f=np.fft.rfftfreq(n,1/sr)
    b=lambda a,c:10*np.log10(on[(f>=a)&(f<c)].mean()+1e-12)
    env=np.sqrt(np.convolve(y**2,np.ones(sr//50)/(sr//50),'same')); fl=20*np.log10(np.percentile(env,5)/env.max()+1e-9)
    rms=np.sqrt((y[np.abs(y)>.03*np.abs(y).max()]**2).mean()); return [sr,b(100,300),b(300,1000),b(1000,3000),b(3000,6000),b(6000,8000),b(8000,11000),fl,20*np.log10(np.abs(y).max()/rms)]
for g in sys.argv[1:]:
    if not glob.glob(g): print("none",g); continue
    r=np.array([m(p) for p in sorted(glob.glob(g))[:40]]).mean(0); k=r[2]; print(g[-34:],int(r[0]),'low %.0f mid 0 hi %.0f %.0f %.0f %.0f floor %.0f crest %.1f'%(r[1]-k,r[3]-k,r[4]-k,r[5]-k,r[6]-k,r[7],r[8]))
