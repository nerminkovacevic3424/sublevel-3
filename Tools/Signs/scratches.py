"""The count on the wall of the cell, scratched in with a spoon: colour with holes, and a normal map. python scratches.py"""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
OUT='D:/HorrorShooter/Horror/My project/Assets/_Project/Art/Textures/Signs/'; W,H=2048,1024; r=np.random.default_rng(17)
G={'M':[[(0,1),(.04,0),(.5,.62),(.96,0),(1,1)]],'O':[[(.5,0),(.12,.2),(0,.55),(.2,.93),(.55,1),(.92,.8),(1,.4),(.8,.08),(.46,.02)]],'R':[[(0,1),(.02,0)],[(0,.02),(.72,.06),(.9,.27),(.66,.5),(.03,.52)],[(.34,.52),(1,1)]],
   'N':[[(0,1),(.03,0)],[(.03,0),(.95,1)],[(.95,1),(1,0)]],'I':[[(.5,0),(.5,1)]],'G':[[(.95,.17),(.55,0),(.12,.2),(0,.6),(.25,.95),(.7,1),(.97,.78),(.96,.55),(.55,.56)]],'H':[[(0,0),(.03,1)],[(1,0),(.97,1)],[(.02,.5),(.98,.47)]],'T':[[(0,.03),(1,0)],[(.52,.02),(.48,1)]]}
groove=Image.new('L',(W,H)); dg=ImageDraw.Draw(groove); thin=Image.new('L',(W,H)); dt=ImageDraw.Draw(thin)
def stroke(pts,w):
    """The same line gone over several times, never quite in the same place."""
    for k in range(r.integers(4,7)):
        q=[(x+r.normal(0,3.2),y+r.normal(0,3.2)) for x,y in pts]; over=r.uniform(-.02,.09)
        (x0,y0),(x1,y1)=q[-2],q[-1]; q[-1]=(x1+(x1-x0)*over,y1+(y1-y0)*over); line=[]
        for (a,b),(c,d) in zip(q,q[1:]):
            n=max(2,int(np.hypot(c-a,d-b)/9)); t=np.linspace(0,1,n); line+=list(zip(a+(c-a)*t+r.normal(0,.9,n),b+(d-b)*t+r.normal(0,.9,n)))
        for i,(a,b) in enumerate(zip(line,line[1:])):
            u=i/len(line); ww=w*(.35+.65*np.sin(np.pi*min(1,.12+u*.95))**.5)*r.uniform(.75,1.15)*(1 if k<3 else .45); (dg if k<3 else dt).line([a,b],fill=255 if k<3 else 170,width=max(2,int(ww)))
def word(t,x,y,h):
    for c in t:
        w=h*(.2 if c=='I' else .8 if c=='M' else .6); tilt=r.uniform(-.07,.07); s=r.uniform(.93,1.07); dy=r.uniform(-9,9)
        for g in G[c]: stroke([(x+u*w+(.5-v)*h*tilt,y+dy+v*h*s) for u,v in g],h*.036)
        x+=w+h*.2
    return x
def tally(n,x,y,h):
    for i in range(n):
        if i%5==4: stroke([(x-4*h*.24-h*.12,y+h*.82),(x-h*.02,y+h*.2)],h*.04); x+=h*.3
        else: stroke([(x+r.normal(0,4),y+r.uniform(-8,8)),(x+r.normal(0,7),y+h+r.uniform(-10,14))],h*.04); x+=h*.24
for t,n,y in (('MORNING',4,90),('NOON',1,410),('NIGHT',7,720)): word(t,110,y,190); tally(n,1370,y-10,215)
for _ in range(34):                                                     # where the spoon slipped
    x,y=r.uniform(60,W-160),r.uniform(40,H-60); a=r.uniform(-.5,.5)+(np.pi/2 if r.random()<.5 else 0); l=r.uniform(30,130); dt.line([(x,y),(x+l*np.cos(a),y+l*np.sin(a))],fill=int(r.uniform(50,120)),width=2)
B=lambda im,k:np.asarray(im.filter(ImageFilter.GaussianBlur(k)),float)/255
rough=np.asarray(Image.fromarray((r.random((H//3+1,W//3+1))*255).astype('u1')).resize((W,H),Image.BICUBIC),float)/255
core=np.clip((np.maximum(B(groove,1.2),.75*B(thin,.8))-.28-.25*(rough-.5))/.3,0,1); wide=np.clip((B(groove,4.5)+.5*B(thin,2.5)-.16-.55*(rough-.5))/.3,0,1); dust=np.clip(B(groove,13)*1.5,0,1)*(.4+.6*rough)
down=np.roll(dust,16,0)
col=np.zeros((H,W,3))+np.array((.80,.77,.70)); col*=(1-.2*(rough-.5))[...,None]                 # broken edge: bare, pale plaster
col=col*(1-core[...,None])+np.array((.10,.085,.075))*(.8+.5*rough)[...,None]*core[...,None]
a=np.maximum(core*.97,np.maximum(wide*.85,down*.22))
h=-1.0*B(Image.fromarray((core*255).astype('u1')),1.6)-.35*B(Image.fromarray((wide*255).astype('u1')),2)+.12*rough*wide
dx=(np.roll(h,-1,1)-np.roll(h,1,1))*3.2; dy=(np.roll(h,1,0)-np.roll(h,-1,0))*3.2; l=np.sqrt(dx*dx+dy*dy+1)
Image.fromarray((np.clip(np.dstack([col,a]),0,1)*255).astype('u1'),'RGBA').save(OUT+'Scratches.png')
Image.fromarray(((np.dstack([-dx/l,-dy/l,1/l])*.5+.5)*255).astype('u1')).save(OUT+'Scratches_N.png')
im=Image.new('RGBA',(W,H),(165,158,142,255)); im.alpha_composite(Image.open(OUT+'Scratches.png')); im.convert('RGB').resize((1280,640)).save('C:/Users/User/AppData/Local/Temp/claude/s/096607224938/scratchpad/p28/scr.png')
