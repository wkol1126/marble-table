# itch.io 封面（630×500 的比例）。用法：blender -b -P blender/cover.py -- store/itch/cover@2x.png [寬] [取樣數]
# 讀 marble_table.blend 的模型擺拍，背景的燈火和人群由程式產生
import bpy, bmesh, math, os, sys, random
import numpy as np
from mathutils import Matrix, Vector
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); A = sys.argv[sys.argv.index('--') + 1:]; OUT = os.path.abspath(A[0]); WIDTH = int(A[1]) if len(A) > 1 else 1260; SAMP = int(A[2]) if len(A) > 2 else 160
bpy.ops.wm.open_mainfile(filepath=os.path.join(ROOT, 'blender', 'marble_table.blend')); s = bpy.context.scene; D = bpy.data
for o in s.objects: o.hide_render = o.name not in ('board', 'cabinet', 'sign_0')
def put(n, x, y, z, k=1, rot=(0, 0, 0), par=None):
    o = D.objects.new('q', D.objects[n].data); o.location = (x, y, z); o.scale = (k,) * 3; o.rotation_euler = [math.radians(a) for a in rot]; s.collection.objects.link(o); o.parent = par; return o
def glow(name, c, e, alpha=1):
    m = D.materials.new(name); m.use_nodes = True; n = m.node_tree; n.nodes.clear(); em = n.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = (*c, 1); em.inputs[1].default_value = e; out = n.nodes.new('ShaderNodeOutputMaterial')
    if alpha < 1: t = n.nodes.new('ShaderNodeBsdfTransparent'); mix = n.nodes.new('ShaderNodeMixShader'); mix.inputs[0].default_value = alpha; n.links.new(t.outputs[0], mix.inputs[1]); n.links.new(em.outputs[0], mix.inputs[2]); n.links.new(mix.outputs[0], out.inputs[0])
    else: n.links.new(em.outputs[0], out.inputs[0])
    return m
def solid(f, m):
    b = bmesh.new(); f(b); q = D.meshes.new('m'); b.to_mesh(q); b.free(); q.materials.append(m); o = D.objects.new('m', q); s.collection.objects.link(o); return o
P, cx = .024, .13; H = P * .8660254; X = lambda r, j: ((j - 7) * P + (0 if r == 9 else .25 if r % 2 else -.25) * P) * 10; Z = lambda r: -(.032 + r * H) * 10
pins = {(1, 3): 'pin_split', (1, 11): 'pin_gold', (3, 6): 'pin_bump', (2, 8): 'pin_burst', (4, 12): 'pin_magnet'}
for r in range(10):
    for j in range(15): put(pins.get((r, j), 'nail'), X(r, j), 0, Z(r))
for n, r, j in (('worm_A', 3, 2), ('worm_B', 4, 9)): put(n, X(r, j) + .12, 0, Z(r))
put('target', -.55, -.08, .16, 1.5); put('wing_l', -.6, -.08, .16, 1.5); put('wing_r', -.5, -.08, .16, 1.5)
for x, z, k, a in ((.9, .12, 'marble', 20), (-1.15, -.42, 'marble_gold', 60), (.35, -.62, 'marble', 120)): put(k, x, -.1, z, 1.25, (a, a, 0))
# 計分板上的英文名
F = {'M': (17, 27, 21, 21, 17, 17, 17), 'A': (14, 17, 17, 31, 17, 17, 17), 'R': (30, 17, 17, 30, 20, 18, 17), 'B': (30, 17, 17, 30, 17, 17, 30), 'L': (16, 16, 16, 16, 16, 16, 31), 'E': (31, 16, 16, 30, 16, 16, 31), 'K': (17, 18, 20, 24, 20, 18, 17), 'I': (14, 4, 4, 4, 4, 4, 14), 'N': (17, 25, 21, 19, 17, 17, 17), 'G': (14, 17, 16, 23, 17, 17, 14), ' ': (0,) * 7}
T = 'MARBLE KING'; px = .0575
def dots(b):
    for i, c in enumerate(T):
        for r in range(7):
            for k in range(5):
                if F[c][r] >> (4 - k) & 1: bmesh.ops.create_cube(b, size=px * .82, matrix=Matrix.Translation((cx + ((i * 6 + k + .5) - (len(T) * 6 - 1) / 2) * px, .01, 1.06 + (3 - r) * px * 1.15)))
solid(dots, glow('led', (1, .36, .03), 1.25))
for q in (-1, 1): put('lantern', cx + q * 2.72, -.35, 1.05, 1.5, (0, q * 5, 0))
# 前景：強化珠和打開的寶盒
put('ball_drill', -2.02, -1.5, -1.32, 5.6, (0, -8, 10)); put('ball_navi', -1.2, -1.75, -1.62, 4.1, (0, 0, 6)); put('ball_clone', -2.5, -1.7, -1.78, 3.6, (0, 0, 14)); put('marble', -.55, -1.9, -1.78, 3, (30, 40, 0))
e = D.objects.new('e', None); s.collection.objects.link(e); e.location = (1.98, -1.35, -1.98); e.rotation_euler = (math.radians(12), 0, math.radians(-16)); e.scale = (.56,) * 3; put('chest_body', 0, 0, 0, par=e); put('chest_lid', 0, .76, .96, rot=(-104, 0, 0), par=e)
R = random.Random(5)
for i in range(16):
    a = R.uniform(-1, 1); t = R.uniform(.15, 1); put('chest_gem_%d' % (i % 3) if i % 4 == 3 else 'slot_coin', 1.98 + a * .95 * t, -1.45 - .3 * R.random(), -1.35 + 1.05 * t - .25 * a * a, .8, (R.uniform(0, 360), R.uniform(0, 360), R.uniform(0, 360)))
