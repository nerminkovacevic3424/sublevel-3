"""The player's hands and clothes, closer to real:  blender -b --factory-startup -P skin.py -- Arms|Body <in.glb> <out.glb>
Same skeleton, same material order (0 skin, 1 clothes, 2 shoes); new pictures, finer relief, folds in the sleeves."""
import bpy, sys, json, struct, math, time, os, random, numpy as np, bmesh
sys.path.insert(0, 'D:/HorrorShooter/Tools/Weapons'); from load import gpu
from mathutils import Vector as V, bvhtree, noise
KIND, SRC, DST = sys.argv[sys.argv.index('--') + 1:][:3]; ARMS = KIND == 'Arms'; T0 = time.time(); rnd = random.Random(5); TMP = os.path.dirname(DST) + '/'
def log(*a): print('SKIN', KIND, '%.0fs' % (time.time() - T0), *a, flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=SRC); sc = bpy.context.scene
rig = [o for o in sc.objects if o.type == 'ARMATURE'][0]; ob = [o for o in sc.objects if o.type == 'MESH' and o.vertex_groups][0]; J = {b.name.rsplit('_', 1)[0]: np.array(rig.matrix_world @ b.head_local) for b in rig.data.bones}
for m in list(ob.modifiers): ob.modifiers.remove(m)
ob.data.transform(ob.matrix_world); ob.parent = None; ob.matrix_world.identity()
def sel(o):
    if bpy.context.object and bpy.context.object.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
sel(ob); bpy.ops.mesh.customdata_custom_splitnormals_clear(); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT')
parts = sorted([o for o in sc.objects if o.type == 'MESH' and o.vertex_groups], key=lambda o: ['skin', 'jacket', 'shoes'].index(o.data.materials[0].name.split('.')[0]))
for o in parts:
    sel(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5)
    if ARMS and o is parts[1]: bpy.ops.mesh.tris_convert_to_quads(face_threshold=.8, shape_threshold=.8); 
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.shade_smooth()
    if ARMS and o is parts[1]: m = o.modifiers.new('s', 'SUBSURF'); m.levels = 1; bpy.ops.object.modifier_apply(modifier='s')
unit = lambda v: v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
def ss(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
_r = np.random.RandomState(3); PERM = np.r_[_r.permutation(256), _r.permutation(256)]; RV = _r.rand(512).astype(np.float32)
def vnoise(p):   # value noise, -1..1
    i = np.floor(p).astype(int); f = p - i; f = f * f * (3 - 2 * f); r = 0
    h = lambda a, b, c: RV[PERM[(PERM[(PERM[(i[:, 0] + a) & 255] + i[:, 1] + b) & 255] + i[:, 2] + c) & 255]]
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1): r = r + h(a, b, c) * (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2])
    return r * 2 - 1
def fbm(p, s, o=4): return sum(vnoise(p * s * 2 ** k + k * 17.3) * .55 ** k for k in range(o)) / 1.6
FN = ('thumb', 'point', 'middle', 'ring', 'pink')

# -------------------------------------------------------------- the lie of a hand
class Hand:
    def __init__(s, S):
        j = lambda n: J[f'{S}_{n}']; s.S = S; s.w = j('wrist'); s.al = unit(j('middle1') - s.w); s.L = np.linalg.norm(j('middle1') - s.w); ac = unit(j('pink1') - j('point1')); n = np.cross(s.al, ac); n = unit(n)
        if n @ (j('middle4') - j('middle1')) > 0: n = -n
        s.n = n; s.ac = unit(np.cross(n, s.al)); s.ac = s.ac if s.ac @ ac > 0 else -s.ac; s.F = {}
        for f in FN: p = [j(f + str(k)) for k in (1, 2, 3, 4)]; d = n if f != 'thumb' else -unit(j('middle2') - j('thumb2')); s.F[f] = (p, d)
    def local(s, P): d = P - s.w; return d @ s.al, d @ s.ac, d @ s.n
    def finger(s, P):
        """nearest finger: index, arc length from its root, distance along to the tip, sideways, how much it faces the back"""
        best = np.full(len(P), 9.); out = [np.zeros(len(P)) for _ in range(5)]; out[0] -= 1
        for fi, f in enumerate(FN):
            p, d = s.F[f]; run = 0.; tot = sum(np.linalg.norm(p[k + 1] - p[k]) for k in range(3))
            for k in range(3):
                a, b = p[k], p[k + 1]; L = np.linalg.norm(b - a); u = (b - a) / L; t = (P - a) @ u; tc = np.clip(t, -1. if k == 0 and False else 0, L); q = a + tc[:, None] * u; dist = np.linalg.norm(P - q, axis=1); m = dist < best; best[m] = dist[m]
                dd = unit(d - u * (d @ u)); sd = np.cross(u, dd); r = P - q; r = r - (r @ u)[:, None] * u
                for o, v in zip(out, (np.full(len(P), fi), run + (t if k in (0, 2) else tc), tot - run - t, r @ sd, unit(r) @ dd)): o[m] = v[m]
                run += L
        return out + [best]
    def joints(s, f): p, _ = s.F[FN[f]]; a = np.linalg.norm(p[1] - p[0]); return a, a + np.linalg.norm(p[2] - p[1])
