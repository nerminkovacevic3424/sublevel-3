import bpy,bmesh,math,json,random,pathlib
from mathutils import Vector as V,Matrix as M
from math import sin,cos,pi,radians as R
out=pathlib.Path(__file__).parent
palette={'rubber':'242325','steel':'555852','ink':'141a1c','glass':'23353a','ivory':'ddd4b1','brass':'967046','red':'a12519','lamp':'ffe9a6','amber':'f17616','olive':'53583b','khaki':'847858','army':'575e41','web':'3d4031','navy':'25364c','armor':'222931','blue':'445673','canvas':'573d2c','rust':'aa5122','moss':'646649','reflect':'d3ca91','blood':'5e1718','coal':'333538'}
def start():
 global parts,mats,bone,random
 bpy.ops.wm.read_factory_settings(use_empty=True);parts={};mats={};bone='Hips';random.seed(8)
 for id,c in palette.items():
  m=bpy.data.materials.new(id);m.diffuse_color=tuple((int(c[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,);mats[id]=m
def B(n):
 global bone
 bone=n
def geo(v,faces,mat):
 bm=parts.setdefault(bone,bmesh.new()) if bone not in parts else parts[bone]
 vv=[bm.verts.new((x,-z,y)) for x,y,z in v]
 for f in faces:
  face=bm.faces.new([vv[i] for i in f]);face.material_index=list(mats).index(mat)
def box(p,size,mat,rot=(0,0,0)):
 from mathutils import Euler
 a=Euler(tuple(R(k) for k in rot)).to_matrix()
 v=[V(p)+a@V([size[i]*(.5 if j&(1<<i) else -.5) for i in range(3)]) for j in range(8)]
 geo(v,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],mat)
def loft(rows,mat,n=18,axis=1,ripple=0):
 v=[];f=[]
 for j,(x,y,z,a,b) in enumerate(rows):
  for i in range(n):
   t=2*pi*i/n;k=1+ripple*(.5*sin(t*5+j*.7)+.5*sin(t*7-j))
   u,h=k*a*cos(t),k*b*sin(t)
   v.append((x+(0 if axis==0 else u),y+(0 if axis==1 else (h if axis==0 else h)),z+(u if axis==0 else h if axis==1 else 0)))
   if j:
    l=(j-1)*n+i;r=(j-1)*n+(i+1)%n;f.append((l,r,r+n,l+n))
 f.extend([tuple(range(n)),tuple(range(len(v)-n,len(v)))])
 geo(v,f,mat)
def drum(p,r,l,mat,axis=1,n=20):
 rows=[]
 for s in (-1,1):
  a=list(p);a[axis]+=s*l*.5;rows.append((*a,r,r))
 loft(rows,mat,n,axis)
def text(s,p,size,mat,ry=0):
 from mathutils import Euler
 cu=bpy.data.curves.new('Stencil','FONT');cu.body=s;cu.align_x='CENTER';cu.align_y='CENTER';cu.size=size;cu.extrude=.001
 o=bpy.data.objects.new('mark',cu);bpy.context.collection.objects.link(o)
 bpy.context.view_layer.update();m=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
 a=Euler((0,R(ry),0)).to_matrix()
 geo([V(p)+a@V((-v.co.x,v.co.y,v.co.z)) for v in m.vertices],[tuple(f.vertices) for f in m.polygons],mat)
 bpy.data.objects.remove(o,do_unlink=True)
def finish(name,rig=None):
 pack={'parts':[],'tracks':[]}
 for joint,bm in parts.items():
  bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
  edges=[e for e in bm.edges if e.is_manifold and e.calc_face_angle()>.73 and e.calc_length()>.012]
  if edges:bmesh.ops.bevel(bm,geom=edges,offset=.003 if rig else .009,segments=2,affect='EDGES',clamp_overlap=True)
  bmesh.ops.triangulate(bm,faces=list(bm.faces))
  bm.normal_update()
  data=bpy.data.meshes.new(joint);bm.to_mesh(data);bm.free()
  obj=bpy.data.objects.new(joint+' kit',data);bpy.context.collection.objects.link(obj)
  for m in mats.values():data.materials.append(m)
  if rig:
   mat=obj.matrix_world.copy();obj.parent=rig;obj.parent_type='BONE';obj.parent_bone=joint;obj.matrix_world=mat
  for idx,m in enumerate(mats):
   polys=[p for p in data.polygons if p.material_index==idx]
   if not polys:continue
   points=[];faces=[]
   for p in polys:
    normal=p.normal;axis=max(range(3),key=lambda i:abs(normal[i]))
    for i in p.vertices:
     v=data.vertices[i].co
     faces.append(len(points)//5)
     points.extend(round(x,5) for x in [v.x,v.z,-v.y,v[(axis+1)%3],v[(axis+2)%3]])
   pack['parts'].append(dict(joint=joint,mat=m,color=palette[m],v=points,t=faces))
 if rig:animate(name,rig,pack)
 bpy.context.scene.frame_set(1);bpy.context.view_layer.update()
 bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')))
 (out/(name+'.bytes')).write_text(json.dumps(pack,separators=(',',':')))
 print(name,sum(len(k['t'])//3 for k in pack['parts']))
def animate(name,rig,pack):
 scene=bpy.context.scene;scene.render.fps=24;scene.frame_end=96
 targets={'Miner':{'Head':[(0,3,0),(18,5,8),(24,-11,-9),(29,5,5),(61,3,0),(72,12,-9),(79,3,0)],'Spine2':[(0,5,0),(26,11,4),(36,4,0),(66,8,-3)]},'Police':{'Head':[(0,0,0),(24,1,28),(38,1,22),(45,-6,-32),(64,6,-24),(91,0,0)],'Spine2':[(0,2,0),(24,1,8),(44,3,-9),(70,2,-4)]},'Army':{'Head':[(0,2,0),(12,2,-5),(31,12,6),(36,-6,2),(44,4,1),(73,1,-9)],'Spine2':[(0,-2,0),(28,6,1),(37,-4,1),(62,1,5),(84,-2,0)]}}[name]
 for joint,keys in targets.items():
  b=rig.pose.bones[joint];b.rotation_mode='XYZ'
  for t,x,y in keys+[(96,*keys[0][1:])]:
   b.rotation_euler=(R(x),R(y),0);b.keyframe_insert(data_path='rotation_euler',frame=t+1)
  vals=[]
  for i in range(96):
   scene.frame_set(i+1);vals.extend([round(math.degrees(b.rotation_euler[j]),3) for j in (0,1)])
  pack['tracks'].append(dict(joint=joint,angles=vals))
 rig.animation_data.action.name=name+' - distress'
def person(name):
 start()
 cop=name=='Police';miner=name=='Miner';army=name=='Army'
 suit='navy' if cop else 'rust' if miner else 'army';vest='armor' if cop else 'canvas' if miner else 'web'
 h,k,ax,el,wrist,ay,az,hy,hz,neck=(.833,.506,.192,.473,.708,1.427,-.022,1.614,.119,1.527) if cop else (.799,.453,.198,.384,.619,1.32,-.102,1.552,-.047,1.419)
 mid=.96 if cop else .865
 bpy.ops.object.armature_add(enter_editmode=True);rig=bpy.context.object;rig.name=name+' rescue rig';bones=rig.data.edit_bones;bones.remove(bones[0])
 def joint(n,p,parent=None):
  b=bones.new(n);x,y,z=p;b.head=(x,-z,y);b.tail=(x,-z,y+.088)
  if parent:b.parent=bones[parent]
 joint('Hips',(0,mid,0));joint('Spine',(0,mid+.09,0),'Hips');joint('Spine2',(0,ay-.17,az*.36),'Spine');joint('Head',(0,hy,hz),'Spine2')
 for side,r in [('Left',-1),('Right',1)]:
  x=r*.1
  joint(side+'UpLeg',(x,h,0),'Hips');joint(side+'Leg',(x,k,0),side+'UpLeg');joint(side+'Foot',(x,.11,-.02),side+'Leg')
  joint(side+'Arm',(r*ax,ay,az),'Spine2');joint(side+'ForeArm',(r*el,ay,az),side+'Arm')
 bpy.ops.object.mode_set(mode='OBJECT');bpy.context.view_layer.update()
 B('Hips')
 loft([(0,y,0,x,z) for y,x,z in [(h-.05,.175,.103),(h+.02,.196,.125),(mid,.18,.127),(mid+.1,.17,.115)]],suit,ripple=.036)
 loft([(0,y,0,.187,.139) for y in (mid+.024,mid+.09)],'rubber')
 box((0,mid+.058,.141),(.091,.053,.018),'steel')
 B('Spine');loft([(0,y,az*.2,.172,.131) for y in (mid+.07,ay-.085)],suit,ripple=.05)
 B('Spine2')
 loft([(0,y,z,x,d) for y,z,x,d in [(ay-.316,az*.25,.174,.14),(ay-.215,az*.35,.204,.154),(ay-.06,az*.53,.226,.155),(ay+.026,az*.65,.221,.118),(ay+.075,az*.5,.112,.1)]],suit,ripple=.045)
 loft([(0,ay+.035,az*.5,.108,.113),(0,neck+.014,az*.45,.092,.085)],vest)
 front=az*.42+.15
 if not miner:
  box((0,ay-.144,front-.027),(.346,.332,.087),vest)
  box((0,ay-.148,az*.55-.129),(.34,.32,.082),vest)
  for i in range(4):
   box((0,ay-.129-.043*i,front+.02),(.335,.021,.015),'coal' if cop else 'olive')
  for z,ang in [(front+.021,0),(az*.55-.174,180)]:
   box((0,ay-.059,z),(.227,.069,.013),'ink')
   text('POLICE' if cop else 'ARMY',(0,ay-.057,z+(.009 if not ang else -.009)),.054,'ivory',ang)
  for i in range(3):
   x=(i-1)*.087
   box((x,ay-.241,front+.052),(.079,.135,.06),vest)
   box((x,ay-.199,front+.086),(.081,.045,.014),'coal' if cop else 'olive')
   drum((x,ay-.21,front+.095),.007,.006,'steel',2,10)
  if army:
   box((0,ay-.149,az*.55-.219),(.33,.4,.131),'army')
   for i in range(3):box((0,ay-.22+i*.086,az*.55-.289),(.344,.027,.022),'web')
 else:
  for y in [ay-.248,ay-.187]:loft([(0,Y,az*.43,.223,.17) for Y in [y,y+.029]],'reflect')
  for r in [-1,1]:
   box((r*.109,ay-.055,front-.014),(.041,.218,.021),'reflect',(12,0,0))
   box((r*.114,ay-.07,az*.55-.137),(.037,.233,.021),'reflect')
  box((0,ay-.107,front+.011),(.156,.055,.014),'canvas');text('HARROW',(0,ay-.105,front+.021),.032,'ivory')
 box((-.16,ay-.013,front+.024),(.071,.115,.046),'rubber')
 drum((-.176,ay+.094,front+.02),.006,.114,'ink')
 for j in range(5):box((-.16,ay-.042+j*.012,front+.05),(.051,.005,.008),'steel')
 for side,r in [('Left',-1),('Right',1)]:
  x=r*.1;B('Hips')
  box((r*.184,mid+.04,.013),(.07,.117,.119),vest)
  B(side+'UpLeg')
  loft([(x,y,z,a,a*1.14) for y,z,a in [(k-.039,.012,.079),(k+.03,.006,.084),(k+.061,.004,.093),(k+.087,.003,.086),(h-.097,0,.103),(h+.049,0,.105)]],suit,ripple=.052)
  box((x+r*.092,k+.198,.002),(.054,.153,.13),suit)
  box((x+r*.117,k+.247,.006),(.014,.044,.132),vest)
  B(side+'Leg')
  loft([(x,y,z,a,a*1.1) for y,z,a in [(.119,-.021,.066),(.213,-.014,.08),(.261,-.01,.078),(.28,-.012,.087),(.335,-.005,.077),(k-.085,.006,.087),(k-.048,.003,.078),(k+.039,.003,.08)]],suit,ripple=.066)
  if miner:
   for y in [.296,.357]:drum((x,y,-.004),.098,.031,'reflect')
  else:
   box((x,k-.019,.082),(.118,.131,.048),vest)
   for i in [-1,0,1]:box((x,k-.019+i*.032,.107),(.089,.014,.012),'rubber')
  B(side+'Foot')
  loft([(x,y,z,a,b) for y,z,a,b in [(.008,.039,.086,.151),(.049,.04,.088,.152),(.097,.031,.083,.138),(.141,-.004,.074,.089),(.205,-.017,.08,.08)]],'rubber')
  for i in range(5):box((x,.122+i*.014,.122-i*.012),(.091,.007,.011),'steel')
  B(side+'Arm')
  loft([(r*a,ay,az,b,b*1.07) for a,b in [(ax-.078,.075),(ax-.012,.098),(ax+.05,.094),(el-.036,.075),(el+.034,.069)]],suit,axis=0,ripple=.05)
  drum((r*(ax+.082),ay,az),.102,.039,'reflect' if miner else vest,0)
  if not miner:box((r*(ax+.086),ay,az+.101),(.072,.071,.008),'blue' if cop else 'khaki')
  B(side+'ForeArm')
  loft([(r*a,ay,az,b,b) for a,b in [(el-.03,.064),(el+.056,.074),(el+.107,.067),(wrist-.042,.055),(wrist,.051)]],suit,axis=0,ripple=.06)
  drum((r*(wrist-.019),ay,az),.059,.04,vest,0)
  if miner:drum((r*(el+.086),ay,az),.078,.034,'reflect',0)
 B('Head')
 if miner or army:
  col='amber' if miner else 'army'
  loft([(0,hy+y,hz+.006,a,b) for y,a,b in [(.094,.139,.151),(.137,.14,.153),(.189,.123,.139),(.213,.092,.107),(.219,.05,.079)]],col,28)
  loft([(0,hy+y,hz+.025,.156,.184) for y in [.091,.102]],col,28)
  loft([(0,hy+y,hz+.007,.142,.159) for y in [.122,.148]],'rubber',28)
  if miner:
   for r in [-1,0,1]:box((r*.039,hy+.218,hz),(.012,.013,.139),'amber')
   drum((0,hy+.136,hz+.173),.047,.075,'steel',2)
   drum((0,hy+.136,hz+.212),.041,.013,'rubber',2)
   drum((0,hy+.136,hz+.221),.033,.009,'lamp',2)
  else:
   box((0,hy+.136,hz+.171),(.082,.071,.042),'steel')
   for r in [-1,1]:box((r*.136,hy+.064,hz),(.041,.108,.101),'web')
 finish(name,rig)
for name in ['Miner','Army','Police']:person(name)

