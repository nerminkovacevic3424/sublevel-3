"""Key art of SUBLEVEL 3: blender -b -P art.py -- <Scene> <out.png> <width> <samples>"""
import bpy, sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils import Vector as V, Matrix, noise
from mutate import gpu
OUT = 'D:/HorrorShooter/Tools/Mutants/Out/'; CC0 = 'D:/HorrorShooter/Horror/My project/Assets/_Project/Textures/CC0/'
R = random.Random(4)

def new():
    global sc; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; gpu(sc); sc.cycles.use_denoising = True; sc.cycles.volume_bounces = 0; sc.cycles.max_bounces = 5; sc.cycles.sample_clamp_indirect = 3
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - High Contrast'; w = bpy.data.worlds.new('w'); w.use_nodes = True; sc.world = w; world((.002, .003, .005))
def world(c, k=1.): b = sc.world.node_tree.nodes['Background']; b.inputs[0].default_value = (*c, 1); b.inputs[1].default_value = k
def tex(folder):
    if folder == 'rockface': b = CC0 + '../../Art/Textures/Drift/rock_face_03_'; return b + 'diff.jpg', b + 'nor_gl.jpg', None
    d = CC0 + folder; f = os.listdir(d); g = lambda *k: next((d + '/' + x for x in f if any(q in x.lower() for q in k) and not x.endswith('.meta')), None); return g('color', 'diff', 'albedo'), g('normalgl', 'normal', 'nor'), g('rough')
def mat(name, folder=None, scale=1., col=(1, 1, 1), rough=None, wet=0., emit=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; p = nt.nodes['Principled BSDF']
    if emit: p.inputs['Emission Color'].default_value = (*emit[:3], 1); p.inputs['Emission Strength'].default_value = emit[3]; p.inputs['Base Color'].default_value = (0, 0, 0, 1); return m
    if folder:
        c, n, r = tex(folder); co = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (scale,) * 3; nt.links.new(co.outputs['Object'], mp.inputs[0])
        def t(f, data): x = nt.nodes.new('ShaderNodeTexImage'); x.image = bpy.data.images.load(f); x.projection = 'BOX'; x.projection_blend = .3; nt.links.new(mp.outputs[0], x.inputs[0]); x.image.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return x
        mx = nt.nodes.new('ShaderNodeMixRGB'); mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; mx.inputs[2].default_value = (*col, 1); nt.links.new(t(c, False).outputs[0], mx.inputs[1]); nt.links.new(mx.outputs[0], p.inputs['Base Color'])
        if n: b = nt.nodes.new('ShaderNodeBump'); b.inputs['Strength'].default_value = .7; b.inputs['Distance'].default_value = .04; nt.links.new(t(c, True).outputs[0], b.inputs['Height']); nt.links.new(b.outputs[0], p.inputs['Normal'])
        if not r and rough is None: p.inputs['Roughness'].default_value = .55
        if r and rough is None: mt = nt.nodes.new('ShaderNodeMath'); mt.operation = 'MULTIPLY'; mt.inputs[1].default_value = 1 - wet; nt.links.new(t(r, True).outputs[0], mt.inputs[0]); nt.links.new(mt.outputs[0], p.inputs['Roughness'])
    else: p.inputs['Base Color'].default_value = (*col, 1)
    if rough is not None: p.inputs['Roughness'].default_value = rough
    return m
def mesh(name, vs, fs, m, smooth=False):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in vs], [], fs); me.update(); o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); me.materials.append(m)
    for p in me.polygons: p.use_smooth = smooth
    return o
def box(c, s, m, rot=(0, 0, 0)):
    q = Matrix.Identity(3); e = __import__('mathutils').Euler(rot).to_matrix(); x, y, z = (k / 2 for k in s); vs = [V((a * x, b * y, d * z)) for a in (-1, 1) for b in (-1, 1) for d in (-1, 1)]
    o = mesh('box', vs, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m); o.location = c; o.rotation_euler = rot; b = o.modifiers.new('b', 'BEVEL'); b.width = min(s) * .08; b.segments = 2; return o
