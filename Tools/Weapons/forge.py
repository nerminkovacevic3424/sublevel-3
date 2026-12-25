"""Makes the worn weapons of SUBLEVEL 3:  blender -b --factory-startup -P forge.py -- <Name> [picture folder]
Takes the parts from In/<Name> (made by WeaponExport in Unity), adds pieces, wears everything down, bakes one picture set
and writes Out/<Name>.glb. Pivots and part names stay the same, so grips, sights and moving parts keep working."""
import sys; sys.path.insert(0, 'D:/HorrorShooter/Tools/Weapons')
from load import *; import math, random, time, bmesh
from mathutils import Vector, Matrix, noise, bvhtree
V = Vector; T0 = time.time(); NAME, *REST = sys.argv[sys.argv.index('--') + 1:]
def log(*a): print('FORGE', NAME, '%.0fs' % (time.time() - T0), *a, flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; P, IMG = load(NAME); rnd = random.Random(7); X = []
G = lambda x, y, z: V(U(x, y, z))                     # gun space: x right, y up, z forward
def sel(obs):
    if bpy.context.object and bpy.context.object.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
def bvh(ob): return bvhtree.BVHTree.FromPolygons([v.co + ob.location for v in ob.data.vertices], [p.vertices for p in ob.data.polygons])
def look(ob, frm, d): return bvh(ob).ray_cast(V(frm), V(d))

# ---------------------------------------------------------------- extra pieces (everything in gun space, metres)
def add(vs, fs, part, col, metal=0., rough=.6, cloth=0., smooth=True, bevel=0.):
    me = bpy.data.meshes.new('x'); me.from_pydata([V(v) for v in vs], [], fs); ob = bpy.data.objects.new('x', me); sc.collection.objects.link(ob); sel([ob])
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    if bevel: m = ob.modifiers.new('b', 'BEVEL'); m.width = bevel; m.segments = 2; m.limit_method = 'ANGLE'; bpy.ops.object.modifier_apply(modifier='b')
    if smooth: bpy.ops.object.shade_smooth_by_angle(angle=.7)
    X.append((ob, part, dict(col=col, metal=metal, rough=rough, cloth=cloth))); return ob
def box(c, size, part, col, rot=(0, 0, 0), bevel=.0012, **k):
    M = Matrix.Rotation(rot[1], 3, 'Y') @ Matrix.Rotation(rot[0], 3, 'X') @ Matrix.Rotation(rot[2], 3, 'Z'); vs = [G(*(V(c) + M @ V([size[i] * s[i] / 2 for i in range(3)]))) for s in [(a, b, d) for a in (-1, 1) for b in (-1, 1) for d in (-1, 1)]]
    return add(vs, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], part, col, bevel=bevel, **k)
def tube(pts, r, part, col, sides=12, caps=True, **k):
    pts = [G(*p) for p in pts]; r = r if isinstance(r, list) else [r] * len(pts); vs, fs = [], []; ref = None
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); a = (d.orthogonal() if ref is None else ref - d * ref.dot(d)).normalized(); ref = a; b = d.cross(a)
        vs += [p + (a * math.cos(2 * math.pi * j / sides) + b * math.sin(2 * math.pi * j / sides)) * r[i] for j in range(sides)]
    for i in range(len(pts) - 1): fs += [(i * sides + j, i * sides + (j + 1) % sides, (i + 1) * sides + (j + 1) % sides, (i + 1) * sides + j) for j in range(sides)]
    if caps: fs += [tuple(range(sides)), tuple(range(len(vs) - sides, len(vs)))]
    return add(vs, fs, part, col, **k)
