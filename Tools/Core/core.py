# The living thing in the wrecked reactor (phase 28).  blender -b --factory-startup -P core.py -- <out.glb> <picture folder>
import bpy, bmesh, math, random, sys
from mathutils import Vector, noise, Matrix
from mathutils.bvhtree import BVHTree
OUT, PIC = sys.argv[sys.argv.index('--')+1:][:2]
random.seed(1987)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
MATS = {}
def mat(name, col, metal=0., rough=.6, glow=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
    if glow: b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = 6
    MATS[name] = m
mat('Steel', (.16, .17, .17), .8, .5); mat('Rust', (.22, .1, .05), .4, .8); mat('Dark', (.03, .03, .035), .3, .6)
mat('Flesh', (.05, .16, .07), 0, .28); mat('Vein', (.2, .9, .4), 0, .3, (.15, 1., .4)); mat('Cable', (.02, .02, .02), 0, .5)
parts = {k: [] for k in MATS}
def add(verts, faces, m, smooth=False):
    me = bpy.data.meshes.new(m); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    if smooth: me.polygons.foreach_set('use_smooth', [True]*len(me.polygons))
    o = bpy.data.objects.new(m, me); bpy.context.collection.objects.link(o); me.materials.append(MATS[m]); parts[m].append(o); return o
def box(c, s, m, rot=None):
    v = [Vector((x*s[0]/2, y*s[1]/2, z*s[2]/2)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
    if rot: v = [rot @ p for p in v]
    return add([p+Vector(c) for p in v], [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)], m)
def ring(r0, r1, z0, z1, m, n=72, a0=0, a1=math.tau):
    full = a1-a0 > 6.28; k = n if full else n+1; v = []; f = []
    for i in range(k):
        a = a0+(a1-a0)*i/n; c, s = math.cos(a), math.sin(a)
        v += [(r0*c, r0*s, z0), (r1*c, r1*s, z0), (r1*c, r1*s, z1), (r0*c, r0*s, z1)]
    for i in range(n):
        p, q = i*4, ((i+1) % k)*4
        for j in range(4): f.append((p+j, q+j, q+(j+1) % 4, p+(j+1) % 4))
    return add(v, f, m)
def tube(pts, r, m, seg=8, taper=None):
    """A pipe through these points."""
    pts = [Vector(p) for p in pts]; v = []; f = []; up = None
    for i, p in enumerate(pts):
        d = (pts[min(i+1, len(pts)-1)]-pts[max(i-1, 0)]).normalized()
        if up is None: up = d.orthogonal().normalized()
        up = (up-d*up.dot(d)).normalized(); s = d.cross(up); k = r*(taper(i/(len(pts)-1)) if taper else 1)
        v += [p+(up*math.cos(a*math.tau/seg)+s*math.sin(a*math.tau/seg))*k for a in range(seg)]
    for i in range(len(pts)-1):
        for a in range(seg): f.append((i*seg+a, i*seg+(a+1) % seg, (i+1)*seg+(a+1) % seg, (i+1)*seg+a))
    f.append(tuple(reversed(range(seg)))); f.append(tuple(range(len(v)-seg, len(v)))); return add(v, f, m, True)
def smooth(pts, n=6):
    P = [Vector(p) for p in pts]; P = [P[0]*2-P[1]]+P+[P[-1]*2-P[-2]]; out = []
    for i in range(1, len(P)-2):
        for k in range(n):
            t = k/n; a, b, c, d = P[i-1:i+3]; out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return out+[P[-2]]
def solid(o, t):
    m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = t; m.offset = 0; return o
pol = lambda r, a, z: Vector((r*math.cos(a), r*math.sin(a), z))

# ---- the pedestal
ring(0.0, 2.72, 0, .22, 'Dark'); ring(2.3, 2.62, .22, .42, 'Steel'); ring(1.7, 2.32, .22, .56, 'Rust')
for i in range(36): box(pol(2.47, i*math.tau/36, .45), (.07, .07, .07), 'Rust', Matrix.Rotation(i*math.tau/36, 3, 'Z'))
# ---- the vessel: torn open at the side the player comes from (towards -y and +x), its edge peeled outwards
def shell(r, z0, height, m, bulge, steps=16, seg=132, down=False):
    v = []; f = []
    for i in range(seg):
        a = i*math.tau/seg; h = height(a)
        for k in range(steps+1):
            t = k/steps; z = z0+(h if not down else -h)*t; peel = max(0, t-.55)/.45
            n = noise.noise((math.cos(a)*2.5, math.sin(a)*2.5, z*1.2)); rr = r+bulge*peel**2*(.6+1.1*noise.noise((math.cos(a)*4, math.sin(a)*4, 7)))+.035*n
            v.append(pol(rr, a, z))
    for i in range(seg):
        for k in range(steps): p, q = i*(steps+1)+k, ((i+1) % seg)*(steps+1)+k; f.append((p, q, q+1, p+1))
    return solid(add(v, f, m, True), .07)
def tear(a, base, amp, seed):
    x, y = math.cos(a), math.sin(a); wound = max(0, math.cos(a+math.radians(62)))**3
    return max(.12, base+amp*noise.noise((x*2, y*2, seed))+.35*amp*noise.noise((x*9, y*9, seed))-1.05*wound+.16*abs(math.sin(a*11+3*noise.noise((x*3, y*3, seed)))))
shell(1.92, .5, lambda a: tear(a, 1.55, .85, 3), 'Steel', .42)
shell(2.12, .5, lambda a: tear(a, .85, .5, 11), 'Rust', .5)
for z in (.75, 1.12): ring(2.0, 2.2, z, z+.1, 'Rust', 72, math.radians(-10), math.radians(255))
for i in range(20):
    a = math.radians(-4+i*13.4); box(pol(2.17, a, 1.0), (.09, .13, 1.0), 'Steel', Matrix.Rotation(a, 3, 'Z'))
# ---- the lid, thrown up against the ceiling, with what is left of the control rods
shell(1.95, 6.0, lambda a: .55+.45*noise.noise((math.cos(a)*2, math.sin(a)*2, 21))+.12*abs(math.sin(a*9)), 'Steel', .3, down=True)
ring(0, 2.65, 5.82, 6.0, 'Rust'); ring(1.85, 2.5, 5.6, 5.83, 'Dark')
for i in range(19):
    r = 0 if i == 0 else .62 if i < 7 else 1.22; a = i*math.tau/6 if i < 7 else i*math.tau/12; p = pol(r, a, 0); L = random.uniform(.5, 1.7); bend = Vector((random.gauss(0, .16), random.gauss(0, .16), 0))
    tube([p+Vector((0, 0, 5.85)), p+Vector((0, 0, 5.85-L*.6))+bend*.3, p+Vector((0, 0, 5.85-L))+bend], .055, 'Steel'); ring_at = p+Vector((0, 0, 5.62))
    box(ring_at, (.17, .17, .1), 'Rust')
# ---- the pipes that fed it: from the floor, over the edge or broken off
for i, d in enumerate((18, 74, 112, 156, 201, 238, 330)):
    a = math.radians(d); r = 2.95; hi = random.uniform(.9, 1.4); broken = i in (2, 6)
    pts = [pol(r, a, 0), pol(r, a, hi*.7), pol(r-.12, a, hi), pol(r-.5, a, hi+.12), pol(2.0, a, hi+.12)] if not broken else [pol(r, a, 0), pol(r, a, .6), pol(r+.05, a+.03, 1.05), pol(r+.28, a+.1, 1.5)]
    tube(smooth(pts), .11, 'Rust', 12)
    for z in (.12, hi*.55): ring_o = tube([pol(r, a, z), pol(r, a, z+.07)], .17, 'Steel', 12)
for i, d in enumerate((40, 95, 175, 265, 300)):
    a = math.radians(d); tube([pol(2.55, a, 5.95), pol(2.5, a, 5.0-.3*(i % 3)), pol(2.44+.1*(i % 2), a+.05, 4.3-.3*(i % 3))], .09, 'Rust', 10); tube([pol(2.55, a, 5.55), pol(2.55, a, 5.48)], .15, 'Steel', 10)
# ---- cables hanging out of the lid
for i in range(17):
    a = random.uniform(0, math.tau); b = a+random.uniform(-.5, .5); r = random.uniform(1.2, 2.4); z = random.uniform(2.7, 4.6)
    tube(smooth([pol(r, a, 5.7), pol(r+.12, a, 4.9), pol(r+.25, (a+b)/2, (z+4.6)/2), pol(r+.15, b, z)], 7), random.uniform(.014, .034), 'Cable', 6)
# ---- the railing
R = 3.6
for i in range(24):
    a = i*math.tau/24+.06; fallen = i in (19, 20)
    tilt = Matrix.Rotation(.55, 3, Vector((-math.sin(a), math.cos(a), 0))) if fallen else Matrix.Identity(3); base = pol(R, a, 0)
    tube([base, base+tilt @ Vector((0, 0, 1.03))], .025, 'Rust', 8); box(base+Vector((0, 0, .015)), (.14, .14, .03), 'Dark', Matrix.Rotation(a, 3, 'Z'))
for z, r in ((1.03, .028), (.56, .018)): tube([pol(R, math.radians(-68+i*3.6)+.06, z) for i in range(88)], r, 'Rust', 8)
ring(R-.1, R+.12, 0, .1, 'Dark')

# ---- the living thing
mb = bpy.data.metaballs.new('M'); mb.resolution = .085; mb.threshold = .55; mo = bpy.data.objects.new('M', mb); bpy.context.collection.objects.link(mo)
def ball(p, r): e = mb.elements.new(); e.co = p; e.radius = r*1.45
def chain(pts, r0, r1, step=.2):
    P = smooth(pts, 10); L = sum((P[i+1]-P[i]).length for i in range(len(P)-1)); d = 0; last = -1
    for i, p in enumerate(P):
        if i: d += (p-P[i-1]).length
        if d-last*step >= step or i == 0: ball(p, r0+(r1-r0)*d/L); last = d/step if i else 0
spine = lambda z: Vector((.22*math.sin(z*1.1), .2*math.cos(z*1.4)-.12, 0))
for i in range(12): z = .5+i*.13; ball(spine(z)+Vector((0, 0, z)), 1.42-.2*abs(z-1.1))
for i in range(15): z = 1.9+i*.17; ball(spine(z)+Vector((0, 0, z)), max(.42, .98-.27*(z-1.9)+.1*math.sin(z*4)))
for i in range(46): # swellings
    z = random.uniform(.7, 3.9); a = random.uniform(0, math.tau); w = (1.36 if z < 1.9 else max(.5, 1.28-.42*(z-1.9))); ball(spine(z)+pol(w*.86, a, z), random.uniform(.22, .46))
for d, top in ((10, 5.7), (95, 5.75), (170, 5.6), (235, 5.8), (300, 5.7)): # up into the lid
    a = math.radians(d); chain([spine(2.8)+pol(.45, a, 2.8), pol(.85, a+.3, 3.9), pol(.7+.5*random.random(), a+.5, 4.8), pol(1.0+.6*random.random(), a+.3, top)], .4, .15)
for d, far in ((-95, 3.35), (-62, 3.9), (-35, 3.2), (-120, 2.9)): # out through the wound, down to the floor
    a = math.radians(d); chain([pol(.9, a, 1.25), pol(1.75, a+.05, 1.15), pol(2.35, a-.03, .72), pol(2.8, a+.06, .22), pol(far, a+.12, .06)], .46, .14)
for d in (25, 80, 130, 190, 245): # over the edge
    a = math.radians(d); z = .5+tear(a, 1.55, .85, 3); chain([pol(1.0, a, 1.7), pol(1.65, a, z+.05), pol(2.12, a+.05, z+.1), pol(2.42, a+.1, z-.4), pol(2.36, a+.06, z-1.0)], .4, .13)
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(mo.evaluated_get(dg)); bpy.data.objects.remove(mo)
bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.004)
seen = set(); keep = [] # only the big piece
for v in bm.verts:
    if v in seen: continue
    st = [v]; seen.add(v); isl = []
    while st:
        w = st.pop(); isl.append(w)
        for e in w.link_edges:
            o = e.other_vert(w)
            if o not in seen: seen.add(o); st.append(o)
    if len(isl) < 1500: keep += isl
bmesh.ops.delete(bm, geom=keep, context='VERTS'); bmesh.ops.smooth_vert(bm, verts=bm.verts, factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True); bm.normal_update()
def folds(p):
    q = Vector((p.x*2.1, p.y*2.1, p.z*1.1)); q += Vector((noise.noise(q), noise.noise(q+Vector((9, 0, 0))), 0))*.7
    return -.13*max(0, 1-abs(noise.noise(q*1.25))*2.6)**2-.05*max(0, 1-abs(noise.noise(q*3.1))*3)**2+.03*noise.noise(p*6)+.012*noise.noise(p*15)
mv = [(v, v.normal*folds(v.co)) for v in bm.verts]
for v, d in mv: v.co += d; v.co.z = min(max(v.co.z, .015 if v.co.xy.length > 2.72 else .2), 5.86)
bm.normal_update(); bmesh.ops.triangulate(bm, faces=bm.faces); fl = bpy.data.meshes.new('Flesh'); bm.to_mesh(fl); fl.polygons.foreach_set('use_smooth', [True]*len(fl.polygons)); fl.materials.append(MATS['Flesh'])
fo = bpy.data.objects.new('Flesh', fl); bpy.context.collection.objects.link(fo); parts['Flesh'] = [fo]; tree = BVHTree.FromBMesh(bm); bm.free()
# ---- its veins crawl over the surface, upwards, and fork; they keep away from one another
verts = [v.co.copy() for v in fl.vertices]; used = {}; ids = iter(range(10**6))
key = lambda p: (int(p.x//.1), int(p.y//.1), int(p.z//.1))
def crowded(p, me, gap):
    x, y, z = key(p)
    return any((q-p).length < gap and w != me for i in (-1, 0, 1) for j in (-1, 0, 1) for k in (-1, 0, 1) for q, w in used.get((x+i, y+j, z+k), ()))
def vein(p, d, L, r, depth=0, parent=None):
    me = next(ids); pts = []; n = int(L/.05); own = []
    for i in range(n):
        hit, nor, _, _ = tree.find_nearest(p)
        if hit is None or (i > 3 and crowded(hit, me, .095)) or hit.z > 5.6: break
        pts.append(hit+nor*r*.1); own.append(hit)
        turn = Vector([noise.noise(hit*2.6+Vector(o)) for o in ((depth*3, 0, 0), (0, 5, 0), (0, 0, 8))]); d = d+turn*.4+Vector((0, 0, .05))
        d = (d-nor*d.dot(nor)).normalized(); p = hit+d*.05
        if depth < 3 and i > 5 and random.random() < .085: vein(p, (d+nor.cross(d)*random.choice((-1, 1))*1.2).normalized(), L*(1-i/n)*.8, r*.66, depth+1, me)
    for q in own: used.setdefault(key(q), []).append((q, me))
    if len(pts) > 6: tube(pts, r, 'Vein', 5, lambda t: max(.14, (1-t)**.6*(1+.2*math.sin(t*31))))
starts = []
for v in random.sample(verts, len(verts)):
    if v.z > .35 and all((v-q).length > .62 for q in starts): starts.append(v)
print('CORE veins from', len(starts), 'places')
for v in sorted(starts, key=lambda v: v.z): vein(v, Vector((random.gauss(0, .4), random.gauss(0, .4), 1)).normalized(), random.uniform(1.2, 2.8), random.uniform(.013, .027))

# ---- one object for each material, box-projected UVs (1 unit = 1 m), out
bpy.ops.object.select_all(action='DESELECT'); final = []
for m, os in parts.items():
    if not os: continue
    for o in os:
        bpy.context.view_layer.objects.active = o; o.select_set(True)
        for md in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=md.name)
        o.select_set(False)
    for o in os: o.select_set(True)
    bpy.context.view_layer.objects.active = os[0]
    if len(os) > 1: bpy.ops.object.join()
    o = os[0]; o.name = 'Core_'+m; me = o.data
    if m not in ('Flesh', 'Vein'): bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    uv = me.uv_layers.new(name='UVMap') if not me.uv_layers else me.uv_layers[0]
    for p in me.polygons:
        n = p.normal; k = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices: c = me.vertices[me.loops[li].vertex_index].co; uv.data[li].uv = (c.y, c.z) if k == 0 else (c.x, c.z) if k == 1 else (c.x, c.y)
    o.select_set(False); final.append(o); print('CORE', o.name, len(me.vertices), 'verts', sum(len(p.vertices)-2 for p in me.polygons), 'tris')
for o in final: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', use_selection=True, export_apply=True, export_animations=False)
# ---- pictures
sc = bpy.context.scene; sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x, sc.render.resolution_y = 760, 620; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.05, .055, .06, 1); sc.view_settings.view_transform = 'AgX'
def lamp(p, e, c): l = bpy.data.lights.new('l', 'POINT'); l.energy = e; l.color = c; l.shadow_soft_size = .4; o = bpy.data.objects.new('l', l); o.location = p; bpy.context.collection.objects.link(o)
lamp((5, -6, 5), 900, (1, .85, .7)); lamp((-6, -3, 4.5), 500, (.7, .85, 1)); lamp((3, 5, 5), 400, (1, .8, .6))
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); bpy.context.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 24
for n, (p, t) in {'front': ((2.6, -7.6, 1.7), (0, 0, 2.7)), 'side': ((-7.6, 1.5, 1.7), (0, 0, 2.7)), 'close': ((2.2, -4.3, 1.7), (.3, -.6, 1.9))}.items():
    cam.location = p; cam.rotation_euler = (Vector(t)-Vector(p)).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = f'{PIC}/core_{n}.png'; bpy.ops.render.render(write_still=True)
print('CORE done')
