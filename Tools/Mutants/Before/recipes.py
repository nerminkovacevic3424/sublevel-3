"""Who the mutants were, and what the core did to them. Everyone faces -y; their left is +x."""
from mutate import *

# ---------------------------------------------------------------------------- cloth
def coveralls(main, second, bands, skin=(.62, .6, .5), hi=(.62, .6, .5)):
    """The worker's jacket and jeans become mine clothes: one colour, dirt, reflective bands."""
    def f(s, mn, base, k):
        M, mix, ramp = k['math'], k['mix'], k['ramp']
        sep = k['node']('SeparateXYZ'); k['link'](k['geo'], sep.inputs[0]); x, y, z = sep.outputs[0], sep.outputs[1], sep.outputs[2]
        if 'jacket' in mn:
            bw = k['node']('RGBToBW'); k['link'](base, bw.inputs[0]); lum = M('ADD', M('MULTIPLY', bw.outputs[0], 1.5), .32)
            g = k['node']('CombineXYZ'); [k['link'](lum, g.inputs[i]) for i in range(3)]
            hip = s.B('Hips').z; c = mix(M('LESS_THAN', z, hip - .02), main, second); c = mix(1., c, g.outputs[0], 'MULTIPLY')
            for axis, at, wd in bands:
                v = z if axis == 'z' else M('ABSOLUTE', x)
                limit = M('LESS_THAN', M('ABSOLUTE', x), s.B('LeftArm').x) if axis == 'z' else 1.
                d = M('ABSOLUTE', M('SUBTRACT', v, at)); c = mix(M('MULTIPLY', M('LESS_THAN', d, wd * 1.9), limit), c, (.55, .5, .05)); c = mix(M('MULTIPLY', M('LESS_THAN', d, wd), limit), c, hi)
            coal = ramp(M('ADD', k['big'], M('MULTIPLY', M('SUBTRACT', k['fine'], .5), .5)), (.4, (0, 0, 0)), (.62, (.85, .85, .85))); return mix(coal, c, mix(1., c, (.16, .14, .13), 'MULTIPLY')), .8
        if 'shoes' in mn: return mix(1., base, (.16, .14, .13), 'MULTIPLY'), .7
        c = mix(1., base, skin, 'MULTIPLY'); c = mix(M('MULTIPLY', k['vein'], .55), c, (.09, .035, .07)); c = mix(M('MULTIPLY', k['vein2'], .4), c, (.2, .05, .06)); c = mix(ramp(k['mid'], (.5, (0, 0, 0)), (.68, (.8, .8, .8))), c, (.12, .06, .055))
        coal = ramp(k['big'], (.45, (0, 0, 0)), (.66, (.75, .75, .75))); return mix(coal, c, (.03, .027, .025)), .5
    return f

def tinted(mul, rough=.6, sat=1.):
    def f(s, mn, base, k):
        h = k['node']('HueSaturation'); h.inputs['Saturation'].default_value = sat; k['link'](base, h.inputs['Color']); return k['mix'](1., h.outputs[0], mul, 'MULTIPLY'), rough
    return f

