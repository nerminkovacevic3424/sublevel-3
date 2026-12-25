import sys; sys.path.insert(0, 'D:/HorrorShooter/Tools/Weapons')
from load import *; from mathutils import Vector
S = sys.argv[-1]
for name in ['Pistol', 'Revolver', 'FlareGun', 'SMG', 'Shotgun', 'Rifle', 'FireAxe', 'Pipe']:
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; P, M = load(name); m = bpy.data.materials.new('m'); m.use_nodes = True; nt = m.node_tree; bs = nt.nodes['Principled BSDF']
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = M['color']; x = nt.nodes.new('ShaderNodeMixRGB'); x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; x.inputs[2].default_value = (*M['tint'][:3], 1); nt.links.new(t.outputs[0], x.inputs[1]); nt.links.new(x.outputs[0], bs.inputs['Base Color'])
    if M['mask']: k = nt.nodes.new('ShaderNodeTexImage'); k.image = M['mask']; nt.links.new(k.outputs[0], bs.inputs['Metallic']); i = nt.nodes.new('ShaderNodeInvert'); nt.links.new(k.outputs[1], i.inputs[1]); nt.links.new(i.outputs[0], bs.inputs['Roughness'])
    pts = []
    for o in P.values(): o.data.materials.append(m); pts += [o.location + v.co for v in o.data.vertices]
    lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)]); c = (lo + hi) / 2; L = max(hi - lo)
    print('GUN', name, {k: (len(o.data.polygons), tuple(round(v, 3) for v in o.location)) for k, o in P.items()}, 'unity z', round(-hi.y, 3), round(-lo.y, 3), 'y', round(lo.z, 3), round(hi.z, 3), 'x', round(-hi.x, 3), round(-lo.x, 3))
    gpu(sc, 32); w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.25, .27, .3, 1)
    for loc, e in (((1.2, -.6, 1), 30), ((-1, .8, .9), 25)): l = bpy.data.lights.new('l', 'AREA'); l.energy = e * L * L; l.size = L * .7; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = c + Vector(loc) * L; o.rotation_euler = (c - o.location).to_track_quat('-Z', 'Y').to_euler()
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = .001; cam.data.lens = 70; cam.location = c + Vector((1.9, .75, .55)) * L; cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x, sc.render.resolution_y = 900, 520; sc.render.filepath = S + '/' + name + '.png'; bpy.ops.render.render(write_still=True)
