# 頒獎台與名人堂。由 build_models.py 執行，共用那裡與 prizes.py 的建模函式。動畫和擺放在 Unity 的 Stage.cs
# 頒獎台：三階由左到右是亞軍、冠軍、季軍，編號 0 是冠軍。高度和 Stage.cs 的 High 相同
HIGH = [1.5, 1.1, .8]
def checker(x0, z0, nx, nz, c, y):
    return [box(x0 + (i + .5) * c, y, z0 + (j + .5) * c, c, .04, c, 'black' if (i + j) % 2 else 'white', 0) for i in range(nx) for j in range(nz)]
for i, h in enumerate(HIGH):
    part('podium_%d' % i, [box(0, 0, h / 2, 1.86, 1.3, h, ['goldpin', 'steel', 'bronze'][i], .04), box(0, -.64, h / 2, 1.6, .06, h - .2, 'darkred', .02), box(0, 0, h + .01, 1.7, 1.14, .03, 'red', .01), text(str(i + 1), .62 - .08 * i, 'signglow', at(0, h - .36, -.69), .03, .008)])
SB = [box(0, .1, -.3, 7, 3, .6, 'casewood', .04), box(0, -1.42, -.14, 7.04, .06, .1, 'gold', .01), box(0, 1.5, 2.7, 6.6, .12, 5.4, 'navy', .02)] + checker(-3.3, 4.5, 22, 3, .3, 1.4)
SB += both(lambda s: [tube([(s * (3.1 + a), .9 + b, -.1), (s * (3.1 + a), .9 + b, 5.2)], .035, 'steel') for a, b in ((-.14, -.14), (.14, -.14), (-.14, .14), (.14, .14))] + [tube([(s * (3.1 - .14), .76, z), (s * (3.1 + .14), .76, z + .4)], .022, 'steel') for z in np.arange(0, 4.8, .4)])
SB += [tube([(-3.25, .76, z), (3.25, .76, z)], .035, 'steel') for z in (5.0, 5.28)] + [tube([(-3.2 + .4 * i, .76, 5.0), (-3.0 + .4 * i, .76, 5.28)], .022, 'steel') for i in range(16)] + [ball(-3 + .5 * i, .68, 4.86, .07, 'bulb', u=10, v=8) for i in range(13)]
SB += [plate([starpts(.16, x, z)], 1.38, 1.42, 'signglow') for x, z in ((-2.5, 3.9), (-1.3, 4.15), (1.3, 4.15), (2.5, 3.9), (0, 4.25))]
part('podium_back', SB)
# 小賽車手：腳底在原點、面向 -Y；手臂另外分開，原點在肩膀、往上伸
for i, suit in enumerate(('red', 'blue', 'green')):
    part('racer_%d' % i, both(lambda s: [ball(s * .15, 0, .28, .13, suit, (1, 1, 1.9), 14, 10), ball(s * .15, -.06, .07, .12, 'black', (1, 1.5, .6), 14, 8)]) + [ball(0, 0, .72, .31, suit, (1, .78, 1.15), 20, 14), box(0, -.235, .78, .1, .03, .4, 'white', .01), plate([starpts(.07, .15, .86)], -.235, -.2, 'goldpin'), torus(.16, .035, 'white', up(1.02) @ rx(90), 18)])
    part('racer_head_%d' % i, [ball(0, 0, 1.3, .3, 'tan', (1, .95, .95), 20, 14), ball(0, .02, 1.37, .315, suit, (1, 1, .88), 20, 14), box(0, -.3, 1.44, .36, .24, .035, suit, .015, rx(-8)), ball(0, .02, 1.655, .045, 'white', u=10, v=8), plate([starpts(.075, 0, 1.53)], -.3, -.27, 'goldpin'),
        tube([(-.08, -.275, 1.2), (-.04, -.29, 1.17), (.04, -.29, 1.17), (.08, -.275, 1.2)], .014, 'darkred')] + eyes(1.29, .1, -.265, .035) + both(lambda s: [ball(s * .19, -.235, 1.22, .04, 'pinksoft', (1, .5, .8), 10, 8)]), (0, 0, 1.3))
    part('racer_arm_%d' % i, [ball(0, 0, .2, .1, suit, (1, 1, 2.3), 14, 10), torus(.085, .025, 'white', up(.38) @ rx(90), 14), ball(0, 0, .48, .105, 'white', u=14, v=10)])
# 獎盃：底部中心在原點
for i, m in enumerate(('gold', 'steel', 'bronze')):
    part('cup_%d' % i, [box(0, 0, .05, .3, .3, .1, 'black', .015), lathe([(.11, .1), (.07, .14), (.035, .19), (.035, .28), (.08, .32), (.17, .42), (.215, .56), (.225, .68), (.2, .68), (.17, .56), (.06, .4), (0, .4)], m, up(0), 24, True)] + both(lambda s: [tube([(s * .2, 0, .62), (s * .3, 0, .62), (s * .33, 0, .54), (s * .27, 0, .44), (s * .14, 0, .39)], .022, m)]) + [plate([starpts(.07, 0, .54)], -.235, -.19, 'white' if m != 'steel' else 'goldpin')])