def wrap(ob, a, b, turns, part, col, thick=.0014, seg=30, far=.09, cloth=1., tail=True, only=None, **k):
    """A band wound round whatever stands between a and b."""
    t = bvh(ob); a, b = G(*a), G(*b); d = (b - a).normalized(); e = d.orthogonal().normalized(); f = d.cross(e); L = (b - a).length; w = L / turns * 1.35; n = int(turns * seg); vs, fs = [], []; acr = 4; last = {}
    for i in range(n + 1):
        ang = 2 * math.pi * i / seg; o = e * math.cos(ang) + f * math.sin(ang); mid = L * i / n
        for j in range(acr + 1):
            s = min(max(mid + (j / acr - .5) * w, -.001), L + .001) + .0006 * noise.noise(V((i * .21, j, 3.))); c = a + d * s; h = t.ray_cast(c + o * far, -o)
            r = far - h[3] if h[0] else last.get(j, .02); r = min(r, last.get(j, r) + .006); last[j] = r
            vs.append(c + o * (r + thick * (.45 + .8 * j / acr) + .0005 * noise.noise(c * 260 + o * 9)))
    for i in range(n): fs += [(i * (acr + 1) + j, i * (acr + 1) + j + 1, (i + 1) * (acr + 1) + j + 1, (i + 1) * (acr + 1) + j) for j in range(acr)]
    x = add(vs, fs, part, col, cloth=cloth, **k); sel([x]); m = x.modifiers.new('s', 'SOLIDIFY'); m.thickness = thick; m.offset = -1; bpy.ops.object.modifier_apply(modifier='s'); return x
RUST, STEEL, BLACK, BRASS, CLOTH, TAPE, CORD, LEATHER = (.16, .07, .03), (.32, .32, .33), (.025, .025, .028), (.62, .4, .13), (.2, .17, .12), (.2, .2, .21), (.06, .07, .04), (.11, .05, .025)
def side_x(ob, y, z, left=True): h = look(ob, G(-.2 if left else .2, y, z), G(1 if left else -1, 0, 0)); return -h[0].x if h[0] else 0.
EDGE = dict(wear=1.45, dirt=1.15, blood=.25, rust=.3)

if NAME == 'Pistol':
    lo = min((v.co + P['Body'].location).z for v in P['Body'].data.vertices); zb = -max(v.co.y for v in P['Body'].data.vertices if v.co.z < lo + .006) + .014
    tube([(0, lo + .004, zb), (0, lo - .004, zb - .001), (.004, lo - .008, zb - .004), (0, lo - .011, zb - .008), (-.004, lo - .008, zb - .008), (0, lo - .003, zb - .008), (0, lo + .004, zb - .008)], .0011, 'Body', STEEL, 8, metal=1., rough=.35)
elif NAME == 'Revolver':
    c = V((.0, .0276, .039)); z0 = min(-(v.co + P['Cylinder'].location).y for v in P['Cylinder'].data.vertices)
    for i in range(6): a = math.pi / 3 * i + math.pi / 6; q = c + V((math.cos(a) * .0112, math.sin(a) * .0112, 0)); q.z = z0; tube([q + V((0, 0, .001)), q - V((0, 0, .0011))], .0048, 'Cylinder', BRASS, 14, metal=1., rough=.3); tube([q - V((0, 0, .0009)), q - V((0, 0, .0013))], .0021, 'Cylinder', (.45, .3, .12), 10, metal=1., rough=.45)
    wrap(P['Body'], (0, -.052, -.05), (0, -.066, -.055), 3, 'Body', BLACK, .0011, cloth=.4, rough=.75)
elif NAME == 'SMG':
    wrap(P['Body'], (0, .03, .115), (0, .03, .185), 5, 'Body', CLOTH, .0016, rough=.95); wrap(P['Magazine'], (0, -.118, -.006), (0, -.104, -.006), 2, 'Magazine', (.45, .42, .3), .0009, cloth=.3, rough=.6)
