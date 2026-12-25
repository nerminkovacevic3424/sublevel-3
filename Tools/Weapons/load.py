"""Reads what Unity handed over. Blender space: barrel = -y, up = +z, the gun's right side = -x."""
import bpy, struct, os, numpy as np
HERE = 'D:/HorrorShooter/Tools/Weapons/'
def U(x, y, z): return (-x, -z, y)          # gun space (Unity) -> Blender
def pic(d, n, data=False):
    for e in ('.png', '.jpg'):
        if os.path.exists(d + n + e):
            im = bpy.data.images.load(d + n + e); im.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return im
def load(name):
    d = HERE + 'In/' + name + '/'; b = open(d + 'parts.bin', 'rb').read(); o = 4; parts = {}
    for _ in range(struct.unpack_from('<i', b)[0]):
        nm = b[o:o + 16].decode().strip(); o += 16; piv = struct.unpack_from('<3f', b, o); o += 12; nv, nt = struct.unpack_from('<2i', b, o); o += 8
        v = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3); o += nv * 12; n = np.frombuffer(b, '<f4', nv * 3, o).reshape(-1, 3); o += nv * 12
        uv = np.frombuffer(b, '<f4', nv * 2, o).reshape(-1, 2); o += nv * 8; t = np.frombuffer(b, '<i4', nt, o).reshape(-1, 3); o += nt * 4
        conv = lambda a: np.c_[-a[:, 0], -a[:, 2], a[:, 1]]
        me = bpy.data.meshes.new(nm); me.from_pydata(conv(v).tolist(), [], t[:, ::-1].tolist()); l = np.array([x.vertex_index for x in me.loops])
        me.uv_layers.new(name='orig').data.foreach_set('uv', uv[l].ravel()); me.normals_split_custom_set(conv(n)[l].tolist())
        ob = bpy.data.objects.new(nm, me); ob.location = U(*piv); bpy.context.scene.collection.objects.link(ob); parts[nm] = ob
    tint = [float(x) for x in open(d + 'tint.txt').read().split()]
    return parts, dict(color=pic(d, 'Color'), normal=pic(d, 'Normal', True), mask=pic(d, 'Mask', True), tint=tint)
def gpu(sc, samples):
    sc.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices()
    for x in p.devices: x.use = x.type != 'CPU'
    sc.cycles.device = 'GPU'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
