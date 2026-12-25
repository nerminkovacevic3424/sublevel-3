from pathlib import Path
import numpy as np
from PIL import Image,ImageDraw
from scipy.ndimage import gaussian_filter
out=Path('Wear');out.mkdir(exist_ok=True)
def create(name,base,n,seed):
 print(name,flush=True)
 rng=np.random.default_rng(seed)
 def noise(k):
  return np.asarray(Image.fromarray(rng.random((k,k),dtype='f')).resize((n,n),Image.Resampling.BICUBIC))
 def sat(z):return np.clip(z,0,1)
 def mask(distance,edge=.04):return sat(.5-distance/edge)
 x,y=np.meshgrid((np.arange(n,dtype='f')/n-.5)*2,2-np.arange(n,dtype='f')/n*2)
 grains=noise(n);fleck=noise(n//4);clumps=noise(89);wick=noise(320);mid=noise(25);wide=noise(8)
 fractal=(mid*.28+clumps*.27+wick*.18+fleck*.14+grains*.13-.5)
 col=np.zeros((n,n,3),'f')+np.array(base,'f')
 def mix(rgb,a):col[:]+= (np.array(rgb,'f')-col)*sat(a)[:,:,None]
 if name=='army' or name=='web':
  cam=noise(14)+.52*noise(38)+.21*noise(97)+.08*noise(285)
  mix([59,56,37],mask(cam-.74));mix([42,47,34],mask(cam-.52));mix([135,122,87],mask(1.16-cam));mix([51,55,37],mask(noise(46)+noise(110)*.28-.32))
 if name=='rubber':mix([89,71,50],mask(y-.081+fractal*.35))
 uv=np.arange(n,dtype='f')
 cloth=(np.sin(uv*2.85)[None,:]*np.cos(uv[:,None]*2.9)+np.sin((x+y)*n*1.81))*.032
 folds=np.sin(108*y+np.sin(30*x+mid*4)+wide*18+mid*2.5)*.032
 wear=(.875+grains*.21+fractal*.71+cloth+folds)
 col*=wear[:,:,None]
 mud=sat((.57-y+fractal*.72)*2.4)+sat((fractal-.061)*3.5)
 mix([41,31,21],mud*.88)
 mix([123,102,75],sat((fractal-.134)*7)*sat(1.15-y))
 mix([14,12,11],sat((.295-mid-fractal*.86)*2.7))
 if name in ('rust','navy','army','web','armor','canvas','reflect'):
  a=np.zeros_like(x)
  targets={1:[(-.09,1.35,.081,.19),(-.18,1.29,.05,.085),(.15,.63,.062,.092),(.49,1.32,.083,.048),(-.11,.43,.042,.084)],2:[(.123,1.455,.12,.11),(-.047,1.41,.051,.105),(-.34,1.42,.087,.08),(-.12,.72,.082,.13),(.13,.37,.061,.065)],3:[(-.16,1.3,.076,.16),(.015,1.18,.068,.099),(.41,1.30,.065,.081),(-.102,.578,.068,.123),(.148,.813,.049,.055)]}[seed]
  im=Image.new('L',(n,n),0);draw=ImageDraw.Draw(im)
  def dot(xx,yy,r,sy,c):
   u=(xx+1)*n/2;v=(2-yy)*n/2;t=max(.5,r*n/2)
   draw.ellipse((u-t,v-t*sy,u+t,v+t*sy),fill=c)
  for X,Y,w,h in targets:
   a=np.maximum(a,sat(1.43-np.hypot((x-X)/w,(y-Y)/h)+fractal*4+(clumps-.5)*.7))
   for j in range(114):
    q=X+rng.normal(0,w);t=Y+rng.normal(0,h*.74)
    dot(q,t,.00065+.009*rng.random()**5,1+rng.random()*1.3,int(rng.integers(105,255)))
   for j in range(11):
    q=X+rng.normal(0,w*.58);t=Y+rng.normal(0,h*.36);l=int(rng.uniform(27,174));r=rng.uniform(.0007,.0046)
    for k in range(l):
     q+=rng.normal(0,.00021);t-=.0015
     dot(q,t,r*(1-.63*k/l),1.22,int(240-63*k/l))
    dot(q,t,r*1.3,1.5,221)
  drops=np.asarray(im).astype('f')/255
  film=np.maximum(a,drops)
  bleed=gaussian_filter(film,n/235)
  mix([39,12,9],sat(bleed*1.84+fractal*bleed*2))
  blend=sat(film*1.42+bleed*.4)
  blood=np.stack([89+fractal*120+wide*14,12+fleck*5,10+wick*7],axis=-1)
  mix(blood,blend)
  mix([43,6,5],film*sat((wide+clumps*.54-.62)*2.32))
 else:film=np.zeros_like(x)
 patina=grains*.26+cloth*1.9+fractal*.48+clumps*.066+film*.17+folds
 dy,dx=np.gradient(patina)
 normal=np.stack([-dx*1.44,dy*1.44,np.ones_like(x)],axis=-1)
 normal/=np.linalg.norm(normal,axis=-1)[:,:,None]
 def dump(k,p):Image.fromarray(np.uint8(np.clip(p,0,255))).save(out/(name+k+'.png'),compress_level=2)
 gloss=sat(.19+grains*.11+film*.44-mud*.112)
 dump('',np.dstack([col,gloss*255]));dump('_n',(normal+1)*127.5)
for m,c,res,i in [('rust',[173,83,42],2048,1),('navy',[55,75,101],2048,2),('army',[93,101,69],2048,3),('armor',[40,47,55],1024,2),('web',[63,67,47],1024,3),('canvas',[83,59,45],1024,1),('reflect',[209,193,134],1024,1),('rubber',[43,39,37],1024,1)]:create(m,c,res,i)