elif NAME == 'Shotgun':
    z0, y = .034, .012; x = side_x(P['Body'], y, z0 + .03) - .0035; box((x + .001, y, z0 + .03), (.004, .044, .122), 'Body', BLACK, bevel=.0015, rough=.7, cloth=.5)
    for i in range(5):                                   # five more on the side
        z = z0 - .018 + .0238 * i; q = V((x - .0105, y, z)); dy = .0012 * (i % 2); col = (.36, .025, .02) if i != 3 else (.3, .02, .018)
        tube([q + V((0, .036 + dy, 0)), q + V((0, .035 + dy, 0)), q + V((0, -.017 + dy, 0))], [.0078, .0097, .0098], 'Body', col, 18, rough=.42); tube([q + V((0, -.016 + dy, 0)), q + V((0, -.029 + dy, 0)), q + V((0, -.0292 + dy, 0)), q + V((0, -.031 + dy, 0))], [.0102, .0102, .0112, .0112], 'Body', BRASS, 18, metal=1., rough=.3)
    for dy in (.013, -.008):
        pts = []
        for i in range(5):
            z = z0 - .018 + .0238 * i; pts += [(x - .001, y + dy, z - .0119), (x - .013, y + dy, z - .0098), (x - .0215, y + dy, z), (x - .013, y + dy, z + .0098)]
        pts.append((x - .001, y + dy, z0 - .018 + .0238 * 4 + .0119)); vs = [G(a, b + s, c) for a, b, c in pts for s in (-.005, .005)]; ob = add(vs, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(pts) - 1)], 'Body', BLACK, cloth=1., rough=.9); sel([ob]); m = ob.modifiers.new('s', 'SOLIDIFY'); m.thickness = .0014; m.offset = 0; bpy.ops.object.modifier_apply(modifier='s')
    wrap(P['Body'], (0, -.052, -.2), (0, -.082, -.3), 5, 'Body', LEATHER, .0018, cloth=.35, rough=.6); wrap(P['Pump'], (0, .0, .33), (0, .0, .355), 2, 'Pump', TAPE, .0009, cloth=.3, rough=.55)
    for i in range(6): t = i / 5; box((side_x(P['Body'], -.056 - .024 * t, -.21 - .08 * t) - .002, -.056 - .024 * t, -.21 - .08 * t), (.0016, .014, .002), 'Body', (.3, .25, .17), rot=(.7 * (-1) ** i, 0, 0), bevel=.0004, rough=.9, cloth=1.)
elif NAME == 'Rifle':
    m = P['Magazine']; me = m.data.copy(); cz = [v.co.z for v in me.vertices]; mid = (min(cz) + max(cz)) / 2                    # its twin, upside down
    for v in me.vertices: v.co = V((-v.co.x, v.co.y, 2 * mid - v.co.z)); 
    ys = [v.co.y for v in m.data.vertices]
    tw = bpy.data.objects.new('twin', me); tw.location = m.location; sc.collection.objects.link(tw)
    for v in me.vertices: v.co = V((-v.co.x, v.co.y, v.co.z)); v.co.x += .0275; v.co.z -= .048
    me.flip_normals(); X.append((tw, 'Magazine', None))
    j = me.copy(); jo = bpy.data.objects.new('j', j); jo.location = m.location; sc.collection.objects.link(jo); k = m.copy(); k.data = m.data.copy(); sc.collection.objects.link(k); sel([k, jo]); bpy.ops.object.join(); my = -.0138
    for y in (-.092, -.128): q = look(k, G(-.2, y, .15), G(1, 0, 0)); zc = [-(v.co + k.location).y for v in k.data.vertices if abs((v.co + k.location).z - y) < .02]; zc = (min(zc) + max(zc)) / 2; wrap(k, (my, y - .011, zc), (my, y + .011, zc), 3, 'Magazine', TAPE, .0011, cloth=.3, rough=.5)
    bpy.data.objects.remove(k)
    top = look(P['Body'], G(0, .3, .3), G(0, -1, 0))[0].z; box((0, top + .013, .33), (.034, .024, .062), 'Body', (.1, .085, .05), bevel=.003, rough=.75); box((0, top + .004, .33), (.024, .008, .07), 'Body', BLACK, rough=.6)
    for sx in (-.009, .008): tube([(sx, top + .014, .359), (sx, top + .014, .3645)], .0052, 'Body', BLACK, 14, rough=.3)
    tube([(.0, top + .02, .3), (-.008, top + .02, .285), (-.018, top + .008, .26), (-.026, .03, .235), (-.027, .012, .215)], .0021, 'Body', BLACK, 8, rough=.5)
    wrap(P['Body'], (0, -.06, -.027), (0, -.1, -.045), 4, 'Body', CORD, .0015, rough=.95)
elif NAME == 'FlareGun':
    wrap(P['Barrel'], (0, .036, .095), (0, .036, .118), 2, 'Barrel', BLACK, .0009, cloth=.3, rough=.5); EDGE.update(wear=1.2, rust=0., dirt=1.7, blood=.5)