# ---------------------------------------------------------------------------- things
def helmet(m, col, tilt=(0, 0, 0), lamp=True, hole=None):
    h = m.B('Head') + V((0, -.062, .092)); R = Matrix.Rotation(tilt[0], 3, 'X') @ Matrix.Rotation(tilt[1], 3, 'Y'); vs, fs = [], []; seg, rings = 32, 9
    for inner in (0, 1):
        for i in range(rings + 1):
            a = i / rings * math.pi / 2
            for j in range(seg):
                b = 2 * math.pi * j / seg; ridge = .008 * (abs(math.sin(b)) < .22) * (1 - inner) * math.sin(a); r = 1 - .05 * inner
                p = V((math.sin(b) * .102 * math.cos(a), -math.cos(b) * .132 * math.cos(a), .118 * math.sin(a) + ridge)) * r
                if i == 0 and not inner: p = V((math.sin(b) * .118, -math.cos(b) * (.152 + .035 * max(0, math.cos(b)) ** 2), -.012))
                if i == 1 and not inner: p = V((math.sin(b) * .103, -math.cos(b) * .134, .004))
                p += noise.noise_vector(p * 22) * .0035; vs.append(h + R @ p)
    n = seg * (rings + 1)
    for inner in (0, 1):
        for i in range(rings):
            for j in range(seg):
                q = [inner * n + i * seg + j, inner * n + i * seg + (j + 1) % seg, inner * n + (i + 1) * seg + (j + 1) % seg, inner * n + (i + 1) * seg + j]
                if hole and sum(((vs[x] - h - V(hole[0])).length for x in q)) / 4 < hole[1] * (1 + .5 * noise.noise(vs[q[0]] * 60)): continue
                fs.append(q)
    for j in range(seg): fs.append((j, (j + 1) % seg, n + (j + 1) % seg, n + j))
    m.add(vs, fs, 'prop', col, 'Head')
    if lamp:
        c = h + R @ V((0, -.137, .045)); d = R @ V((0, -1, .05)); m.tube([c, c + d * .03, c + d * .034], [.033, .036, .03], 'prop', (.05, .05, .05), 'Head', 16); m.tube([c + d * .034, c + d * .037], [.027, .024], 'prop', (1., .86, .6), 'Head', 16, glow=1.)
        m.tube([c + V((.03, .02, -.01)), h + R @ V((.1, -.05, .012)), h + R @ V((.108, .04, .0)), m.B('Neck') + V((.05, .1, .03)), m.B('Spine2') + V((.07, .17, .1))], [.004] * 5, 'prop', (.03, .03, .03), None, 6)
    return h

def pickaxe(m, side='Right', reach=.42, size=.3):
    x = -1 if side == 'Right' else 1; h = m.B(side + 'Hand'); e = m.B(side + 'ForeArm', .45); a = e + V((0, -.05, .03)); b = h + V((x * reach, -.03, -.01))
    m.tube([a.lerp(b, i / 6) for i in range(7)], [.017 + .003 * (i % 2) for i in range(7)], 'prop', (.27, .17, .09), side + 'Hand', 9)
    c = b + V((-x * .03, 0, 0)); n = 13; pts = []; rad = []
    for i in range(n):
        t = i / (n - 1) * 2 - 1; pts.append(c + V((-x * .11 * t * t, t * size, 0))); w = (1 - abs(t)) ** .7; rad.append((.006 + .02 * w, .005 + .024 * w))
    m.tube(pts, rad, 'prop', (.17, .13, .11), side + 'Hand', 8); m.tube([c + V((-x * .035, 0, 0)), c + V((x * .035, 0, 0))], [.032, .032], 'prop', (.14, .11, .1), side + 'Hand', 10)
    # the hand has grown round it
    for i in range(7): t = i / 6; p = e.lerp(h + V((x * .12, 0, 0)), t); m.limb([p + V((0, .03, .03)), p + V((0, -.03, .055)), p + V((x * .02, -.085, .03)), p + V((x * .035, -.06, -.02)), p + V((x * .03, .01, -.035))], .014, .008, .3)
    m.lumps(h + V((x * .03, -.03, .01)), .085, 16, .014, .034); m.lumps(e, .08, 9, .012, .03); m.push(h, .14, .012)

def claws(m, side, length, r=.009, extra=0):
    x = 1 if side == 'Left' else -1
    for f in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb'):
        a, b = m.B(f'{side}Hand{f}3'), m.B(f'{side}Hand{f}4'); d = (b - a).normalized(); m.spike(b - d * .018, d, length * m.rnd.uniform(.8, 1.2), r, bend=(0, 0, -.35), bone=f'{side}Hand{f}3', col=(1, 1, 1)); m.infect(a, .05, .85)

def back_spines(m, n, z0, z1, length, lean=.5, bone='Spine2', spread=.03):
    for i in range(n):
        t = i / max(n - 1, 1); z = z0 + (z1 - z0) * t; x = m.rnd.uniform(-spread, spread); hit = m.bvh.ray_cast(V((x, 1, z)), V((0, -1, 0)))
        if not hit[0]: continue
        k = math.sin(math.pi * (.15 + .75 * t)); m.spike(hit[0] - V((0, .02, 0)), (m.rnd.uniform(-.3, .3) + x * 6, 1, lean), length * k * m.rnd.uniform(.75, 1.2), .013 * (.6 + k * .6), bend=(0, .1, .35), bone=bone if t > .35 else 'Spine1'); m.lumps(hit[0], .045, 5, .012, .026)

