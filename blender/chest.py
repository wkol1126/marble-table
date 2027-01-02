# 寶盒。由 build_models.py 執行。原點在底部中心，寬 2.4、深 1.7、闔上高 1.8，面向 -Y；盒蓋的軸在後上緣
# 檯面上的小寶盒（chest）是同一個造型縮小，少了鉚釘和財寶
def arch(r0, r1, x, w, m, a0=0, a1=math.pi, n=18):  # 沿盒蓋弧面的帶子
    q = [(r1 * math.cos(a0 + (a1 - a0) * i / n), r1 * S(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]; p = q + ([(r0 * math.cos(a1 - (a1 - a0) * i / n), r0 * S(a1 - (a1 - a0) * i / n)) for i in range(n + 1)] if r0 else [])
    return mv([plate([p], -w / 2, w / 2, m, .008)], Matrix.Translation((x, 0, .95)) @ rz(90))
def chest_body(fine):
    L = [box(0, s * .74, .17 + .3 * k, 2.28, .1, .285, 'chestwood' if k % 2 else 'chestwood2', .02) for k in range(3) for s in (-1, 1)] + [box(s * 1.1, 0, .17 + .3 * k, .1, 1.45, .285, 'chestwood2' if k % 2 else 'chestwood', .02) for k in range(3) for s in (-1, 1)] + [box(0, 0, .06, 2.2, 1.4, .08, 'chestdark', 0), box(0, -.68, .5, 2.1, .03, .86, 'chestdark', 0), box(0, .68, .5, 2.1, .03, .86, 'chestdark', 0)]
    L += [box(0, s * .77, z, 2.42, .1, .1, 'gold', .02) for s in (-1, 1) for z in (.05, .91)] + [box(s * 1.15, 0, z, .1, 1.6, .1, 'gold', .02) for s in (-1, 1) for z in (.05, .91)] + [box(s * 1.14, t * .76, .48, .2, .2, .9, 'gold', .025) for s in (-1, 1) for t in (-1, 1)] + [box(s * .62, -.79, .48, .17, .05, .84, 'gold', .015) for s in (-1, 1)]
    L += [plate([[(-.2, .84), (.2, .84), (.22, .62), (.14, .42), (0, .33), (-.14, .42), (-.22, .62)]], -.9, -.78, 'gold', .02), lathe([(.065, 0), (.065, .012)], 'black', at(0, .64, -.9) @ FACE, 16), box(0, -.905, .54, .05, .02, .17, 'black', .004)]
    if fine: L += [ball(s * .62, -.825, z, .032, 'goldpin', (1, .6, 1), 10, 6) for s in (-1, 1) for z in (.18, .34, .62, .78)] + [ball(s * 1.14, -.87, z, .036, 'goldpin', (1, .5, 1), 10, 6) for s in (-1, 1) for z in (.16, .48, .8)]
    return L
def chest_lid(fine):
    n = 8; L = [box(0, 0, 0, 2.28, .3, .09, 'chestwood' if k % 2 else 'chestwood2', .016, Matrix.Translation((0, 0, .95)) @ rx(-(k + .5) * 180 / n) @ Matrix.Translation((0, -.755, 0)) @ rx(90)) for k in range(n)]
    L += arch(.62, .71, 0, 2.2, 'velvet') + [o for s in (-1, 1) for o in arch(0, .74, s * 1.1, .09, 'chestwood') + arch(.68, .8, s * 1.15, .1, 'gold') + arch(.76, .83, s * .62, .17, 'gold')]
    L += [box(0, s * .77, 1.01, 2.42, .1, .09, 'gold', .02) for s in (-1, 1)] + [box(s * 1.15, 0, 1.01, .1, 1.6, .09, 'gold', .02) for s in (-1, 1)] + [box(0, -.86, 1.0, .2, .08, .26, 'goldpin', .025)]
    if fine: L += [ball(s * .62, -.84 * math.cos(a), .95 + .84 * S(a), .032, 'goldpin', u=10, v=6) for s in (-1, 1) for a in np.linspace(.35, math.pi - .35, 7)]
    return L
def heap():  # 滿出來的金幣和寶石
    g = np.random.default_rng(8); L = [ball(0, 0, .48, .6, 'gold', (1.7, 1.05, .5), 24, 10)]
    for i in range(54):
        x, y = g.uniform(-.93, .93), g.uniform(-.58, .58); z = .48 + .3 * math.sqrt(max(0, 1 - (x / 1.05) ** 2 - (y / .66) ** 2)); L += [lathe([(.115, -.014), (.125, 0), (.115, .014)], 'gold' if i % 3 else 'goldpin', Matrix.Translation((x, y, z + .03)) @ rx(g.uniform(-38, 38)) @ ry(g.uniform(-38, 38)), 16)]
    return L + [gemstone(x, y, z, r, m, a) for x, y, z, r, m, a in ((-.5, -.3, .83, .15, 'symred', 20), (.42, -.34, .82, .14, 'symblue', -25), (.02, -.2, .9, .13, 'symteal', 10), (-.78, .1, .72, .13, 'lilac', 40), (.76, .12, .74, .15, 'symred', -35))]
def gemstone(x, y, z, r, m, a=0): return lathe([(0, -r), (r * .95, .1 * r), (r * .6, .55 * r), (0, .56 * r)], m, Matrix.Translation((x, y, z)) @ rx(-a) @ ry(a), 8)
part('chest_body', chest_body(True) + heap()); part('chest_lid', chest_lid(True), (0, .76, .96))
part('chest', mv(chest_body(False) + chest_lid(False), Matrix.Translation((0, -.068, -.062)) @ Matrix.Scale(.072, 4)))
for i, m in enumerate(('symred', 'symblue', 'symteal')): part('chest_gem_%d' % i, [gemstone(0, 0, 0, .14, m)])