elif NAME == 'FireAxe':
    EDGE.update(blood=1.3, rust=.8, dirt=1.2)
    y = .47; cz = [-(v.co).y for v in P['Body'].data.vertices if abs(v.co.z - y) < .02]; zc = (min(cz) + max(cz)) / 2; wrap(P['Body'], (0, y - .03, zc), (0, y + .03, zc), 5, 'Body', CLOTH, .0022, rough=.95)
elif NAME == 'Pipe':
    EDGE.update(blood=1.2, rust=1.3, dirt=1.2); wrap(P['Body'], (0, -.165, 0), (0, -.02, 0), 8, 'Body', CLOTH, .0022, rough=.95)
    for y in (-.155, -.03): tube([(math.cos(a) * .0235, y + .0007 * a, math.sin(a) * .0235) for a in [i * .45 for i in range(30)]], .0011, 'Body', (.25, .2, .12), 6, cloth=1., rough=.9)
    pts = [];  n = 150                                                             # barbed wire, seven times round
    for i in range(n): a = i / n * 2 * math.pi * 7; pts.append((math.cos(a) * (.0225 + .002 * math.sin(i * .9)), .235 + .15 * i / n + .006 * math.sin(a * .5), math.sin(a) * (.0225 + .002 * math.cos(i * 1.3))))
    tube(pts, .0012, 'Body', (.24, .17, .12), 6, metal=1., rough=.55)
    for i in range(4, n, 7):
        p = V(pts[i]); o = V((p.x, 0, p.z)).normalized(); d = (V(pts[min(i + 1, n - 1)]) - V(pts[i - 1])).normalized(); u = o.cross(d)
        for s in (-1, 1): q = (o * .8 + u * .8 * s + d * .3 * s).normalized(); tube([p - q * .003, p + q * .005, p + q * .0135], [.001, .0009, .0002], 'Body', (.3, .26, .22), 5, metal=1., rough=.45)
        tube([p + (o * math.cos(t) + u * math.sin(t)) * .0021 + d * .0009 * (t - 3) for t in [j * .9 for j in range(8)]], .0009, 'Body', (.24, .18, .13), 5, metal=1., rough=.5)
    tube([(0, .418, 0), (0, .421, 0), (0, .446, 0), (0, .449, 0)], [.0265, .028, .028, .0265], 'Body', RUST, 8, smooth=False, metal=.8, rough=.7, bevel=.001)
log('pieces', len(X))

# ---------------------------------------------------------------- one mesh, one atlas, then the parts again
names = list(P); allobs = []
for nm, ob in P.items(): X.append((ob, nm, None))
for ob, part, k in X:
    me = ob.data
    for a, d in (('col', (1, 1, 1)), ('metal', 0.), ('rough', .5), ('cloth', 0.)):
        v = (k or {}).get(a, d); at = me.attributes.new(a, 'FLOAT_VECTOR' if a == 'col' else 'FLOAT', 'POINT'); at.data.foreach_set('vector' if a == 'col' else 'value', np.tile(v, len(me.vertices)).astype(float))
    me.attributes.new('extra', 'FLOAT', 'POINT').data.foreach_set('value', np.full(len(me.vertices), 1. if k else 0.)); me.attributes.new('part', 'INT', 'FACE').data.foreach_set('value', np.full(len(me.polygons), names.index(part)))
    if not me.uv_layers: sel([ob]); me.uv_layers.new(name='orig'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.1, island_margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
    sel([ob]); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); allobs.append(ob)
piv = {nm: V((0, 0, 0)) for nm in names}
import struct as _s
b = open(HERE + 'In/' + NAME + '/parts.bin', 'rb').read(); o = 4
for _ in names: nm = b[o:o + 16].decode().strip(); piv[nm] = V(U(*_s.unpack_from('<3f', b, o + 16))); nv, nt = _s.unpack_from('<2i', b, o + 28); o += 36 + nv * 32 + nt * 4
sel(allobs); bpy.ops.object.join(); one = bpy.context.object; me = one.data; at = me.uv_layers.new(name='atlas'); me.uv_layers.active = at; at.active_render = True
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True, scale=True, merge_overlap=False, margin_method='SCALED', margin=.0012, shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT')
log('joined', len(me.polygons), 'faces')