def light(kind, loc, energy, col, size=.1, to=None, cone=40, blend=.4):
    l = bpy.data.lights.new('l', kind); l.energy = energy; l.color = col
    if kind == 'AREA': l.size = size
    else: l.shadow_soft_size = size
    if kind == 'SPOT': l.spot_size = math.radians(cone); l.spot_blend = blend
    o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = loc; o.visible_camera = False
    if to is not None: o.rotation_euler = (V(to) - V(loc)).to_track_quat('-Z', 'Y').to_euler()
    return o
def fog(density, lo, hi, col=(.8, .85, .9), aniso=.35):
    m = bpy.data.materials.new('fog'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); v = nt.nodes.new('ShaderNodeVolumePrincipled'); v.inputs['Color'].default_value = (*col, 1); v.inputs['Anisotropy'].default_value = aniso
    n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = .9; n.inputs['Detail'].default_value = 4; co = nt.nodes.new('ShaderNodeNewGeometry'); nt.links.new(co.outputs['Position'], n.inputs['Vector']); r = nt.nodes.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value = .3; r.inputs['From Max'].default_value = .75; r.inputs['To Min'].default_value = density * .3; r.inputs['To Max'].default_value = density * 1.7; nt.links.new(n.outputs['Fac'], r.inputs[0]); nt.links.new(r.outputs[0], v.inputs['Density']); nt.links.new(v.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs['Volume'])
    c = (V(lo) + V(hi)) / 2; box(c, V(hi) - V(lo), m).modifiers.clear()
def cam(loc, to, lens=35, focus=None, f=2.8, roll=0):
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); sc.collection.objects.link(o); sc.camera = o; o.location = loc; q = (V(to) - V(loc)).to_track_quat('-Z', 'Y'); o.rotation_euler = (q @ __import__('mathutils').Quaternion((0, 0, 1), roll)).to_euler(); c.lens = lens; c.clip_start = .02
    if focus is not None: c.dof.use_dof = True; c.dof.focus_distance = (V(focus) - V(loc)).length; c.dof.aperture_fstop = f

