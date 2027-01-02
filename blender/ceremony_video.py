"""把頒獎台和名人堂動畫算成一張張圖，時間軸和 unity/Assets/Scripts/Game/Stage.cs 相同。
  blender -b blender/marble_table.blend -P blender/ceremony_video.py -- podium|hall 輸出資料夾 起始格 結束格 [寬 高 取樣]
每秒 15 格；另外輸出 pos_格.json，記錄文字在畫面上的位置。"""
import bpy, json, math, os, random, sys
from mathutils import Matrix, Vector, Euler
from bpy_extras.object_utils import world_to_camera_view
A = sys.argv[sys.argv.index('--') + 1:]; hall = A[0] == 'hall'; out = A[1]; f0, f1 = int(A[2]), int(A[3]); W, H, SPP = [int(v) for v in A[4:7]] if len(A) > 4 else (480, 640, 16); FPS = 15
S = math.sin; C = math.cos; sc = bpy.context.scene; D = bpy.data
for o in D.objects: o.hide_render = True
HIGH, X, APP, CUP = [1.5, 1.1, .8], [0, -2.05, 2.05], [1.3, 1, .7], [2.9, 2.4, 1.9]; POPT = 4.6
cl = lambda x: max(0, min(1, x)); ease = lambda x: 1 - (1 - cl(x)) ** 3
def pop(x): x = cl(x) - 1; return 1 + 2.7 * x ** 3 + 1.7 * x * x
def put(n): o = D.objects.new('v_' + n, D.objects[n].data); sc.collection.objects.link(o); o.rotation_mode = 'XYZ'; return o
def M(x, y, z, s=1, r=(0, 0, 0)): s = s if isinstance(s, tuple) else (s,) * 3; return Matrix.Translation((x, y, z)) @ Euler([math.radians(a) for a in r]).to_matrix().to_4x4() @ Matrix.Diagonal((*[max(1e-4, abs(v)) * (1 if v >= 0 else -1) for v in s], 1))
# 粒子：固定亂數，任何一格都能單獨算出來
def mat(name, c):
    m = D.materials.new(name); m.use_nodes = True; e = m.node_tree.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (*c, 1); m.node_tree.links.new(e.outputs[0], m.node_tree.nodes['Material Output'].inputs[0]); return m
COL = [mat('p%d' % i, c) for i, c in enumerate([(1, .75, .1), (1, .9, .5)] if hall else [(1, .2, .2), (.2, .6, 1), (.2, .9, .4), (1, .75, .1), (.9, .4, 1), (1, 1, 1)])]; FOAM = mat('foam', (1, .97, .85))
bits = []
def paper(t0, t1, rate, top):
    r = random.Random(int(t0 * 100)); n = int((t1 - t0) * rate)
    for i in range(n): bits.append((t0 + i / rate, r.uniform(1.8, 3), (r.uniform(-3.3, 3.3), r.uniform(-1.4, .6), top), (r.uniform(-.4, .4), 0, r.uniform(-1.2, -.3)), .12 * 9.81, r.uniform(.06, .13), r.choice(COL)))
def bottle(t):
    sp = POPT < t < POPT + 2.6; a = 14 + 5 * S(t * 6); j = abs(S((t - 3.4) * 5)) * .16 if t > 3.4 else 0; l = ease((t - CUP[0] + .35) / .45); a = 155 + (a - 155) * l
    hand = M(0, -.1, HIGH[0] + j, 1.1, (0, 0, S(t * 1.4) * 8 * l)) @ M(.3, 0, .93, 1, (0, a, 0)) @ Vector((0, -.06, .36)); return M(*hand, pop((t - CUP[0]) / .35) if t > CUP[0] else 0, (18 if sp else 0, -S(t * 9) * 22 if sp else 6, 0))
if hall: paper(4.1, 7.1, 60, 6.1)
else:
    paper(2.9, 9, 70, 5.2); r = random.Random(5)
    for i in range(int(2.6 * 260)):
        t = POPT + i / 260; m = bottle(t); u = (m.to_3x3() @ Vector((0, 0, 1))).normalized(); v = (u + Vector((r.gauss(0, .12), r.gauss(0, .12), r.gauss(0, .12)))) * r.uniform(3.6, 5.6); v.y -= r.uniform(0, 1.2); bits.append((t, r.uniform(.7, 1.6), tuple(m @ Vector((0, 0, .82))), tuple(v), .55 * 9.81, r.uniform(.05, .16), FOAM))
pm = D.meshes.new('bits'); po = D.objects.new('bits', pm); sc.collection.objects.link(po); ML = COL + [FOAM]
for m in ML: pm.materials.append(m)
def particles(t):
    V, F, I = [], [], []
    for b, life, p, v, g, s, m in bits:
        a = t - b
        if 0 <= a < life:
            q = Vector(p) + Vector(v) * a - Vector((0, 0, g * a * a / 2)); k = s * (1 - a / life) * .5; n = len(V); V += [q + Vector(d) * k for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]; F += [(n + x, n + y, n + z) for x, y, z in ((0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5))]; I += [ML.index(m)] * 8
    pm.clear_geometry(); pm.from_pydata(V, [], F); pm.polygons.foreach_set('material_index', I); pm.update()