def ribs(m, side, z0, z1, n, reach=.13, bone='Spine2'):
    """Ribs that broke outwards through the front."""
    x = 1 if side == 'Left' else -1
    for i in range(n):
        z = z0 + (z1 - z0) * i / (n - 1); hit = m.bvh.ray_cast(V((x * .115, -1, z)), V((0, 1, 0)))
        if hit[0]: m.spike(hit[0] + V((x * .02, .03, 0)), (x * .35, -1, .1), reach * m.rnd.uniform(.8, 1.2), .0105, bend=(-x * .75, .1, -.12), bone=bone, sides=6, rings=8); m.lumps(hit[0], .035, 4, .012, .022)

# ---------------------------------------------------------------------------- the policeman
def Cop(out):
    m = Mutant('MutantCop', 'cop', 11)
    m.stretch(LeftForeArm=(1.22, 1.12), LeftHand=(1.25, 1.2), RightArm=(1.05, 1.35), RightForeArm=(1.12, 1.55), RightHand=(1.2, 1.35), Neck=(1.12, .95))
    h = m.B('Head'); m.cut(lambda c, f, b: c.z > h.z + .092); m.subdivide(); h = m.B('Head'); e = m.B('LeftEye')
    # the skull has opened like a wet flower
    m.lumps(h + V((-.01, -.09, .125)), .125, 46, .018, .05, .25); m.lumps(h + V((.055, -.1, .1)), .075, 18, .012, .034, .2); m.lumps(h + V((.04, -.01, .06)), .09, 16, .016, .04)
    for i in range(7):
        a = 2 * math.pi * i / 7 + .3; r = V((math.cos(a), math.sin(a) * 1.2, 0)); c = h + V((0, -.095, .13)); m.limb([c + r * .045, c + r * .095 + V((0, 0, .06)), c + r * .13 + V((0, 0, .1)), c + r * (.15 + .03 * m.rnd.random()) + V((0, 0, .06 + .06 * m.rnd.random()))], .024, .006, .5)
        m.spike(c + r * .06 + V((0, 0, .03)), r * .5 + V((0, 0, 1)), .07, .009, bend=r * .3, bone='Head')
    m.maw(h + V((0, -.095, .185)), (0, -.25, 1), (0, 1, .2), .05, .058, .016, 13, .04, 'Head')
    # the swollen arm, the neck, the back
    ra, rf, rh = m.B('RightArm', .5), m.B('RightForeArm', .5), m.B('RightHand', .3); m.push(rf, .22, .035, .8); m.push(ra, .2, .03, .7); m.lumps(rf, .14, 34, .02, .046, .4); m.lumps(ra + V((0, 0, .03)), .12, 24, .018, .042); m.lumps(m.B('RightShoulder', .9) + V((0, .02, .05)), .12, 26, .022, .05)
    m.vein(m.B('RightShoulder', .8), h + V((-.08, -.08, .02)), .018, .011); m.vein(m.B('RightShoulder', .8), m.B('Spine1') + V((-.06, -.2, 0)), .017, .006); m.vein(m.B('RightShoulder', .8), m.B('Spine') + V((.02, .15, 0)), .018, .006); m.vein(ra, rh, .014, .008)
    m.lumps(m.B('Neck') + V((-.05, -.06, .02)), .08, 16, .014, .034); claws(m, 'Right', .085, .013); claws(m, 'Left', .05, .009); back_spines(m, 7, m.B('Spine').z + .05, m.B('Neck').z - .04, .1); m.infect(m.B('LeftHand'), .2, .75); m.infect(m.B('LeftLeg', .6), .16, .7)
    m.finish(out, 9500, uniform=tinted((.8, .8, .82), .62, .85), glow=(1., .55, .12), glowk=.8)