class Who:
    """One mutant on stage. aims: bone -> direction of that bone in his own space (he faces -y)."""
    def __init__(s, name, loc, yaw=0., scale=1., aims=(), turn=(0, 0, 0), glow=3., hips=0., pitch=0.):
        with bpy.data.libraries.load(f'{OUT}{name}/Mutant{name}.blend') as (a, b): b.objects = a.objects
        s.arm = next(o for o in b.objects if o and o.type == 'ARMATURE'); s.body = next(o for o in b.objects if o and o.type == 'MESH')
        for o in (s.arm, s.body): sc.collection.objects.link(o)
        for n in s.body.data.materials[0].node_tree.nodes:
            if n.type == 'BSDF_PRINCIPLED': n.inputs['Emission Strength'].default_value = glow * .42
        pb = s.arm.pose.bones; kid = {'Arm': 'ForeArm', 'ForeArm': 'Hand', 'Hand': 'HandMiddle1', 'UpLeg': 'Leg', 'Leg': 'Foot', 'Foot': 'ToeBase', 'Hips': 'Spine', 'Spine': 'Spine1', 'Spine1': 'Spine2', 'Spine2': 'Neck', 'Neck': 'Head', 'Head': 'HeadTop_End', 'Shoulder': 'Arm'}
        for b, d in aims:
            side = 'Left' if b.startswith('Left') else 'Right' if b.startswith('Right') else ''; k = side + kid.get(b[len(side):], ''); 
            if k == side: k = b[:-1] + str(int(b[-1]) + 1)
            bpy.context.view_layer.update(); h = pb['mixamorig:' + b].head.copy(); q = (pb['mixamorig:' + k].head - h).rotation_difference(V(d)); s.rot('mixamorig:' + b, h, q)
        bpy.context.view_layer.update(); hd = pb['mixamorig:Head']; s.rot('mixamorig:Head', hd.head.copy(), __import__('mathutils').Euler([math.radians(x) for x in turn]).to_quaternion())
        s.arm.rotation_mode = 'XYZ'; s.arm.location = loc; s.arm.rotation_euler = (math.radians(pitch), 0, math.radians(yaw)); s.arm.scale = (scale,) * 3; bpy.context.view_layer.update()
    def rot(s, b, h, q): p = s.arm.pose.bones[b]; p.matrix = Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h) @ p.matrix
    def fingers(s, curl):
        for side in ('Left', 'Right'):
            for f in ('Index', 'Middle', 'Ring', 'Pinky'):
                for i in (1, 2, 3):
                    bpy.context.view_layer.update(); b = s.arm.pose.bones.get(f'mixamorig:{side}Hand{f}{i}'); w = s.arm.pose.bones[f'mixamorig:{side}Hand']; ax = (s.arm.pose.bones[f'mixamorig:{side}HandIndex1'].head - s.arm.pose.bones[f'mixamorig:{side}HandPinky1'].head).normalized(); q = __import__('mathutils').Quaternion(ax, math.radians(curl) * (1 if side == 'Left' else -1)); s.rot(b.name, b.head.copy(), q)
        bpy.context.view_layer.update()
    def at(s, bone, off=(0, 0, 0)): b = s.arm.pose.bones['mixamorig:' + bone]; return s.arm.matrix_world @ (b.head + V(off))
    def head(s, off): b = s.arm.pose.bones['mixamorig:Head']; r = s.arm.data.bones['mixamorig:Head'].head_local; return s.arm.matrix_world @ (b.matrix @ s.arm.data.bones['mixamorig:Head'].matrix_local.inverted() @ (r + V(off)))
    def lamp(s, energy, cone=38, col=(1, .84, .6)): a, b = s.head((0, -.26, .14)), s.head((0, -1.3, .1)); return light('SPOT', a, energy, col, .02, b, cone, .5)
    def eyes(s, col, k=25., r=.008, at=((.031, -.158, .062), (-.031, -.158, .062))):
        m = mat('eye', emit=(*col, k))
        for p in at: bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=s.head(p), segments=12, ring_count=8); bpy.context.object.data.materials.append(m)

