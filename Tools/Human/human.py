# Makes Body.glb and Arms.glb from MakeHuman's CC0 base mesh, clothes and skins.
import json,struct,io,sys,numpy as np
from PIL import Image,ImageFilter,ImageChops
OUT=sys.argv[1]
def obj(p):
    V,T,F,G=[],[],[],[]; g=''
    for l in open(p,encoding='utf-8',errors='ignore'):
        a=l.split()
        if not a: continue
        if a[0]=='v': V.append([float(x) for x in a[1:4]])
        elif a[0]=='vt': T.append([float(x) for x in a[1:3]])
        elif a[0]=='g': g=a[1] if len(a)>1 else ''
        elif a[0]=='f': F.append([tuple(int(x)-1 for x in c.split('/')[:2]) for c in a[1:]]); G.append(g)
    return np.array(V),np.array(T),F,G
V,T,F,G=obj('core/base.obj')
def target(n,k=1.0):
    for l in open('core/'+n+'.target',encoding='utf-8',errors='ignore'):
        a=l.split()
        if len(a)==4 and a[0][0]!='#': V[int(a[0])]+=k*np.array([float(x) for x in a[1:]])
target('caucasian-male-young'); target('universal-male-young-averagemuscle-averageweight')
# ---- skeleton
sk=json.load(open('core/default.mhskel')); J={k:V[v].mean(0) for k,v in sk['joints'].items()}
head=lambda b:J[sk['bones'][b]['head']]; tail=lambda b:J[sk['bones'][b]['tail']]
FI=[('Thumb','thumb',1),('Index','point',2),('Middle','middle',3),('Ring','ring',4),('Pinky','pink',5)]
bones=[('Hips','_rootJoint',head('root'))] ; own={}   # name,parent,position ; MakeHuman bone -> ours
def B(n,p,at,*mh):
    bones.append((n,p,at)); 
    for m in mh: own[m]=n
own['root']='Hips'
for m in ('pelvis.L','pelvis.R'): own[m]='Hips'
B('Spine','Hips',head('spine04'),'spine05','spine04'); B('Spine1','Spine',head('spine03'),'spine03'); B('Spine2','Spine1',head('spine02'),'spine02','spine01','breast.L','breast.R')
B('Neck','Spine2',head('neck01'),'neck01','neck02','neck03'); B('Head','Neck',head('head'),'head'); B('HeadTop_End','Head',tail('head'))
for s,S in (('L','Left'),('R','Right')):
    B(S+'Shoulder','Spine2',head('clavicle.'+s),'clavicle.'+s,'shoulder01.'+s)
    B(S+'Arm',S+'Shoulder',head('upperarm01.'+s),'upperarm01.'+s,'upperarm02.'+s)
    B(S+'ForeArm',S+'Arm',head('lowerarm01.'+s),'lowerarm01.'+s,'lowerarm02.'+s)
    B(S+'Hand',S+'ForeArm',head('wrist.'+s),'wrist.'+s,*[f'metacarpal{i}.{s}' for i in range(1,5)])
    for f,_,i in FI:
        for k in range(1,4): B(f'{S}Hand{f}{k}',S+'Hand' if k==1 else f'{S}Hand{f}{k-1}',head(f'finger{i}-{k}.{s}'),f'finger{i}-{k}.{s}')
        B(f'{S}Hand{f}4',f'{S}Hand{f}3',tail(f'finger{i}-3.{s}'))
for s,S in (('L','Left'),('R','Right')):
    B(S+'UpLeg','Hips',head('upperleg01.'+s),'upperleg01.'+s,'upperleg02.'+s); B(S+'Leg',S+'UpLeg',head('lowerleg01.'+s),'lowerleg01.'+s,'lowerleg02.'+s)
    B(S+'Foot',S+'Leg',head('foot.'+s),'foot.'+s); B(S+'ToeBase',S+'Foot',head('toe1-1.'+s)*.5+head('toe3-1.'+s)*.5,*[b for b in sk['bones'] if b.startswith('toe') and b.endswith('.'+s)]); B(S+'Toe_End',S+'ToeBase',tail('toe2-3.'+s))
names=[b[0] for b in bones]; idx={n:i for i,n in enumerate(names)}
for b in sk['bones']:
    if b not in own:   # the face follows the head
        p=b
        while p not in own: p=sk['bones'][p]['parent'] or 'head'
        own[b]=own[p] if own[p] in('Head','Neck') or sk['bones'][b]['parent'] is None else 'Head'
