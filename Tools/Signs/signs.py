"""Enamel plates for the rooms. python signs.py   (first, in Unity: HorrorGame.EditorTools.SignPlates.List)"""
import numpy as np, zlib
from PIL import Image, ImageDraw, ImageFont, ImageFilter
P='D:/HorrorShooter/Horror/My project/'; OUT=P+'Assets/_Project/Art/Textures/Signs/'; F=P+'Assets/_Project/Art/Fonts/BarlowCondensed-SemiBold.ttf'
KIND={'white':((214,209,192),(28,27,25)),'yellow':((205,160,38),(24,22,18)),'red':((146,30,24),(226,218,200)),'blue':((30,62,104),(222,220,208)),'green':((26,92,58),(222,226,210)),'wood':((92,66,42),(206,190,152))}
def noise(r,w,h,k):
    a=np.asarray(Image.fromarray((r.random((max(2,h//k+2),max(2,w//k+2)))*255).astype('u1')).resize((w,h),Image.BICUBIC),float)/255; return (a-a.mean())/(a.std()+1e-6)
for line in open(P+'Temp/signs.txt',encoding='utf-8-sig'):
    key,kind,size,text=line.rstrip('\n').split('|'); size=int(size); r=np.random.default_rng(zlib.crc32(key.encode()))
    # "ROOM  -  WHAT": the room large, the rest under it
    rows=[]
    for row in text.split('\\n'): rows+= [' '.join(x.split()) for x in row.split('  -  ',1)] if '  -  ' in row else [' '.join(row.split())]
    bunk=text.isdigit() or text in ('VERA','ILYA','TOM','RUTH'); px=88 if bunk else max(26,int(min(size,56)*2.5)); sizes=[px]+[int(px*(.62 if len(rows)>1 else 1))]*(len(rows)-1)
    if kind=='wood' or text.startswith('MERIDIAN'): sizes=[px]*len(rows)
    fonts=[ImageFont.truetype(F,max(20,s)) for s in sizes]
    wide=lambda t,f:sum(f.getlength(c) for c in t)+(len(t)-1)*f.size*.05
    pad=int(px*(.36 if bunk else .55))+14; gap=int(px*.18); hs=[int(f.size*.74) for f in fonts]
    W=int(max(wide(t,f) for t,f in zip(rows,fonts)))+2*pad+30; H=sum(hs)+gap*(len(rows)-1)+2*pad; W+=-W%4; H+=-H%4
    bg,ink=KIND[kind]; im=Image.new('RGB',(W,H),bg); d=ImageDraw.Draw(im)
    if kind!='wood': d.rounded_rectangle((7,7,W-8,H-8),9,outline=ink,width=4)
    y=pad
    for t,f,h in zip(rows,fonts,hs):
        x=(W-wide(t,f))/2
        for c in t: d.text((x,y+h),c,font=f,fill=ink,anchor='ls'); x+=f.getlength(c)+f.size*.05
        y+=h+gap
    a=np.asarray(im,float)/255; Y,X=np.mgrid[0:H,0:W]
    edge=np.minimum(np.minimum(X,W-1-X),np.minimum(Y,H-1-Y)).astype(float)
    corner=np.min([np.hypot(X-cx,Y-cy) for cx in(12,W-12) for cy in((12,H-12) if H>120 else (H/2,))],0)
    n1,n2,n3=noise(r,W,H,26),noise(r,W,H,7),noise(r,W,H,2)
    if kind=='wood':
        g=noise(r,W//24+4,H,3); g=np.asarray(Image.fromarray(((g-g.min())/np.ptp(g)*255).astype('u1')).resize((W,H),Image.BICUBIC),float)/255
        a*=(.72+.5*g)[...,None]; a*=(.95+.05*n3)[...,None]; a=np.where((edge<3)[...,None],a*.5,a)
    else:
        dirt=np.clip(.10+.07*n1+.05*n2+.22*np.exp(-edge/16),0,.6)[...,None]; a=a*(1-dirt)+np.array((.19,.15,.11))*dirt
        runs=noise(r,W,8,5)[4]; run=np.clip(runs-1.1,0,1)[None,:]*np.clip(Y/H,0,1)*.35; a=a*(1-run[...,None])+np.array((.25,.13,.07))*run[...,None]
        chip=(1.25*np.exp(-corner/15)+.85*np.exp(-edge/5)+.24*n1+.24*n2+.05*n3)
        rim=np.clip((chip-.72)/.12,0,1)[...,None]; core=np.clip((chip-.95)/.1,0,1)[...,None]
        a=a*(1-rim*.75)+np.array((.36,.18,.09))*rim*.75; a=a*(1-core)+np.array((.16,.09,.06))*(1+.3*n3[...,None])*core
        a*=(1+.015*n3)[...,None]
    Image.fromarray((np.clip(a,0,1)*255).astype('u1')).save(OUT+key+'.png')
