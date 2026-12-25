"""Builds the mutants of SUBLEVEL 3 out of the game's own characters, in Blender without a window:
   blender -b --factory-startup -P mutate.py -- <Name> <out folder>
A mutant = a person (stretched bone by bone) + flesh that bursts out of the clothes + bone + one baked texture set."""
import bpy, bmesh, sys, math, random, os, time
import numpy as np
from mathutils import Vector, Matrix, noise, bvhtree, kdtree
from bpy_extras import mesh_utils

HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
ART = 'D:/HorrorShooter/Horror/My project/Assets/_Project/Art/'
V = Vector
T0 = time.time()
def log(*a): print('MUT', '%.0fs' % (time.time() - T0), *a, flush=True)

class Mutant:
    def __init__(s, name, base, seed=1):
        s.name = name; s.rnd = random.Random(seed); s.balls = []; s.extra = []; s.inf = []; s.dark = []; s.eye_at = None
        bpy.ops.wm.read_factory_settings(use_empty=True)
        s.sc = bpy.context.scene
        if base == 'miner': bpy.ops.import_scene.gltf(filepath=ART + 'Models/Source~/Body.glb')
        else: bpy.ops.import_scene.fbx(filepath=ART + {'cop': 'Monsters/Policeman/Copzombie.fbx', 'soldier': 'Monsters/Officer/Officer.fbx'}[base], use_anim=False)
        s.arm = next(o for o in s.sc.objects if o.type == 'ARMATURE')
        meshes = [o for o in s.sc.objects if o.type == 'MESH' and o.name != 'Icosphere']
        for o in [o for o in s.sc.objects if o not in meshes and o != s.arm]: bpy.data.objects.remove(o)
        s.sel(meshes); bpy.context.view_layer.objects.active = max(meshes, key=lambda o: len(o.data.vertices))
        if len(meshes) > 1: bpy.ops.object.join()
        s.body = bpy.context.active_object
        s.sel([s.arm, s.body]); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        s.body.data.uv_layers[0].name = 'orig'
        for b in s.arm.data.bones:
            n = b.name.replace('mixamorig:', '')
            if base == 'miner' and n[-3:-2] == '_': n = n[:-3]
            if n == '_rootJoint': continue
            b.name = 'mixamorig:' + n
        if base == 'miner': s.tpose()
        s.refresh()

    # ------------------------------------------------------------------ small tools
    def sel(s, objs):
        if bpy.context.object and bpy.context.object.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
    def refresh(s):
        bpy.context.view_layer.update()
        me = s.body.data
        s.co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', s.co); s.co = s.co.reshape(-1, 3)
        s.bvh = bvhtree.BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices for p in me.polygons])
    def B(s, bone, t=0., off=(0, 0, 0)):
        b = s.arm.data.bones['mixamorig:' + bone]; k = {'LeftForeArm': 'LeftHand', 'RightForeArm': 'RightHand', 'LeftArm': 'LeftForeArm', 'RightArm': 'RightForeArm', 'LeftUpLeg': 'LeftLeg', 'RightUpLeg': 'RightLeg',
            'LeftLeg': 'LeftFoot', 'RightLeg': 'RightFoot', 'Spine2': 'Neck', 'Spine': 'Spine1', 'Spine1': 'Spine2', 'Neck': 'Head', 'Head': 'HeadTop_End', 'LeftHand': 'LeftHandMiddle2', 'RightHand': 'RightHandMiddle2', 'LeftShoulder': 'LeftArm', 'RightShoulder': 'RightArm'}.get(bone)
        e = s.arm.data.bones['mixamorig:' + k].head_local if k else b.tail_local
        return b.head_local.lerp(e, t) + V(off)
    def near(s, p): return s.bvh.find_nearest(V(p))

    # ------------------------------------------------------------------ the skeleton
    def bake_pose(s):
        s.sel([s.body])
        m = next((m for m in s.body.modifiers if m.type == 'ARMATURE'), None)
        bpy.ops.object.modifier_apply(modifier=m.name)
        s.sel([s.arm]); bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.armature_apply(selected=False); bpy.ops.object.mode_set(mode='OBJECT')
        m = s.body.modifiers.new('Armature', 'ARMATURE'); m.object = s.arm
        s.refresh()
    def tpose(s):
        pb = s.arm.pose.bones
        def aim(a, b, d):
            bpy.context.view_layer.update()
            h = pb['mixamorig:' + a].head.copy(); q = (pb['mixamorig:' + b].head - h).rotation_difference(V(d))
            pb['mixamorig:' + a].matrix = Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ pb['mixamorig:' + a].matrix
        for side, x in (('Left', 1), ('Right', -1)):
            for a, b in (('Arm', 'ForeArm'), ('ForeArm', 'Hand'), ('Hand', 'HandMiddle1')): aim(side + a, side + b, (x, 0, 0))
            for a, b in (('UpLeg', 'Leg'), ('Leg', 'Foot')): aim(side + a, side + b, (x * .03, 0, -1))
        bpy.context.view_layer.update(); s.bake_pose()
    def stretch(s, **bones):
        """bone=(length, thickness): children keep their own size."""
        pb = s.arm.pose.bones
        for b in pb: b.bone.inherit_scale = 'NONE'
        for n, (l, w) in bones.items(): pb['mixamorig:' + n].scale = (w, l, w)
        bpy.context.view_layer.update(); s.bake_pose()
        for b in pb: b.bone.inherit_scale = 'FULL'
        lo = s.co[:, 2].min()
        if abs(lo) > .001:
            for o in ([s.arm] if s.body.parent == s.arm else [s.arm, s.body]): o.location.z -= lo
            s.sel([s.arm, s.body]); bpy.ops.object.transform_apply(location=True, rotation=False, scale=False); s.refresh()

    # ------------------------------------------------------------------ the body
    def subdivide(s):
        s.sel([s.body]); m = s.body.modifiers.new('sub', 'SUBSURF'); m.levels = 1; m.subdivision_type = 'CATMULL_CLARK'
        bpy.ops.object.modifier_move_to_index(modifier='sub', index=0); bpy.ops.object.modifier_apply(modifier='sub'); s.refresh()
    def cut(s, test):
        """Removes the faces whose middle passes the test (a cap, a pair of glasses)."""
        bm = bmesh.new(); bm.from_mesh(s.body.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if test(f.calc_center_median(), f, bm)], context='FACES'); bm.to_mesh(s.body.data); bm.free(); s.refresh()
    def push(s, centre, radius, amount, rough=.5, direction=None, scale=14.):
        """Swells the body around a point, unevenly."""
        c = V(centre); me = s.body.data
        s.body.data.update(); n = [v.normal.copy() for v in me.vertices]
        for i, v in enumerate(me.vertices):
            d = (v.co - c).length / radius
            if d < 1:
                k = (1 - d * d) ** 2 * (1 - rough + rough * (.5 + .9 * noise.noise(v.co * scale)))
                v.co += (V(direction) if direction else n[i]) * amount * k
        s.refresh()

    # ------------------------------------------------------------------ flesh, bone, things
    def ball(s, p, r): s.balls.append((V(p), r))
    def infect(s, p, r, k=1.): s.inf.append((V(p), r, k))
    def lumps(s, centre, spread, n, r0, r1, sink=.35, side=None):
        """A cluster of tumours that hugs the skin."""
        c = V(centre); s.infect(c, spread * 1.5)
        for _ in range(n):
            d = V([s.rnd.gauss(0, 1) for _ in range(3)]).normalized() * spread * s.rnd.random() ** .6
            p, nor, _, dist = s.near(c + d)
            if side and (p - c).dot(V(side)) < -spread * .1: continue
            f = 1 - min((p - c).length / spread, 1) * .6; r = s.rnd.uniform(r0, r1) * f
            s.ball(p + nor * r * (1 - 2 * sink), r)
    def vein(s, a, b, r0, r1, wander=.05, lift=.3, steps=None):
        """A root that crawls over the skin from a to b."""
        a, b = V(a), V(b); L = (b - a).length; n = steps or max(4, int(L / (max(min(r0, r1), .004) * .7))); seed = V([s.rnd.random() * 50 for _ in range(3)])
        for i in range(n + 1):
            t = i / n; r = r0 + (r1 - r0) * t; w = noise.noise_vector(seed + V((t * L * 9, 0, 0))) * wander * math.sin(math.pi * min(t * 1.2, 1) )
            p, nor, _, _ = s.near(a.lerp(b, t) + w); s.ball(p + nor * r * lift, r)
        s.infect(a.lerp(b, .3), L * .35, .8)
    def limb(s, pts, r0, r1, wobble=.0):
        """A tube through the air (tentacle, extra finger, strand)."""
        pts = [V(p) for p in pts]; out = []
        for i in range(len(pts) - 1):
            p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, len(pts) - 1)]
            for k in range(14):
                t = k / 14; out.append(.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
        out.append(pts[-1]); tot = sum((out[i + 1] - out[i]).length for i in range(len(out) - 1)); done = 0
        for i in range(len(out) - 1):
            seg = (out[i + 1] - out[i]).length; r = r0 + (r1 - r0) * done / tot; m = max(1, int(seg / (r * .5)))
            for k in range(m): s.ball(out[i].lerp(out[i + 1], k / m), r * (1 + wobble * noise.noise(V((done * 40 + k, 0, 7)))))
            done += seg
        return out
    def add(s, verts, faces, kind, col=(1, 1, 1), bone=None, smooth=True, glow=0.):
        me = bpy.data.meshes.new(kind); me.from_pydata([tuple(v) for v in verts], [], faces); me.update(); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        for p in me.polygons: p.use_smooth = smooth
        o = bpy.data.objects.new(kind, me); s.sc.collection.objects.link(o); s.extra.append((o, kind, col, bone, glow)); return o
    def spike(s, p, d, length, r, bend=(0, 0, 0), sides=7, rings=6, bone=None, kind='bone', col=(1, 1, 1)):
        p, d = V(p), V(d).normalized(); x = d.orthogonal().normalized(); y = d.cross(x); vs, fs = [], []
        for i in range(rings):
            t = i / rings; c = p + d * length * t + V(bend) * length * t * t; rr = r * (1 - t) ** .75 * (1 + .18 * noise.noise(c * 60))
            for k in range(sides): a = 2 * math.pi * k / sides; vs.append(c + (x * math.cos(a) + y * math.sin(a)) * rr)
        vs.append(p + d * length + V(bend) * length)
        for i in range(rings - 1):
            for k in range(sides): fs.append((i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k))
        for k in range(sides): fs.append(((rings - 1) * sides + k, (rings - 1) * sides + (k + 1) % sides, len(vs) - 1))
        fs.append(tuple(reversed(range(sides)))); return s.add(vs, fs, kind, col, bone)
    def tube(s, pts, radii, kind, col=(1, 1, 1), bone=None, sides=10, glow=0., smooth=True):
        pts = [V(p) for p in pts]; vs, fs = [], []; up = None
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); x = d.orthogonal().normalized() if up is None else (up - d * up.dot(d)).normalized(); up = x; y = d.cross(x)
            r = radii[i]; rx, ry = r if isinstance(r, tuple) else (r, r)
            for k in range(sides): a = 2 * math.pi * k / sides; vs.append(p + x * math.cos(a) * rx + y * math.sin(a) * ry)
        for i in range(len(pts) - 1):
            for k in range(sides): fs.append((i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k))
        fs += [tuple(reversed(range(sides))), tuple(range(len(vs) - sides, len(vs)))]; return s.add(vs, fs, kind, col, bone, smooth, glow)
    def maw(s, centre, out, up, w, h, lip, teeth, tl, bone, rows=2, face=False):
        """A mouth where there should be none: lips of flesh, a dark pit, teeth all round.
        face=True: set into the head. The skin is cut open and the lips follow the curve of the face."""
        if face: return s.face_maw(V(centre), w, h, lip, teeth, tl, bone, rows)
        c, o, u = V(centre), V(out).normalized(), V(up).normalized(); r = o.cross(u).normalized(); u = r.cross(o).normalized()
        n = 26
        for i in range(n):
            a = 2 * math.pi * i / n; p = c + r * math.cos(a) * w + u * math.sin(a) * h; s.ball(p + o * lip * s.rnd.uniform(-.1, .35), lip * s.rnd.uniform(.8, 1.35)); q = c + r * math.cos(a) * w * 1.12 + u * math.sin(a) * h * 1.12 - o * lip; s.ball(q, lip * 1.2)
        vs = [c - o * min(w, h) * .55]; fs = []
        for ring, dep in ((.45, .5), (.8, .25), (1.05, -.05)):
            for i in range(20): a = 2 * math.pi * i / 20; vs.append(c + r * math.cos(a) * w * ring + u * math.sin(a) * h * ring - o * min(w, h) * dep)
        for i in range(20):
            j = (i + 1) % 20; fs.append((0, 1 + i, 1 + j))
            for k in range(2): fs.append((1 + k * 20 + i, 1 + (k + 1) * 20 + i, 1 + (k + 1) * 20 + j, 1 + k * 20 + j))
        ob = s.add(vs, fs, 'dark', bone=bone)
        if ob.data.polygons[0].normal.dot(o) < 0: ob.data.flip_normals()
        for row in range(rows):
            for i in range(teeth):
                a = 2 * math.pi * (i + .5 * row + s.rnd.uniform(-.2, .2)) / teeth; k = .95 - .22 * row; e = r * math.cos(a) * w + u * math.sin(a) * h
                s.spike(c + e * k - o * lip * (.1 + .8 * row), -e.normalized() * .75 + o * .75, tl * s.rnd.uniform(.6, 1.25), tl * .16, bend=-e.normalized() * .25 - o * .1, sides=5, rings=4, bone=bone)
        s.infect(c, max(w, h) * 1.9)

    def front(s, x, z, trees=None):
        """How far forward the skin is at this place, seen from the front (None: past the edge)."""
        ys = [hit[0].y for hit in (t.ray_cast(V((x, -1, z)), V((0, 1, 0))) for t in trees or [s.bvh]) if hit[0]]
        return min(ys) if ys else None
    def face_maw(s, c, w, h, lip, teeth, tl, bone, rows):
        n = 26; ring = [V((math.cos(2 * math.pi * i / n) * w, 0, math.sin(2 * math.pi * i / n) * h)) for i in range(n)]
        d = [s.front(c.x + p.x, c.z + p.z) for p in ring]; seen = sorted(y for y in d if y is not None); mid = seen[len(seen) // 3]
        d = [min(max(y if y is not None else mid + .035, mid - .012), mid + .035) for y in d]
        for _ in range(3): d = [(d[i - 1] + d[i] * 2 + d[(i + 1) % n]) / 4 for i in range(n)]
        d = [y - .004 for y in d]
        def at(a, k, back=0.):  # k: 0 the middle, 1 the lips
            f = (a / (2 * math.pi) * n) % n; i = int(f); y = d[i % n] * (1 - f + i) + d[(i + 1) % n] * (f - i)
            return V((c.x + math.cos(a) * w * k, mid * (1 - k) + y * k + back, c.z + math.sin(a) * h * k))
        s.cut(lambda q, f, b: ((q.x - c.x) / w) ** 2 + ((q.z - c.z) / h) ** 2 < .8 and q.y < mid + .05)
        for i in range(n):
            a = 2 * math.pi * i / n
            s.ball(at(a, 1., lip * s.rnd.uniform(-.35, .1)), lip * s.rnd.uniform(.8, 1.3)); s.ball(at(a, 1.12, lip * .9), lip * 1.25); s.ball(at(a, 1.05, lip * 2.2), lip * 1.4)
        deep = min(.055, max(w, h) * .8); vs = [at(0, 0, deep)]; fs = []
        for k, back in ((.5, deep * .9), (.85, deep * .55), (1.05, lip * .6)): vs += [at(2 * math.pi * i / 20, k, back) for i in range(20)]
        for i in range(20):
            j = (i + 1) % 20; fs.append((0, 1 + i, 1 + j))
            for k in range(2): fs.append((1 + k * 20 + i, 1 + (k + 1) * 20 + i, 1 + (k + 1) * 20 + j, 1 + k * 20 + j))
        ob = s.add(vs, fs, 'dark', bone=bone)
        if ob.data.polygons[0].normal.y > 0: ob.data.flip_normals()
        for row in range(rows):
            for i in range(teeth):
                a = 2 * math.pi * (i + .5 * row + s.rnd.uniform(-.2, .2)) / teeth; e = V((math.cos(a) * w, 0, math.sin(a) * h)).normalized()
                s.spike(at(a, .95 - .22 * row, lip * (.1 + .8 * row)), -e * .75 + V((0, -.6, 0)), tl * s.rnd.uniform(.6, 1.25), tl * .16, bend=-e * .25 + V((0, .1, 0)), sides=5, rings=4, bone=bone)
        s.infect(V((c.x, mid, c.z)), max(w, h) * 1.9)

    # ------------------------------------------------------------------ putting it together
    def finish(s, out, tris=9000, voxel=.0065, wet=.75, tex=4096, uniform=None, glow=(0, 0, 0), glowk=0., skinpale=.6):
        rnd = s.rnd
        # flesh: every ball melted into one skin
        bm = bmesh.new()
        for p, r in s.balls: bmesh.ops.create_icosphere(bm, subdivisions=1 if r < .012 else 2, radius=r, matrix=Matrix.Translation(p) @ Matrix.Diagonal((rnd.uniform(.9, 1.1), rnd.uniform(.9, 1.1), rnd.uniform(.9, 1.1), 1)))
        me = bpy.data.meshes.new('flesh'); bm.to_mesh(me); bm.free(); fl = bpy.data.objects.new('flesh', me); s.sc.collection.objects.link(fl); s.sel([fl])
        m = fl.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel; bpy.ops.object.modifier_apply(modifier='r')
        m = fl.modifiers.new('s', 'SMOOTH'); m.factor = .5; m.iterations = 5; bpy.ops.object.modifier_apply(modifier='s')
        me = fl.data; me.update(); ns = [v.normal.copy() for v in me.vertices]
        for i, v in enumerate(me.vertices): v.co += ns[i] * (.0045 * noise.noise(v.co * 38) + .0025 * noise.noise(v.co * 95))
        bm = bmesh.new(); bm.from_mesh(me); hid = set()
        for v in bm.verts:
            p, nor, _, d = s.near(v.co)
            if (v.co - p).dot(nor) < -.012: hid.add(v)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(v in hid for v in f.verts)], context='FACES'); bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(me); bm.free()
        n = sum(len(p.vertices) - 2 for p in me.polygons)
        if n > tris: m = fl.modifiers.new('d', 'DECIMATE'); m.ratio = tris / n; s.sel([fl]); bpy.ops.object.modifier_apply(modifier='d')
        for p in fl.data.polygons: p.use_smooth = True
        log('flesh', len(s.balls), 'balls,', n, 'tris ->', len(fl.data.polygons))
        if s.eye_at:  # half sunk into whatever is in front there now; the game puts the glow .026 before the bone
            me = fl.data; trees = [s.bvh, bvhtree.BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices for p in me.polygons])]
            pts = []
            for p in s.eye_at:
                y = s.front(p.x, p.z, trees); pts.append(V((p.x, (y if y is not None else s.near(p)[0].y) + .026, p.z)))
            s.eye_bones(*pts)
        # weights: flesh hangs on the skin below it; things hang on one bone
        kd = kdtree.KDTree(len(s.body.data.vertices))
        for v in s.body.data.vertices: kd.insert(v.co, v.index)
        kd.balance(); names = [g.name for g in s.body.vertex_groups]
        def follow(o):
            for g in names: o.vertex_groups.new(name=g)
            for v in o.data.vertices:
                w = {}
                for _, i, d in kd.find_n(v.co, 6):
                    k = 1 / (d + .01)
                    for g in s.body.data.vertices[i].groups: w[g.group] = w.get(g.group, 0) + g.weight * k
                top = sorted(w.items(), key=lambda x: -x[1])[:4]; tot = sum(x for _, x in top) or 1
                for g, x in top: o.vertex_groups[g].add([v.index], x / tot, 'REPLACE')
        def attrs(o, flesh=0., bone=0., dark=0., prop=0., glowv=0., col=(1, 1, 1)):
            me = o.data; k = len(me.vertices)
            for nme, val in (('flesh', flesh), ('bone', bone), ('dark', dark), ('prop', prop), ('lamp', glowv)): me.attributes.new(nme, 'FLOAT', 'POINT').data.foreach_set('value', np.full(k, val) if np.isscalar(val) else val)
            me.attributes.new('tint', 'FLOAT_VECTOR', 'POINT').data.foreach_set('vector', np.tile(col, k).astype(float))
        follow(fl); attrs(fl, flesh=1.)
        inf = np.zeros(len(s.co))
        for p, r, k in s.inf: inf = np.maximum(inf, k * np.clip(1.25 - np.linalg.norm(s.co - np.array(p), axis=1) / r, 0, 1))
        attrs(s.body, flesh=inf)
        for o, kind, col, bone, g in s.extra:
            attrs(o, bone=float(kind == 'bone'), dark=float(kind == 'dark'), prop=float(kind == 'prop'), glowv=g, col=col)
            if bone: vg = o.vertex_groups.new(name='mixamorig:' + bone); vg.add(list(range(len(o.data.vertices))), 1., 'REPLACE')
            else: follow(o)
        # atlas
        for o in [fl] + [e[0] for e in s.extra]:
            if not o.data.uv_layers: o.data.uv_layers.new(name='orig')
            o.data.materials.append(s.shader(None, uniform, glow, glowk, wet, skinpale))
        s.sel([fl] + [e[0] for e in s.extra]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.002); bpy.ops.object.mode_set(mode='OBJECT')
        for i, sl in enumerate(s.body.material_slots): sl.material = s.shader(sl.material, uniform, glow, glowk, wet, skinpale)
        s.sel([s.body, fl] + [e[0] for e in s.extra]); bpy.ops.object.join(); me = s.body.data
        at = me.uv_layers.new(name='atlas'); me.uv_layers.active = at; at.active_render = True
        s.sel([s.body]); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
        hg = s.body.vertex_groups['mixamorig:Head'].index; head = [sum(g.weight for g in v.groups if g.group == hg) > .5 for v in me.vertices]; uv = me.uv_layers['atlas'].data
        for isl in mesh_utils.mesh_linked_uv_islands(me):
            vs = [i for f in isl for i in me.polygons[f].vertices]
            if sum(head[i] for i in vs) > len(vs) * .6:
                for f in isl:
                    for l in me.polygons[f].loop_indices: uv[l].uv = uv[l].uv * 1.6
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, merge_overlap=False, margin_method='SCALED', margin=.001, shape_method='AABB'); bpy.ops.object.mode_set(mode='OBJECT')
        me.uv_layers.active = me.uv_layers['atlas']
        log('joined', len(me.vertices), 'verts', sum(len(p.vertices) - 2 for p in me.polygons), 'tris')
        s.bake(out, tex)

    def shader(s, src, uniform, glow, glowk, wet, pale):
        """One material that knows cloth, skin, flesh, bone, dark and painted things, by vertex attribute."""
        m = bpy.data.materials.new('u'); m.use_nodes = True; nt = m.node_tree; N, Lk = nt.nodes, nt.links; N.clear()
        def node(t, **k):
            n = N.new('ShaderNode' + t)
            for a, v in k.items():
                if a.startswith('i_'): n.inputs[a[2:].replace('_', ' ')].default_value = v
                else: setattr(n, a, v)
            return n
        def val(x): return x
        def link(a, b): Lk.new(a, b)
        def attr(n): return node('Attribute', attribute_name=n).outputs['Fac']
        def math_(op, a, b=0., c=0., clamp=False):
            n = node('Math', operation=op, use_clamp=clamp)
            for i, x in enumerate((a, b, c)):
                if hasattr(x, 'links'): link(x, n.inputs[i])
                else: n.inputs[i].default_value = x
            return n.outputs[0]
        def mix(f, a, b, mode='MIX'):
            n = node('MixRGB', blend_type=mode)
            for i, x in enumerate((f, a, b)):
                if hasattr(x, 'links'): link(x, n.inputs[i])
                else: n.inputs[i].default_value = x if i == 0 else (*x[:3], 1)
            return n.outputs[0]
        def ramp(f, *stops):
            n = node('ValToRGB'); link(f, n.inputs[0]); e = n.color_ramp.elements
            while len(e) < len(stops): e.new(.5)
            for i, (p, c) in enumerate(stops): e[i].position = p; e[i].color = (*c, 1) if len(c) == 3 else c
            return n.outputs[0]
        geo = node('NewGeometry').outputs['Position']
        def nz(sc, det=5., dist=0.): n = node('TexNoise', i_Scale=sc, i_Detail=det, i_Distortion=dist); link(geo, n.inputs['Vector']); return n.outputs['Fac']
        warp = node('TexNoise', i_Scale=11., i_Detail=4.); link(geo, warp.inputs['Vector']); wv = node('VectorMath', operation='MULTIPLY_ADD'); link(warp.outputs['Color'], wv.inputs[0]); wv.inputs[1].default_value = (.09, .09, .09); link(geo, wv.inputs[2])
        def vo(sc, feat='F1'): n = node('TexVoronoi', feature=feat, i_Scale=sc); link(wv.outputs[0], n.inputs['Vector']); return n.outputs['Distance']
        big, mid, fine = nz(7), nz(28, 6, .6), nz(140, 4); cells = vo(34); ves = vo(16, 'DISTANCE_TO_EDGE'); ves2 = vo(42, 'DISTANCE_TO_EDGE')
        # --- flesh
        fc = ramp(mid, (.28, (.045, .008, .008)), (.45, (.15, .022, .02)), (.58, (.27, .075, .058)), (.74, (.38, .21, .15)))
        fc = mix(math_('SMOOTH_MIN', ramp(big, (.45, (0, 0, 0)), (.7, (1, 1, 1))), .75, .1), fc, (.27, .24, .19)); vein = math_('SUBTRACT', 1., math_('MULTIPLY', ves, 14.), clamp=True); vein2 = math_('SUBTRACT', 1., math_('MULTIPLY', ves2, 26.), clamp=True)
        fc = mix(math_('MULTIPLY', vein, .7), fc, (.07, .012, .03)); fc = mix(math_('MULTIPLY', vein2, .35), fc, (.3, .02, .02)); pus = ramp(cells, (.1, (1, 1, 1)), (.22, (0, 0, 0))); fc = mix(math_('MULTIPLY', pus, ramp(big, (.5, (0, 0, 0)), (.62, (.8, .8, .8)))), fc, (.5, .42, .2))
        # --- what was there before
        img = nrm = None; mn = src.name.lower() if src else ''
        if src:
            for n in src.node_tree.nodes:
                if n.type == 'TEX_IMAGE' and n.image and n.outputs[0].links:
                    to = n.outputs[0].links[0]
                    if to.to_socket.name == 'Base Color': img = n.image
                    if to.to_node.type == 'NORMAL_MAP': nrm = n.image
        uv = node('UVMap', uv_map='orig').outputs[0]; base = (.2, .2, .2)
        if img: t = node('TexImage', image=img); link(uv, t.inputs[0]); base = t.outputs[0]
        rough = .72
        if uniform and img: base, rough = uniform(s, mn, base, dict(node=node, link=link, math=math_, mix=mix, ramp=ramp, nz=nz, geo=geo, big=big, mid=mid, fine=fine, ves=ves, ves2=ves2, vein=vein, vein2=vein2))
        # dirt and old blood near the wounds
        fa = attr('flesh'); edge = math_('ADD', fa, math_('MULTIPLY', math_('SUBTRACT', mid, .5), 1.1)); soak = ramp(edge, (.12, (0, 0, 0)), (.42, (1, 1, 1)))
        cl = mix(ramp(big, (.42, (0, 0, 0)), (.75, (.55, .55, .55))), base, mix(1., base, (.33, .27, .21), 'MULTIPLY')); cl = mix(math_('MULTIPLY', soak, .85), cl, mix(.82, base, (.075, .009, .007)))
        raw = ramp(edge, (.5, (0, 0, 0)), (.56, (1, 1, 1))); col = mix(raw, cl, fc); r = math_('ADD', math_('MULTIPLY', raw, (1 - wet) - .0 - .72 + .0), math_('ADD', .72 if not hasattr(rough, 'links') else rough, math_('MULTIPLY', soak, -.22)), clamp=True)
        if not hasattr(rough, 'links') and rough != .72: r = math_('ADD', r, rough - .72, clamp=True)
        r = math_('ADD', r, math_('MULTIPLY', math_('SUBTRACT', fine, .5), .25), clamp=True)
        # --- bone, pit, things
        bo = attr('bone'); col = mix(bo, col, mix(ramp(nz(45, 6, 1.), (.4, (0, 0, 0)), (.65, (1, 1, 1))), (.5, .43, .3), (.17, .075, .04))); r = math_('ADD', math_('MULTIPLY', r, math_('SUBTRACT', 1., bo)), math_('MULTIPLY', bo, .38))
        dk = attr('dark'); col = mix(dk, col, mix(mid, (.03, .002, .002), (.12, .012, .01))); r = math_('ADD', math_('MULTIPLY', r, math_('SUBTRACT', 1., dk)), math_('MULTIPLY', dk, .18))
        pr = attr('prop'); tint = node('Attribute', attribute_name='tint').outputs['Vector']; grime = ramp(mid, (.38, (1, 1, 1)), (.62, (.3, .24, .2))); col = mix(pr, col, mix(.85, mix(1., tint, grime, 'MULTIPLY') , mix(1., tint, grime, 'MULTIPLY'))); r = math_('ADD', math_('MULTIPLY', r, math_('SUBTRACT', 1., pr)), math_('MULTIPLY', pr, math_('ADD', .35, math_('MULTIPLY', mid, .45))))
        # --- relief
        h = math_('ADD', math_('MULTIPLY', math_('SUBTRACT', math_('ADD', math_('MULTIPLY', mid, .8), math_('MULTIPLY', fine, .22)), math_('ADD', math_('MULTIPLY', cells, .35), math_('MULTIPLY', vein, -.3))), raw), math_('MULTIPLY', bo, math_('MULTIPLY', mid, .5)))
        h = math_('ADD', h, math_('MULTIPLY', raw, .35)); h = math_('ADD', h, math_('MULTIPLY', fine, .05))
        bump = node('Bump', i_Strength=.85, i_Distance=.006); link(h, bump.inputs['Height'])
        if nrm: nrm.colorspace_settings.name = 'Non-Color'; t = node('TexImage', image=nrm); link(uv, t.inputs[0]); nm = node('NormalMap', uv_map='orig', i_Strength=1.); link(t.outputs[0], nm.inputs['Color']); link(nm.outputs[0], bump.inputs['Normal'])
        # --- the light inside
        lamp = attr('lamp'); gl = math_('MULTIPLY', math_('MULTIPLY', math_('MULTIPLY', math_('SUBTRACT', 1., math_('MULTIPLY', ves, 22.), clamp=True), raw), ramp(big, (.54, (0, 0, 0)), (.7, (.8, .8, .8)))), glowk); keep = math_('SUBTRACT', 1., math_('MAXIMUM', math_('MAXIMUM', bo, dk), pr))
        em = mix(lamp, mix(math_('MULTIPLY', gl, keep), (0, 0, 0), glow), tint)
        p = node('BsdfPrincipled'); link(col, p.inputs['Base Color']); link(r, p.inputs['Roughness']); link(bump.outputs[0], p.inputs['Normal']); link(em, p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = 1.
        link(p.outputs[0], node('OutputMaterial').inputs[0]); return m

    def bake(s, out, size):
        os.makedirs(out + '/Textures', exist_ok=True); sc = s.sc; sc.render.engine = 'CYCLES'; gpu(sc); me = s.body.data
        W = bpy.data.worlds.new('w'); sc.world = W; sc.render.bake.margin = 12
        s.arm.data.pose_position = 'REST'
        def go(kind, colour, samples, px=size, **k):
            im = bpy.data.images.new(kind, px, px, alpha=False, float_buffer=False); im.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'
            for m in me.materials: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
            sc.cycles.samples = samples; s.sel([s.body]); bpy.ops.object.bake(type=kind, **k); a = np.empty(px * px * 4, np.float32); im.pixels.foreach_get(a); log('baked', kind); return a.reshape(px, px, 4)
        dif = go('DIFFUSE', True, 4, pass_filter={'COLOR'}); rou = go('ROUGHNESS', False, 4); ao = go('AO', False, 48, size // 2); emi = go('EMIT', True, 4, size // 2); nor = go('NORMAL', False, 6)
        ao = np.repeat(np.repeat(ao[..., 0], 2, 0), 2, 1); dif[..., :3] *= (.25 + .75 * np.clip(ao * 1.15, 0, 1))[..., None]; dif[..., 3] = 1 - rou[..., 0]
        def save(a, kind, colour, alpha=False):
            im = bpy.data.images.new('o' + kind, a.shape[1], a.shape[0], alpha=alpha); im.alpha_mode = 'CHANNEL_PACKED'; im.colorspace_settings.name = 'sRGB' if colour else 'Non-Color'; im.pixels.foreach_set(a.ravel()); im.filepath_raw = f'{out}/Textures/{s.name}_{kind}.png'; im.file_format = 'PNG'; im.save(); return im
        d, n, e = save(dif, 'diffuse', True, True), save(nor, 'normal', False), save(emi, 'glow', True)
        # one plain material on the finished model
        for l in [l for l in me.uv_layers if l.name != 'atlas']: me.uv_layers.remove(l)
        m = bpy.data.materials.new(s.name); m.use_nodes = True; nt = m.node_tree; p = nt.nodes['Principled BSDF']
        def tx(im): t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; return t
        t = tx(d); nt.links.new(t.outputs[0], p.inputs['Base Color']); iv = nt.nodes.new('ShaderNodeInvert'); nt.links.new(t.outputs[1], iv.inputs['Color']); nt.links.new(iv.outputs[0], p.inputs['Roughness'])
        nm = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tx(n).outputs[0], nm.inputs['Color']); nt.links.new(nm.outputs[0], p.inputs['Normal']); nt.links.new(tx(e).outputs[0], p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = 1.5
        me.materials.clear(); me.materials.append(m)
        for q in me.polygons: q.material_index = 0
        for a in ('flesh', 'bone', 'dark', 'prop', 'lamp', 'tint'):
            if a in me.attributes: me.attributes.remove(me.attributes[a])
        s.arm.data.pose_position = 'POSE'; s.body.name = s.name
        # at most four bones per point
        s.sel([s.body]); bpy.ops.object.mode_set(mode='WEIGHT_PAINT'); bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False); bpy.ops.object.mode_set(mode='OBJECT')
        bpy.ops.wm.save_as_mainfile(filepath=f'{out}/{s.name}.blend', compress=True)
        s.sel([s.arm, s.body]); bpy.ops.export_scene.fbx(filepath=f'{out}/{s.name}.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', apply_scale_options='FBX_SCALE_ALL', use_tspace=False, mesh_smooth_type='OFF')
        log('done')

    def eyes(s, left, right): s.eye_at = [V(left), V(right)]
    def eye_bones(s, left, right):
        s.sel([s.arm]); bpy.ops.object.mode_set(mode='EDIT'); eb = s.arm.data.edit_bones
        for n, p in (('LeftEye', left), ('RightEye', right)):
            b = eb.get('mixamorig:' + n) or eb.new('mixamorig:' + n); b.head = V(p); b.tail = V(p) + V((0, 0, .05)); b.parent = eb['mixamorig:Head']; b.use_connect = False
        bpy.ops.object.mode_set(mode='OBJECT')

def gpu(sc):
    p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type != 'CPU'
    sc.cycles.device = 'GPU'

if __name__ == '__main__':
    import recipes
    a = sys.argv[sys.argv.index('--') + 1:]; getattr(recipes, a[0])(a[1])