W=np.zeros((len(V),len(bones)))
for b,l in json.load(open('core/default_weights.mhw'))['weights'].items():
    for v,w in l: W[v,idx[own[b]]]+=w
W/=np.maximum(W.sum(1,keepdims=True),1e-9)
# ---- clothes
def clothes(d,n):
    v,t,f,_=obj(f'{d}/{n}.obj'); S=np.ones(3); R=[]; dele=set(); mode=''
    for l in open(f'{d}/{n}.mhclo',encoding='utf-8',errors='ignore'):
        a=l.split()
        if not a or a[0]=='#': continue
        if a[0] in('x_scale','y_scale','z_scale'): i='xyz'.index(a[0][0]); S[i]=abs(V[int(a[1])][i]-V[int(a[2])][i])/float(a[3])
        elif a[0]=='verts': mode='v'
        elif a[0]=='delete_verts': mode='d'; a=a[1:]
        elif mode=='v' and a[0].lstrip('-').isdigit(): R.append([float(x) for x in a] if len(a)>1 else [float(a[0])]*3+[1,0,0,0,0,0])
        elif mode and not a[0][0].isdigit(): mode=''
        if mode=='d' and a:
            i=0
            while i<len(a):
                if i+2<len(a) and a[i+1]=='-': dele.update(range(int(a[i]),int(a[i+2])+1)); i+=3
                else: dele.add(int(a[i])); i+=1
    R=np.array(R); I=R[:,:3].astype(int); w=R[:,3:6]
    assert len(R)==len(v),(len(R),len(v))
    P=(V[I]*w[:,:,None]).sum(1)+R[:,6:9]*S
    WW=(W[I]*np.abs(w)[:,:,None]).sum(1); return P,t,f,WW/WW.sum(1,keepdims=True),dele
suit=clothes('sys/clothes/male_casualsuit05','male_casualsuit05'); shoes=clothes('sys/clothes/shoes01','shoes01')
body=[f for f,g in zip(F,G) if g=='body']
# ---- meshes
def normals(P,f):
    N=np.zeros_like(P)
    for q in f:
        i=[c[0] for c in q]; n=np.cross(P[i[2]]-P[i[0]],P[i[-1]]-P[i[1]]) if len(i)>3 else np.cross(P[i[1]]-P[i[0]],P[i[2]]-P[i[0]]); N[i]+=n
    return N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-12)
def smooth(P,T,f,Wt):   # one Catmull-Clark step: round fingers
    from collections import defaultdict
    fp=np.array([P[[c[0] for c in q]].mean(0) for q in f]); fw=np.array([Wt[[c[0] for c in q]].mean(0) for q in f]); E=defaultdict(list); VF=defaultdict(list)
    for k,q in enumerate(f):
        for a,b in zip(q,q[1:]+q[:1]): E[tuple(sorted((a[0],b[0])))].append(k); VF[a[0]].append(k)
    nv=len(P); eid={e:nv+i for i,e in enumerate(E)}; ne=len(E); Q=np.zeros((nv+ne+len(f),3)); U=np.zeros((len(Q),Wt.shape[1])); VE=defaultdict(list)
    for (a,b),k in E.items():
        m=(P[a]+P[b])/2; i=eid[(a,b)]; Q[i]=(P[a]+P[b]+fp[k].sum(0))/4 if len(k)==2 else m; U[i]=(Wt[a]+Wt[b])/2; VE[a].append((m,len(k))); VE[b].append((m,len(k)))
    Q[nv+ne:]=fp; U[nv+ne:]=fw; U[:nv]=Wt; Q[:nv]=P
    for v,ks in VF.items():
        e=VE[v]; edge=[m for m,c in e if c==1]
        if edge: Q[v]=P[v]*.5+.5*np.mean(edge,0) if len(edge)==2 else P[v]
        else: n=len(ks); Q[v]=(fp[ks].mean(0)+2*np.mean([m for m,_ in e],0)+(n-3)*P[v])/n
    T=list(map(np.array,T)); tm={}; nf=[]
    def tv(a,b):
        k=tuple(sorted((a,b)))
        if k not in tm: tm[k]=len(T); T.append((T[a]+T[b])/2)
        return tm[k]
    for k,q in enumerate(f):
        c=len(T); T.append(np.mean([T[x[1]] for x in q],0)); L=len(q)
        for i in range(L):
            a,b,z=q[i],q[(i+1)%L],q[i-1]; nf.append([a,(eid[tuple(sorted((a[0],b[0])))],tv(a[1],b[1])),(nv+ne+k,c),(eid[tuple(sorted((a[0],z[0])))],tv(a[1],z[1]))])
    return Q,np.array(T),nf,U
