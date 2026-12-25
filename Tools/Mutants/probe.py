import sys; sys.path.insert(0,'D:/HorrorShooter/Tools/Mutants')
from mutate import *
b=sys.argv[-1]; m=Mutant('x',b)
print('P',b,'verts',len(m.co),'min',m.co.min(0).round(3),'max',m.co.max(0).round(3),[ (s.material.name) for s in m.body.material_slots])
for n in ('Hips','Spine','Spine2','Neck','Head','HeadTop_End','LeftEye','LeftShoulder','LeftArm','LeftForeArm','LeftHand','LeftHandMiddle1','LeftHandMiddle4','RightHand','LeftUpLeg','LeftLeg','LeftFoot'):
    k='mixamorig:'+n
    if k in m.arm.data.bones: print('P',b,n,tuple(round(x,3) for x in m.arm.data.bones[k].head_local))
h=m.B('Head')
for dz in (-.05,-.02,0,.02,.04,.06,.08,.1,.12,.14,.17,.2):
    r=m.bvh.ray_cast(V((0,-1,h.z+dz)),V((0,1,0))); r2=m.bvh.ray_cast(V((.033,-1,h.z+dz)),V((0,1,0))); r3=m.bvh.ray_cast(V((1,h.y,h.z+dz)),V((-1,0,0)));r4=m.bvh.ray_cast(V((0,1,h.z+dz)),V((0,-1,0))); print('P',b,'face',dz,[round(x[0].y,3) if x[0] else None for x in (r,r2,r4)], round(r3[0].x,3) if r3[0] else None)
for bn in ('Spine','Spine1','Spine2'):
    z=m.B(bn).z; print('P',b,bn,'front/back/side',[round(m.bvh.ray_cast(V((0,y,z)),V((0,-y,0)))[0].y,3) for y in (-1,1)])