def tunnel(y0, y1, w=2.1, h=2.7, bend=0., frames=1.9, rock='Rock035', rails=True):
    m = mat('rock', rock, .38, (.62, .5, .42) if rock == ROCK else (.5, .5, .5), wet=.45); n, seg = int((y1 - y0) / .1), 72; vs = []; fs = []
    for i in range(n + 1):
        y = y0 + (y1 - y0) * i / n; cx = bend * ((y - y0) / 10) ** 2
        for j in range(seg):
            a = 2 * math.pi * j / seg; p = V((math.cos(a) * w * (1 + .06 * abs(math.sin(2 * a))), y, h * .47 + math.sin(a) * h * .58)); d = V((math.cos(a), 0, math.sin(a))); p += d * (.32 * noise.noise(p * .8) + .16 * noise.noise(p * 2.3) + .06 * noise.noise(p * 6)); p.z = max(p.z, .03 * noise.noise(p * 3) + .02 * noise.noise(p * 9)); p.x += cx; vs.append(p)
    for i in range(n):
        for j in range(seg): fs.append((i * seg + j, (i + 1) * seg + j, (i + 1) * seg + (j + 1) % seg, i * seg + (j + 1) % seg))
    mesh('tunnel', vs, fs, m, True); wood = mat('wood', 'Wood', .9, (.5, .4, .3)) if os.path.isdir(CC0 + 'Wood') else mat('wood', WOOD, .9, (.42, .34, .27), wet=.2); steel = mat('steel', col=(.16, .1, .07), rough=.5)
    y = y0 + 1.2
    while frames and y < y1:
        cx = bend * ((y - y0) / 10) ** 2; j = lambda: R.uniform(-.04, .04)
        for x in (-1, 1): box((cx + x * w * .86, y + j(), h * .44), (.2, .2, h * .93), wood, (j(), j(), j()))
        box((cx, y + j(), h * .93), (w * 1.95, .22, .22), wood, (0, j(), j())); y += frames
    if rails:
        for x in (-.34, .34): mesh('rail', [V((bend * ((y0 + k * .5 - y0) / 10) ** 2 + x + a * .025, y0 + k * .5, .1 + b * .05)) for k in range(int((y1 - y0) * 2)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(k * 4 + q, k * 4 + (q + 1) % 4, (k + 1) * 4 + (q + 1) % 4, (k + 1) * 4 + q) for k in range(int((y1 - y0) * 2) - 1) for q in range(4)], steel)
        y = y0
        while y < y1: box((bend * ((y - y0) / 10) ** 2 + R.uniform(-.03, .03), y, .035), (1.05, .17, .08), wood, (0, 0, R.uniform(-.06, .06))); y += .62
    for _ in range(90):
        y = R.uniform(y0, y1); x = R.choice((-1, 1)) * R.uniform(.7, w * .8) + bend * ((y - y0) / 10) ** 2; r = R.uniform(.03, .16); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=r, location=(x, y, r * .3)); o = bpy.context.object
        for v in o.data.vertices: v.co += v.co.normalized() * r * .6 * noise.noise(v.co / r * 1.3 + V((y * 9, 0, 0)))
        o.data.materials.append(m)

REACH = [('LeftArm', (.45, -.75, -.25)), ('LeftForeArm', (.1, -.95, .15)), ('LeftHand', (0, -1, .1))]
HANG = [('LeftArm', (.3, -.1, -1)), ('LeftForeArm', (.12, -.35, -1)), ('LeftHand', (.05, -.3, -1))]
HANGR = [('RightArm', (-.3, -.1, -1)), ('RightForeArm', (-.12, -.35, -1)), ('RightHand', (-.05, -.2, -1))]
HUNCH = [('Spine', (0, -.12, 1)), ('Spine1', (0, -.28, 1)), ('Spine2', (.03, -.42, 1)), ('Neck', (.05, -.75, 1))]
STEP = [('LeftUpLeg', (.1, -.4, -1)), ('LeftLeg', (.05, .1, -1)), ('RightUpLeg', (-.1, .25, -1)), ('RightLeg', (-.05, .55, -1))]