# ---------------------------------------------------------------- the material
m = bpy.data.materials.new('u'); m.use_nodes = True; nt = m.node_tree; N, Lk = nt.nodes, nt.links; N.clear()
def node(t, **k):
    n = N.new('ShaderNode' + t)
    for a, v in k.items():
        if a.startswith('i_'): n.inputs[a[2:].replace('_', ' ')].default_value = v
        else: setattr(n, a, v)
    return n
def put(x, s):
    if hasattr(x, 'links'): Lk.new(x, s)
    elif not hasattr(s.default_value, '__len__'): s.default_value = float(x)
    else: n = len(s.default_value); x = tuple(x) if isinstance(x, tuple) else (x,) * 3; s.default_value = x if len(x) == n else (*x, 1.)[:n]
def M(op, a, b=0., c=0., cl=False):
    n = node('Math', operation=op, use_clamp=cl); [put(x, n.inputs[i]) for i, x in enumerate((a, b, c))]; return n.outputs[0]
def mix(f, a, b, mode='MIX'): n = node('MixRGB', blend_type=mode); [put(x, n.inputs[i]) for i, x in enumerate((f, a, b))]; return n.outputs[0]
def step(x, a, b): n = node('MapRange', interpolation_type='SMOOTHSTEP'); put(x, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b; return n.outputs[0]
A = lambda n, v=False: node('Attribute', attribute_name=n).outputs['Vector' if v else 'Fac']
geo = node('NewGeometry'); pos = geo.outputs['Position']
def nz(s, det=5., stretch=None, rough=.5):
    n = node('TexNoise', i_Scale=s, i_Detail=det, i_Roughness=rough); q = pos
    if stretch: mp = node('Mapping'); mp.inputs['Scale'].default_value = stretch; mp.inputs['Rotation'].default_value = (.5, .3, .8); Lk.new(pos, mp.inputs[0]); q = mp.outputs[0]
    Lk.new(q, n.inputs['Vector']); return n.outputs['Fac']
uvn = node('UVMap', uv_map='orig').outputs[0]
def tx(im): n = node('TexImage', image=im); Lk.new(uvn, n.inputs[0]); return n
TONE = dict(FireAxe=(.6, .33, .33), FlareGun=(.55, .45, .4)).get(NAME); ex = A('extra'); t = tx(IMG['color']); base = mix(1., t.outputs[0], tuple(min(x, 1.) if NAME != 'x' else x for x in IMG['tint'][:3]), 'MULTIPLY')
gain = max(IMG['tint'][:3]); base = mix(1., base, (max(1., gain),) * 3, 'MULTIPLY') if gain > 1 else base
if TONE: base = mix(1., base, TONE, 'MULTIPLY')
if IMG['mask']: k = tx(IMG['mask']); met = k.outputs[0]; rou = M('SUBTRACT', 1., M('MULTIPLY', k.outputs[1], IMG['tint'][3]))
else: met, rou = 0., .6
base = mix(ex, base, A('col', True)); met = mix(ex, met, A('metal')); rou = mix(ex, rou, A('rough')); cloth = M('MULTIPLY', A('cloth'), ex)
hard = M('SUBTRACT', 1., cloth, cl=True); ismetal = step(met, .3, .7)
# rounded edges, and where they rub
bev = node('Bevel', samples=6); bev.inputs['Radius'].default_value = .0011; bv2 = node('Bevel', samples=6); bv2.inputs['Radius'].default_value = .0026
dt = node('VectorMath', operation='DOT_PRODUCT'); Lk.new(bv2.outputs[0], dt.inputs[0]); Lk.new(geo.outputs['Normal'], dt.inputs[1]); edge = step(M('SUBTRACT', 1., dt.outputs['Value']), .004, .07)
ao = node('AmbientOcclusion', samples=6, only_local=True); ao.inputs['Distance'].default_value = .009; ain = node('AmbientOcclusion', samples=6, only_local=True, inside=True); ain.inputs['Distance'].default_value = .004
cav = step(M('SUBTRACT', 1., ao.outputs['AO']), .12, .75); convex = step(M('SUBTRACT', 1., ain.outputs['AO']), .35, .9)
big, fine = nz(38., 6., rough=.6), nz(330., 5., rough=.65)
wear = M('MULTIPLY', M('MULTIPLY', M('MULTIPLY', edge, step(M('ADD', big, M('MULTIPLY', fine, .45)), .55, .86)), M('SUBTRACT', 1., cav, cl=True)), hard); wear = M('MULTIPLY', wear, EDGE['wear'], cl=True)
rub = M('MULTIPLY', M('MULTIPLY', step(nz(24., 4.), .57, .72), step(fine, .42, .62)), M('MULTIPLY', hard, .33 * EDGE['wear']))
s1 = step(nz(60., 2., (1., 26., 1.)), .70, .735); s2 = step(nz(70., 2., (24., 1., 3.)), .715, .745); scr = M('MULTIPLY', M('MAXIMUM', s1, s2), M('MULTIPLY', hard, .75))
bare = mix(ismetal, mix(.12, mix(1., base, (1.9, 1.8, 1.7), 'MULTIPLY'), (.55, .5, .45)), (.46, .45, .435)); al = M('MAXIMUM', M('MAXIMUM', wear, rub), M('MULTIPLY', scr, .7), cl=True)
col = mix(al, base, bare); 
if NAME == 'FireAxe':
    zz = node('SeparateXYZ'); Lk.new(pos, zz.inputs[0]); ys = [v.co.y for v in me.vertices if v.co.z > .5]; lo_ = min(ys); w_ = M('MULTIPLY', M('SUBTRACT', 1., step(M('ADD', zz.outputs[1], M('MULTIPLY', M('SUBTRACT', nz(60.), .5), .02)), lo_ + .010, lo_ + .022)), step(zz.outputs[2], .48, .5)); al = M('MAXIMUM', al, w_); ismetal = M('MAXIMUM', ismetal, w_); col = mix(w_, col, (.42, .41, .4)); met = mix(w_, met, 1.)
rou = mix(M('MULTIPLY', al, ismetal), rou, .3); rou = mix(M('MULTIPLY', al, M('SUBTRACT', 1., ismetal)), rou, .7)
# cloth: threads
def wave(d): n = node('TexWave', wave_type='BANDS', bands_direction=d, i_Scale=260., i_Distortion=1.2, i_Detail=1.); Lk.new(pos, n.inputs['Vector']); return n.outputs['Fac']
weave = M('MULTIPLY', M('ADD', M('ADD', wave('X'), wave('Y')), wave('Z')), .333); col = mix(M('MULTIPLY', cloth, .75), col, mix(1., col, mix(weave, (.4, .4, .4), (1.5, 1.5, 1.5)), 'MULTIPLY')); col = mix(M('MULTIPLY', cloth, step(nz(55.), .45, .7)), col, mix(1., col, (.38, .33, .27), 'MULTIPLY'))
# rust, grime, dust, blood
ru = M('MULTIPLY', M('MULTIPLY', M('MULTIPLY', step(M('ADD', nz(46., 8., rough=.7), M('MULTIPLY', cav, .22)), .6, .74), ismetal), EDGE['rust']), .85, cl=True); col = mix(ru, col, mix(step(fine, .35, .65), (.055, .02, .01), (.21, .085, .03))); rou = mix(ru, rou, .88)
gr = M('MULTIPLY', M('MULTIPLY', cav, step(nz(70.), .25, .6)), .8 * EDGE['dirt'], cl=True); col = mix(gr, col, (.018, .013, .009)); rou = mix(gr, rou, .82)
dst = M('MULTIPLY', step(nz(16., 7., rough=.68), .5, .75), .22); col = mix(dst, col, (.15, .115, .08)); rou = mix(dst, rou, .8)
if NAME in ('FireAxe', 'Pipe'): z = node('SeparateXYZ'); Lk.new(pos, z.inputs[0]); high = step(z.outputs[2], .22, .42)
else: high = 1.
sp = node('TexVoronoi', i_Scale=150.); jit = node('MixRGB', blend_type='ADD'); jit.inputs[0].default_value = .012; Lk.new(pos, jit.inputs[1]); nn = node('TexNoise', i_Scale=90.); Lk.new(pos, nn.inputs['Vector']); Lk.new(nn.outputs['Color'], jit.inputs[2]); Lk.new(jit.outputs[0], sp.inputs['Vector'])
drops = M('MULTIPLY', M('SUBTRACT', 1., step(sp.outputs['Distance'], .16, .24)), step(nz(11., 3.), .52, .62)); smear = M('MULTIPLY', step(nz(21., 7., rough=.62), .53, .63), 1. if EDGE['blood'] > 1 else .0)
bl = M('MULTIPLY', M('MULTIPLY', M('MAXIMUM', drops, smear), high), min(1., .75 * max(EDGE['blood'], .55)), cl=True); col = mix(bl, col, mix(step(fine, .4, .6), (.035, .003, .002), (.10, .006, .004))); rou = mix(bl, rou, .34); met = mix(M('MAXIMUM', M('MAXIMUM', ru, gr), M('MAXIMUM', bl, dst), cl=True), met, 0.); met = mix(M('MULTIPLY', al, ismetal), met, 1.)
rou = M('ADD', rou, M('MULTIPLY', M('SUBTRACT', nz(120., 6., rough=.7), .5), .28), cl=True); col = mix(M('MULTIPLY', M('SUBTRACT', 1., ao.outputs['AO']), .55), col, mix(1., col, (.25, .25, .25), 'MULTIPLY'))
# relief
h = M('ADD', M('MULTIPLY', fine, .10), M('MULTIPLY', weave, M('MULTIPLY', cloth, 1.4))); h = M('SUBTRACT', h, M('MULTIPLY', scr, .45)); h = M('SUBTRACT', h, M('MULTIPLY', wear, .22)); h = M('ADD', h, M('MULTIPLY', M('MULTIPLY', ru, fine), .9)); h = M('ADD', h, M('MULTIPLY', bl, .25))
nrm = bev.outputs[0]
if IMG['normal']:
    nm = node('NormalMap', uv_map='orig'); t = tx(IMG['normal']); Lk.new(t.outputs[0], nm.inputs['Color']); df = node('VectorMath', operation='SUBTRACT'); Lk.new(nm.outputs[0], df.inputs[0]); Lk.new(geo.outputs['Normal'], df.inputs[1]); sca = node('VectorMath', operation='SCALE'); Lk.new(df.outputs[0], sca.inputs[0]); put(M('SUBTRACT', 1., ex), sca.inputs['Scale'])
    ad = node('VectorMath', operation='ADD'); Lk.new(bev.outputs[0], ad.inputs[0]); Lk.new(sca.outputs[0], ad.inputs[1]); no = node('VectorMath', operation='NORMALIZE'); Lk.new(ad.outputs[0], no.inputs[0]); nrm = no.outputs[0]
bp = node('Bump', i_Strength=1., i_Distance=.00016); Lk.new(h, bp.inputs['Height']); Lk.new(nrm, bp.inputs['Normal'])
bs = node('BsdfDiffuse'); em = node('Emission'); out = node('OutputMaterial'); Lk.new(bp.outputs[0], bs.inputs['Normal']); me.materials.clear(); me.materials.append(m)
for p in me.polygons: p.material_index = 0

# ---------------------------------------------------------------- parts, bake
pid = np.empty(len(me.polygons), int); me.attributes['part'].data.foreach_get('value', pid); PARTS = []
for i, nm in enumerate(names):
    ob = one.copy(); ob.data = me.copy(); sc.collection.objects.link(ob); bm = bmesh.new(); bm.from_mesh(ob.data); l = bm.faces.layers.int['part']; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[l] != i], context='FACES'); bm.to_mesh(ob.data); bm.free(); ob.name = 'P_' + nm; PARTS.append((nm, ob))
