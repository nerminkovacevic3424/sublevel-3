# Dan being hit: real cries (emopreben, CC0) at the level of his speech
import sys,glob,numpy as np,soundfile as sf,librosa
from scipy.signal import butter,sosfiltfilt
sr=24000
for f,t in zip(('dan_10e39acb','dan_830e5cd7','dan_cbfe59c9','dan_5d9d1ebc','dan_38ec1334'),(1,6,2,3,5)):
    y,_=librosa.load(glob.glob(f'cries/*Track {t} *')[0],sr=sr); y,_=librosa.effects.trim(y,top_db=32); y=sosfiltfilt(butter(2,70,'high',fs=sr,output='sos'),y); y*=.55/np.abs(y).max(); y[:96]*=np.linspace(0,1,96); q=int(.08*sr); y[-q:]*=np.linspace(1,0,q); sf.write(f'{sys.argv[1]}/{f}.wav',np.r_[np.zeros(240),y,np.zeros(1920)],sr,subtype='PCM_16'); print(f,round(len(y)/sr,2))