# ---------------------------------------------------------------------------- the soldier
def Soldier(out):
    m = Mutant('MutantSoldier', 'soldier', 23)
    m.stretch(LeftArm=(1.12, 1.45), LeftForeArm=(1.3, 1.6), LeftHand=(1.1, 1.3), LeftShoulder=(1.1, 1.15), Spine2=(1.06, 1.12), Neck=(1.35, 1.05), RightForeArm=(1.06, 1.))
    h = m.B('Head'); m.eyes(h + V((.036, -.15, .105)), h + V((-.036, -.15, .105)))
    # the mask has split from the inside
    m.maw(h + V((0, -.128, .0)), (0, -1, -.15), (0, 0, 1), .042, .062, .013, 12, .036, 'Head'); m.lumps(h + V((0, -.06, -.06)), .08, 18, .012, .03)
    m.lumps(h + V((.06, .06, .16)), .07, 20, .014, .036, .2)
    for i in range(5): a = -.6 + .5 * i; m.limb([h + V((.02 * i - .02, .08, .13)), h + V((.035 * i - .04, .13, .12)), h + V((.045 * i - .06, .15, .02)), h + V((.05 * i - .07, .13 + .02 * (i % 2), -.09 - .02 * (i % 3)))], .017, .005, .4)
    # the plates have been pushed apart by a second mouth
    c = V((0, m.bvh.ray_cast(V((0, -1, m.B('Spine1').z + .05)), V((0, 1, 0)))[0].y - .004, m.B('Spine1').z + .05)); m.push(c, .2, .03, .4); m.maw(c + V((0, -.012, 0)), (0, -1, 0), (0, 0, 1), .068, .15, .02, 22, .062, 'Spine1', 2); ribs(m, 'Left', c.z - .1, c.z + .12, 4, .12, 'Spine1'); ribs(m, 'Right', c.z - .1, c.z + .12, 4, .12, 'Spine1')
    for t in ((-.1, .17), (.12, .16), (-.12, -.12), (.1, -.15)): m.vein(c + V((t[0] * .5, 0, t[1] * .7)), c + V((t[0] * 1.6, .05, t[1] * 1.6)), .017, .006)
    # the left arm is a blade now
    a, f, hd = m.B('LeftArm', .5), m.B('LeftForeArm', .5), m.B('LeftHand'); m.push(a, .2, .04, .7); m.push(f, .22, .035, .7); m.lumps(a + V((0, 0, .03)), .15, 34, .02, .052); m.lumps(f, .15, 34, .02, .05, .4); m.lumps(m.B('LeftShoulder', 1.) + V((0, .02, .06)), .13, 30, .024, .06); m.lumps(hd, .1, 20, .018, .04)
    n = 12; pts = [f.lerp(hd, .3) + V((.62 * i / (n - 1), .02 - .05 * math.sin(i / (n - 1) * 2.6), .035 + .03 * (i / (n - 1)) ** 2)) for i in range(n)]; m.tube(pts, [(.008 + .012 * (1 - i / (n - 1)), .004 + .062 * (1 - (i / (n - 1)) ** 2.2)) for i in range(n)], 'bone', bone='LeftForeArm', sides=8)
    for i in range(6): p = f.lerp(hd, i / 6); m.spike(p + V((0, .03, .05)), (.5, .5, .9), .09, .012, bend=(.4, 0, 0), bone='LeftForeArm')
    claws(m, 'Right', .06, .011); m.infect(m.B('RightHand', .5), .13, .8); back_spines(m, 6, m.B('Spine1').z, m.B('Neck').z - .02, .13); m.lumps(m.B('Spine2') + V((.06, .16, .02)), .13, 26, .02, .046); m.lumps(m.B('RightUpLeg', .5) + V((-.03, -.07, 0)), .08, 12, .014, .03); m.infect(m.B('LeftLeg', .4), .13, .8)
    m.finish(out, 11000, uniform=tinted((1.05, 1.08, .86), .62, .8), glow=(1., .32, .05), glowk=1.1)

# ---------------------------------------------------------------------------- the miners
def bands(m, legs=True):
    s2 = m.B('Spine2').z; b = [('z', s2 + .03, .02), ('z', s2 - .16, .02), ('x', m.B('LeftForeArm').x - .06, .018)]
    if legs: b += [('z', m.B('LeftLeg').z - .1, .02), ('z', m.B('LeftLeg').z - .18, .02)]
    return b