HANDS = [Hand(S) for S in 'LR'] if ARMS else []
VEINS = [[(-.05, -.012), (.18, -.016), (.38, -.004), (.62, -.010), (.9, -.013)], [(.38, -.004), (.6, .006), (.88, .010)], [(-.05, .012), (.2, .008), (.45, .016), (.7, .020), (.92, .029)], [(.2, .008), (.38, -.004)], [(.15, -.016), (.35, -.026), (.55, -.030)]]
NAILW = (.0073, .0058, .0060, .0057, .0047)
def relief(h, P, N):
    """height in metres, and the masks the colours need"""
    a, c, n = h.local(P); al = a / h.L; f, s, tip, side, dors, dist = h.finger(P); wob = vnoise(P * 420) * .0004 + vnoise(P * 160) * .0005; H = np.zeros(len(P)); crease = np.zeros(len(P)); red = np.zeros(len(P)); nail = np.zeros(len(P)); rim = np.zeros(len(P)); moon = np.zeros(len(P)); free = np.zeros(len(P))
    back = ss(N @ h.n, .1, .6); on = ss(s, .012, .02)
    for fi in range(5):
        m = f == fi; j1, j2 = h.joints(fi); d = ss(dors[m], .05, .55); v = ss(-dors[m], .1, .5); x = s[m] + wob[m]; cr = 0
        for jn, big in ((j1, 1.), (j2, .75)):
            if fi == 0 and jn == j1: big = .6
            for o, w in ((-.0052, .35), (-.0034, .7), (-.0017, .9), (.0002, 1.), (.0019, .85), (.0037, .6), (.0056, .3)): cr = cr + w * big * d * np.exp(-((x - jn - o - .10 * abs(side[m]) * np.sign(o)) / .00033) ** 2) * ss(-abs(side[m]), -.0085, -.004)
            for o, w in ((-.0011, 1.), (.0011, .8)): cr = cr + .38 * w * v * np.exp(-((x - jn - o) / .0007) ** 2)
            H[m] += .0007 * big * d * np.exp(-((x - jn) / .0062) ** 2); red[m] = np.maximum(red[m], big * d * np.exp(-((x - jn) / .0065) ** 2))
        cr = cr + .32 * v * np.exp(-((x - .021) / .0008) ** 2) * (fi > 0); crease[m] += cr
        # the nail
        W, Ln = NAILW[fi], NAILW[fi] * 2.15; y = tip[m]; u = side[m] / W; t = (y - .0012) / Ln; q = np.maximum(np.abs(u) ** 2.5 + np.maximum(np.abs(t * 2 - 1), 0) ** 2.5, 0) ** (1 / 2.5); inside = ss(-q, -1.03, -.97) * (dors[m] > .15); nail[m] = inside; rim[m] = np.exp(-((q - 1.04) / .06) ** 2) * (dors[m] > .1); moon[m] = inside * ss(t + .12 * u * u, .80, .86); free[m] = inside * ss(-t - .07 * u * u, -.10, -.05)
        H[m] += inside * .00022 - rim[m] * .00035 + .00002 * inside * np.sin(u * 40)
    # over the back of the hand: tendons, knuckles, veins, the wrist's folds
    hand = back * ss(al, -.35, -.1) * ss(-s, -.012, .004)
    for fi, fn in enumerate(FN[1:]):
        k = h.F[fn][0][0] - h.w; ka, kc = k @ h.al, k @ h.ac; t = np.clip(a / ka, 0, 1.); line = kc * (.25 + .75 * t); H += .0011 * back * np.exp(-((c - line) / .0028) ** 2) * ss(al, .1, .5) * ss(-al, -1.12, -.9); g = np.exp(-(((a - ka) / .0085) ** 2 + ((c - kc) / .0075) ** 2)) * back; H += .0013 * g; red = np.maximum(red, g)
        for o in (-.004, -.0018, .0005, .0026): crease += .4 * g * np.exp(-((a - ka - o + wob * 2) / .00035) ** 2)
    vein = np.zeros(len(P)); A2 = a + vnoise(P * 60) * .003; C2 = c + vnoise(P * 55 + 9) * .003
    for line in VEINS:
        for (a0, c0), (a1, c1) in zip(line, line[1:]):
            p0 = np.array((a0 * h.L, c0)); d = np.array((a1 * h.L, c1)) - p0; L2 = d @ d; t = np.clip(((A2 - p0[0]) * d[0] + (C2 - p0[1]) * d[1]) / L2, 0, 1); vein = np.maximum(vein, np.exp(-((A2 - p0[0] - t * d[0]) ** 2 + (C2 - p0[1] - t * d[1]) ** 2) / .0013 ** 2))
    vein *= back * ss(-s, -.014, .0); H += vein * .00055; palm = ss(-(N @ h.n), .2, .6) * (s < .02)
    for k0, k1, k2 in ((.86, .35, 5.), (.72, -.25, -6.), (.42, 1.3, 9.)): crease += .42 * palm * np.exp(-((al - k0 - k1 * c / .04 * .3 - k2 * c * c * 20 + wob * 14) / .013) ** 2) * ss(-abs(c), -.045, -.03)
    crease += .5 * ss(-np.abs(al + .02), -.12, -.03) * np.maximum(0, 1 - np.abs(((a + wob * 3) / .0036) % 1 - .5) * 6) * .6
    H -= np.clip(crease, 0, 1.6) * .00030; return H, dict(crease=np.clip(crease, 0, 1), red=np.clip(red, 0, 1), nail=nail, rim=rim, moon=moon, free=free, vein=vein, back=back, al=al, f=f, s=s, tip=tip)