# 背景：夜空、燈火光斑、人群
bg = D.images.new('bg', 1260, 1000); yy, xx = np.mgrid[0:1000, 0:1260]; v = yy / 1000; c = np.stack([.035 + .10 * (1 - v), .05 + .05 * (1 - v), .13 + .10 * (1 - v)], 2); rng = np.random.default_rng(4)
c += np.exp(-((xx - 630) / 520) ** 2 - ((yy - 520) / 330) ** 2)[..., None] * np.array([.42, .15, .05])
for i in range(90):
    x, y, r = rng.uniform(0, 1260), rng.normal(520, 190), rng.uniform(10, 46); k = np.array([(1, .62, .22), (1, .34, .2), (1, .85, .5), (.3, .8, .85)][rng.integers(4)]); d = np.hypot(xx - x, yy - y); c += (np.clip((r - d) / 2.5, 0, 1) * rng.uniform(.10, .38) * (.75 + .25 * np.clip(d / r, 0, 1)))[..., None] * k
im = D.images.load(os.path.join(ROOT, 'unity/Assets/Resources/crowd.png')); W_, H_ = im.size; at = np.array(im.pixels[:], np.float32).reshape(H_, W_, 4)
for x, who, f, k, dark in ((40, 8, 3, 2.1, .05), (205, 5, 14, 2.0, .05), (1000, 3, 2, 2.0, .05), (1130, 6, 14, 2.1, .05)):
    cell = at[H_ - (who + 1) * 204 + 1:H_ - who * 204 - 1, f * 128:(f + 1) * 128, 3]; h, w = int(202 * k), int(128 * k); g = cell[(np.arange(h) / k).astype(int).clip(0, 201)][:, (np.arange(w) / k).astype(int).clip(0, 127)]; x0, y0 = x - w // 2, 90; X0, X1 = max(0, x0), min(1260, x0 + w); g = g[:, X0 - x0:X1 - x0, None] * .8; c[y0:y0 + h, X0:X1] = c[y0:y0 + h, X0:X1] * (1 - g) + np.array([.05, .03, .07]) * g
bg.pixels = np.concatenate([np.clip(c, 0, 1), np.ones((1000, 1260, 1))], 2).astype(np.float32).ravel()
cam = D.cameras.new('c'); cam.lens = 77; o = D.objects.new('c', cam); o.location = (cx - .9, -15.2, -.35); aim = Vector((cx, 0, .5)); o.rotation_euler = (aim - o.location).to_track_quat('-Z', 'Y').to_euler(); s.collection.objects.link(o); s.camera = o; cam.dof.use_dof = True; cam.dof.focus_distance = 15; cam.dof.aperture_fstop = 1.0
m = glow('bgm', (1, 1, 1), 1); t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bg; m.node_tree.links.new(t.outputs[0], m.node_tree.nodes['Emission'].inputs[0])
L_ = 24; hw = L_ * 18 / 77; hh = hw * 500 / 630; q = D.meshes.new('b'); q.from_pydata([(-hw, -hh, -L_), (hw, -hh, -L_), (hw, hh, -L_), (-hw, hh, -L_)], [], [(0, 1, 2, 3)]); uv = q.uv_layers.new()
for i, k in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))): uv.data[i].uv = k
q.materials.append(m); b = D.objects.new('b', q); b.parent = o; b.visible_shadow = b.visible_diffuse = b.visible_glossy = False; s.collection.objects.link(b)
def area(loc, e, size, col, to=(cx, 0, .2)):
    l = D.lights.new('l', 'AREA'); l.energy = e; l.size = size; l.color = col; o = D.objects.new('l', l); o.location = loc; o.rotation_euler = (Vector(to) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); s.collection.objects.link(o)
area((-4, -7, 5), 620, 2.5, (1, .9, .76)); area((6, -5, 2), 260, 3, (.55, .7, 1)); area((0, -6, -3.5), 110, 4, (1, .6, .35)); area((1.9, -2.2, -.3), 14, .6, (1, .75, .3), (1.98, -1.2, -1.6)); area((cx, 3, 5), 300, 4, (1, .5, .3))
w = s.world = D.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.2, .16, .2, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8
s.render.engine = 'CYCLES'; s.cycles.samples = SAMP; s.cycles.use_denoising = False; s.render.resolution_x = WIDTH; s.render.resolution_y = round(WIDTH * 500 / 630); s.view_settings.view_transform = 'Standard'; s.render.filepath = OUT; bpy.ops.render.render(write_still=True)
