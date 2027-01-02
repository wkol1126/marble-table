"""夜市彈珠王：用程式建立所有 3D 模型。

  blender -b -P blender/build_models.py                     產生 marble_table.blend、給 Unity 的 FBX、材質表與木紋貼圖
  blender -b -P blender/build_models.py -- --render out.png  另外擺成一局的樣子算一張預覽圖（--res 寬 高、--samples n）

單位：1 Blender 單位 = 檯面 10 公分。X 向右、Z 向上、-Y 朝玩家，檯面表面在 Y = 0。
尺寸和 unity/Assets/Scripts/Core/Board.cs 相同，改一邊要改另一邊。
"""
import bpy, bmesh, json, math, os, sys
import numpy as np
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(ROOT, 'unity', 'Assets', 'Resources')
FONT = '/usr/share/fonts/truetype/wqy/wqy-zenhei.ttc'
K = 10.0
D = .016; R = D / 2; P = 1.5 * D; H = P * .8660254; Y0 = 2 * D; N, M = 10, 15
Y5 = Y0 + (N - 1) * H; W = (M + 1) / 2 * P; HT = .001; XD = W + HT; LANE = 1.5 * D; WR = W + 2 * HT + LANE
FLOOR = Y5 + .05; TOP = -.05; ARC = .06
ROWS = [[(j - (M - 1) / 2) * P + (0 if r == N - 1 else .25 if r % 2 else -.25) * P for j in range(M)] for r in range(N)]
DEPTH = .26  # 檯面邊框往玩家凸出的深度
def X(x): return x * K
def Z(y): return -y * K

# 名稱: (顏色, 金屬, 粗糙, 自發光)。Unity 讀 materials.json 建立同樣的材質
MATS = {
    'red': ('d0201a', 0, .32, 0), 'darkred': ('7a0c0a', 0, .4, 0), 'gold': ('ffc13a', 1, .25, 0), 'steel': ('d5dbe2', 1, .22, 0),
    'wood': ('ffffff', 0, .55, 0), 'darkwood': ('8a4f26', 0, .6, 0), 'black': ('15100e', .2, .4, 0), 'white': ('fff8ea', 0, .4, 0), 'cream': ('ffe9bd', 0, .5, 0),
    'lampon': ('ff3a22', 0, .3, 2.6), 'lampoff': ('4a0f0c', 0, .25, 0), 'bulb': ('ffdf8a', 0, .3, 3), 'lantern': ('f0281a', 0, .5, .9), 'signglow': ('ffcf33', 0, .4, .45),
    'split': ('8d4bef', .2, .3, .25), 'burst': ('ff6a14', .2, .3, .25), 'magnet': ('2458e0', .2, .3, .25), 'bump': ('10a35c', .2, .3, .25), 'goldpin': ('ffb400', .8, .25, .2),
    'wormA': ('00c2e6', .1, .3, 1.2), 'wormB': ('f0389c', .1, .3, 1.2), 'void': ('0a0618', 0, .9, 0), 'voidring': ('ff9a2e', .1, .4, 1.5),
    'marble': ('2f9fd8', .1, .08, .05), 'swirl': ('fff2b0', .1, .1, .1), 'marblegold': ('ffc02a', .9, .14, .15), 'clone': ('8a45ee', .1, .1, .1), 'navi': ('0fa077', .1, .1, .1), 'navisweep': ('a8ecd2', 0, .3, .3), 'drill': ('ee5812', .1, .1, .1),
    'shield': ('48c8ff', 0, .1, 1), 'chestwood': ('8f4718', 0, .42, 0), 'chestwood2': ('a9581f', 0, .42, 0), 'chestdark': ('3a1a0a', 0, .8, 0), 'velvet': ('8c1230', 0, .9, .06), 'pink': ('ff6fae', 0, .35, 0), 'blue': ('3f8dff', .3, .3, 0), 'brown': ('b9783f', 0, .85, 0), 'tan': ('f0c894', 0, .85, 0), 'eye': ('ff4a3a', 0, .3, 2), 'glass': ('a8dcf5', .2, .08, 0), 'green': ('2fa84f', 0, .5, 0),
    'orange': ('ff8a1f', 0, .4, 0), 'yellow': ('ffcf24', 0, .4, 0), 'mint': ('86ecb0', 0, .5, 0), 'lilac': ('a866ff', 0, .35, 0), 'navy': ('20407f', 0, .5, 0), 'sky': ('58b6ff', 0, .4, 0),
    'plushpink': ('ffd3e0', 0, .85, 0), 'plushwhite': ('fff4f2', 0, .85, 0), 'pinksoft': ('ff9fc2', 0, .8, 0), 'lilacsoft': ('cdb2ff', 0, .85, 0), 'skysoft': ('b4e2ff', 0, .85, 0),
    'fxred': ('ff4a34', 0, .4, 1.1), 'fxpink': ('ff5fa2', 0, .4, 1.1), 'jar': ('d8f4ff', 0, .05, 0), 'casewood': ('5b3320', 0, .7, 0), 'casefront': ('2b1510', 0, .5, 0),
    'bronze': ('c9783a', 1, .3, 0), 'bottleglass': ('0f6a34', .2, .1, 0),
    'milktea': ('d9a066', 0, .35, 0), 'fried': ('d07a1c', 0, .8, 0), 'friedlight': ('f6b850', 0, .8, 0), 'shiba': ('e2924a', 0, .8, 0), 'skin': ('f7c79c', 0, .6, 0), 'catblack': ('2c2536', 0, .6, 0), 'catye': ('ffe14a', 0, .2, .4), 'skylamp': ('ff6a2a', 0, .6, .7),
    'enamel': ('c4121a', .3, .16, 0), 'bulboff': ('7a4a1c', 0, .25, 0), 'markglow': ('ffe04a', 0, .3, 2.2), 'reel': ('fff4da', 0, .45, .3), 'shade': ('1a0800', 0, 1, 0), 'shine': ('ffffff', 0, 1, 0), 'rayA': ('ffd23f', 0, 1, 0), 'rayB': ('ff5a3a', 0, 1, 0),
    'symink': ('3a1206', 0, .5, 0), 'symred': ('e2161c', .1, .18, .3), 'symgreen': ('2f9e2a', 0, .35, .25), 'symgold': ('ffb01a', .35, .22, .3), 'symlight': ('fff3b8', .1, .2, .4), 'symblue': ('1f8fe6', .2, .12, .3), 'symsky': ('7fdcff', .2, .12, .4), 'symteal': ('1fae8c', .1, .1, .3)}