bpy.data.objects.remove(one); gpu(sc, 8); sc.render.bake.margin = 6; W = bpy.data.worlds.new('w'); sc.world = W; big_ = NAME in ('Shotgun', 'Rifle', 'SMG', 'FireAxe', 'Pipe'); SIZE = 4096 if big_ else 2048
def bake(kind, src, colour, samples, SIZE=SIZE):
    im = bpy.data.images.new(kind + str(id(src)), SIZE, SIZE, alpha=False, float_buffer=not colour); im.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; n = node('TexImage', image=im); nt.nodes.active = n
    for l in list(out.inputs[0].links): Lk.remove(l)
    if kind == 'EMIT': put(src, em.inputs[0]); Lk.new(em.outputs[0], out.inputs[0])
    else: Lk.new(bs.outputs[0], out.inputs[0])
    sc.cycles.samples = samples
    for i, (_, ob) in enumerate(PARTS):
        for q, x in PARTS: x.hide_render = x is not ob
        sel([ob]); bpy.ops.object.bake(type=kind, use_clear=i == 0, margin=6)
    N.remove(n); a = np.empty(SIZE * SIZE * 4, np.float32); im.pixels.foreach_get(a); return im, a.reshape(SIZE, SIZE, 4)
def rgb(r, g, b): n = node('CombineColor'); [put(x, n.inputs[i]) for i, x in enumerate((r, g, b))]; return n.outputs[0]
c_im, _ = bake('EMIT', col, True, 4 if big_ else 10); log('colour'); o_im, orm = bake('EMIT', rgb(1., rou, met), False, 8, 2048); log('metal, roughness'); n_im, na = bake('NORMAL', None, False, 5 if big_ else 12); log('relief')
def keep(a, nme, colour, px):
    im = bpy.data.images.new(nme, px, px, alpha=False); im.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; im.pixels.foreach_set(a.astype(np.float32).ravel()); im.filepath_raw = HERE + f'Out/{NAME}_{nme}.png'; im.file_format = 'PNG'; im.save(); return im