def Menu(dark=False):
    """The way down. Everyone who came before is walking back up it."""
    new(); tunnel(-6, 26, 2.3, 2.9, .9); cam((-.5, -4.9, 1.2), (-.62, 0, 1.36), 29, (.9, -1.2, 1.6), 2.6)
    f = Who('Foreman', (1.0, -1.05, 0), -16, 1.06, HUNCH + STEP + [('RightArm', (-.5, -.25, -.85)), ('RightForeArm', (-.3, -.75, -.5)), ('RightHand', (-.1, -.9, -.15)), ('LeftArm', (.42, -.15, -.9)), ('LeftForeArm', (.1, -.55, -.9)), ('LeftHand', (0, -.5, -1))], (10, 6, -20), 2.6); f.fingers(18)
    m = Who('Miner', (.05, 1.3, 0), 6, 1.08, HUNCH + STEP + HANG + [('RightArm', (-.35, .1, -.9)), ('RightForeArm', (-.2, -.3, -1)), ('RightHand', (0, -.2, -1))], (4, -10, -8), 3)
    s = Who('Soldier', (1.75, 2.0, 0), -10, 1.07, HUNCH + STEP + [('LeftArm', (.6, -.2, -.7)), ('LeftForeArm', (.35, -.6, -.7)), ('LeftHand', (.2, -.6, -.7))] + HANGR, (0, 8, 0), 2.5)
    c = Who('Cop', (-.95, 3.6, 0), 12, 1., HUNCH + STEP + REACH + HANGR, (0, 14, -10), 2.); b = Who('Brute', (.75, 5.2, 0), 0, 1.25, HUNCH + STEP + HANG + HANGR, (0, 0, 0), 2.5)
    s.eyes((1, .35, .05), 30, .011, ((.036, -.16, .105), (-.036, -.16, .105)))
    light('AREA', (1.5, 9, 2.4), 90, (1, .2, .07), 1.6, (.6, 0, 1.)); light('AREA', (3.4, 17, 2.), 420, (.95, .2, .06), 2.5, (1, 6, 1)); light('AREA', (-.9, -3.5, 2.1), 46, (.5, .66, 1), .7, (1, -1., 1.5)); light('AREA', (1.75, -2.6, .7), 16, (1, .5, .25), .5, (1, -1., 1.4)); light('AREA', (1.7, .6, 2.1), 40, (1, .3, .1), .5, (1, -1, 1.6)); light('AREA', (-.9, 1.0, 1.9), 9, (.5, .65, 1), .4, (0, 1.4, 1.4))
    k = .04 if dark else 1.
    f.lamp(150 * k, 26); m.lamp(260 * k, 28); b.lamp(320 * k, 26)
    if dark:
        for w in (f, m, b): pass
    fog(.07, (-5, -4.6, -.2), (8, 25, 3.8))

def Miner(_=0):
    new(); tunnel(-5, 16, 2., 2.6, -.8); m = Who('Miner', (.62, -1.2, 0), -10, 1.05, HUNCH + [('RightArm', (-.75, -.35, .35)), ('RightForeArm', (-.35, -.5, .9)), ('RightHand', (0, -.2, 1)), ('LeftArm', (.4, -.55, -.7)), ('LeftForeArm', (-.1, -.95, -.15)), ('LeftHand', (-.1, -1, .25))], (6, 10, -16), 3.5); m.fingers(14); m.eyes((1, .1, .04), 35, .007)
    cam((-.35, -3.5, 1.3), (.0, -1.2, 1.7), 30, m.at('Head'), 2.); m.lamp(110, 30); light('AREA', (.5, 7, 1.7), 60, (1, .45, .15), 1., (.5, -1, 1.4)); light('AREA', (-.75, -2.7, 2.0), 26, (.55, .7, 1), .6, (.6, -1.2, 1.5)); light('AREA', (1.25, -2.4, .8), 9, (1, .45, .2), .4, (.6, -1.2, 1.4)); light('AREA', (1.2, .2, 1.9), 50, (1, .45, .15), .4, (.6, -1.2, 1.5)); fog(.1, (-4, -3.3, -.2), (4, 15, 3.6))

def Soldier(_=0):
    new(); tunnel(-5, 18, 2.2, 2.7, 0, rock=CONC, frames=2.4, rails=False)
    a = Who('Soldier', (.75, -1., 0), -16, 1.06, HUNCH + STEP + [('LeftArm', (.7, -.5, -.1)), ('LeftForeArm', (.1, -1, -.25)), ('LeftHand', (0, -1, -.2))] + HANGR, (3, 6, -14), 3); a.eyes((1, .4, .05), 40, .012, ((.036, -.16, .105), (-.036, -.16, .105))); a.fingers(20)
    b = Who('Soldier', (-.7, 3.2, 0), 14, 1.03, HUNCH + STEP + HANG + HANGR, (0, -12, 0), 3); b.eyes((1, .4, .05), 40, .012, ((.036, -.16, .105), (-.036, -.16, .105))); c = Who('Soldier', (.9, 5.4, 0), -4, 1.05, HUNCH + STEP + HANG + HANGR, (0, 8, 0), 3); c.eyes((1, .4, .05), 40, .012, ((.036, -.16, .105), (-.036, -.16, .105)))
    cam((-.5, -3.9, 1.15), (-.1, 0, 1.4), 32, a.at('Head'), 2.2); red = (1, .04, .02)
    for y in (2.2, 7., 12.): light('AREA', (0, y, 2.4), 60, red, .5, (0, y - 1.2, 0)); box((0, y, 2.42), (.3, .16, .06), mat('l', emit=(*red, 20)))
    light('AREA', (-.7, -2.9, 1.9), 40, (.6, .74, 1), .6, (.7, -1, 1.4)); light('AREA', (1.5, .5, 2.), 40, red, .5, (.7, -1, 1.5)); fog(.09, (-4, -3.7, -.2), (4, 17, 3.8))