def verts(me): a = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', a); n = np.empty_like(a); me.vertices.foreach_get('normal', n); return a.reshape(-1, 3).astype(float), n.reshape(-1, 3).astype(float)
near = lambda P: np.array([np.linalg.norm(P - h.w, axis=1) for h in HANDS]).argmin(0)
if ARMS:
    P, N = verts(parts[0].data); w = near(P); D = np.zeros(len(P))
    for i, h in enumerate(HANDS): m = w == i; D[m] = relief(h, P[m], N[m])[0]
    P += N * np.clip(D, -.0004, .003)[:, None]; parts[0].data.vertices.foreach_set('co', P.astype(np.float32).ravel()); parts[0].data.update()
    # the sleeves: folds that run round the arm, bunched at the elbow and above the cuff
    P, N = verts(parts[1].data); w = near(P); D = np.zeros(len(P))
    for i, S in enumerate('LR'):
        m = w == i; e, r, u = J[S + '_elbow'], J[S + '_wrist'], J[S + '_arm']; L = np.linalg.norm(r - e); ax = (r - e) / L; t = (P[m] - e) @ ax; q = P[m] - ax * t[:, None]; upper = t < 0; ux = unit(e - u); tt = np.where(upper, (P[m] - e) @ ux, t)
        x = np.c_[q * 13 + i * 5, tt * 21 + 2.2 * vnoise(P[m] * 11)][:, [0, 1, 3]] + np.c_[q[:, 2] * 13, 0 * t, 0 * t]; k = vnoise(x); fold = 1 - np.abs(k) * 2; fold = np.maximum(fold, 0) ** 1.25
        amp = .0025 + .0065 * np.exp(-((t - .02) / .06) ** 2) + .0075 * np.exp(-((t - (L - .085)) / .035) ** 2); amp *= 1 - .93 * ss(t, L - .058, L - .045); D[m] = (fold - .22) * amp + .002 * vnoise(P[m] * 22) * (1 - ss(t, L - .06, L - .045))
    ed = np.array([x.vertices[:] for x in parts[1].data.edges]); dg = np.bincount(ed.ravel(), minlength=len(P))
    for _ in range(3): D = .4 * D + .6 * (np.bincount(ed[:, 0], D[ed[:, 1]], len(P)) + np.bincount(ed[:, 1], D[ed[:, 0]], len(P))) / np.maximum(dg, 1)
    P += N * D[:, None]; parts[1].data.vertices.foreach_set('co', P.astype(np.float32).ravel()); parts[1].data.update()