ALPHA = {'shield': .3, 'jar': .22, 'shade': .24, 'shine': .13, 'rayA': .3, 'rayB': .28}  # 半透明材質

def rgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c] + [1]

def board_png(path, n=1024):
    """淺木板加放射光束，和網頁版的檯面同一個感覺"""
    y, x = np.mgrid[0:n, 0:n] / n
    a = np.arctan2(y - .62, x - .5); ray = (np.sin(a * 14) > 0).astype(float)
    rng = np.random.default_rng(7); g = np.zeros((n, n))
    for f, k in ((6, .5), (19, .3), (53, .2)): g += k * np.sin(x * f * 6.28 + 1.5 * np.sin(y * 5 + f) + rng.random() * 6)
    plank = ((x * 9) % 1 < .012).astype(float)
    base = np.array([.96, .82, .58]); c = np.repeat(base[None, None], n * n, 0).reshape(n, n, 3)
    c = c * (1 + .03 * g[..., None]) - ray[..., None] * np.array([.03, .11, .13]) - plank[..., None] * .07
    c *= (1 - .25 * np.clip(np.hypot(x - .5, y - .5) - .42, 0, 1))[..., None] + .02 * rng.random((n, n, 1))
    # 每根釘子根部的暗影（畫在木紋上，不增加繪圖負擔）；被迴旋珠拔起時看起來像釘孔
    px, py = (x - .5) * (W + WR) * K + (WR - W) / 2 * K, (FLOOR - TOP) * K * y + TOP * K; dark = np.ones((n, n))
    for r, L in enumerate(ROWS):
        for v in L: d = np.hypot(px - v * K, py - (Y0 + r * H) * K); dark *= 1 - .4 * np.exp(-(d / .05) ** 2) - .3 * np.exp(-(d / .022) ** 4)
    c *= dark[..., None]
    img = bpy.data.images.new('board', n, n); img.pixels = np.concatenate([np.clip(c, 0, 1)[::-1], np.ones((n, n, 1))], 2).astype(np.float32).ravel()
    img.filepath_raw = path; img.file_format = 'PNG'; img.save(); return img

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
os.makedirs(RES, exist_ok=True)
tex = board_png(os.path.join(RES, 'board.png'))
mats = {}
for n, (h, me, ro, em) in MATS.items():
    m = mats[n] = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; c = rgb(h); m.diffuse_color = c
    b.inputs['Base Color'].default_value = c; b.inputs['Metallic'].default_value = me; b.inputs['Roughness'].default_value = ro
    if em: b.inputs['Emission Color'].default_value = c; b.inputs['Emission Strength'].default_value = em
    if n in ALPHA: b.inputs['Alpha'].default_value = ALPHA[n]
t = mats['wood'].node_tree; im = t.nodes.new('ShaderNodeTexImage'); im.image = tex; t.links.new(im.outputs[0], t.nodes['Principled BSDF'].inputs['Base Color'])
json.dump({'items': [{'name': n, 'color': '#' + h, 'metal': me, 'smooth': round(1 - ro, 3), 'glow': em, 'alpha': ALPHA.get(n, 1)} for n, (h, me, ro, em) in MATS.items()]}, open(os.path.join(RES, 'materials.json'), 'w'), indent=0)

# ---------- 建模工具：每個函式回傳一個已套用變形的物件 ----------
def done(o, mat, smooth=False):
    bpy.context.view_layer.objects.active = o
    o.data.transform(o.matrix_world); o.matrix_world = Matrix(); o.data.materials.clear(); o.data.materials.append(mats[mat])
    for p in o.data.polygons: p.use_smooth = smooth
    return o
def mesh(make, mat, smooth=False, mx=Matrix()):
    bm = bmesh.new(); make(bm); me = bpy.data.meshes.new('m'); bmesh.ops.transform(bm, matrix=mx, verts=bm.verts); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new('m', me); scene.collection.objects.link(o); return done(o, mat, smooth)
def box(x, y, z, sx, sy, sz, mat, bevel=.02, rot=Matrix()):
    def f(bm):
        bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
        if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect='EDGES', profile=.5)
    return mesh(f, mat, False, Matrix.Translation((x, y, z)) @ rot)