def Crawler(_=0):
    new(); tunnel(-4, 12, 1.5, 1.7, .4, 1.7)
    c = Who('Crawler', (.42, .05, -.52), -12, 1.05, [('Hips', (0, -1, .28)), ('Spine', (0, -1, .3)), ('Spine1', (0, -1, .32)), ('Spine2', (0, -.95, .3)), ('Neck', (0, -.8, .7)), ('Head', (0, -.25, 1)), ('LeftArm', (.75, -.5, -.3)), ('LeftForeArm', (.0, -.45, -1)), ('LeftHand', (0, -1, -.25)), ('RightArm', (-.6, -.85, .1)), ('RightForeArm', (-.05, -.9, -.62)), ('RightHand', (0, -1, -.12)), ('LeftUpLeg', (.35, 1, -.1)), ('LeftLeg', (.1, 1, -.15)), ('RightUpLeg', (-.4, .9, -.12)), ('RightLeg', (-.05, 1, -.12))], (0, 8, -6), 3.5); c.eyes((1, .9, .6), 30, .006, ((.05, -.12, .1), (-.05, -.12, .1))); print('ART hand', c.at('RightHand'), c.at('LeftHand'), c.at('Head'), c.at('Hips'))
    cam((-.3, -2.6, .42), (.02, -.4, .62), 30, c.at('Head'), 2.); light('SPOT', (-.5, -2.9, .9), 130, (1, .92, .78), .03, (.45, -.7, .62), 46, .8); light('AREA', (.6, 4, 1.3), 90, (.9, .3, .1), .9, (.3, 0, .5)); light('AREA', (1.2, -.2, 1.5), 14, (.35, .6, 1), .4, (.4, -.4, .6)); fog(.09, (-3, -2.4, -.2), (3, 11, 2.4))

def Howler(_=0):
    new(); tunnel(-4, 12, 2., 2.6, .3); h = Who('Howler', (.52, -1., 0), -12, 1., [('Spine', (0, .1, 1)), ('Spine1', (0, .02, 1)), ('Spine2', (0, -.2, 1)), ('Neck', (.05, -.55, 1)), ('LeftArm', (.8, -.2, -.5)), ('LeftForeArm', (.55, -.6, .5)), ('LeftHand', (.1, -.5, .9)), ('RightArm', (-.8, -.15, -.5)), ('RightForeArm', (-.5, -.6, .6)), ('RightHand', (-.1, -.4, .9))], (-4, 8, -16), 3); h.fingers(16); h.eyes((.75, .9, 1), 30, .007, ((.033, -.15, .085), (-.033, -.15, .085)))
    cam((-.22, -2.75, 1.42), (.12, -1, 1.6), 33, h.at('Head'), 1.8); light('SPOT', (-.6, -3., 1.9), 150, (.95, .97, 1), .03, (.55, -1.1, 1.65), 40, .9); light('AREA', (.6, 2.8, 1.9), 80, (.35, .6, 1), .9, (.4, -1, 1.5)); light('AREA', (1.3, -1.9, .9), 9, (1, .2, .08), .5, (.5, -1, 1.4)); fog(.09, (-3, -2.5, -.2), (3, 11, 3.6))

