# Extra takes for lines that came out wrong; short ones are cut out of a longer sentence. usage: retry29.py outdir
import sys; out0=sys.argv[1]; sys.argv=['speakdan.py','ClassicWizard','0','1',out0]
src=open('speakdan.py',encoding='utf-8').read(); exec(src[:src.index('for l in L:\n')])
def runs(w,gap=.14):
    o=[]
    for a,b in librosa.effects.split(w,top_db=32,frame_length=1024,hop_length=128):
        if o and a-o[-1][1]<gap*sr: o[-1][1]=b
        else: o.append([a,b])
    return [w[max(0,a-int(.03*sr)):b+int(.06*sr)] for a,b in o if b-a>.1*sr]
def gen(t,i,mood): 
    LIMIT[0]=int((3+len(t)*.2)*25); torch.manual_seed(2000+i*31); w=m.generate(t,exaggeration=(.7,.85,.6,.95)[i%4] if mood>.9 else .65,cfg_weight=(.4,.5,.3)[i%3],temperature=(.75,.65,.8)[i%3]).squeeze().cpu().numpy().astype('f4'); return librosa.effects.trim(w,top_db=36)[0]
def save(f,w,lv):
    y=loud(w,lv); q=144; y[:q]*=np.linspace(0,1,q); y[-576:]*=np.linspace(1,0,576); sf.write(f'{out}/{f}.wav',np.r_[np.zeros(480),y,np.zeros(2880)],sr,subtype='PCM_16')
def best(f,say,want,mood,lv,n=14,pick=None):
    B=None
    for i in range(n):
        w=gen(say,i,mood)
        if pick:
            w=pick(runs(w))
            if w is None: continue
        h=hear(w); e=min(err(x,h) for x in want)
        if B is None or e<B[0]: B=(e,w,h)
        if e==0: break
    print(f,'%.2f'%B[0],B[2],'%.1f s'%(len(B[1])/sr),i,flush=True); save(f,B[1],lv)
best('dan_5e1cf161','Get out of my head!',['Get out of my head!'],1.15,.15)
best('dan_2f8fc5bd','Varga, Dee. Admitted.',['Varga, D. Admitted...','Varga D admitted','Varga Dee admitted'],.8,.135)
last2=lambda r: np.concatenate([r[-2],np.zeros(int(.45*sr)),r[-1]]) if len(r)>=3 else None
best('dan_806917fe','Please, open your eyes. Tom? Tom.',['Tom? Tom...'],1.,.135,pick=last2)
