# Mixes the door and menu sounds from real recordings (source/, all CC0) into the game: python mix.py
# A door is a handle, a hinge and - when it shuts - the slam, placed where the panel really stops (0.9 s).
import os,sys,numpy as np,soundfile as sf,librosa
from scipy.signal import butter,sosfilt
D=os.path.dirname(os.path.abspath(__file__)); OUT=sys.argv[1] if len(sys.argv)>1 else D+'/../../Horror/My project/Assets/_Project/Audio/Recorded'; SR=44100; C={}
def load(n):
    if n not in C:
        p=next(D+'/source/'+n+e for e in('.wav','.flac','.mp3') if os.path.exists(D+'/source/'+n+e)); y,sr=sf.read(p,always_2d=True); y=y.mean(1); C[n]=librosa.resample(y,orig_sr=sr,target_sr=SR) if sr!=SR else y
    return C[n]
def P(n,at=0.,gain=0.,a=0.,len=9.,pitch=1.,low=0,high=0,fi=.004,fo=.06):
    """gain is the loudest 10 ms in dB, so recordings of any level can be compared"""
    y=load(n)[int(a*SR):int((a+len)*SR)].astype(float)
    if pitch!=1: y=np.interp(np.arange(0,y.size-1,pitch),np.arange(y.size),y)
    if high: y=sosfilt(butter(2,high,'low',fs=SR,output='sos'),y)
    if low: y=sosfilt(butter(2,low,'high',fs=SR,output='sos'),y)
    i,o=min(int(fi*SR),y.size//2),min(int(fo*SR),y.size//2); y[:i]*=np.linspace(0,1,i); y[-o:]*=np.linspace(1,0,o)**1.5
    r=np.sqrt(np.convolve(y**2,np.ones(441)/441,'same')).max(); return int(at*SR),y/max(r,1e-9)*10**(gain/20)
def mix(name,peak,*L,tail=.02):
    n=max(a+y.size for a,y in L)+int(tail*SR); o=np.zeros(n)
    for a,y in L: o[a:a+y.size]+=y
    o=sosfilt(butter(2,45,'high',fs=SR,output='sos'),o); o*=peak/np.abs(o).max(); p=f'{OUT}/{name}.wav'; os.makedirs(os.path.dirname(p),exist_ok=True); sf.write(p,o,SR,subtype='PCM_16')
SHUT=.84
# ---- hinged steel doors, four of each so that neighbours differ
mix('Doors/Hinge_Open',.8,P('qubodup-DoorOpen01',0,0,len=.5),P('0616',.16,-7,.05,1.15,1.02,high=5500,fi=.08,fo=.35))
mix('Doors/Hinge_Open_2',.8,P('1703',0,0,.08,.3,.94),P('3211',.18,-8,.15,1.2,.92,high=5000,fi=.08,fo=.4))
mix('Doors/Hinge_Open_3',.8,P('qubodup-DoorOpen05',0,0,len=.4,pitch=.9),P('3205',.15,-8,.17,1.25,.9,high=5000,fi=.08,fo=.35))
mix('Doors/Hinge_Open_4',.8,P('1702',0,0,.09,.3,.9),P('0616',.2,-7,7.55,1.1,.95,high=5500,fi=.08,fo=.35))
S1=dict(high=4200,fi=.1,fo=.12)
mix('Doors/Hinge_Close',.92,P('0616',.02,-15,5.26,.78,1.02,**S1),P('0223',SHUT,0,.9,.55,.92),P('qubodup-DoorClose04',SHUT,-3,len=.45),P('DoorLock',SHUT+.02,-13))
mix('Doors/Hinge_Close_2',.92,P('3205',.02,-15,1.79,.78,.92,**S1),P('1501',SHUT,0,.165,.5,.9),P('qubodup-DoorClose01',SHUT+.01,-7,.03,.6,.9))
mix('Doors/Hinge_Close_3',.92,P('3211',.02,-16,.6,.78,.9,**S1),P('0223',SHUT,0,1.8,.55,.9),P('qubodup-DoorClose08',SHUT,-2,len=.4,pitch=.9),P('DoorLock',SHUT+.03,-12))
mix('Doors/Hinge_Close_4',.92,P('0616',.02,-15,.3,.78,.95,**S1),P('qubodup-DoorClose04',SHUT,0,len=.5,pitch=.92),P('1339',SHUT,-3,.005,.4,.85),P('qubodup-DoorClose09',SHUT+.015,-9,len=.5))
# ---- locks
mix('Doors/Locked',.62,P('LockedDoorHandleJiggle',0,0,.05,.8,.95),P('metal_interaction2',.02,-9,len=.3,pitch=.9,high=4000))
mix('Doors/Unlock',.62,P('1320',0,-6,2.1,.25),P('UnlockDoor',.24,0,.15,.4,.92),P('metal_interaction1',.27,-10,len=.4,pitch=.8))
# ---- things that slide
mix('Doors/Slide',.75,P('metal_interaction2',0,-6,len=.4,pitch=.8),P('old_elevator_door',.06,-3,.15,2.0,1.05,high=6000,fi=.12,fo=.4),P('1711',.05,-6,3.43,1.9,high=5000,fi=.1,fo=.3),P('qubodup-DoorClose04',1.46,-1,len=.5,pitch=.85,high=2500))
mix('Doors/Grate',.78,P('metal_interaction2',0,-6,len=.4,pitch=.75),P('2355',.05,0,.17,1.56,high=6500,fi=.05,fo=.25),P('qubodup-DoorClose04',1.52,0,len=.5,pitch=.8,high=2800),P('metal_interaction1',1.53,-6,len=.45,pitch=.7))
mix('Doors/Shutter',.82,P('metal_interaction1',0,-4,len=.4,pitch=.75),P('2469',.1,-1,1.02,2.6,high=6500,fi=.12,fo=.3),P('2472',.4,-6,.5,2.2,.9,high=5000,fi=.2,fo=.3),P('qubodup-DoorClose04',2.66,1,len=.5,pitch=.75,high=2500))
mix('Doors/ShutterShort',.82,P('metal_interaction1',0,-4,len=.4,pitch=.75),P('2469',.06,-1,1.3,1.5,1.05,high=6500,fi=.08,fo=.2),P('qubodup-DoorClose04',1.42,1,len=.5,pitch=.75,high=2500))
mix('Doors/BigGate',.8,P('metal_interaction1',0,-3,len=.4,pitch=.65),P('1125',.1,-2,.6,2.9,.9,high=5000,fi=.2,fo=.4),P('2357',.15,-6,.29,.95,.7,high=5000,fi=.1,fo=.3),P('2355',1.35,-7,.17,1.5,.8,high=5000,fi=.2,fo=.4),P('qubodup-DoorClose04',2.9,1,len=.5,pitch=.7,high=2500))
# ---- a body against a steel door
mix('Doors/Bash',.97,P('0224',0,0,5.8,.52,.95),P('0223',.004,-1,.02,.5,.75),P('qubodup-DoorClose04',.002,0,len=.5,pitch=.7),P('metal_interaction2',.03,-9,len=.4,pitch=.65))
# ---- lockers
for i,(o,s,p) in enumerate(((.65,2.87,1.),(5.37,7.39,.95))): mix(f'Doors/Locker_Open_{i+1}',.6,P('metal_button_press2',0,-3,len=.3,pitch=.9),P('0773',.05,0,o,.66,p,fo=.15)); mix(f'Doors/Locker_Close_{i+1}',.75,P('0773',0,-6,s,.5,p,fi=.05,fo=.15),P('qubodup-DoorClose06',.34,0,len=.45,pitch=1.1),P('metal_button_press1',.36,-8,len=.25))
# ---- menus: an old switch in a wall, never a beep
mix('UI/Click',.42,P('0540',0,0,.175,.09,.72,high=4200,fi=.0005,fo=.05),P('qubodup-DoorClose08',0,-5,len=.11,pitch=1.5,high=900,fi=.001,fo=.08))
mix('UI/Hover',.3,P('0540',0,0,1.685,.05,.8,high=2600,fi=.0005,fo=.035))
mix('UI/Back',.38,P('0540',0,0,1.685,.09,.62,high=3600,fi=.0005,fo=.05),P('qubodup-DoorClose08',0,-4,len=.1,pitch=1.25,high=700,fi=.001,fo=.08))
mix('UI/Start',.85,P('3062',0,0,0,.6,.8,high=6000),P('qubodup-DoorClose04',.01,0,len=.6,pitch=.6,high=1800,fo=.3))
mix('UI/Open',.4,P('0540',0,0,.175,.09,.6,high=3200,fi=.0005,fo=.05),P('qubodup-DoorClose08',0,-3,len=.14,pitch=1.1,high=700,fi=.001,fo=.1))