def Forest(_=0):
    new(); world((.012, .02, .035)); gm = mat('ground', GROUND, .5, (.12, .09, .06)); N = 90; vs = [V((x / N * 60 - 30, y / N * 70 - 8, .35 * noise.noise(V((x * .14, y * .14, 0))) + .1 * noise.noise(V((x * .5, y * .5, 3))))) for y in range(N) for x in range(N)]; mesh('g', vs, [(y * N + x, y * N + x + 1, (y + 1) * N + x + 1, (y + 1) * N + x) for y in range(N - 1) for x in range(N - 1)], gm, True)
    trees = []
    for f in ('pine', 'pine_dead'):
        before = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath='D:/HorrorShooter/Horror/My project/Assets/_Project/Art/Models/Source~/Furniture/' + f + '.glb'); got = [o for o in set(bpy.data.objects) - before if o.type == 'MESH']; bpy.ops.object.select_all(action='DESELECT')
        for o in got: o.select_set(True)
        bpy.context.view_layer.objects.active = got[0]
        if len(got) > 1: bpy.ops.object.join()
        o = bpy.context.object; bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(); z = [v.co.z for v in o.data.vertices]; print('ART tree', f, min(z), max(z), o.dimensions); trees.append((o, min(z), max(z) - min(z))); o.location = (0, -500, 0)
    for _ in range(150):
        x, y = R.uniform(-22, 22), R.uniform(1.5, 45)
        if abs(x - .3) < 1.3 + y * .075: continue
        t, lo, hh = trees[0 if R.random() < .6 else 1]; c = bpy.data.objects.new('t', t.data); sc.collection.objects.link(c); k = R.uniform(7, 13) / hh; c.scale = (k,) * 3; c.location = (x, y, -lo * k - .15); c.rotation_euler = (R.uniform(-.04, .04), R.uniform(-.04, .04), R.uniform(0, 6))
    ground = lambda x, y: .35 * noise.noise(V((round((x + 30) * 1.5) * .14, round((y + 8) * N / 70) * .14, 0))) - .05
    st = mat('st', col=(.012, .012, .014), rough=.7)   # the head frame of the mine
    H = 13; Y = 40
    for x, y in ((-2.4, 0), (2.4, 0), (-2.4, 4), (2.4, 4)): a, b = V((x * 1.5, Y + y, 0)), V((x * .6, Y + 2 + (y - 2) * .5, H)); o = box((a + b) / 2, (.35, .35, (b - a).length), st); o.rotation_euler = (b - a).to_track_quat('Z', 'Y').to_euler()
    for z in (3, 6, 9, 12): w = 7.4 * (1 - z / H * .6); box((0, Y, z), (w, .25, .25), st); box((0, Y, z - 1.5), (w * 1.12, .14, .14), st, (0, .5, 0))
    for x in (-.9, .9): bpy.ops.mesh.primitive_torus_add(location=(x, Y + 1, H + 1), rotation=(math.pi / 2, 0, 0), major_radius=1.1, minor_radius=.1); bpy.context.object.data.materials.append(st)
    box((0, Y + 1, H + .1), (4, 3, .3), st); box((6, Y + 2, 2), (7, 5, 4), st)
    a = Who('Cop', (.85, .3, .05), -14, 1., HUNCH + STEP + [('LeftArm', (.45, -.75, -.4)), ('LeftForeArm', (.1, -.95, .0)), ('LeftHand', (0, -1, -.1)), ('RightArm', (-.4, -.3, -.9)), ('RightForeArm', (-.2, -.7, -.7)), ('RightHand', (0, -.7, -.7))], (6, 10, -20), 3); a.fingers(15)
    for x, y, r, w in ((-2.2, 6.5, 14, 'Cop'), (2.5, 9.5, -12, 'Cop'), (.2, 14, 4, 'Miner')): Who(w, (x, y, ground(x, y)), r, 1., HUNCH + STEP + (REACH if y < 7 else HANG) + HANGR, (0, 0, 8), 3)
    cam((-.35, -2.75, 1.15), (.1, 2, 1.75), 30, a.at('Head'), 2.6); light('AREA', (-14, 44, 22), 60000, (.55, .72, 1), 5, (0, 4, 0)); light('SPOT', (-1.3, -3.2, 1.2), 210, (1, .9, .75), .03, (.8, .2, 1.45), 42, .8); light('POINT', (0, Y - 1.5, 6), 6000, (1, .12, .05), .3); light('AREA', (3, 2.5, 3), 60, (.5, .7, 1), 1, (.8, .3, 1.3)); fog(.02, (-32, -2.4, -.5), (32, 60, 26), (.75, .85, 1), .5)

