"""The creased sheet of the note reader, its ruled line, and every note as a written page. python pages.py  (after the notes' words changed)"""
import glob, os, re, zlib, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
P='D:/HorrorShooter/Horror/My project/Assets/_Project/'; OUT=P+'Art/Textures/Notes/'; F=P+'Art/Fonts/'
def noise(r,w,h,k): a=np.asarray(Image.fromarray((r.random((h//k+3,w//k+3))*255).astype('u1')).resize((w,h),Image.BICUBIC),float)/255; return (a-a.mean())/a.std()
def paper(w,h,seed,torn):
    r=np.random.default_rng(seed); s=w/800; Y,X=np.mgrid[0:h,0:w].astype(float)
    a=np.ones((h,w,3))*np.array((.845,.80,.69)); a*=(1+.022*noise(r,w,h,int(90*s)+1)+.016*noise(r,w,h,int(14*s)+1)+.012*noise(r,w,h,1))[...,None]
    e=np.minimum(np.minimum(X,w-1-X),np.minimum(Y,h-1-Y))/s; a*=(1-.30*np.exp(-e/26)-.10*np.exp(-e/90))[...,None]*np.array((1,.985,.95))
    for at,v in ((h*.335,0),(h*.66,0),(w*.5,1)):                       # folded twice, and once across
        d=((X if v else Y)-at)/s+1.2*noise(r,w,h,int(30*s)+1); a*=(1+.055*np.exp(-((d-3)/3.2)**2)-.11*np.exp(-(d/1.6)**2)-.03*np.tanh(d/18)*np.exp(-abs(d)/60))[...,None]
    for _ in range(2):                                                 # a ring from a mug, a thumb
        cx,cy,R=r.uniform(.1,.95)*w,r.uniform(.55,.98)*h,r.uniform(60,80)*s; q=np.hypot(X-cx,Y-cy)-R; k=.13*np.exp(-(q/(3.5*s))**2)*np.clip(.7+.5*noise(r,w,h,int(40*s)+1),0,1)+.035*(q<0); a=a*(1-k[...,None])+np.array((.36,.24,.13))*k[...,None]
    al=np.ones((h,w))
    if torn: al=np.clip(e*s-2.2-1.6*noise(r,w,h,9)-1.1*noise(r,w,h,3),0,1)
    return np.dstack([np.clip(a,0,1),al])
def save(a,n): Image.fromarray((a*255).astype('u1'),'RGBA').save(OUT+n+'.png')
save(paper(800,960,3,True),'Sheet')
rule=np.zeros((64,8,4)); rule[...,:3]=(.32,.42,.55); rule[61:63,:,3]=.34; save(rule,'Rule')
FONT={'Reenie':('ReenieBeanie',29,(34,28,28)),'Patrick':('PatrickHand-Regular',20,(24,24,30)),'Kalam':('Kalam-Regular',18,(22,32,82))}
code=open(P+'Editor/NotePages.cs',encoding='utf-8').read(); names=lambda v:re.findall(r'"(Note_\w+)"',code.split(v+' =')[1].split('};')[0]); scr,neat=names('Scrawled'),names('Neat')
import json
def field(t,k):
    m=re.search(r'^  '+k+r': (.*(?:\n(?!  \w+:).*)*)',t,re.M); v=m.group(1)
    if v.startswith('"'): return json.loads(re.sub(r"\\x([0-9A-Fa-f]{2})",r"\\u00\1",re.sub(r'\n\s*',lambda q:'\\n'*(q.group(0).count('\n')-1) or ' ',re.sub(r'\\\n\s*(\\(?= ))?','',v))))
    return re.sub(r'\s*\n\s*',lambda q:'\n'*(q.group(0).count('\n')-1) or ' ',v.strip()).strip("'").replace("''","'")
for f in glob.glob(P+'Settings/Notes/Note_*.asset'):
    n=os.path.basename(f)[:-6]; t=open(f,encoding='utf-8').read(); title,body=field(t,'title'),field(t,'body'); seed=zlib.crc32(n.encode()); r=np.random.default_rng(seed)
    w,h=420,594; a=paper(w,h,seed,False); im=Image.fromarray((a[...,:3]*255).astype('u1')); d=ImageDraw.Draw(im)
    name,size,ink=FONT['Reenie' if n in scr else 'Patrick' if n in neat else 'Kalam']; font=ImageFont.truetype(F+name+'.ttf',size); big=ImageFont.truetype(F+name+'.ttf',int(size*1.3)); step=int(size*1.12)
    d.text((w/2,34),title,font=big,fill=ink,anchor='mm'); y=74
    for par in body.split('\n'):
        line=''
        for word in par.split(' ')+[None]:
            if word is None or d.textlength(line+word,font=font)>w-76:
                if y<h-20: d.text((36+r.uniform(-1.5,1.5),y+r.uniform(-1,1)),line,font=font,fill=ink)
                y+=step if line else step//2; line=''
            if word is not None: line+=word+' '
    im.save(OUT+'Page_'+n+'.png')