def face_split(m, w=.036, hgt=.062, teeth=12, tl=.034):
    h = m.B('Head'); m.maw(h + V((0, -.158, -.005)), (0, -1, -.1), (0, 0, 1), w, hgt, .011, teeth, tl, 'Head'); m.eyes(h + V((.031, -.148, .062)), h + V((-.031, -.148, .062)))
    for x in (-.031, .031): m.dark.append(h + V((x, -.15, .065)))

def rags(m, n=11):
    """Small wounds and torn places all over the clothes."""
    for _ in range(n):
        p = V(m.co[m.rnd.randrange(len(m.co))]); m.infect(p, m.rnd.uniform(.05, .11), m.rnd.uniform(.55, .95))
        if m.rnd.random() < .5: m.lumps(p, .035, 5, .008, .018)

def Miner(out):
    """Tall and thin: he never put the pick down."""
    m = Mutant('MutantMiner', 'miner', 5)
    m.stretch(Spine=(1.1, .95), Spine1=(1.12, .95), Neck=(1.35, .9), LeftArm=(1.15, .92), LeftForeArm=(1.35, .95), LeftHand=(1.45, 1.1), LeftUpLeg=(1.1, .95), RightUpLeg=(1.1, .95), LeftLeg=(1.12, .95), RightLeg=(1.12, .95), RightForeArm=(1.1, 1.25))
    h = m.B('Head'); face_split(m); helmet(m, (.75, .42, .03), (.06, .16), hole=((.07, .05, .1), .055)); m.lumps(h + V((.07, -.01, .16)), .075, 26, .014, .036, .15); m.lumps(h + V((.06, -.05, .0)), .07, 14, .01, .024)
    for i in range(4): m.limb([h + V((.075, -.03 + .025 * i, .12)), h + V((.115, -.035 + .035 * i, .1)), h + V((.12, -.04 + .045 * i, .02)), h + V((.105, -.04 + .05 * i, -.07 - .03 * (i % 2)))], .012, .004, .4)
    pickaxe(m); m.push(m.B('RightShoulder', 1.), .2, .03, .6); m.lumps(m.B('RightShoulder', .9) + V((0, .03, .04)), .13, 30, .02, .05); m.vein(m.B('RightShoulder', .9), m.B('RightHand'), .02, .012); m.vein(m.B('RightShoulder', .8), h + V((-.06, -.06, -.03)), .015, .008)
    c = m.B('Spine2') + V((.03, -.2, -.04)); c = m.near(c)[0]; ribs(m, 'Left', c.z - .09, c.z + .1, 5, .12); m.lumps(c + V((.06, 0, 0)), .11, 24, .014, .032); m.vein(c, m.B('Hips') + V((-.05, -.17, .05)), .015, .006); m.vein(c, m.B('Neck') + V((.03, -.06, 0)), .015, .008)
    claws(m, 'Left', .09, .009); m.infect(m.B('LeftHand', .6), .2, .85); back_spines(m, 8, m.B('Spine').z + .03, m.B('Neck').z - .06, .11); m.infect(m.B('RightLeg', .5), .12, .8); m.lumps(m.B('LeftUpLeg', .7) + V((.04, -.06, 0)), .07, 12, .012, .028)
    rags(m)
    m.finish(out, 9500, uniform=coveralls((.42, .13, .03), (.045, .055, .09), bands(m)), glow=(.35, 1., .12), glowk=1.2)

