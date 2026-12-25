import glob,librosa,numpy as np,sys
B="D:/HorrorShooter/Horror/My project/Assets/_Project/Audio/"
def m(p):
    y,sr=librosa.load(p,sr=None); w=int(.05*sr); r=np.sqrt(np.convolve(y**2,np.ones(w)/w,'same')); f=librosa.feature.spectral_flatness(y=y)[0]
    S=np.abs(librosa.stft(y))**2; fr=librosa.fft_frequencies(sr=sr)
    return 20*np.log10(np.percentile(r,95)+1e-6),20*np.log10(np.percentile(r,10)+1e-6),np.median(f),S[fr>2000].sum()/S.sum()
for v in ['dan','tom','core','army','narrator']:
    a=np.array([m(p) for p in glob.glob(B+f'Voice/{v}_*.wav')]); print('%-10s loud %.0f dB  floor %.0f dB flat %.3f high %.2f'%(v,*a.mean(0)), 'worst floor %.0f'%a[:,1].max())
for p in ['Radio_On','Radio_Off','Radio_Wrong','Forest_Wind','Dan_Pant_1','Dan_Pant_2','Dan_Pant_3','Dan_Pant_4']:
    print('%-12s loud %.0f dB floor %.0f dB flat %.3f high %.2f'%(p,*m(B+f'Recorded/Horror/{p}.wav')))