def ball(x, y, z, r, mat, s=(1, 1, 1), u=16, v=10): return mesh(lambda bm: bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=r), mat, True, Matrix.Translation((x, y, z)) @ Matrix.Diagonal((*s, 1)))
FACE = Matrix.Rotation(math.pi / 2, 4, 'X')  # 局部 +Z 轉成朝玩家（-Y），局部 XY 對到 XZ
def lathe(prof, mat, mx=FACE, seg=20, smooth=False):
    """把 [(半徑, 高)] 繞局部 Z 軸旋轉；預設高度朝玩家"""
    def f(bm):
        rings = [[bm.verts.new((r * math.cos(i * 2 * math.pi / seg), r * math.sin(i * 2 * math.pi / seg), h)) for i in range(seg)] if r > 1e-6 else [bm.verts.new((0, 0, h))] for r, h in prof]
        for a, b in zip(rings, rings[1:]):
            for i in range(seg):
                j = (i + 1) % seg; q = [a[i % len(a)], a[j % len(a)], b[j % len(b)], b[i % len(b)]]; q = list(dict.fromkeys(q))
                if len(q) > 2: bm.faces.new(q)
        for e in (rings[0], rings[-1]):
            if len(e) > 1: bm.faces.new(e)
    return mesh(f, mat, smooth, mx)
def at(x, z, y=0): return Matrix.Translation((x, y, z))
def plate(loops, y0, y1, mat, bevel=0):
    """平面輪廓（第一圈是外框，其餘是洞）擠成 y0 到 y1 的板子"""
    c = bpy.data.curves.new('c', 'CURVE'); c.dimensions = '2D'; c.fill_mode = 'BOTH'; c.extrude = abs(y1 - y0) / 2 - bevel; c.bevel_depth = bevel; c.bevel_resolution = 1; c.offset = -bevel
    for L in loops:
        s = c.splines.new('POLY'); s.points.add(len(L) - 1); s.use_cyclic_u = True
        for p, q in zip(s.points, L): p.co = (*q, 0, 1)
    return curve(c, mat, Matrix.Translation((0, (y0 + y1) / 2, 0)) @ FACE)
def curve(c, mat, mx, smooth=False):
    o = bpy.data.objects.new('c', c); scene.collection.objects.link(o); dg = bpy.context.evaluated_depsgraph_get(); dg.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); bpy.data.objects.remove(o)
    q = bpy.data.objects.new('m', me); scene.collection.objects.link(q); q.matrix_world = mx; bpy.context.view_layer.update(); return done(q, mat, smooth)