a = np.empty(SIZE * SIZE * 4, np.float32); c_im.pixels.foreach_get(a); px = 4096 if big_ else 2048; ci = keep(a.reshape(SIZE, SIZE, 4), 'color', True, px); oi = keep(orm, 'orm', False, 2048); ni = keep(na, 'normal', False, px)
f = bpy.data.materials.new(NAME); f.use_nodes = True; nt = f.node_tree; b = nt.nodes['Principled BSDF']
def tx2(im): t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; return t
nt.links.new(tx2(ci).outputs[0], b.inputs['Base Color']); sp2 = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(tx2(oi).outputs[0], sp2.inputs[0]); nt.links.new(sp2.outputs[1], b.inputs['Roughness']); nt.links.new(sp2.outputs[2], b.inputs['Metallic']); nn = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tx2(ni).outputs[0], nn.inputs[1]); nt.links.new(nn.outputs[0], b.inputs['Normal'])
for nm, ob in PARTS:
    ob.hide_render = False; d = ob.data
    for l in [l for l in d.uv_layers if l.name != 'atlas']: d.uv_layers.remove(l)
    for a in ('col', 'metal', 'rough', 'cloth', 'extra', 'part'):
        if a in d.attributes: d.attributes.remove(d.attributes[a])
    d.materials.clear(); d.materials.append(f); d.transform(Matrix.Translation(-piv[nm])); ob.location = piv[nm]
