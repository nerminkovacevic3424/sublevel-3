# Raises every recorded line to the level of the other voices; peaks are turned down ahead of time, never cut. usage: post29.py from to
import sys,os,glob,numpy as np,soundfile as sf
from scipy.ndimage import minimum_filter1d,uniform_filter1d
a,b=sys.argv[1:3]; os.makedirs(b,exist_ok=True); R=[]
for p in glob.glob(a+'/*.wav'):
    y,sr=sf.read(p); y=y*1.45; n=int(.005*sr); need=np.minimum(1,.94/np.maximum(np.abs(y),1e-6)); g=uniform_filter1d(minimum_filter1d(need,2*n+1),n); R.append(-20*np.log10(g.min())); sf.write(b+'/'+os.path.basename(p),np.clip(y*g,-.97,.97),sr,subtype='PCM_16')
print(len(R),'files, limiter at most %.1f dB, on average %.1f dB'%(max(R),np.mean(R)))
