import soundfile as sf, librosa, numpy as np
y,sr=librosa.load('out/ref_tom.wav',sr=None); r=2**(2.2/12)   # a different man: between Dan and Tom, smaller and harder
z=librosa.effects.time_stretch(librosa.resample(y,orig_sr=sr*r,target_sr=sr),rate=1/r*1.06); sf.write('out/ref_army.wav',z/np.abs(z).max()*.8,sr)
