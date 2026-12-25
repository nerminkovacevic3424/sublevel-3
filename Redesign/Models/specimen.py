import bpy, math
from mathutils import Vector
from pathlib import Path
out=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(out/'Mutant.glb'))
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
for obj in meshes:
    m=obj.matrix_world.copy()
    obj.parent=None
    obj.matrix_world=m
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    for v in obj.data.vertices:
        v.co=(v.co+Vector((0,.0825*100,1.17)))*.0091
    obj.name='Thorax' if len(obj.data.vertices)>6000 else 'Legs'
    print(obj.name,obj.dimensions,len(obj.data.vertices))
for obj in list(bpy.context.scene.objects):
    if obj.type=='EMPTY':bpy.data.objects.remove(obj,do_unlink=True)
bones=bpy.data.armatures.new('Suspension')
rig=bpy.data.objects.new('Specimen',bones)
bpy.context.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
def joint(name,head,tail,parent=None):
    b=bones.edit_bones.new(name)
    b.head=head;b.tail=tail
    if parent:b.parent=bones.edit_bones[parent]
joint('Sacrum',(0,.05,.84),(0,.04,1))
joint('Ribs',(0,.04,1),(0,0,1.33),'Sacrum')
joint('Skull',(0,-.047,1.34),(0,-.2,1.51),'Ribs')
for s,side in ((1,'L'),(-1,'R')):
    joint('Arm'+side,(s*.17,0,1.3),(s*.245,0,.99),'Ribs')
    joint('Wrist'+side,(s*.245,0,.99),(s*.27,-.035,.72),'Arm'+side)
    joint('Knee'+side,(s*.1,.04,.49),(s*.14,.11,.15),'Sacrum')
bpy.ops.object.mode_set(mode='OBJECT')
def ramp(x,lo,hi):
    t=min(1,max(0,(x-lo)/(hi-lo)));return t*t*(3-2*t)
for ob in meshes:
    groups={b.name:ob.vertex_groups.new(name=b.name) for b in bones.bones}
    for v in ob.data.vertices:
        x,y,z=v.co;side='L' if x>0 else 'R'
        chest=ramp(z,.85,1.14)
        head=ramp(z,1.30,1.45)*(1-ramp(abs(x),.085,.155))
        shoulder=ramp(abs(x),.136,.208)*(1-ramp(z,1.20,1.385))*ramp(z,.63,.71) if ob.name=='Thorax' else 0
        elbow=1-ramp(z,.91,1.06)
        calf=1-ramp(z,.39,.59)
        torso=1-shoulder-head
        weights={'Arm'+side:shoulder*(1-elbow),'Wrist'+side:shoulder*elbow,'Skull':head,'Ribs':torso*chest,'Knee'+side:calf,'Sacrum':torso*(1-chest)-calf}
        for k,w in weights.items():
            if w>.00001:groups[k].add([v.index],w,'REPLACE')
    ob.parent=rig
    ob.modifiers.new('Suspension','ARMATURE').object=rig
scene=bpy.context.scene;scene.render.fps=30;scene.frame_start=1;scene.frame_end=241
for f in range(1,242,2):
    t=math.tau*(f-1)/240;s=math.sin(t);c=math.cos(t)
    convulse=math.exp(-((f-169)/3.8)**2)-.35*math.exp(-((f-177)/5)**2)
    poses={'Sacrum':(1.8*s,4*s,2*c),'Ribs':(3*math.sin(2*t)-7*convulse,-3*s,2*c),'Skull':(7*math.cos(2*t)+17*convulse,9*s,8*math.sin(t+.8)-17*convulse),'ArmL':(3*c+6*convulse,0,2*s),'ArmR':(-2*s,0,2*c),'WristL':(6*s,4*c,2*s),'WristR':(5*c+8*convulse,3*s,3*c),'KneeL':(4*s,0,1*c),'KneeR':(-3*c,0,2*s)}
    for name,angles in poses.items():
        p=rig.pose.bones[name];p.rotation_mode='XYZ';p.rotation_euler=tuple(map(math.radians,angles));p.keyframe_insert(data_path='rotation_euler',frame=f)
        if name=='Sacrum':
            p.location=(.009*s,.034*s,.009*c);p.keyframe_insert(data_path='location',frame=f)
rig.animation_data.action.name='Suspended'
scene.frame_set(1)
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Suspended.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'Suspended.fbx'),object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.15,path_mode='STRIP',use_mesh_modifiers=False)