if hall:
    put('hall_back'); R = 2
    for i in range(10): put('hall_cell').matrix_world = M(-2.7 + i * .6, .3, 6.55)
    lit, cu, medal, plaque = put('hall_lit'), [put('curtain') for _ in (0, 1)], put('medal'), put('plaque'); ball = put('marble'); br = max(v.co.length for v in ball.data.vertices); leaf = [put('leaf') for _ in range(22)]
else:
    put('podium_back'); blk = [put('podium_%d' % i) for i in range(3)]; man = [put('racer_%d' % i) for i in range(3)]; head = [put('racer_head_%d' % i) for i in range(3)]; arm = [[put('racer_arm_%d' % i) for _ in (0, 1)] for i in range(3)]; cup = [put('cup_%d' % i) for i in range(3)]; bot = put('bottle')
w = sc.world = D.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.16, .15, .2, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.6
l = D.lights.new('l', 'SUN'); l.energy = 3; l.angle = .05; o = D.objects.new('l', l); o.rotation_euler = (math.radians(50), 0, math.radians(-25)); sc.collection.objects.link(o)
cam = D.cameras.new('c'); cam.sensor_fit = 'VERTICAL'; cam.angle = math.radians(26); co = D.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
mid, wide, tall = (3.45, 7.7, 8.1) if hall else (2.4, 7.3, 6.1); d = max(wide / (2 * math.tan(math.radians(13)) * W / H), tall / .72 / (2 * math.tan(math.radians(13)))) + 1.2
co.location = (0, -d * C(.052), mid + d * S(.052)); co.rotation_euler = (math.pi / 2 - .052, 0, 0)
sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = False; sc.cycles.max_bounces = 3; sc.render.use_persistent_data = True; sc.render.film_transparent = True; sc.render.resolution_x, sc.render.resolution_y = W, H; sc.render.resolution_percentage = 100; sc.view_settings.view_transform = 'Standard'
os.makedirs(out, exist_ok=True)
for f in range(f0, f1):
    t = f / FPS
    if hall:
        k = cl((t - .4) / 1.3); k = k * k * (3 - 2 * k); op = (1 - .8 * k) * .77; dr = cl((t - 1.6) / .35); z = 9 + (3.35 - 9) * dr * dr + (.12 * math.exp(-(t - 1.95) * 7) * abs(S((t - 1.95) * 18)) if t > 1.95 else 0)
        cu[0].matrix_world = M(-2.75, 0, 0, (op, 1, 1)); cu[1].matrix_world = M(2.75, 0, 0, (-op, 1, 1)); medal.hide_render = ball.hide_render = t <= 1.6; medal.matrix_world = M(0, -.15, z); ball.matrix_world = M(0, -.25, z, .6 / br, (-20, 0, t * -40))
        for i, o in enumerate(leaf): s = -1 if i < 11 else 1; a = math.radians(-78 + i % 11 * 15.5); q = 2.15 + i % 11 * .095; o.matrix_world = M(s * 1.32 * C(a), -.2, 3.35 + 1.32 * S(a), pop((t - q) / .3) if t > q else 0, (0, s * (28 - math.degrees(a)), 0))
        plaque.matrix_world = M(0, -.25, 1.3, pop((t - 3.1) / .4) if t > 3.1 else 0); lit.matrix_world = M(-2.7 + R * .6, .27, 6.55, pop((t - 4.4) / .35) * (1 + .05 * S(t * 5)) if t > 4.4 else 0); P = {'name': (0, -.36, 1.46), 'score': (0, -.36, 1.04)}
    else:
        for i in range(3):
            up = max(.01, ease((t - APP[i] + .5) / .5)); blk[i].matrix_world = M(X[i], 0, 0, (1, 1, up)); sh = pop((t - APP[i]) / .35) if t > APP[i] else 0; li = ease((t - CUP[i] + .35) / .45); j = abs(S((t - 3.4) * 5)) * .16 if i == 0 and t > 3.4 else 0
            man[i].matrix_world = m = M(X[i], -.1, HIGH[i] * up + j, sh * 1.1, (0, 0, S(t * 1.4 + i) * 8 * li)); a = 155 + (14 + 5 * S(t * 6 + i) - 155) * li; head[i].matrix_world = m @ M(0, 0, 1.3)
            for q, s in enumerate((-1, 1)): arm[i][q].matrix_world = m @ M(s * .3, 0, .93, 1, (0, s * a, 0))
            cup[i].matrix_world = M(*(arm[i][0].matrix_world @ Vector((0, 0, .5))), pop((t - CUP[i]) / .35) if t > CUP[i] else 0)
        bot.matrix_world = bottle(t); P = {'%s%d' % (n, i): (X[i], -1.45, z) for i in range(3) for n, z in (('name', -.29), ('score', -.51))}
    particles(t); bpy.context.view_layer.update(); pr = lambda p: (lambda v: (v.x * W, (1 - v.y) * H))(world_to_camera_view(sc, co, Vector(p))); json.dump({**{k: pr(p) for k, p in P.items()}, 'unit': pr((1, -1.45, 0))[0] - pr((0, -1.45, 0))[0]}, open(os.path.join(out, 'pos_%03d.json' % f), 'w'))
    sc.render.filepath = os.path.join(out, 'f_%03d.png' % f); bpy.ops.render.render(write_still=True)
