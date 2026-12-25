"""The patient file of bed 17: the form on the clipboard and the cover of the folder. python file17.py"""
import numpy as np, re
from PIL import Image, ImageDraw, ImageFont, ImageFilter
src=open('D:/HorrorShooter/Tools/Notes/pages.py',encoding='utf-8').read(); exec(src.split("save(paper(")[0])   # its paper
r=np.random.default_rng(1987); W,H=720,1000
f=lambda n,s:ImageFont.truetype(F+n+'.ttf',s)
import glob
bar=(glob.glob(P+'Art/Fonts/Barlow*SemiBold*.ttf')+glob.glob(P+'Art/Fonts/Barlow*.ttf'))[0]; B=lambda s:ImageFont.truetype(bar,s)
def stamp(im,text,at,turn,size,ink):
    t=Image.new('L',(620,150)); d=ImageDraw.Draw(t); q=B(size); w=d.textlength(text,font=q); d.text((310,75),text,font=q,fill=255,anchor='mm'); d.rounded_rectangle((310-w/2-18,75-size*.75,310+w/2+18,75+size*.75),8,outline=255,width=5)
    a=np.asarray(t,float)*np.clip(.62+.33*noise(r,620,150,5),0,.9); im.paste(ink,at,Image.fromarray(a.astype('u1')).rotate(turn,Image.BICUBIC,expand=True))
im=Image.fromarray((paper(W,H,17,False)[...,:3]*255).astype('u1')); d=ImageDraw.Draw(im); K=(38,36,34); I=(22,32,92); hand=f('PatrickHand-Regular',44)
d.text((50,92),'MERIDIAN INSTITUTE',font=B(40),fill=K); d.text((50,140),'HARROW  -  PATIENT FILE',font=B(26),fill=K); d.line((50,182,W-50,182),fill=K,width=4)
px,py,pw,ph=488,206,178,226                                             # the photograph: a small boy, overexposed
Y,X=np.mgrid[0:ph,0:pw].astype(float); g=.62+.05*noise(r,pw,ph,40); cx=pw/2
el=lambda x,y,a,b:np.clip((1-np.hypot((X-x)/a,(Y-y)/b))*7+.5,0,1)
for m,v in ((el(cx,ph+18,82,84),.27),(el(cx,ph-62,21,34),.68),(el(cx,86,52,58),.16),(el(cx,106,43,54),.76)): g=g*(1-m)+v*m
fr=el(cx,64,46,26)*(Y<80); g=g*(1-fr)+.17*fr
for s in (-1,1): m=el(cx+s*17,104,8,5); g=g*(1-m)+.2*m; m=el(cx+s*17,93,11,3); g=g*(1-m*.6)+.25*m*.6
m=el(cx,136,12,3); g=g*(1-m*.7)+.4*m*.7; m=el(cx,121,6,4); g=g*(1-m*.35)+.5*m*.35
ph_=Image.fromarray((np.clip(g+.03*noise(r,pw,ph,1),0,1)[...,None]*np.array((1,.95,.84))*255).astype('u1')).filter(ImageFilter.GaussianBlur(1.6))
d.rectangle((px-10,py-10,px+pw+10,py+ph+10),fill=(222,216,200)); im.paste(ph_,(px,py)); d.rectangle((px+70,py-24,px+84,py+30),outline=(120,120,122),width=4)
def row(y,label,text,right=W-50,x=50):
    d.text((x,y),label,font=B(20),fill=(90,84,76)); d.line((x,y+72,right,y+72),fill=(120,112,100),width=2); d.text((x+8,y+72),text,font=hand,fill=I,anchor='ls')
row(200,'NAME','VARGA, D.',450); row(290,'AGE','4',220); row(290,'BED','17',450,250); row(380,'ADMITTED','1987',450)
row(470,'DISCHARGED',''); row(560,'EXPOSURE','55 minutes, by hand'); row(650,'DIET','warm milk')
d.text((50,745),'REMARKS',font=B(20),fill=(90,84,76)); 
for i in range(6): d.line((50,800+i*32,W-50,800+i*32),fill=(170,160,142),width=1); d.text((58+r.uniform(-3,3),800+i*32),'not yet arrived',font=f('PatrickHand-Regular',28),fill=(22+i*9,32+i*8,92),anchor='ls')
stamp(im,'KEEP BED FREE',(250,800),9,40,(150,28,24)); im.save(OUT+'File_Form.png')
a=paper(720,1000,99,False)[...,:3]*np.array((.86,.72,.50))/np.array((.845,.80,.69)); im=Image.fromarray((np.clip(a,0,1)*255).astype('u1')); d=ImageDraw.Draw(im)
d.rectangle((110,190,610,440),fill=(226,219,200),outline=K,width=4); d.text((360,232),'MERIDIAN INSTITUTE',font=B(34),fill=K,anchor='mm'); d.line((130,262,590,262),fill=K,width=3); d.text((360,322),'Varga, D.',font=f('PatrickHand-Regular',74),fill=I,anchor='mm'); d.text((360,400),'bed 17   1987 -',font=f('PatrickHand-Regular',48),fill=I,anchor='mm')
stamp(im,'CONFIDENTIAL',(60,600),14,58,(150,28,24)); im.save(OUT+'File_Cover.png')
o=Image.new('RGB',(1450,1000)); o.paste(Image.open(OUT+'File_Form.png'),(0,0)); o.paste(im,(730,0)); o.save('C:/Users/User/AppData/Local/Temp/claude/s/096607224938/scratchpad/p28/file.png')