def Core(_=0):
    new(); tunnel(-6, 18, 3.2, 3.7, 0, 3.2, rails=False); g = (.22, 1, .12)
    f = Who('Foreman', (.8, -.6, 0), -8, 1.15, HUNCH + [('RightArm', (-.7, -.2, -.45)), ('RightForeArm', (-.45, -.75, .1)), ('RightHand', (-.2, -.8, .5)), ('LeftArm', (.75, -.2, -.4)), ('LeftForeArm', (.35, -.85, .1)), ('LeftHand', (.1, -.9, .4))], (6, 8, -18), 4); f.fingers(16)
    for i in range(7): bpy.ops.mesh.primitive_cylinder_add(radius=.34, depth=3.4, location=(math.cos(i * .9) * 1.3, 8 + math.sin(i * .9) * 1.3, 1.7)); bpy.context.object.data.materials.append(mat('core', emit=(*g, 2.2 + 1.2 * (i % 3))))
    dark = mat('ring', col=(.03, .035, .03), rough=.4)
    for i in range(7):
        for z in (.15, .8, 1.5, 2.2, 2.9, 3.4): bpy.ops.mesh.primitive_torus_add(location=(math.cos(i * .9) * 1.3, 8 + math.sin(i * .9) * 1.3, z), major_radius=.37, minor_radius=.055); bpy.context.object.data.materials.append(dark)
        for k in range(5): a = k * 1.257; box((math.cos(i * .9) * 1.3 + .38 * math.cos(a), 8 + math.sin(i * .9) * 1.3 + .38 * math.sin(a), 1.75), (.05, .05, 3.4), dark)
    cam((-.5, -3.9, .75), (-.12, 0, 1.55), 28, f.at('Head'), 2.6); f.lamp(90, 40); light('AREA', (.3, 5.5, 2), 110, (.35, 1, .28), 2, (.4, 0, 1.4)); light('AREA', (-1.1, -3.1, 2.1), 46, (.55, .7, 1), .9, (.8, -.6, 1.6)); light('AREA', (1.9, -2, .8), 14, (1, .3, .1), .6, (.8, -.6, 1.4)); fog(.075, (-5, -3.7, -.2), (5, 17, 5))

if __name__ == '__main__':
    a = sys.argv[sys.argv.index('--') + 1:]; d = os.listdir(CC0); pick = lambda *k: next((x for q in k for x in d if q in x.lower() and os.path.isdir(CC0 + x)), None)
    ROCK, WOOD, CONC, GROUND = 'rockface', pick('wood', 'plank'), pick('concrete034'), pick('concrete048'); print('ART', ROCK, WOOD, CONC, GROUND, d)
    tunnel.__defaults__ = tuple(ROCK if x == 'Rock035' else x for x in tunnel.__defaults__)
    globals()[a[0].replace('Dark', '')](a[0].endswith('Dark')); w = int(a[2]); sc.render.resolution_x, sc.render.resolution_y = w, w * 9 // 16; sc.cycles.samples = int(a[3]); sc.render.image_settings.file_format = 'PNG'; sc.render.filepath = a[1]
    bpy.ops.render.render(write_still=True); print('ART done')