def tube(pts, r, mat, closed=False, res=2):
    c = bpy.data.curves.new('c', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = r; c.bevel_resolution = res; c.use_fill_caps = True; s = c.splines.new('POLY'); s.points.add(len(pts) - 1); s.use_cyclic_u = closed
    for p, q in zip(s.points, pts): p.co = (*q, 1)
    return curve(c, mat, Matrix(), True)
FONT_EN = '/usr/share/fonts/opentype/inter/Inter-Black.otf'
def text(s, size, mat, mx, ext=.02, bevel=0, res=2, font=None):
    c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.font = bpy.data.fonts.load(font or FONT, check_existing=True); c.size = size; c.extrude = ext; c.bevel_depth = bevel; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.resolution_u = res
    return curve(c, mat, mx @ FACE)
def torus(r, w, mat, mx=Matrix(), seg=24):
    return lathe_ring(r, w, mat, mx, seg)
def lathe_ring(r, w, mat, mx, seg):
    pts = [(r * math.cos(i * 2 * math.pi / seg), 0, r * math.sin(i * 2 * math.pi / seg)) for i in range(seg)]; o = tube(pts, w, mat, True); o.data.transform(mx); return o
PARTS = {}
def part(name, objs, origin=(0, 0, 0)):
    """合併成一個物件；origin 是模型自己的中心"""
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active
    o.data.transform(Matrix.Translation(-Vector(origin))); o.location = origin; o.name = o.data.name = name; PARTS[name] = o; return o
def circ(x, z, r, a0, a1, n=12): return [(x + r * math.cos(a0 + (a1 - a0) * i / n), z + r * math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]

# ---------- 檯子 ----------
def hole(g=0):
    a = X(ARC) + g; l, r, t, b = X(-W) - g, X(WR) + g, Z(TOP) + g, Z(FLOOR) - g
    return [(l, b), (r, b)] + circ(r - a, t - a, a, 0, math.pi / 2) + circ(l + a, t - a, a, math.pi / 2, math.pi)
def rect(l, r, b, t): return [(l, b), (r, b), (r, t), (l, t)]
L_, R_, T_, B_ = X(-W), X(WR), Z(TOP), Z(FLOOR); cx = (L_ + R_) / 2
FL, FR = L_ - .22, R_ + .22; FT = T_ + 1.02; FB = B_ - .62
wood = plate([rect(L_ - .1, R_ + .1, B_ - .1, T_ + .1)], 0, .12, 'wood')
uv = wood.data.uv_layers.new(name='UVMap') if not wood.data.uv_layers else wood.data.uv_layers[0]
for l in wood.data.loops: v = wood.data.vertices[l.vertex_index].co; uv.data[l.index].uv = ((v.x - L_) / (R_ - L_), (v.z - B_) / (T_ - B_))
part('board', [wood])
scr = rect(cx - 2.02, cx + 2.02, T_ + .24, T_ + .88)
C = [plate([rect(FL, FR, FB, FT), hole(), scr], -DEPTH, .14, 'red', .025), plate([rect(FL - .06, FR + .06, FB - .06, FT + .06)], .14, .5, 'darkred', .03),
     plate([rect(cx - 2.1, cx + 2.1, T_ + .16, T_ + .96)], .02, .1, 'black')]
C.append(tube([(x, -DEPTH, z) for x, z in hole(.02)], .028, 'gold', True))
C.append(tube([(x, -DEPTH, z) for x, z in rect(scr[0][0] - .03, scr[1][0] + .03, scr[0][1] - .03, scr[2][1] + .03)], .026, 'gold', True))
C.append(tube([(x, -DEPTH, z) for x, z in rect(FL + .05, FR - .05, FB + .05, FT - .05)], .02, 'gold', True))
# 槽隔板、發射通道隔板、每槽編號
for x in ROWS[-1]: C.append(plate([[(X(x) - .012, B_), (X(x) + .012, B_), (X(x) + .012, Z(Y5) - .03), (X(x), Z(Y5) - .01), (X(x) - .012, Z(Y5) - .03)]], -.17, 0, 'darkwood'))
C.append(plate([[(X(XD) - .012, B_), (X(XD) + .012, B_), (X(XD) + .012, Z(Y0 + .001)), (X(XD) - .012, Z(Y0 + .001))]], -.2, 0, 'darkred')); C.append(tube([(X(XD), -.2, B_), (X(XD), -.2, Z(Y0))], .016, 'gold'))
slots = [-W] + ROWS[-1] + [W]; SX = [X((a + b) / 2) for a, b in zip(slots, slots[1:])]; LZ = B_ - .2
for i, x in enumerate(SX): C.append(lathe([(.1, 0), (.1, .03), (.08, .045)], 'gold', at(x, LZ, -DEPTH) @ FACE, 16)); C.append(text(str(i + 1), .15, 'cream', at(x, B_ - .43, -DEPTH - .004), .004, 0, 1))
for x in (FL + .12, FR - .12):
    for z in (FB + .13, FT - .13): C.append(lathe([(.055, 0), (.055, .02), (.03, .04), (0, .045)], 'gold', at(x, z, -DEPTH) @ FACE, 12))
# 棚子：紅白條紋遮陽棚、燈泡、招牌
aw = 14; aww = (FR - FL + .3) / aw
for i in range(aw):
    x = FL - .15 + aww * (i + .5); m = 'red' if i % 2 == 0 else 'white'
    C.append(box(x, -.16, FT + .2, aww, .72, .05, m, 0, Matrix.Rotation(math.radians(26), 4, 'X')))
    C.append(plate([[(x - aww / 2, FT + .05), (x + aww / 2, FT + .05)] + circ(x, FT - .02, aww / 2, 0, -math.pi, 8)], -.51, -.47, m))
for i in range(aw + 1): x = FL - .15 + aww * i; C.append(ball(x, -.53, FT + .06, .045, 'bulb', u=10, v=6))
SZ = FT + .82; C.append(plate([[(cx + 1.62 + a, SZ + b) for a, b in circ(0, 0, .42, -math.pi / 2, math.pi / 2)] + [(cx - 1.62 + a, SZ + b) for a, b in circ(0, 0, .42, math.pi / 2, 3 * math.pi / 2)]], -.12, .08, 'darkred', .03))
C.append(tube([(cx + 1.62 + a, -.12, SZ + b) for a, b in circ(0, 0, .39, -math.pi / 2, math.pi / 2)] + [(cx - 1.62 + a, -.12, SZ + b) for a, b in circ(0, 0, .39, math.pi / 2, 3 * math.pi / 2)], .025, 'gold', True))
for s in (-1, 1): C.append(box(cx + s * 1.5, .1, FT + .3, .1, .1, .6, 'darkwood'))
part('cabinet', C)
# 每種語言一組招牌字，編號順序和 Lang.Codes 相同
def sign(name, s, en, size, w, h, x, y, z, ext, bev):
    o = text(s, size, 'signglow', Matrix(), ext, bev, 2, FONT_EN if en else FONT); v = [q.co for q in o.data.vertices]; a, b, c, d = min(q.x for q in v), max(q.x for q in v), min(q.z for q in v), max(q.z for q in v); k = min(w / (b - a), h / (d - c))
    o.data.transform(Matrix.Translation((x, y, z)) @ Matrix.Diagonal((k, 1, k, 1)) @ Matrix.Translation((-(a + b) / 2, 0, -(c + d) / 2))); part(name, [o])
for i, s in enumerate(('夜市彈珠王', '夜市弹珠王', 'Marble King', 'ビー玉キング', '구슬왕')): sign('sign_%d' % i, s, i == 2, .66, 3.45, .58, cx, -.17, SZ, .04, .012)
LN = [lathe([(0, -.3), (.09, -.29), (.1, -.25), (.2, -.17), (.26, 0), (.2, .17), (.1, .25), (.09, .29), (0, .3)], 'lantern', Matrix(), 18, True)]
for z in (-.27, .27): LN.append(lathe([(.1, z - .03), (.1, z + .03)], 'gold', Matrix(), 16))
for i in range(9): a = i * 2 * math.pi / 9; LN.append(tube([(.2 * math.cos(a), .2 * math.sin(a), -.17), (.262 * math.cos(a), .262 * math.sin(a), 0), (.2 * math.cos(a), .2 * math.sin(a), .17)], .005, 'darkred', res=0))
LN += [tube([(0, 0, .3), (0, 0, .5)], .012, 'gold'), lathe([(.02, -.3), (.035, -.5), (.03, -.56)], 'gold', Matrix(), 10)]; part('lantern', LN)
# ---------- 檯面零件（中心在檯面表面，朝玩家凸出） ----------
# 釘子：銅底座、鋼釘身、銅環托著圓頂釘頭。釘頭比釘身寬，但高過彈珠，不影響看到的碰撞位置
part('nail', [lathe([(.031, -.01), (.031, .006), (.021, .018), (.013, .022)], 'gold', FACE, 12), lathe([(.011, .0), (.011, .132)], 'steel', FACE, 10, True), lathe([(.017, .124), (.031, .131), (.031, .137), (.0275, .141)], 'gold', FACE, 16),
              lathe([(.027, .137), (.027, .145), (.0253, .154), (.0203, .163), (.0112, .169), (0, .171)], 'steel', FACE, 16, True)])
part('lamp_on', [lathe([(.075, 0), (.07, .035), (.04, .06), (0, .068)], 'lampon', FACE, 16, True)]); part('lamp_off', [lathe([(.075, 0), (.07, .035), (.04, .06), (0, .068)], 'lampoff', FACE, 16, True)])
F = at(0, 0, -.13)
def disc(m, r=.1): return [lathe([(r * .55, 0), (r, .05), (r, .1), (r * .9, .115)], m, FACE, 24), torus(r, .012, 'white', at(0, 0, -.1)), ]
def icon(pts, m='white'): return plate([pts], -.135, -.112, m)
part('pin_split', disc('split') + [ball(x, -.118, z, .027, 'white', u=10, v=6) for x, z in ((0, .035), (-.036, -.025), (.036, -.025))])
part('pin_burst', disc('burst') + [icon([((.07 if i % 2 else .033) * math.sin(i * math.pi / 8), (.07 if i % 2 else .033) * math.cos(i * math.pi / 8)) for i in range(16)])])
part('pin_magnet', disc('magnet') + [icon(circ(0, -.012, .058, math.pi, 2 * math.pi, 10) + [(.058, .05), (.026, .05)] + circ(0, -.012, .026, 2 * math.pi, math.pi, 8) + [(-.026, .05), (-.058, .05)])])
part('pin_bump', disc('bump') + [icon([(-.055, z - .022), (0, z + .03), (.055, z - .022), (.055, z - .002), (0, z + .05), (-.055, z - .002)]) for z in (-.035, .01)])
part('pin_gold', disc('goldpin') + [text('x2', .1, 'white', at(0, 0, -.12), .008)])
def spiral(m, r, y): return tube([((r * i / 30) * math.cos(i * .42), y, (r * i / 30) * math.sin(i * .42)) for i in range(3, 31)], .009, m, res=1)
for s in 'AB': part('worm_' + s, [lathe([(.07, .005), (0, .006)], 'void', FACE), torus(.078, .018, 'worm' + s, at(0, 0, -.015)), spiral('worm' + s, .062, -.012), spiral('white', .03, -.016)])
part('hole', [lathe([(.085, .005), (0, .006)], 'void', FACE, 24), torus(.092, .012, 'voidring', at(0, 0, -.012), 28), spiral('voidring', .08, -.01)])
def marble(name, m, m2):
    r = R * K; tw = [[(r * 1.004 * math.cos(a) * math.sin(b), r * 1.004 * math.sin(a) * math.sin(b), r * 1.004 * math.cos(b)) for a, b in [(k * math.pi + i * .16, .35 + i * .135) for i in range(18)]] for k in (0, 1)]
    part(name, [ball(0, 0, 0, r, m, u=20, v=14)] + [tube(t, .009, m2, res=1) for t in tw])
marble('marble', 'marble', 'swirl'); marble('marble_gold', 'marblegold', 'white');
TAU = 2 * math.pi
# 強化珠：正面的花紋和按鈕圖示（網頁版 gem()）相同，遊戲裡永遠正面朝玩家
def decal(mat, f, nu, nv):  # f(u, v) 傳回單位圓內的 x、z，貼在球面上
    def make(bm):
        g = []
        for i in range(nu + 1):
            for j in range(nv + 1):
                x, z = f(i / nu, j / nv); q = math.hypot(x, z); k = min(1, .97 / max(q, 1e-9)); x *= k; z *= k; g.append(bm.verts.new((x * R * K, -math.sqrt((1.05 if mat == 'white' else 1.025) ** 2 - x * x - z * z) * R * K, z * R * K)))
        for i in range(nu):
            for j in range(nv):
                q = [g[i * (nv + 1) + j], g[(i + 1) * (nv + 1) + j], g[(i + 1) * (nv + 1) + j + 1], g[i * (nv + 1) + j + 1]]; c = (q[1].co - q[0].co).cross(q[3].co - q[0].co); c = c if c.length > 1e-12 else (q[2].co - q[1].co).cross(q[3].co - q[1].co); bm.faces.new(q if c.y < 0 else q[::-1])
    return mesh(make, mat, True)
def spot(mat, x, z, r): return decal(mat, lambda u, v: (x + r * v * math.cos(u * TAU), z + r * v * math.sin(u * TAU)), 16, 2)
def band(mat, r, w, a0=0, a1=TAU): return decal(mat, lambda u, v: ((r + w * (v - .5)) * math.cos(a0 + (a1 - a0) * u), (r + w * (v - .5)) * math.sin(a0 + (a1 - a0) * u)), 32, 2 if w < .5 else 10)
def blade(mat, a, w):  # 二次曲線 (0,0) → (.55,-.1) → (.62,.75)
    def f(u, v):
        x, z = 1.1 * u * (1 - u) + .62 * u * u, -.2 * u * (1 - u) + .75 * u * u; dx, dz = 1.1 * (1 - 2 * u) + 1.24 * u, -.2 * (1 - 2 * u) + 1.5 * u; l = math.hypot(dx, dz); x, z = x - dz / l * w * (v - .5), z + dx / l * w * (v - .5); return x * math.cos(a) + z * math.sin(a), x * math.sin(a) - z * math.cos(a)
    return decal(mat, f, 14, 2)
def gem(name, mat, face): part(name, [ball(0, 0, 0, R * K, mat, u=24, v=16), torus(R * K, .0055, 'white', Matrix(), 32)] + face)
gem('ball_clone', 'clone', [spot('white', 0, 0, .2)] + [spot('white', .52 * math.cos(a), .52 * math.sin(a), .2) for a in (math.pi / 4 + i * math.pi / 2 for i in range(4))])
gem('ball_navi', 'navi', [band('navisweep', .47, .94, -1.2, -2.1), band('white', .36, .11), band('white', .7, .11)])
gem('ball_drill', 'drill', [blade('white', i * TAU / 3, .24) for i in range(3)])
part('target', [lathe([(.045 * q, .07 + i * .004), (.045 * q, .078 + i * .004)], m, FACE, 20) for i, (q, m) in enumerate(((1.1, 'darkred'), (1, 'eye'), (.74, 'white'), (.48, 'eye'), (.22, 'gold')))])
for s, n in ((-1, 'wing_l'), (1, 'wing_r')): part(n, [plate([[(s * a, b) for a, b in ((0, -.012), (.03, -.02), (.085, .01), (.1, .045), (.055, .05), (.015, .025))]], -.085, -.075, 'white')])
part('shield', [ball(0, 0, 0, .12, 'shield', u=24, v=16)])
SPR = [((.055 * math.cos(i * .7), -.08 + .055 * math.sin(i * .7), i * .0042)) for i in range(72)]
part('plunger', [tube(SPR, .01, 'steel'), lathe([(.075, .3), (.075, .33)], 'gold', Matrix.Translation((0, -.08, 0)), 16)])
# ---------- 獎品、禮物盒、展示櫃 ----------
def up(z=0, x=0, y=0): return Matrix.Translation((x, y, z))
exec(compile(open(os.path.join(ROOT, 'blender', 'prizes.py'), encoding='utf-8').read(), 'prizes.py', 'exec'))
exec(compile(open(os.path.join(ROOT, 'blender', 'ceremony.py'), encoding='utf-8').read(), 'ceremony.py', 'exec'))
exec(compile(open(os.path.join(ROOT, 'blender', 'avatars.py'), encoding='utf-8').read(), 'avatars.py', 'exec'))
exec(compile(open(os.path.join(ROOT, 'blender', 'slot.py'), encoding='utf-8').read(), 'slot.py', 'exec'))
exec(compile(open(os.path.join(ROOT, 'blender', 'chest.py'), encoding='utf-8').read(), 'chest.py', 'exec'))
# 方向標記：Unity 依它們換算方向和比例，不必管匯入設定
for n, p in (('mk0', (0, 0, 0)), ('mkx', (1, 0, 0)), ('mkz', (0, 0, 1)), ('mky', (0, 1, 0))): o = box(0, 0, 0, .01, .01, .01, 'black', 0); part(n, [o]); o.location = p
bpy.context.view_layer.update()
tri = {n: sum(len(p.vertices) - 2 for p in o.data.polygons) for n, o in PARTS.items()}
print('零件', len(tri), '個；三角形', {k: v for k, v in tri.items() if v > 900}, '一局約', sum(tri[k] for k in ('board', 'cabinet')) + 150 * tri['nail'] + 16 * tri['lamp_on'] + 12 * tri['pin_burst'] + 2 * tri['lantern'])
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, 'blender', 'marble_table.blend'), compress=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(RES, 'marble_table.fbx'), object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', bake_anim=False, path_mode='STRIP', embed_textures=False, add_leaf_bones=False)

# ---------- 預覽圖 ----------
A = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
if '--prizes' in A:  # 24 款放進展示櫃的總覽
    for n, o in PARTS.items(): o.hide_render = n not in ('showcase', 'case_0')
    for t_ in range(6):
        for j in range(4):
            o = bpy.data.objects.new('p', PARTS['prize_%d_%d' % (t_, j)].data); o.location = ((j - 1.5) * CW, -.02, (5 - t_) * CH_ + .01); o.rotation_euler = (0, 0, -.3); scene.collection.objects.link(o)
    w = scene.world = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .38, .42, 1)
    l = bpy.data.lights.new('l', 'SUN'); l.energy = 3; l.angle = .2; o = bpy.data.objects.new('l', l); o.rotation_euler = (math.radians(55), 0, math.radians(-25)); scene.collection.objects.link(o)
    cam = bpy.data.cameras.new('cam'); cam.lens = 70; co = bpy.data.objects.new('cam', cam); co.location = (0, -21, 5); co.rotation_euler = (math.radians(89), 0, 0); scene.collection.objects.link(co); scene.camera = co
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 24; scene.cycles.use_denoising = False; scene.render.resolution_x, scene.render.resolution_y = 1000, 1750; scene.view_settings.view_transform = 'Standard'
    scene.render.filepath = os.path.abspath(A[A.index('--prizes') + 1]); bpy.ops.render.render(write_still=True)