def Crawler(out):
    """Crushed in the fall. The legs died; the arms did not."""
    m = Mutant('MutantCrawler', 'miner', 31)
    m.stretch(LeftArm=(.98, 1.2), LeftForeArm=(1., 1.25), LeftHand=(1.2, 1.35), RightArm=(.98, 1.2), RightForeArm=(1., 1.25), RightHand=(1.2, 1.35), LeftUpLeg=(.95, .72), RightUpLeg=(.95, .72), LeftLeg=(1., .6), RightLeg=(.95, .6), Neck=(1.6, 1.05), Spine2=(1.05, 1.15))
    h = m.B('Head'); m.maw(h + V((0, -.15, .022)), (0, -1, .05), (0, 0, 1), .026, .105, .014, 22, .034, 'Head', 1); m.lumps(h + V((.05, -.09, .0)), .07, 16, .014, .034); m.lumps(m.B('Neck', .5) + V((0, -.03, 0)), .09, 26, .014, .034); m.eyes(h + V((.052, -.125, .1)), h + V((-.052, -.125, .1))); m.lumps(h + V((0, -.03, .15)), .1, 34, .014, .038, .25); m.lumps(h + V((0, .04, .06)), .1, 20, .016, .036)
    for i in range(6): x = (i - 2.5) * .028; m.limb([h + V((x, .03, .14)), h + V((x * 1.6, .09, .2)), h + V((x * 2.4, .16, .19)), h + V((x * 3, .24, .1 + .03 * (i % 2)))], .013, .004, .4)
    back_spines(m, 13, m.B('Hips').z + .05, m.B('Neck').z, .2, .8); m.lumps(m.B('Spine2') + V((0, .14, .04)), .17, 44, .02, .048)
    for side in ('Left', 'Right'):
        claws(m, side, .11, .012); m.push(m.B(side + 'ForeArm', .4), .2, .025, .7); m.lumps(m.B(side + 'ForeArm', .1), .1, 18, .016, .036); m.lumps(m.B(side + 'Shoulder', 1.), .11, 18, .018, .042); m.vein(m.B(side + 'Shoulder', 1.), m.B(side + 'Hand'), .017, .009); m.infect(m.B(side + 'Hand', .5), .22, .95); m.infect(m.B(side + 'Leg', .3), .2, .9)
        x = 1 if side == 'Left' else -1; m.spike(m.B(side + 'Leg') + V((0, .01, .02)), (x * .5, -1, .3), .13, .014, bend=(0, 0, .3), bone=side + 'Leg')
    m.infect(m.B('Hips') + V((0, -.1, 0)), .2, .9); m.lumps(m.B('Hips') + V((0, -.12, .02)), .12, 22, .014, .036)
    rags(m)
    m.finish(out, 10500, uniform=coveralls((.045, .06, .1), (.045, .055, .09), bands(m, False)), glow=(.35, 1., .12), glowk=1.3)

def Brute(out):
    """A drill crew's strongest man, and then some of the crew."""
    m = Mutant('MutantBrute', 'miner', 47)
    m.stretch(Spine=(1.02, 1.4), Spine1=(1.05, 1.6), Spine2=(1.05, 1.75), LeftShoulder=(1.55, 1.5), RightShoulder=(1.55, 1.5), LeftArm=(1.2, 1.9), RightArm=(1.2, 2.2), LeftForeArm=(1.2, 1.95), RightForeArm=(1.35, 2.6), LeftHand=(1.3, 1.6), RightHand=(1.4, 1.9), LeftUpLeg=(.95, 1.4), RightUpLeg=(.95, 1.4), LeftLeg=(.95, 1.35), RightLeg=(.95, 1.35), LeftFoot=(1.2, 1.3), RightFoot=(1.2, 1.3), Hips=(1., 1.35), Neck=(.8, 1.35))
    h = m.B('Head'); m.maw(h + V((0, -.15, -.03)), (0, -1, -.1), (0, 0, 1), .085, .034, .015, 22, .036, 'Head', 1); m.lumps(h + V((.04, -.12, .05)), .06, 14, .012, .03); m.eyes(h + V((.031, -.15, .064)), h + V((-.031, -.15, .064))); helmet(m, (.62, .05, .03), (-.05, -.1), hole=((-.06, 0, .11), .05)); m.lumps(h + V((-.05, 0, .16)), .07, 20, .014, .036, .2)
    for side in ('Left', 'Right'): m.lumps(m.B(side + 'Shoulder', 1.) + V((0, .02, .08)), .2, 44, .03, .075); m.push(m.B(side + 'ForeArm', .5), .3, .05, .9); m.push(m.B(side + 'Arm', .5), .28, .05, .9); m.lumps(m.B(side + 'ForeArm', .4), .2, 34, .025, .06, .45); claws(m, side, .09, .018); m.infect(m.B(side + 'Hand', .5), .25, .95); m.vein(m.B(side + 'Shoulder', 1.), m.B('Spine') + V((.0, -.2, 0)), .028, .01)
    m.push(m.B('Spine1') + V((0, -.2, 0)), .34, .05, .8); y = m.bvh.ray_cast(V((0, -1, m.B('Spine1').z)), V((0, 1, 0)))[0].y; m.maw(V((.02, y - .012, m.B('Spine1').z - .02)), (0, -1, 0), (.25, 0, 1), .085, .16, .026, 20, .075, 'Spine1'); back_spines(m, 9, m.B('Spine').z, m.B('Neck').z, .2, .7, spread=.1); m.lumps(m.B('Spine2') + V((0, .24, .05)), .26, 60, .03, .075)
    # another man's hand and face-less head, still in there
    p = m.B('Spine2') + V((.16, .2, .16)); 
    for i in range(5): a = -.8 + .4 * i; m.limb([p, p + V((.05 + .02 * i, .05, .08)), p + V((.07 + .05 * math.cos(a), .07, .15 + .05 * math.sin(a))), p + V((.08 + .11 * math.cos(a), .04, .2 + .09 * math.sin(a)))], .017, .007)
    rags(m)
    m.finish(out, 13000, .008, uniform=coveralls((.42, .13, .03), (.42, .13, .03), bands(m)), glow=(.35, 1., .12), glowk=1.2)