part('bottle', [lathe([(.13, 0), (.14, .02), (.14, .4), (.1, .5), (.055, .56), (.05, .76), (.06, .77), (.06, .8), (0, .8)], 'bottleglass', up(0), 20, True), lathe([(.057, .6), (.056, .77), (.066, .78), (.064, .81), (0, .81)], 'gold', up(0), 18, True), lathe([(.143, .12), (.143, .34)], 'cream', up(0), 20, True), plate([starpts(.07, 0, .23)], -.155, -.14, 'goldpin')])
# 名人堂：紅牆、金柱、拱門，上方十格對應前十名
HB = [box(0, .5, 3.6, 7.4, .2, 7.8, 'darkred', .02), box(0, -.2, -.3, 7.4, 2.2, .6, 'casewood', .04), box(0, -1.3, -.12, 7.44, .06, .1, 'gold', .01), box(0, -.3, .01, 2.4, 2, .03, 'red', .01), box(0, .34, 7.3, 7.5, .5, .34, 'goldpin', .04), box(0, .3, 5.98, 6.1, .4, .1, 'goldpin', .03)]
HB += both(lambda s: [lathe([(.3, 0), (.3, .18), (.22, .26), (.19, .4), (.17, 5.5), (.22, 5.7), (.32, 5.8), (.32, 5.95)], 'cream', up(0, s * 3.1, .1), 22), torus(.215, .035, 'gold', up(.34, s * 3.1, .1) @ rx(90), 20), torus(.2, .035, 'gold', up(5.56, s * 3.1, .1) @ rx(90), 20)] + [tube([(s * 3.1 + .18 * C_(a), .1 + .18 * S(a), .5), (s * 3.1 + .165 * C_(a), .1 + .165 * S(a), 5.4)], .012, 'gold') for a in np.linspace(-math.pi, 0, 7)])
HB += [tube([(2.5 * C_(a), .36, 3.1 + 2.5 * S(a)) for a in np.linspace(0, math.pi, 40)], .06, 'gold')] + both(lambda s: [tube([(s * 2.5, .36, 0), (s * 2.5, .36, 3.1)], .06, 'gold')]) + [tube([(1.75 * C_(a), .36, 3.3 + 1.75 * S(a)), (2.35 * C_(a), .36, 3.3 + 2.35 * S(a))], .02, 'goldpin') for a in np.linspace(.15, math.pi - .15, 21)]
part('hall_back', HB)
part('hall_cell', [box(0, 0, 0, .5, .1, .62, 'gold', .02), box(0, -.05, 0, .4, .04, .52, 'casefront', .01), plate([starpts(.13, 0, 0)], -.085, -.06, 'casewood')])
part('hall_lit', [box(0, 0, 0, .54, .12, .66, 'goldpin', .02), box(0, -.06, 0, .42, .04, .54, 'bulb', .01), plate([starpts(.17, 0, 0)], -.11, -.07, 'red')])
def drape(bm, n=44, w=3.6, h=6):
    v = [[bm.verts.new((w * i / n, .13 * S(i * .95) - .02 * S(i * .4), z)) for i in range(n + 1)] for z in (0, h)]
    for i in range(n): bm.faces.new((v[0][i], v[0][i + 1], v[1][i + 1], v[1][i]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.03)
part('curtain', [mesh(drape, 'red', True), box(1.8, 0, .1, 3.6, .36, .12, 'gold', .03)])  # 原點在靠牆那一側的底部，往 +X 展開
part('medal', [lathe([(1.02, -.1), (1.06, -.06), (1.06, .06), (1.0, .1), (.94, .07), (.76, .07), (.72, .04), (0, .04)], 'gold', FACE, 56)] + [ball(.85 * C_(a), -.08, .85 * S(a), .035, 'goldpin', u=8, v=6) for a in np.linspace(0, TAU, 28, False)] + [torus(.72, .03, 'goldpin', at(0, 0, -.06), 48)])
part('leaf', [ball(0, 0, .2, .2, 'goldpin', (.42, .22, 1), 12, 10), tube([(0, -.03, 0), (0, -.05, .36)], .012, 'gold')])
part('plaque', [box(0, 0, 0, 3.7, .12, 1.15, 'gold', .04), box(0, -.05, 0, 3.5, .06, .95, 'bronze', .02)] + [ball(x, -.1, z, .05, 'goldpin', u=10, v=8) for x in (-1.62, 1.62) for z in (-.35, .35)])