if '--avatars' in A:  # 33 個頭像圖示：6 欄，每格 170 像素，透明背景。沒解鎖的黑影由遊戲把圖染黑
    for n, o in PARTS.items(): o.hide_render = True
    for k in range(33):
        o = bpy.data.objects.new('a', PARTS['marble' if k == 0 else 'avatar_%d' % k if k < 9 else 'prize_%d_%d' % ((k - 9) // 4, (k - 9) % 4)].data); x, z = k % 6 * 2.2, -(k // 6) * 2.2
        V_ = [v.co for v in o.data.vertices]; cz = 0 if k < 9 else (min(v.z for v in V_) + max(v.z for v in V_)) / 2; s = .82 / (R * K) if k == 0 else .93 if k < 9 else min(2, .86 / max(max(abs(v.x) for v in V_), max(v.z for v in V_) - cz)); o.scale = (s,) * 3; o.location = (x, 0, z - cz * s); o.rotation_euler = (0, 0, 0 if k == 0 else -.12 if k < 9 else -.3); scene.collection.objects.link(o)
    w = scene.world = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.6, .62, .66, 1)
    l = bpy.data.lights.new('l', 'SUN'); l.energy = 3; l.angle = .3; o = bpy.data.objects.new('l', l); o.rotation_euler = (math.radians(48), 0, math.radians(-25)); scene.collection.objects.link(o)
    cam = bpy.data.cameras.new('cam'); cam.type = 'ORTHO'; cam.ortho_scale = 2.2 * 1024 / 170; co = bpy.data.objects.new('cam', cam); co.location = (-1.1 + cam.ortho_scale / 2, -20, 1.1 - cam.ortho_scale / 2); co.rotation_euler = (math.pi / 2, 0, 0); scene.collection.objects.link(co); scene.camera = co
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 64; scene.cycles.use_denoising = False; scene.render.film_transparent = True; scene.render.resolution_x = scene.render.resolution_y = 1024; scene.view_settings.view_transform = 'Standard'
    scene.render.filepath = os.path.join(RES, 'avatars.png'); bpy.ops.render.render(write_still=True)
if '--help-icons' in A:  # 遊戲說明的圖示：4 欄 2 列，每格 128 像素，透明背景，順序和 GameHelp.cs 的 Gear 相同
    for n, o in PARTS.items(): o.hide_render = True
    def put(n, k, s, dx=0, y=0):
        o = bpy.data.objects.new('a', PARTS[n].data); o.location = (k % 4 + .5 + dx * s, y, -(k // 4) - .5); o.scale = (s,) * 3; scene.collection.objects.link(o)
    for k, (n, s) in enumerate((('pin_split', 4.1), ('pin_burst', 4.1), ('pin_magnet', 4.1), ('pin_bump', 4.1), ('pin_gold', 4.1), ('worm_A', 4.4), ('hole', 4.2), ('target', 3.5))): put(n, k, s)
    put('wing_l', 7, 3.5, -.035); put('wing_r', 7, 3.5, .035)
    w = scene.world = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.6, .62, .66, 1)
    l = bpy.data.lights.new('l', 'SUN'); l.energy = 2.6; l.angle = .3; o = bpy.data.objects.new('l', l); o.rotation_euler = (math.radians(48), 0, math.radians(-25)); scene.collection.objects.link(o)
    cam = bpy.data.cameras.new('cam'); cam.type = 'ORTHO'; cam.ortho_scale = 4; co = bpy.data.objects.new('cam', cam); co.location = (2, -20, -1); co.rotation_euler = (math.pi / 2, 0, 0); scene.collection.objects.link(co); scene.camera = co
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 64; scene.cycles.use_denoising = False; scene.render.film_transparent = True; scene.render.resolution_x, scene.render.resolution_y = 512, 256; scene.view_settings.view_transform = 'Standard'
    scene.render.filepath = os.path.join(RES, 'help.png'); bpy.ops.render.render(write_still=True)
if '--ceremony' in A:  # 頒獎台和名人堂動畫結束時的樣子，擺法和 Stage.cs 相同
    for n, o in PARTS.items(): o.hide_render = True
    def put(n, x, y, z, s=1, rot=(0, 0, 0)):
        o = bpy.data.objects.new(n, PARTS[n].data); o.location = (x, y, z); o.scale = s if isinstance(s, tuple) else (s,) * 3; o.rotation_euler = [math.radians(a) for a in rot]; scene.collection.objects.link(o)
    put('podium_back', 0, 0, 0)
    for i, x in enumerate((0, -2.05, 2.05)):
        put('podium_%d' % i, x, 0, 0); put('racer_%d' % i, x, -.1, HIGH[i], 1.1); put(('avatar_5', 'avatar_7', 'prize_2_2')[i], x, -.1, HIGH[i] + 1.1 * (1.37 - (.52 * .68 if i == 2 else 0)), 1.1 * (.68 if i == 2 else .4))
        for s, a in ((-1, -14), (1, 14)): put('racer_arm_%d' % i, x + s * .33, -.1, HIGH[i] + 1.02, 1.1, (0, a, 0))
        put('cup_%d' % i, x - .47, -.15, HIGH[i] + 1.6, 1)
    put('bottle', .47, -.15, HIGH[0] + 1.5)
    D = 9; put('hall_back', D, 0, 0); put('curtain', D - 2.75, 0, 0, (.2, 1, 1)); put('curtain', D + 2.75, 0, 0, (-.2, 1, 1)); put('medal', D, -.15, 3.35); put('avatar_1', D, -.3, 3.35, .66); put('plaque', D, -.25, 1.3)
    for i in range(10): put('hall_lit' if i == 2 else 'hall_cell', D - 2.7 + i * .6, .3, 6.55)
    for s in (-1, 1):
        for i in range(11): a = math.radians(-78 + i * 15.5); put('leaf', D + s * 1.32 * math.cos(a), -.2, 3.35 + 1.32 * math.sin(a), 1, (0, s * (-math.degrees(a) + 28), 0))
    w = scene.world = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .38, .42, 1)
    l = bpy.data.lights.new('l', 'SUN'); l.energy = 3; l.angle = .2; o = bpy.data.objects.new('l', l); o.rotation_euler = (math.radians(50), 0, math.radians(-25)); scene.collection.objects.link(o)
    cam = bpy.data.cameras.new('cam'); cam.lens = 70; co = bpy.data.objects.new('cam', cam); co.location = (4.5, -33, 4.6); co.rotation_euler = (math.radians(88), 0, 0); scene.collection.objects.link(co); scene.camera = co
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 24; scene.cycles.use_denoising = False; scene.render.resolution_x, scene.render.resolution_y = 1500, 800; scene.view_settings.view_transform = 'Standard'
    scene.render.filepath = os.path.abspath(A[A.index('--ceremony') + 1]); bpy.ops.render.render(write_still=True)
if '--render' in A:
    keep = {'board', 'cabinet', 'sign_0'}
    for n, o in PARTS.items(): o.hide_render = n not in keep
    def put(n, x, y, z, s=1, ry=0, rz=0):
        o = bpy.data.objects.new(n, PARTS[n].data); o.location = (x, y, z); o.scale = (s,) * 3; o.rotation_euler = (0, ry, rz); scene.collection.objects.link(o); return o
    pins = {(2, 4): 'split', (3, 9): 'gold', (5, 6): 'magnet', (4, 2): 'bump', (6, 11): 'burst', (2, 12): 'bump'}; ch = (6, 4)
    for r in range(N):
        for j in range(M): put('chest' if (r, j) == ch else 'pin_' + pins[(r, j)] if (r, j) in pins else 'nail', X(ROWS[r][j]), 0, Z(Y0 + r * H))
    for n, r, j in (('worm_A', 1, 7), ('worm_A', 7, 1), ('worm_B', 4, 11), ('worm_B', 7, 9), ('hole', 5, 8)): put(n, X(ROWS[r][j] + P / 2), 0, Z(Y0 + r * H))
    for i, x in enumerate(SX): put('lamp_on' if i % 4 == 2 else 'lamp_off', x, -DEPTH - .02, LZ)
    for x, y, n, a in ((.03, .06, 'marble', .4), (-.09, .13, 'marble', 1.2), (.11, .1, 'marble_gold', 2), (X0 := W + 2 * HT + LANE / 2, FLOOR - .037, 'ball_navi', .8)): put(n, X(x), -R * K, Z(y), 1, a, a)
    put('plunger', X(X0), 0, B_); put('target', -.5, -.06, .1); put('wing_l', -.54, -.06, .1); put('wing_r', -.46, -.06, .1)
    for s in (FL, FR): put('lantern', s, -.46, 1.19, .7)
    for i in range(6): put('prize_%d_0' % i, cx - 2.35 + i * .94, -1.35, FB - .62, .58, 0, -.35)
    sc = bpy.data.materials.new('led'); sc.use_nodes = True; lz = T_ + .56
    PX = {**{str(k): v for k, v in zip(range(10), ((14,17,19,21,25,17,14),(4,12,4,4,4,4,14),(14,17,1,2,4,8,31),(31,2,4,2,1,17,14),(2,6,10,18,31,2,2),(31,16,30,1,1,17,14),(6,8,16,30,17,17,14),(31,1,2,4,8,8,8),(14,17,17,14,17,17,14),(14,17,17,15,1,2,12)))}, 'S': (15,16,16,14,1,1,30), 'C': (14,17,16,16,16,17,14), 'O': (14,17,17,17,17,17,14), 'R': (30,17,17,30,20,18,17), 'E': (31,16,16,30,16,16,31), 'B': (30,17,17,30,17,17,30), 'A': (14,17,17,31,17,17,17), 'L': (16,16,16,16,16,16,31), ' ': (0,) * 7}
    dots = {'eye': [], 'signglow': []}; s = 'SCORE 4200  BALLS 7'; px = 3.84 / (len(s) * 6)
    for i, c in enumerate(s):
        for r in range(7):
            for b in range(5):
                if PX[c][r] >> (4 - b) & 1: dots['signglow' if c.isdigit() else 'eye'].append((cx - 1.92 + (i * 6 + b + .5) * px, lz + (3 - r) * px * 1.5))
    for m, L in dots.items():
        def f(bm, L=L):
            for x, z in L: bmesh.ops.create_cube(bm, size=px * .8, matrix=Matrix.Translation((x, .01, z)))
        mesh(f, m)
    w = scene.world = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.012, .05, .06, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.2
    mesh(lambda bm: bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=14), 'darkwood', False, up(FB - .62)); mesh(lambda bm: bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=14), 'void', False, Matrix.Translation((0, 4, 0)) @ FACE)
    def area(loc, e, size, col):
        l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = size; l.color = col; o = bpy.data.objects.new('l', l); o.location = loc; o.rotation_euler = (Vector((cx, 0, -.5)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); scene.collection.objects.link(o)
    area((-3.5, -6, 4.5), 420, 2.5, (1, .93, .82)); area((5, -5, 1), 110, 4, (.6, .8, 1)); area((0, -2.5, 6), 120, 3, (1, .8, .6))
    cam = bpy.data.cameras.new('cam'); cam.lens = 62; co = bpy.data.objects.new('cam', cam); co.location = (cx + 1.0, -14.2, .55); co.rotation_euler = (Vector((cx, 0, -.42)) - co.location).to_track_quat('-Z', 'Y').to_euler(); scene.collection.objects.link(co); scene.camera = co
    g = lambda k, n, d: [int(v) for v in A[A.index(k) + 1:A.index(k) + 1 + n]] if k in A else d
    scene.render.engine = 'CYCLES'; scene.cycles.samples = g('--samples', 1, [32])[0]; scene.cycles.use_denoising = False; scene.render.resolution_x, scene.render.resolution_y = g('--res', 2, [540, 720]); scene.view_settings.view_transform = 'Filmic'; scene.view_settings.look = 'Medium High Contrast'
    scene.render.filepath = os.path.abspath(A[A.index('--render') + 1]); bpy.ops.render.render(write_still=True)