def prim(P,T,f,Wt,mat):
    N=normals(P,f); m={}; out=[]; tri=[]
    for q in f:
        r=[]
        for c in q:
            if c not in m: m[c]=len(out); out.append(c)
            r.append(m[c])
        for i in range(1,len(r)-1): tri+= [r[0],r[i],r[i+1]]
    v=[c[0] for c in out]; w=Wt[v]; j=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,j,1); ww/=ww.sum(1,keepdims=True)
    return dict(P=P[v].astype('<f4'),N=N[v].astype('<f4'),T=np.array([[T[c[1]][0],1-T[c[1]][1]] for c in out],'<f4'),J=j.astype('<u2'),W=ww.astype('<f4'),I=np.array(tri,'<u4'),mat=mat)
S=.1; ground=min(shoes[0][:,1].min(),V[[c[0] for q in body for c in q],1].min()); tall=(V[[c[0] for q in body for c in q],1].max()-ground)*S; k=S*1.80/tall
place=lambda P:(P-[0,ground,0])*k
print('height %.2f m -> 1.80'%tall)
# ---- pictures
def jpg(im,q=93): b=io.BytesIO(); im.convert('RGB').save(b,'JPEG',quality=q); return b.getvalue()
def png(im): b=io.BytesIO(); im.save(b,'PNG'); return b.getvalue()
def bump(im,strength,hi=6):   # fine relief from the picture itself
    L=np.asarray(im.convert('L'),float); h=L-np.asarray(im.convert('L').filter(ImageFilter.GaussianBlur(hi)),float); gy,gx=np.gradient(h); n=np.dstack([-gx*strength,gy*strength,np.ones_like(h)*32]); n/=np.linalg.norm(n,axis=2,keepdims=True); return Image.fromarray(((n*.5+.5)*255).astype('u1'))
