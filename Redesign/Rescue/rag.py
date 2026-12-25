from pathlib import Path
p=Path("kit.py")
s=p.read_text().replace("'blood':'5e1718'","'blood':'6d1613','sore':'52201d','pale':'8a695a','thread':'ae8965','stitch':'67533d','tar':'251d17'")
s=s.replace('def person(name):','''def fiber(a,b,r,c):
 a=V(a);b=V(b);d=(b-a).normalized();u=d.orthogonal().normalized()*r;v=d.cross(u)
 geo([p+cos(t)*u+sin(t)*v for p in [a,b] for t in [0,pi*.5,pi,pi*1.5]],[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(0,1,2,3),(4,5,6,7)],c)
def tattered(x,k,h,suit,cut):
 n=40;verts=[];fs=[]
 def xyz(i,y,radius):
  a=i*2*pi/n;return V((x+radius*cos(a),y,.004+radius*1.14*sin(a)))
 for j in range(19):
  q=j/18
  for i in range(n):
   a=i*2*pi/n;y=(k-.03)*(1-q)+(h+.058)*q
   v=.006*sin(a*3+y*56)+.005*sin(2*a-y*123)+random.uniform(-.0019,.0019)
   radius=.083+.018*q+.005*sin(q*pi)+v
   y+=sin(a*2+q*5)*.012
   if cut and 5<=j<=10:y+=random.uniform(-.008,.008)
   verts.append(xyz(i,y,radius))
   if j:
    l=(j-1)*n+i;r=(j-1)*n+(i+1)%n
    if cut and ((j==7 and 4<i<15) or (j==8 and 7<=i<=14) or (j==9 and 10<=i<=13) or (j==5 and 6<i<11)):continue
    fs.append((l,r,r+n,l+n))
 fs.extend([tuple(range(n)),tuple(range(len(verts)-n,len(verts)))])
 geo(verts,fs,suit)
 if cut:
  loft([(x,k+.025,.002,.067,.073),(x,k+.146,.007,.084,.095),(x,k+.24,0,.077,.087)],'sore',30,ripple=.105)
  for i in range(5,15):
   a=verts[6*n+i];b=verts[6*n+i+1]
   c=verts[(9 if i>=10 else 8 if i>=7 else 7)*n+i]
   edge=(a+b)*.5+V((0,random.uniform(.005,.028),.009))
   geo([a,b,edge,a+V((0,.005,.003))],[(0,1,2),(0,3,1),(0,2,3),(1,3,2)],'blood' if i%3==0 else suit)
   fiber(a,b,.0017,'thread' if i%2 else 'tar')
   fiber(c,c+V((.006,-random.uniform(.011,.039),.009)),.0013,'thread' if i%3 else 'blood')
   if i%2:fiber(a,c,.0009,'stitch')
def sleeve(r,el,wrist,ay,az,suit,cut):
 n=34;v=[];f=[]
 def pos(t,u,rad):return V((r*u,ay+rad*sin(t),az+rad*cos(t)))
 for j in range(13):
  q=j/12
  for i in range(n):
   t=i*2*pi/n
   end=wrist-(.084+.021*sin(t*3)+.013*cos(t*5) if cut else .0)
   z=(el-.031)*(1-q)+end*q+(random.uniform(-.018,.018) if j==12 and cut else .004*sin(t*4+j))
   rad=.067+.014*sin(q*pi)-.012*q+.006*sin(19*q+sin(t*4)+2*t)+random.uniform(-.0018,.0018)
   if cut and j==12:rad+=random.uniform(.001,.018)
   v.append(pos(t,z,rad))
   if j:
    a=(j-1)*n+i;b=(j-1)*n+(i+1)%n;f.append((a,b,b+n,a+n))
 f.append(tuple(range(n)));geo(v,f,suit)
 if cut:
  loft([(r*(el+.006),ay,az,.045,.045),(r*(el+.094),ay,az,.052,.051),(r*(wrist-.035),ay,az,.043,.046),(r*(wrist+.021),ay,az,.038,.04)],'pale',26,0,.064)
  for i in range(n):
   t=i*2*pi/n;a=v[-n+i];b=v[-n+(i+1)%n];c=(a+b)/2+V((r*random.uniform(.004,.046),.006*sin(t),.013*cos(t)))
   geo([a,b,c,a+V((0,.003,.002))],[(0,1,2),(0,3,1),(0,2,3),(1,3,2)],random.choice([suit,suit,'blood','tar']))
   fiber(a,b,.0014,'thread' if i%4 else 'blood')
   fiber(c,c+V((r*.013,-random.uniform(.001,.02),.001)),.0008,'thread')
   u=pos(t,wrist-.081,.048);w=pos(t+.075,wrist-random.uniform(.002,.062),.044)
   if i%3:fiber(u,w,random.uniform(.0015,.005),'sore' if i%2 else 'blood')
def person(name):''')
lines=s.splitlines()
for i,line in enumerate(lines):
 if line.startswith('  loft([(x,y,z,a,a*1.14)'):lines[i]="  tattered(x,k,h,suit,r==(1 if miner else -1))"
 if line.startswith('  loft([(r*a,ay,az,b,b)'):lines[i]="  cut=r==(-1 if cop else 1);sleeve(r,el,wrist,ay,az,suit,cut)"
 if line.startswith('  drum((r*(wrist-'):lines[i]=line.replace('  drum','  if not cut:drum')
 if 'if miner:drum((r*(el+' in line:lines[i]=line.replace('if miner:', 'if miner and not cut:')
 if 'for i in range(5):box((x,.122' in line:lines[i]='''  for i in range(5):
   y=.107+i*.018;z=.125-i*.011
   for sign in [-1,1]:
    fiber((x+sign*.044,y,z),(x-sign*.044,y+.015,z-.011),.0039,'tar')
    drum((x+sign*.044,y,z),.005,.006,'brass',2,8)
  for i in range(8):box((x,.009,-.081+i*.035),(.128,.013,.021),'ink')
  loft([(x,y,.041,.087,.153) for y in [.019,.042]],'tar',26)'''
 if line.startswith('  box((r*.184'):lines[i]='''  box((r*.184,mid+.04,.013),(.07,.117,.119),vest)
  box((r*.185,mid+.063,.075),(.069,.043,.009),'tar')
  drum((r*.182,mid+.06,.082),.006,.007,'brass',2,10)'''
 if line.startswith(" B('Head')"):lines[i]=''' B('Spine2')
 if miner:
  box((0,ay-.124,front+.007),(.017,.356,.012),'tar')
  for j in range(33):box((0,ay+.034-.01*j,front+.016),(.012,.004,.004),'steel')
  box((.051,ay-.067,front+.015),(.106,.092,.024),'rust')
  box((.051,ay-.034,front+.03),(.111,.038,.012),'canvas')
  drum((.051,ay-.04,front+.04),.008,.006,'brass',2)
 if cop:
  drum((.122,ay+.012,front+.033),.035,.008,'brass',2,6)
  drum((.122,ay+.012,front+.039),.021,.009,'blue',2,12)
  drum((.122,ay+.012,front+.045),.011,.005,'brass',2,6)
 for side in (-1,1):
  for j in range(12):
   y=ay-.312+j*.024
   box((side*.129,y,front+.012),(.002,.016,.005),'stitch')
 B('Head')'''
s='\n'.join(lines)
s=s.replace("if rig:animate(name,rig,pack)",'''if rig:
  animate(name,rig,pack)
  for obj in bpy.context.scene.objects:
   if obj.type!='MESH':continue
   mesh=obj.data;uv=mesh.uv_layers.new(name='Workwear')
   for loop in mesh.loops:
    x,z,y=mesh.vertices[loop.vertex_index].co
    uv.data[loop.index].uv=(.5+(x-.29*z)*.5,(y-.127*z)*.5)
   for poly in mesh.polygons:poly.use_smooth=True
  for key,mat in mats.items():
   if not (out/'Wear'/(key+'.png')).exists():continue
   mat.use_nodes=True;nodes=mat.node_tree.nodes;links=mat.node_tree.links
   img=nodes.new('ShaderNodeTexImage');img.image=bpy.data.images.load(str(out/'Wear'/(key+'.png')),check_existing=True);img.image.alpha_mode='CHANNEL_PACKED';img.image.pack()
   links.new(img.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])''')
p.with_name('uniforms.py').write_text(s)