def Howler(out):
    """The one who called for help until the throat gave out, and then grew a better one."""
    m = Mutant('MutantHowler', 'miner', 61)
    m.stretch(Spine=(1.05, .85), Spine1=(1.08, .85), Spine2=(1., .88), Neck=(2., 1.1), LeftArm=(1.2, .8), RightArm=(1.2, .8), LeftForeArm=(1.35, .8), RightForeArm=(1.35, .8), LeftHand=(1.4, 1.), RightHand=(1.4, 1.), LeftUpLeg=(1.05, .8), RightUpLeg=(1.05, .8), LeftLeg=(1.1, .8), RightLeg=(1.1, .8))
    h = m.B('Head'); n = m.B('Neck'); m.maw(h + V((0, -.145, -.02)), (0, -1, -.2), (0, 0, 1), .05, .1, .013, 20, .042, 'Head'); m.eyes(h + V((.031, -.148, .075)), h + V((-.031, -.148, .075)))
    t = n.lerp(h, .35) + V((0, -.09, -.02)); m.push(t, .13, .035, .5)
    for i in range(16): a = i * 2.4; m.ball(t + V((math.cos(a) * .055, -.01 + math.sin(a * 1.7) * .03, math.sin(a) * .05)), m.rnd.uniform(.03, .05))
    m.infect(t, .17); m.lumps(h + V((0, .0, .12)), .09, 26, .012, .03, .3)
    for i in range(18):  # hair that is not hair
        a = -1.2 + 2.4 * i / 17; p = h + V((math.sin(a) * .07, .0 + .03 * math.cos(a), .12)); m.limb([p, p + V((math.sin(a) * .05, .05, .02)), p + V((math.sin(a) * .08, .08, -.08)), p + V((math.sin(a) * .1 + m.rnd.uniform(-.03, .03), .08, -.2 - .12 * m.rnd.random()))], .009, .0035, .3)
    for side in ('Left', 'Right'): claws(m, side, .1, .008); m.infect(m.B(side + 'Hand', .5), .2, .9); m.vein(m.B(side + 'Shoulder', .8), m.B(side + 'ForeArm'), .013, .007); ribs(m, side, m.B('Spine1').z, m.B('Spine2').z + .1, 5, .1)
    m.lumps(m.B('Spine2') + V((0, -.16, -.02)), .1, 22, .012, .028); m.vein(t, m.B('Spine') + V((0, -.16, 0)), .02, .008); back_spines(m, 9, m.B('Spine').z, n.z - .03, .09)
    rags(m)
    m.finish(out, 11000, uniform=coveralls((.5, .47, .4), (.5, .47, .4), bands(m), skin=(.72, .7, .64)), glow=(.55, .8, 1.), glowk=1.)