C='sys/clothes/'; sd=Image.open(C+'male_casualsuit05/male_casualsuit05_diffuse.png').convert('RGB'); ao=Image.open(C+'male_casualsuit05/male_casualsuit05_ao.png').convert('L').resize(sd.size); a=np.asarray(ao,float)/255
cloth=Image.fromarray((np.asarray(sd,float)*(.45+.55*a)[:,:,None]).astype('u1'))
skin=Image.open('sys/skins/young_caucasian_male2/young_lightskinned_male_diffuse2.png').convert('RGB')
mats=[('skin',jpg(skin),png(bump(skin,1.1,3)),.6),('jacket',jpg(cloth),png(Image.open(C+'male_casualsuit05/male_casualsuit05_normal.png').convert('RGB')),.92),('shoes',jpg(Image.open(C+'shoes01/shoes01_diffuse.png')),png(Image.open(C+'shoes01/shoes01_normal.png').convert('RGB')),.6)]
def glb(path,prims,nodes,mats):   # nodes: name,parent,pos
    buf=b''; views=[]; acc=[]
    def view(b):
        nonlocal buf; buf+=b'\0'*(-len(buf)%4); views.append(dict(buffer=0,byteOffset=len(buf),byteLength=len(b))); buf+=b; return len(views)-1
    def ac(x,ct,ty): acc.append(dict(bufferView=view(x.tobytes()),componentType=ct,count=len(x),type=ty,**(dict(min=x.min(0).tolist(),max=x.max(0).tolist()) if ty=='VEC3' else {}))); return len(acc)-1
    ms=[dict(attributes=dict(POSITION=ac(p['P'],5126,'VEC3'),NORMAL=ac(p['N'],5126,'VEC3'),TEXCOORD_0=ac(p['T'],5126,'VEC2'),JOINTS_0=ac(p['J'],5123,'VEC4'),WEIGHTS_0=ac(p['W'],5126,'VEC4')),indices=ac(p['I'],5125,'SCALAR'),material=p['mat']) for p in prims]
    im=[];M=[]
    for n,c,nm,r in mats:
        i=len(im); im+=[dict(mimeType='image/jpeg',bufferView=view(c)),dict(mimeType='image/png',bufferView=view(nm))]; M.append(dict(name=n,pbrMetallicRoughness=dict(baseColorTexture=dict(index=i),metallicFactor=0,roughnessFactor=r),normalTexture=dict(index=i+1)))
    pos={n:np.array(p) for n,_,p in nodes}; id2={n:i for i,(n,_,_) in enumerate(nodes)}; N=[]
    for i,(n,p,at) in enumerate(nodes): N.append(dict(name=f'{n}_{i:02d}',translation=(at-(pos[p] if p in pos else 0)).tolist(),children=[id2[c] for c,q,_ in nodes if q==n])); 
    for x in N:
        if not x['children']: del x['children']
    N.append(dict(name='Mesh',mesh=0,skin=0)); js=list(range(len(nodes))); ibm=np.array([np.r_[np.eye(4)[:3].ravel(),-pos[n],1] for n,_,_ in nodes],'<f4')
    ib=dict(bufferView=view(ibm.tobytes()),componentType=5126,count=len(ibm),type='MAT4'); acc.append(ib)
    g=dict(asset=dict(version='2.0',generator='human.py from MakeHuman CC0 assets'),scene=0,scenes=[dict(nodes=[0,len(nodes)])],nodes=N,meshes=[dict(primitives=ms)],skins=[dict(joints=js,inverseBindMatrices=len(acc)-1)],accessors=acc,bufferViews=views,buffers=[dict(byteLength=len(buf))],images=im,textures=[dict(source=i) for i in range(len(im))],materials=M)
    j=json.dumps(g).encode(); j+=b' '*(-len(j)%4); buf+=b'\0'*(-len(buf)%4)
    open(path,'wb').write(struct.pack('<III',0x46546C67,2,28+len(j)+len(buf))+struct.pack('<II',len(j),0x4E4F534A)+j+struct.pack('<II',len(buf),0x004E4942)+buf)
    print(path,len(buf)//1024,'KB',[len(p['I'])//3 for p in prims],'triangles')
# ---- the whole man
gone=suit[4]|shoes[4]
seen=[f for f in body if not all(c[0] in gone for c in f)]
nb=[('_rootJoint','',np.zeros(3))]+[(n,p,place(at)) for n,p,at in bones]; off=lambda w:np.c_[np.zeros(len(w)),w]
glb(OUT+'/Body.glb',[prim(place(V),T,seen,off(W),0),prim(place(suit[0]),suit[1],suit[2],off(suit[3]),1),prim(place(shoes[0]),shoes[1],shoes[2],off(shoes[3]),2)],nb,mats)
# ---- the arms, for the first person view
an=[('_rootJoint','',np.zeros(3))]; src={}
for s,Sd in (('L','Left'),('R','Right')):
    for n,p,m in [('arm','_rootJoint','Arm'),('elbow','arm','ForeArm'),('wrist','elbow','Hand')]: an.append((f'{s}_{n}',p if p[0]=='_' else f'{s}_{p}',place(bones[idx[Sd+m]][2]))); src[idx[Sd+m]]=len(an)-1
    src[idx[Sd+'Shoulder']]=src[idx[Sd+'Arm']]
    for f,m,i in FI:
        for q in range(1,5): an.append((f'{s}_{m}{q}',f'{s}_wrist' if q==1 else f'{s}_{m}{q-1}',place(bones[idx[f'{Sd}Hand{f}{q}']][2]))); src[idx[f'{Sd}Hand{f}{q}']]=len(an)-1
def arms(Wt):
    o=np.zeros((len(Wt),len(an)))
    for a,b in src.items(): o[:,b]+=Wt[:,a]
    s=o.sum(1); return np.where(s[:,None]>.02,o/np.maximum(s,1e-9)[:,None],np.eye(len(an))[0]),s
wa,sa=arms(W); ws,ss=arms(suit[3])
hand=[]; P=V.copy()
for s in 'LR':   # hand, wrist and the last part of the forearm, thinner where the sleeve covers it
    e,w=head('lowerarm01.'+s),head('wrist.'+s); d=w-e; L=np.linalg.norm(d); d/=L
    t=(V-e)@d/L; side=np.sign(V[:,0])==np.sign(w[0]); ok=side&(sa>.9)&(t>.55); ax=e+np.outer((V-e)@d,d)
    h=ok&(t<.97); q=np.clip((.97-t)/.12,0,1)*.22; P[h]=ax[h]+(V[h]-ax[h])*(1-q[h])[:,None]
    hand+=[f for f in body if all(ok[c[0]] for c in f)]
sleeve=[f for f in suit[2] if all(ss[c[0]]>.55 for c in f)]
hp=smooth(P,T,hand,wa); sp=smooth(suit[0],suit[1],sleeve,ws)
glb(OUT+'/Arms.glb',[prim(place(hp[0]),hp[1],hp[2],hp[3],0),prim(place(sp[0]),sp[1],sp[2],sp[3],1)],an,mats[:2])