log('shape', [len(o.data.polygons) for o in parts])

# -------------------------------------------------------------- pictures
gpu(sc, 8); W = bpy.data.worlds.new('w'); sc.world = W; sc.render.bake.margin = 8
def bake(o, kind, build, px, samples, flt=False, uvname=None):
    m = bpy.data.materials.new('b'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); out = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(build(nt), out.inputs[0]); im = bpy.data.images.new('i', px, px, alpha=True, float_buffer=flt); im.colorspace_settings.name = 'Non-Color'; im.generated_color = (0, 0, 0, 0)
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; nt.nodes.active = t; old = o.data.materials[0]; o.data.materials[0] = m; sc.cycles.samples = samples
    for x in parts: x.hide_render = x is not o
    sel(o); o.data.uv_layers.active = o.data.uv_layers['atlas']; o.data.uv_layers['atlas'].active_render = True; bpy.ops.object.bake(type=kind, margin=0 if flt else 8, use_clear=True); o.data.materials[0] = old; a = np.empty(px * px * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(-1, 4)
def emit(src):
    def b(nt): e = nt.nodes.new('ShaderNodeEmission'); nt.links.new(src(nt), e.inputs[0]); return e.outputs[0]
    return b
lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4); srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055)
OUTI = []
for idx, o in enumerate(parts):
    me = o.data; base = [n.image for n in me.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE']; col0 = [i for i in base if i.colorspace_settings.name == 'sRGB'][0]; nor0 = [i for i in base if i is not col0][0]; me.uv_layers[0].name = 'orig'; at = me.uv_layers.new(name='atlas'); me.uv_layers.active = at
    if ARMS: sel(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True, scale=True, merge_overlap=False, margin_method='SCALED', margin=.004, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
    px = 2048 if not (ARMS and idx == 0) else 2048
    def olduv(nt, im, cs):
        im.colorspace_settings.name = cs; u = nt.nodes.new('ShaderNodeUVMap'); u.uv_map = 'orig'; t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; nt.links.new(u.outputs[0], t.inputs[0]); return t.outputs[0]
    def f_col(nt): return olduv(nt, col0, 'sRGB')
    def f_pos(nt): return nt.nodes.new('ShaderNodeNewGeometry').outputs['Position']
    def f_nor(nt): return nt.nodes.new('ShaderNodeNewGeometry').outputs['Normal']
    def f_ao(nt): a = nt.nodes.new('ShaderNodeAmbientOcclusion'); a.samples = 16; a.only_local = True; a.inputs['Distance'].default_value = .02; return a.outputs['AO']
    C = bake(o, 'EMIT', emit(f_col), px, 4)[:, :3].astype(float); Pm = bake(o, 'EMIT', emit(f_pos), px, 1, True); Nm = bake(o, 'EMIT', emit(f_nor), px, 1, True); AO = bake(o, 'EMIT', emit(f_ao), px, 16)[:, 0].astype(float); on = (np.abs(Pm[:, :3]).sum(1) > 1e-6); P, N = Pm[on, :3].astype(float), unit(Nm[on, :3].astype(float)); log('maps', idx, int(on.sum()))
    H = np.zeros(len(C)); R = np.full(len(C), .85); c = C[on]; ao = AO[on]
    if idx == 0:
        g = c.mean(1, keepdims=True); c = (g + (c - g) * .72) * (1.02, .985, .98); big, mid, fine = fbm(P, 34), fbm(P, 110), fbm(P, 520, 3); c *= (1 + .10 * big + .08 * mid)[:, None]; r = .56 + .08 * mid
        if ARMS:
            w = near(P); h_ = np.zeros(len(P)); K = {}
            for i, h in enumerate(HANDS):
                m = w == i; hh, k = relief(h, P[m], N[m]); h_[m] = hh
                for a, v in k.items(): K.setdefault(a, np.zeros(len(P)))[m] = v
            mixc = lambda c, k, t: c * (1 - np.clip(k, 0, 1)[:, None]) + np.array(t) * np.clip(k, 0, 1)[:, None]
            c = c * (1 + np.array((.10, -.20, -.22)) * (K['red'] * (.75 + .5 * big))[:, None]); c = c * (1 + np.array((.05, -.12, -.10)) * ss(-K['tip'], -.016, -.002)[:, None] * (K['f'] >= 0)[:, None]); c = c * (1 - np.array((.20, .07, .02)) * (K['vein'] * .8)[:, None])
            nl = np.array((.52, .31, .26)) * (1 + .05 * mid)[:, None]; k = K['nail'][:, None]; c = c * (1 - k) + nl * k; c = mixc(c, K['moon'] * .4, (.68, .50, .44)); c = mixc(c, K['free'] * .85, (.50, .42, .32)); r = r * (1 - K['nail']) + .34 * K['nail']
            c = c * (1 - .48 * np.clip(K['crease'], 0, 1))[:, None]; grime = np.clip(ss(big + .4 * mid, .02, .7) * .5 + ss(mid + .5 * fine, .25, .8) * .35 + K['crease'] * .35 + K['rim'] * 1.0 + K['free'] * .8 * ss(mid, -.5, .1), 0, .93); c = c * (1 - grime[:, None] * (1 - np.array((.36, .28, .22)))); r = r + .22 * grime
        else: h_ = np.zeros(len(P))
        c = np.clip(c * np.array((.86, .82, .80)), 0, 1)
    else:
        big, mid, fine = fbm(P, 16), fbm(P, 60), fbm(P, 380, 3); rng = P @ np.array((.31, .52, .79)); h_ = .00025 * mid
        d = 700.; q = [np.sin(P[:, k] * d * 2 * math.pi / 1.4) for k in range(3)]; tw = (q[0] * (1 - np.abs(N[:, 0])) + q[1] * (1 - np.abs(N[:, 1])) + q[2] * (1 - np.abs(N[:, 2]))) / 2; near_ = .5 + .5 * tw; h_ += .00006 * tw
        if ARMS:
            w = near(P)
            for i, S in enumerate('LR'):
                m = w == i; e, q_, u_ = J[S + '_elbow'], J[S + '_wrist'], J[S + '_arm']; L = np.linalg.norm(q_ - e); ax = (q_ - e) / L; t = (P[m] - e) @ ax; q = P[m] - ax * t[:, None]; tt = np.where(t < 0, (P[m] - e) @ unit(e - u_), t); x = np.c_[q[:, 0] * 20, tt * 46 + 2 * vnoise(P[m] * 14), q[:, 2] * 20]; k = np.maximum(1 - np.sqrt(vnoise(x) ** 2 + .012) * 1.8, 0) ** 1.2; amp = (.0004 + .0009 * np.exp(-((t - .02) / .07) ** 2) + .0010 * np.exp(-((t - (L - .09)) / .04) ** 2)) * (1 - .9 * ss(t, L - .058, L - .045)); h_[m] += k * amp; ao[m] *= .80 + .20 * np.clip(k * 1.6, 0, 1)
        gain = 1.9 if ARMS else 1.35; c = np.clip(c * gain, 0, 1); 
        if idx == 1: c = c * (.80 + .28 * near_)[:, None]
        worn = ss(ao, .8, .99) * ss(.35 * mid + .8 * fine, -.2, .9); c = c * (1 + .30 * worn[:, None]); dust = ss(big + .3 * mid + .3 * fine, -.3, .9) * .10; c = c * (1 - dust[:, None]) + np.array((.40, .35, .28)) * dust[:, None] * (.7 if idx == 1 else .5)
        dark = ss(-big + .5 * mid + .3 * fine, -.1, 1.) * .42; c = c * (1 - dark[:, None] * (1 - np.array((.55, .48, .42)))); r = .9 - .25 * dark * (mid > .1); c = c * (.35 + .65 * np.clip(ao * 1.05, 0, 1))[:, None]
    C[on], H[on], R[on] = c, h_, r
    # what lies on top, stroke by stroke
    me.calc_loop_triangles(); co = [v.co for v in me.vertices]; tl = [t.vertices[:] for t in me.loop_triangles]; ll = [t.loops[:] for t in me.loop_triangles]; bv = bvhtree.BVHTree.FromPolygons(co, tl); uv = me.uv_layers['atlas'].data; img = C.reshape(px, px, 3); hi = H.reshape(px, px)
    def at_(p):
        loc, nn, i, _ = bv.find_nearest(V(p))
        if loc is None: return None
        a, b, c_ = (co[k] for k in tl[i]); v0, v1, v2 = b - a, c_ - a, loc - a; d00, d01, d11, d20, d21 = v0.dot(v0), v0.dot(v1), v1.dot(v1), v2.dot(v0), v2.dot(v1); den = d00 * d11 - d01 * d01 or 1e-12; y = (d11 * d20 - d01 * d21) / den; z = (d00 * d21 - d01 * d20) / den; q = [uv[k].uv for k in ll[i]]; s = q[0] * (1 - y - z) + q[1] * y + q[2] * z; return np.array(loc), np.array(nn), s.x * px, s.y * px, i
    me_area = sum(t.area for t in me.loop_triangles); uva = float(on.mean()); PXM = math.sqrt(uva * px * px / me_area)   # picture points per metre
    def dab(x, y, rad, colr, k, dh=0.):
        r_ = max(rad * PXM, .55); x0, x1, y0, y1 = int(x - r_ - 1.5), int(x + r_ + 2.5), int(y - r_ - 1.5), int(y + r_ + 2.5)
        if x0 < 0 or y0 < 0 or x1 >= px or y1 >= px: return
        yy, xx = np.mgrid[y0:y1, x0:x1]; m = np.clip(r_ + .5 - np.hypot(xx + .5 - x, yy + .5 - y), 0, 1) * k * min(1, rad * PXM / .55); img[y0:y1, x0:x1] = img[y0:y1, x0:x1] * (1 - m[..., None]) + np.array(colr) * m[..., None]
        if dh: hi[y0:y1, x0:x1] += m * dh
    def stroke(p, d, ln, wid, colr, k, bend=0., dh=0., taper=True):
        steps = max(3, int(ln * PXM / .6)); q = np.array(p, float); d = unit(np.array(d, float))
        for i in range(steps):
            g = at_(q)
            if g is None or np.linalg.norm(g[0] - q) > .004: return
            t = i / steps; dab(g[2], g[3], wid * ((1 - t) if taper else math.sin(math.pi * (t * .94 + .03))), colr, k, dh); d = unit(d - g[1] * (d @ g[1])); d = unit(d + np.cross(g[1], d) * bend / steps); q = g[0] + d * ln / steps
    if ARMS and idx == 0:
        for h in HANDS:
            for _ in range(620):    # fine dark hair: wrist, outer edge, between the knuckles
                fi = rnd.random()
                if fi < .8: a, c_ = rnd.uniform(-.75, .62), rnd.gauss(.008, .017); p = h.w + h.al * a * h.L + h.ac * c_ + h.n * .02
                else: q0, _ = h.F[FN[rnd.randint(1, 4)]]; p = q0[0] + (q0[1] - q0[0]) * rnd.uniform(.4, .8) + h.n * .012 + h.ac * rnd.gauss(0, .003)
                g = at_(p)
                if g is None or g[1] @ h.n < .25: continue
                stroke(g[0], h.al * .8 + h.ac * rnd.uniform(.2, .9), rnd.uniform(.004, .009), .00007, (.10, .07, .05), .55, rnd.uniform(-.6, .6), .00002)
            for _ in range(5):       # scratches and cuts of the last hours
                p = h.w + h.al * rnd.uniform(.05, 1.35) * h.L + h.ac * rnd.uniform(-.03, .035) + h.n * .02; g = at_(p)
                if g is None or g[1] @ h.n < .2: continue
                d = h.al * rnd.uniform(-1, 1) + h.ac * rnd.uniform(-1, 1); ln = rnd.uniform(.006, .02); b = rnd.uniform(-.5, .5); s0 = rnd.random(); stroke(g[0], d, ln, .0012, (.45, .16, .12), .08, b, 0, False); stroke(g[0], d, ln, .00032 + .0003 * s0, (.11, .014, .010), .8, b, -.00008, False)
            for _ in range(70): p = h.w + h.al * rnd.uniform(-.1, 1.7) * h.L + h.ac * rnd.gauss(0, .025) + h.n * .02; g = at_(p); g and dab(g[2], g[3], rnd.uniform(.0002, .0009), (.16, .02, .015) if rnd.random() < .5 else (.09, .06, .04), rnd.uniform(.3, .85))
    # relief
    him = bpy.data.images.new('h', px, px, alpha=False, float_buffer=True); him.colorspace_settings.name = 'Non-Color'; a = np.ones((px * px, 4), np.float32); a[:, :3] = (hi.reshape(-1, 1) - hi.min()) * 1000; him.pixels.foreach_set(a.ravel()); him.update()
    def f_n(nt):
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = him; t.interpolation = 'Cubic'; u = nt.nodes.new('ShaderNodeUVMap'); u.uv_map = 'atlas'; nt.links.new(u.outputs[0], t.inputs[0]); b = nt.nodes.new('ShaderNodeBump'); b.inputs['Strength'].default_value = 1.; b.inputs['Distance'].default_value = .001; ht = t.outputs[0]; g = nt.nodes.new('ShaderNodeNewGeometry')
        if idx == 0:    # the fine net of lines in skin
            v = nt.nodes.new('ShaderNodeTexVoronoi'); v.feature = 'DISTANCE_TO_EDGE'; v.inputs['Scale'].default_value = 900. if ARMS else 500.; nt.links.new(g.outputs['Position'], v.inputs['Vector']); mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs[2].default_value = .22; mr.inputs[4].default_value = .045; nt.links.new(v.outputs[0], mr.inputs[0]); ad = nt.nodes.new('ShaderNodeMath'); nt.links.new(ht, ad.inputs[0]); nt.links.new(mr.outputs[0], ad.inputs[1]); ht = ad.outputs[0]
        nt.links.new(ht, b.inputs['Height'])
        if idx > 0: nm = nt.nodes.new('ShaderNodeNormalMap'); nm.uv_map = 'orig'; nt.links.new(olduv(nt, nor0, 'Non-Color'), nm.inputs[1]); nt.links.new(nm.outputs[0], b.inputs['Normal'])
        d = nt.nodes.new('ShaderNodeBsdfDiffuse'); nt.links.new(b.outputs[0], d.inputs['Normal']); return d.outputs[0]
    na = bake(o, 'NORMAL', f_n, px, 6)
    def spread(a):   # past the islands' edges
        a = a.reshape(px, px, -1).copy(); have = on.reshape(px, px).copy()
        for _ in range(8):
            for ax, sh in ((0, 1), (0, -1), (1, 1), (1, -1)): b, hb = np.roll(a, sh, ax), np.roll(have, sh, ax); m = hb & ~have; a[m] = b[m]; have |= m
        return a.reshape(px * px, -1)
    def save(a, name, alpha=None):
        im = bpy.data.images.new('o', px, px, alpha=False); im.colorspace_settings.name = 'Non-Color'; q = np.ones((px * px, 4), np.float32); q[:, :3] = a; im.pixels.foreach_set(q.ravel()); im.filepath_raw = TMP + name; im.file_format = 'PNG'; im.save(); return open(TMP + name, 'rb').read()
    nm = ['skin', 'jacket', 'shoes'][idx]; mr = np.zeros((px * px, 3)); mr[:, 1] = np.clip(R, .2, 1); mr[:, 0] = 1
    ENC = C if True else srgb(C)
    OUTI.append((save(srgb(spread(np.clip(C, 0, 1))), f'{KIND}_{nm}_color.png'), save(spread(na[:, :3]), f'{KIND}_{nm}_normal.png'), save(spread(mr), f'{KIND}_{nm}_mr.png'))); log('pictures', nm)

# -------------------------------------------------------------- back into the same file
raw = open(SRC, 'rb').read(); n = struct.unpack_from('<I', raw, 12)[0]; G = json.loads(raw[20:20 + n]); names = [G['nodes'][j]['name'] for j in G['skins'][0]['joints']]; bl = struct.unpack_from('<I', raw, 20 + n)[0]; old = raw[28 + n:28 + n + bl]; buf = bytearray(); views, acc = [], []
def view(b): buf.extend(b'\0' * (-len(buf) % 4)); views.append(dict(buffer=0, byteOffset=len(buf), byteLength=len(b))); buf.extend(b); return len(views) - 1
def ac(x, ct, ty): acc.append(dict(bufferView=view(x.tobytes()), componentType=ct, count=len(x), type=ty, **(dict(min=x.min(0).tolist(), max=x.max(0).tolist()) if ty == 'VEC3' else {}))); return len(acc) - 1
ia = G['accessors'][G['skins'][0]['inverseBindMatrices']]; iv = G['bufferViews'][ia['bufferView']]; ib = old[iv.get('byteOffset', 0) + ia.get('byteOffset', 0):][:ia['count'] * 64]; prims = []
for idx, o in enumerate(parts):
    me = o.data; gi = {g.index: names.index(g.name) for g in o.vertex_groups if g.name in names}; Jw = np.zeros((len(me.vertices), 4), '<u2'); Ww = np.zeros((len(me.vertices), 4), '<f4')
    for v in me.vertices:
        g = sorted(((x.weight, gi[x.group]) for x in v.groups if x.group in gi), reverse=True)[:4]; t = sum(x for x, _ in g) or 1
        for k, (x, j) in enumerate(g): Jw[v.index, k] = j; Ww[v.index, k] = x / t
        if not g: Ww[v.index, 0] = 1
    me.calc_loop_triangles(); uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers['atlas'].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2); lv = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', lv); P, N = verts(me); lt = np.array([t.loops[:] for t in me.loop_triangles]).ravel(); key = np.c_[lv, np.round(uv * 65536)].astype(np.int64); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); vi = lv[first]; y = lambda a: np.c_[a[:, 0], a[:, 2], -a[:, 1]].astype('<f4'); u = uv[first].astype('<f4'); u[:, 1] = 1 - u[:, 1]
    prims.append(dict(attributes=dict(POSITION=ac(y(P[vi]), 5126, 'VEC3'), NORMAL=ac(y(N[vi]), 5126, 'VEC3'), TEXCOORD_0=ac(u, 5126, 'VEC2'), JOINTS_0=ac(Jw[vi], 5123, 'VEC4'), WEIGHTS_0=ac(Ww[vi], 5126, 'VEC4')), indices=ac(inv[lt].astype('<u4'), 5125, 'SCALAR'), material=idx))
acc.append(dict(bufferView=view(ib), componentType=5126, count=ia['count'], type='MAT4')); G['skins'][0]['inverseBindMatrices'] = len(acc) - 1; G['images'] = []; G['textures'] = []
for idx, tri in enumerate(OUTI):
    t = []
    for b in tri: G['images'].append(dict(mimeType='image/png', bufferView=view(b))); G['textures'].append(dict(source=len(G['images']) - 1)); t.append(len(G['images']) - 1)
    G['materials'][idx] = dict(name=G['materials'][idx]['name'], pbrMetallicRoughness=dict(baseColorTexture=dict(index=t[0]), metallicRoughnessTexture=dict(index=t[2]), metallicFactor=0, roughnessFactor=1), normalTexture=dict(index=t[1]))
G['meshes'] = [dict(primitives=prims)]; G['accessors'] = acc; G['bufferViews'] = views; buf.extend(b'\0' * (-len(buf) % 4)); G['buffers'] = [dict(byteLength=len(buf))]; G['asset']['generator'] = 'Tools/Player/skin.py from MakeHuman CC0 assets'; j = json.dumps(G).encode(); j += b' ' * (-len(j) % 4); open(DST, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(j) + len(buf)) + struct.pack('<II', len(j), 0x4E4F534A) + j + struct.pack('<II', len(buf), 0x004E4942) + bytes(buf)); log('saved', [len(p.data.loop_triangles) for p in parts], len(buf) // 1024, 'KB')