def Foreman(out):
    """White helmet, long coat of flesh: the shift foreman stood closest to the core."""
    m = Mutant('MutantForeman', 'miner', 83)
    m.stretch(Spine=(1.1, 1.25), Spine1=(1.12, 1.4), Spine2=(1.08, 1.5), Neck=(1.3, 1.25), LeftShoulder=(1.35, 1.3), RightShoulder=(1.35, 1.3), LeftArm=(1.3, 1.5), RightArm=(1.3, 1.5), LeftForeArm=(1.5, 1.7), RightForeArm=(1.4, 1.5), LeftHand=(1.7, 1.7), RightHand=(1.4, 1.4), LeftUpLeg=(1.1, 1.25), RightUpLeg=(1.1, 1.25), LeftLeg=(1.12, 1.2), RightLeg=(1.12, 1.2), Hips=(1., 1.2))
    h = m.B('Head'); m.eyes(h + V((.034, -.165, .05)), h + V((-.034, -.165, .05))); m.lumps(h + V((0, -.12, .02)), .105, 54, .013, .036, .3); m.push(h + V((0, -.15, 0)), .12, .02)
    for i in range(17):
        p = m.near(h + V((m.rnd.uniform(-.075, .075), -.2, m.rnd.uniform(-.07, .075))))[0] + V((0, -.02 - .012 * m.rnd.random(), 0)); r = m.rnd.uniform(.006, .015); m.ball(p + V((0, .006, 0)), r * 1.5)
        m.tube([p + V((0, r * math.cos(k * math.pi / 5) , 0)) - V((0, r * 1.2, 0)) for k in range(6)], [max(r * math.sin(k * math.pi / 5), .0006) for k in range(6)], 'prop', (.35, 1., .2), 'Head', 9, glow=1.)
    helmet(m, (1., .97, .9), (.0, .05), hole=((.0, .08, .1), .06)); m.lumps(h + V((0, .05, .14)), .1, 34, .016, .045, .2)
    for i in range(8): a = 2 * math.pi * i / 8; m.limb([h + V((0, .06, .15)), h + V((.07 * math.cos(a), .11, .19 + .05 * math.sin(a))), h + V((.17 * math.cos(a), .17, .2 + .13 * math.sin(a))), h + V((.24 * math.cos(a), .15, .17 + .2 * math.sin(a)))], .02, .005, .5)
    pickaxe(m, 'Right', .5, .38); claws(m, 'Left', .17, .017); m.infect(m.B('LeftHand', .5), .3, 1.)
    for side in ('Left', 'Right'): m.push(m.B(side + 'ForeArm', .4), .28, .035, .9); m.lumps(m.B(side + 'Shoulder', 1.) + V((0, .02, .06)), .18, 40, .025, .062); m.lumps(m.B(side + 'ForeArm', .3), .16, 26, .02, .046, .4); m.vein(m.B(side + 'Shoulder', 1.), m.B(side + 'Hand'), .024, .012)
    y = m.bvh.ray_cast(V((0, -1, m.B('Spine2').z - .02)), V((0, 1, 0)))[0].y; m.maw(V((0, y - .01, m.B('Spine2').z - .06)), (0, -1, 0), (0, 0, 1), .075, .2, .024, 28, .08, 'Spine1'); back_spines(m, 11, m.B('Spine').z, m.B('Neck').z, .24, .6, spread=.08)
    for i in range(12):  # strands to the knees
        a = 2 * math.pi * i / 12 + .2; p = m.near(m.B('Hips') + V((math.cos(a) * .25, math.sin(a) * .22, .06)))[0]; q = V((math.cos(a), math.sin(a), 0)); m.limb([p, p + q * .035 + V((0, 0, -.1)), p + q * .03 + V((0, 0, -.22)), p + q * .05 + V((0, 0, -.3 - .14 * m.rnd.random()))], .017, .005, .5)
    m.lumps(m.B('Hips') + V((0, 0, .05)), .26, 40, .018, .04)
    rags(m)
    m.finish(out, 15000, .008, uniform=coveralls((.06, .06, .065), (.06, .06, .065), bands(m)), glow=(.3, 1., .15), glowk=2.)