for nm in names:
    if nm in bpy.data.objects: bpy.data.objects[nm].name = 'old'
for nm, ob in PARTS: ob.name = nm
sel([ob for _, ob in PARTS]); bpy.ops.export_scene.gltf(filepath=HERE + f'Out/{NAME}.glb', use_selection=True, export_format='GLB', export_animations=False, export_yup=True, export_image_format='AUTO'); bpy.ops.wm.save_as_mainfile(filepath=HERE + f'Out/{NAME}.blend', compress=True)
log('saved', sum(len(o.data.polygons) for _, o in PARTS), 'faces')
if REST:
    pts = [o.location + v.co for n, o in PARTS if n != 'Round' for v in o.data.vertices]; lo = V([min(p[i] for p in pts) for i in range(3)]); hi = V([max(p[i] for p in pts) for i in range(3)]); c = (lo + hi) / 2; L = max(hi - lo); gpu(sc, 48); W.use_nodes = True; W.node_tree.nodes['Background'].inputs[0].default_value = (.2, .22, .25, 1)
    for loc, e in (((1.2, -.6, 1), 34), ((-1, .8, .9), 25), ((.6, 1.2, .1), 8)): l = bpy.data.lights.new('l', 'AREA'); l.energy = e * L * L; l.size = L * .6; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = c + V(loc) * L; o.rotation_euler = (c - o.location).to_track_quat('-Z', 'Y').to_euler()
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = .001; cam.data.lens = 60; cam.location = c + V((2., .75, .5)) * L; cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.resolution_x, sc.render.resolution_y = 1100, 640 if NAME not in ('FireAxe', 'Pipe') else 1100; sc.render.filepath = REST[0] + '/' + NAME + '_new.png'; bpy.ops.render.render(write_still=True); log('picture')
