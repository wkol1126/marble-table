# 24 款獎品、禮物盒、展示櫃。由 build_models.py 執行，共用那裡的建模函式。
# 每款立在原點：寬不超過 1、高約 1、正面朝 -Y，名稱 prize_等級_款式（順序和網頁版的 KIT 相同，只能往後加）
S = math.sin; C_ = math.cos; TAU = 2 * math.pi
def rx(a): return Matrix.Rotation(math.radians(a), 4, 'X')
def ry(a): return Matrix.Rotation(math.radians(a), 4, 'Y')
def rz(a): return Matrix.Rotation(math.radians(a), 4, 'Z')
def mv(objs, mx):
    for o in objs: o.data.transform(mx)
    return objs
def both(f): return [o for s in (-1, 1) for o in f(s)]
def eyes(z, d, y, r=.03): return both(lambda s: [ball(s * d, y, z, r, 'black', u=10, v=8), ball(s * d + .01, y - r * .8, z + r * .4, r * .35, 'white', u=6, v=4)])
def starpts(r, x=0, z=0, k=.42): return [(x + r * (1 if i % 2 == 0 else k) * S(i * math.pi / 5), z + r * (1 if i % 2 == 0 else k) * C_(i * math.pi / 5)) for i in range(10)]
def bow(x, y, z, m, k=1): return [ball(x - .07 * k, y, z, .062 * k, m, (1, .5, .75), 10, 8), ball(x + .07 * k, y, z, .062 * k, m, (1, .5, .75), 10, 8), ball(x, y - .01, z, .035 * k, m, u=8, v=6)]
RB = ['red', 'orange', 'yellow', 'green', 'blue', 'lilac']

# 糖果
def wedge(i, n, r):  # 漩渦棒棒糖的一瓣
    a0, a1 = i * TAU / n, (i + 1) * TAU / n; tw = lambda q, a: (q * C_(a + q * 4.5), .68 + q * S(a + q * 4.5))
    return [(0, .68)] + [tw(r * k / 7, a0) for k in range(1, 8)] + [tw(r, a0 + (a1 - a0) * k / 4) for k in range(1, 4)] + [tw(r * k / 7, a1) for k in range(7, 0, -1)]
part('prize_0_0', [plate([wedge(i, 12, .3)], -.05, .05, RB[i // 2] if i % 2 == 0 else 'white') for i in range(12)] + [torus(.3, .03, 'pink', up(.68), 32), tube([(0, 0, 0), (0, 0, .42)], .022, 'white')] + bow(0, -.05, .34, 'yellow', 1.1))
part('prize_0_1', mv([box(0, 0, 0, .52, .28, .28, 'cream', .06), box(0, 0, .09, .5, .296, .05, 'sky', .01), box(0, 0, -.09, .5, .296, .05, 'sky', .01)] + [ball(x, -.14, z, r, 'brown', (1.3, .25, 1), 10, 8) for x, z, r in ((-.12, .01, .035), (.05, -.015, .03), (.15, .02, .025))]
    + both(lambda s: [lathe([(.05, .22), (.07, .27), (.2, .44), (.21, .47), (.05, .42)], 'cream', ry(s * 90), 9), lathe([(.07, .25), (.075, .28)], 'sky', ry(s * 90), 12)]), up(.5) @ ry(14)))
part('prize_0_2', [lathe([(0, 0), (.1, .42), (.11, .45)], 'white', up(0), 16)] + [tube([(.03 * k * C_(k * 1.3 + a), .03 * k * S(k * 1.3 + a) * 1, .1 + .1 * k) for k in range(4)], .012, 'pink', res=0) for a in (0, 2, 4)] + [ball(x, y, z, r, m, u=14, v=10) for x, y, z, r, m in ((0, 0, .68, .24, 'plushpink'), (-.2, 0, .62, .17, 'pinksoft'), (.2, .02, .62, .17, 'lilacsoft'), (-.13, 0, .84, .16, 'lilacsoft'), (.13, 0, .85, .16, 'plushpink'), (0, .12, .8, .18, 'skysoft'), (0, -.02, .5, .16, 'pinksoft'), (.0, .0, .93, .1, 'skysoft'))] + eyes(.7, .08, -.225, .025) + both(lambda s: [ball(s * .14, -.21, .65, .03, 'pink', (1, .4, .7), 8, 6)]))
rj = np.random.default_rng(3); JB = []
while len(JB) < 46:
    a, q, z = rj.random() * TAU, .235 * math.sqrt(rj.random()), .1 + .56 * rj.random(); p = (q * C_(a), q * S(a), z)
    if all((Vector(p) - Vector(o)).length > .085 for o in JB) or rj.random() < .004: JB.append(p)
part('prize_0_3', [ball(*p, .052, RB[i % 6], u=8, v=6) for i, p in enumerate(JB)] + [lathe([(.28, 0), (.3, .03), (.3, .62), (.24, .72), (.24, .76)], 'jar', up(0), 24, True), lathe([(.29, 0), (.29, .03)], 'white', up(0), 24), lathe([(.265, .75), (.265, .87), (.24, .9)], 'gold', up(0), 24), ball(0, 0, .94, .05, 'gold')]
    + [tube([(r * C_(k * math.pi / 10), -.31, .3 + r * S(k * math.pi / 10)) for k in range(11)], .012, m, res=1) for r, m in ((.15, 'red'), (.125, 'yellow'), (.1, 'green'), (.075, 'blue'))])

# 車
def car(z, xs, r, ys=(-.24, .24)): return [w for x in xs for y in ys for w in (lathe([(r, -.05), (r, .05)], 'black', up(z, x, y) @ FACE, 18), lathe([(r * .55, -.06), (r * .55, .06)], 'steel', up(z, x, y) @ FACE, 10))]
part('prize_1_0', [plate([[(-.48, .13), (.48, .13), (.5, .24), (.44, .3), (.2, .34), (-.46, .36), (-.5, .28)]], -.22, .22, 'red', .025), plate([[(-.3, .33), (.2, .33), (.06, .5), (-.2, .5)]], -.17, .17, 'glass', .02), plate([[(-.21, .48), (.07, .48), (.05, .53), (-.19, .53)]], -.17, .17, 'red', .01), plate([[(-.49, .2), (.49, .2), (.49, .235), (-.49, .235)]], -.226, .226, 'white')]
    + car(.13, (-.3, .3), .125, (-.2, .2)) + [lathe([(.075, 0), (.075, .012)], 'yellow', up(.28, .0, -.225) @ FACE, 18), text('5', .12, 'black', up(.28, 0, -.24), .004)] + both(lambda s: [ball(.49, s * .14, .26, .035, 'bulb', u=8, v=6)]) + [box(-.46, 0, .42, .1, .4, .02, 'red', .005), box(-.45, -.13, .385, .02, .02, .06, 'black', 0), box(-.45, .13, .385, .02, .02, .06, 'black', 0)])
part('prize_1_1', [box(-.12, 0, .3, .68, .36, .28, 'red', .025), box(.35, 0, .34, .27, .36, .36, 'red', .04), box(.4, 0, .41, .2, .372, .14, 'glass', .02), box(0, 0, .17, .97, .38, .05, 'white', .01), box(.35, 0, .55, .1, .22, .05, 'wormA', .015)] + car(.12, (-.32, .3), .115, (-.18, .18))
    + [box(x, -.182, .32, .15, .02, .13, 'steel', .008) for x in (-.36, -.18, 0)] + mv([box(0, y, 0, .8, .025, .035, 'steel', .005) for y in (-.09, .09)] + [box(x, 0, 0, .025, .18, .025, 'steel', .005) for x in np.linspace(-.36, .36, 8)], Matrix.Translation((-.1, 0, .6)) @ ry(-9)) + [box(-.3, 0, .47, .14, .2, .08, 'black', .02)] + both(lambda s: [ball(.485, s * .13, .24, .03, 'bulb', u=8, v=6)]))
trk = circ(.17, .11, .11, -math.pi / 2, math.pi / 2) + circ(-.27, .11, .11, math.pi / 2, 3 * math.pi / 2)
part('prize_1_2', [o for s in (-1, 1) for o in [plate([trk], s * .17 - .06, s * .17 + .06, 'black', .01)] + [lathe([(.06, -.07), (.06, .07)], 'steel', up(.11, x, s * .17) @ FACE, 12) for x in (-.27, -.05, .17)]] + [box(-.06, 0, .26, .42, .34, .08, 'darkwood', .015), box(-.2, 0, .4, .3, .34, .2, 'yellow', .03), box(.02, -.06, .5, .2, .2, .36, 'yellow', .02), box(.03, -.06, .54, .204, .204, .2, 'glass', .015)]
    + mv([box(0, 0, 0, .44, .07, .09, 'yellow', .015)], Matrix.Translation((.22, .1, .62)) @ ry(-48)) + mv([box(0, 0, 0, .34, .06, .075, 'yellow', .015)], Matrix.Translation((.42, .1, .62)) @ ry(68)) + [plate([[(.36, .3), (.52, .34), (.5, .42), (.46, .46), (.38, .44)]], .0, .2, 'steel', .01), lathe([(.045, -.06), (.045, .06)], 'steel', up(.78, .36, .1) @ FACE, 10), ball(-.2, 0, .53, .04, 'orange', u=8, v=6)])
part('prize_1_3', [plate([[(-.44, .1), (.3, .1), (.5, .13), (.5, .16), (.2, .24), (.05, .27), (-.05, .24), (-.2, .36), (-.4, .26)]], -.08, .08, 'gold', .02), box(-.1, 0, .17, .36, .34, .13, 'gold', .03)] + car(.13, (-.33,), .13, (-.24, .24)) + car(.11, (.32,), .11, (-.23, .23)) + [box(.46, 0, .09, .1, .52, .025, 'goldpin', .005), box(-.46, 0, .4, .12, .46, .025, 'goldpin', .005), ball(.0, 0, .31, .07, 'eye', u=12, v=8), box(.03, -.03, .31, .07, .09, .025, 'black', .004), tube([(.32, -.22, .11), (.25, 0, .15), (.32, .22, .11)], .012, 'steel'), tube([(-.33, -.22, .13), (-.3, 0, .2), (-.33, .22, .13)], .012, 'steel'), lathe([(.05, 0), (.05, .01)], 'white', up(.2, .2, -.085) @ FACE, 14), text('1', .09, 'black', up(.2, .2, -.1), .003)] + both(lambda s: [box(-.46, s * .22, .34, .12, .015, .14, 'gold', .004)]))

# 玩偶
def plush(m, belly, ears, armup=True):
    L = [ball(0, 0, .3, .27, m, (1, .85, 1.05)), ball(0, -.09, .28, .19, belly, (1, .85, 1.05)), ball(0, -.02, .7, .25, m, (1.08, .95, .95)), ball(0, -.21, .64, .1, belly, (1.15, .8, .8)), ball(0, -.3, .675, .032, 'black', (1.2, .8, .8), 8, 6)] + eyes(.74, .1, -.225) + bow(0, -.23, .47, 'sky' if m == 'plushwhite' else 'red')
    for s in (-1, 1): L += [ball(s * .2, -.16, .08, .11, m, (1, 1.15, .85)), ball(s * .2, -.265, .08, .06, belly, (1, .4, 1), 10, 8), ball(s * .15, -.2, .645, .035, 'pinksoft', (1, .4, .7), 8, 6)]
    L += mv([ball(0, 0, 0, .085, m, (1, 1, 1.7))], Matrix.Translation((-.28, -.06, .36)) @ ry(28)) + mv([ball(0, 0, 0, .085, m, (1, 1, 1.7))], Matrix.Translation((.33, -.06, .46)) @ ry(125 if armup else -28))
    return L + ears
part('prize_2_0', plush('brown', 'tan', both(lambda s: [ball(s * .2, 0, .9, .09, 'brown'), ball(s * .2, -.045, .9, .055, 'tan')])))
part('prize_2_1', plush('plushwhite', 'plushpink', both(lambda s: mv([ball(0, 0, 0, .07, 'plushwhite', (1, .6, 2.5)), ball(0, -.025, 0, .042, 'pinksoft', (1, .5, 2.6))], Matrix.Translation((s * .11, 0, .99)) @ ry(s * 10)))))
part('prize_2_2', [ball(0, 0, .42, .32, 'navy', (.95, .85, 1.25)), ball(0, -.08, .36, .25, 'white', (.95, .85, 1.25)), ball(0, 0, .74, .24, 'navy', (1.05, .95, .9))] + both(lambda s: [ball(s * .085, -.14, .73, .115, 'white', (1, .7, 1)), ball(s * .17, -.1, .05, .1, 'orange', (1, 1.5, .45))]) + eyes(.75, .085, -.222) + [lathe([(.055, 0), (0, .12)], 'orange', up(.68, 0, -.2) @ FACE, 10, True), torus(.25, .05, 'red', up(.575) @ rx(90), 24), box(.13, -.29, .46, .085, .04, .2, 'red', .015)]
    + mv([ball(0, 0, 0, .07, 'navy', (1, 1.2, 2.6))], Matrix.Translation((-.32, 0, .42)) @ ry(18)) + mv([ball(0, 0, 0, .07, 'navy', (1, 1.2, 2.6))], Matrix.Translation((.35, 0, .52)) @ ry(-130)))
part('prize_2_3', plush('plushwhite', 'plushpink', both(lambda s: mv([lathe([(.07, 0), (0, .14)], 'plushwhite', up(0), 10, True), lathe([(.04, -.01), (0, .1)], 'pinksoft', up(0, 0, -.03), 8, True)], Matrix.Translation((s * .15, 0, .87)) @ ry(s * 18)))) + mv([lathe([(.05, 0), (.033, .1), (0, .24)], 'gold', up(0), 10)] + [torus(.045 - .012 * k, .007, 'white', up(.03 + .055 * k) @ rx(90 + 8), 12) for k in range(3)], Matrix.Translation((0, -.06, .9)) @ rx(12))
    + [ball(-.04 * math.copysign(1, k - 2.5) * 0 - .22 - .03 * S(k), .06, .86 - .1 * k, .075, RB[k], u=10, v=8) for k in range(6)] + [ball(-.02 + .05 * k - .12, .02, .93 - .01 * k * k, .06, RB[k + 1], u=10, v=8) for k in range(3)] + [tube([(.18 + .012 * k, .2 + .01 * k, .22), (.33 + .02 * k, .24, .3 - .03 * k), (.44 - .01 * k, .2, .2 - .03 * k), (.46 - .02 * k, .18, .08)], .026, RB[k]) for k in range(6)])

# 機器人
def mech(a, b, c, sh, arms):
    L = [box(0, 0, .5, .36, .24, .3, a, .035), box(0, -.12, .55, .2, .04, .12, c, .015), ball(0, -.14, .55, .05, 'wormA', u=12, v=8), box(0, 0, .33, .24, .18, .08, 'steel', .015), box(0, 0, .31, .3, .2, .05, b, .01), box(0, 0, .77, .2, .19, .18, a, .03), box(0, -.09, .78, .16, .03, .05, 'black', .01), box(0, -.1, .78, .13, .025, .025, 'eye', .005), box(0, -.095, .71, .1, .03, .05, 'steel', .01)]
    L += [plate([[(s * .02, .84), (s * .05, .84), (s * .16, 1.0)]], -.11, -.08, 'goldpin') for s in (-1, 1)] + [box(0, 0, .88, .03, .16, .07, c, .008)]
    for s in (-1, 1): L += [box(s * .27, 0, .6, .2, .24, .15, b, .035), box(s * .27, 0, .685, .21, .25, .025, c, .008), box(s * .1, 0, .22, .12, .14, .16, 'steel', .015), box(s * .11, -.01, .13, .15, .18, .16, a, .025), box(s * .11, -.05, .035, .17, .28, .07, b, .02)]
    return L + [o for s, up_ in zip((-1, 1), arms) for o in ([box(s * .32, 0, .74, .09, .11, .14, 'steel', .015), box(s * .33, 0, .88, .13, .14, .17, a, .025), ball(s * .33, 0, .98, .05, c, u=8, v=6)] if up_ else [box(s * .33, 0, .48, .09, .11, .14, 'steel', .015), box(s * .34, -.02, .36, .13, .15, .17, a, .025), ball(s * .34, -.04, .26, .055, c, u=8, v=6)])] + sh
part('prize_3_0', mech('red', 'darkred', 'goldpin', [plate([[(-.47, .46), (-.25, .46), (-.25, .3), (-.36, .17), (-.47, .3)]], -.2, -.15, 'goldpin', .01), plate([starpts(.07, -.36, .34)], -.215, -.2, 'white'), box(.34, -.17, .27, .035, .2, .035, 'steel', .005), box(.34, -.46, .27, .025, .42, .07, 'wormA', .01), box(.34, -.26, .27, .05, .025, .12, 'goldpin', .005)], (0, 0)))
part('prize_3_1', mech('blue', 'navy', 'sky', both(lambda s: [lathe([(.045, 0), (.045, .16), (.03, .16), (.03, .1)], 'steel', up(.95, s * .33, 0), 12), box(s * .15, .16, .6, .11, .12, .3, 'navy', .02), ball(s * .33, 0, 1.12, .028, 'wormA', u=8, v=6)]), (1, 1)))
body = [(-.5, .3), (-.3, .28), (-.16, .2), (.06, .2), (.14, .34), (.16, .56), (.4, .58), (.42, .66), (.2, .68), (.36, .72), (.44, .76), (.42, .86), (.3, .92), (.12, .9), (.02, .76), (-.08, .58), (-.2, .44)]
part('prize_3_2', [plate([body], -.11, .11, 'green', .03), plate([[(.05, .24), (.13, .36), (.145, .56), (.08, .6), (-.02, .42), (-.06, .26)]], -.125, .125, 'mint', .01), ball(.26, -.11, .83, .035, 'eye', u=10, v=8), ball(.26, .11, .83, .035, 'eye', u=10, v=8), ball(.02, -.13, .44, .045, 'wormA', u=10, v=8)] + [plate([[(x - .05, z - .03), (x + .05, z + .02), (x - .06, z + .1)]], -.02, .02, 'goldpin') for x, z in ((-.01, .78), (-.09, .63), (-.18, .5), (-.3, .41))]
    + [plate([[(x - .016, .672), (x + .016, .672), (x, .635)]], y - .012, y + .012, 'white') for x in np.linspace(.24, .39, 5) for y in (-.09, .09)] + [o for s in (-1, 1) for o in (box(.0, s * .13, .2, .17, .1, .2, 'green', .03), box(.03, s * .14, .06, .24, .13, .1, 'steel', .02), box(.16, s * .13, .5, .16, .05, .05, 'steel', .01), box(.24, s * .13, .48, .05, .06, .08, 'goldpin', .01))])
wing = [(.16, .6), (.5, .92), (.47, .74), (.52, .62), (.42, .54), (.44, .42), (.18, .46)]
part('prize_3_3', mech('white', 'blue', 'goldpin', [plate([[(s * a, b) for a, b in wing]], .1, .14, 'red', .008) for s in (-1, 1)] + [plate([[(s * (.2 + (a - .16) * .7), .56 + (b - .6) * .7) for a, b in wing]], .07, .1, 'goldpin') for s in (-1, 1)] + [plate([starpts(.075, 0, .55)], -.2, -.17, 'goldpin'), plate([starpts(.05, 0, .95)], -.12, -.09, 'eye')] + both(lambda s: [box(s * .11, -.02, .21, .16, .15, .03, 'red' if s < 0 else 'green', .006)]), (1, 1)))

# 煙火：底座火箭筒加上立體火花
def tubebase(m): return [lathe([(.16, 0), (.16, .03), (.07, .05), (.07, .22), (.09, .24), (.09, .27)], m, up(0), 16), torus(.085, .012, 'gold', up(.13) @ rx(90), 16), tube([(0, 0, .25), (0, 0, .4)], .008, 'bulb')]
def rays(dirs, r0, m, m2, droop=0, w=.009): return [o for i, (x, y, z, r) in enumerate(dirs) for o in (tube([(x * r * q, y * r * q, .64 + z * r * q - droop * q ** 3) for q in np.linspace(r0, 1, 5 if droop else 2)], w, m if i % 2 else m2, res=0), ball(x * r, y * r, .64 + z * r - droop, .02, m2 if i % 2 else m, u=6, v=5))]
def sph(n): return [(math.sqrt(1 - z * z) * C_(i * 2.39996), math.sqrt(1 - z * z) * S(i * 2.39996), z) for i in range(n) for z in [1 - 2 * (i + .5) / n]]
part('prize_4_0', tubebase('pink') + rays([(x, y, z, .34) for x, y, z in sph(54)], .45, 'fxpink', 'signglow') + rays([(x, y, z, .15) for x, y, z in sph(16)], .3, 'bulb', 'fxpink'))
part('prize_4_1', tubebase('goldpin') + rays([(C_(a), S(a), .75 + .25 * (k % 2), .32 - .04 * k) for k in range(3) for a in np.linspace(0, TAU, 13)[:12] + k * .26], .12, 'signglow', 'bulb', .3))
ht = [(.34 * .0625 * 16 * S(t) ** 3, .0625 * .34 * (13 * C_(t) - 5 * C_(2 * t) - 2 * C_(3 * t) - C_(4 * t))) for t in np.linspace(0, TAU, 31)[:30]]
part('prize_4_2', tubebase('red') + [o for q, m in ((1, 'fxred'), (.62, 'fxpink')) for x, z in ht for o in (tube([(x * q * .84, 0, .66 + z * q * .84), (x * q, 0, .66 + z * q)], .01, m, res=0), ball(x * q, 0, .66 + z * q, .021, 'bulb' if q == 1 else m, u=6, v=5))])
dg = [(.05 + .36 * C_(t) * (1 - .05 * t), .22 * S(t) * 1.0, .28 + .085 * t) for t in np.linspace(0, 7.2, 46)]
part('prize_4_3', tubebase('navy') + [ball(*p, .032 + .04 * S(min(1, i / 30) * 1.6), 'fxred' if i % 3 else 'signglow', u=8, v=6) for i, p in enumerate(dg)] + [lathe([(.022, 0), (0, .07)], 'signglow', Matrix.Translation(Vector(p) + Vector((0, 0, .05))), 5) for p in dg[6::3]]
    + mv([ball(0, 0, 0, .1, 'fxred', (1.25, .9, .85)), ball(.11, 0, -.02, .07, 'signglow', (1.3, .9, .6)), ball(.06, -.07, .05, .024, 'bulb', u=8, v=6), ball(.06, .07, .05, .024, 'bulb', u=8, v=6)] + both(lambda s: [tube([(-.03, s * .05, .07), (-.1, s * .08, .15), (-.18, s * .08, .17)], .012, 'signglow'), tube([(.17, s * .05, -.01), (.26, s * .1, .03), (.3, s * .1, -.05)], .007, 'bulb')]), Matrix.Translation(Vector(dg[-1]) + Vector((.04, -.02, .04))) @ rz(-35)))

# 傳說
pin = [[(-.3, .1), (.3, .1), (.3, .86)] + circ(.16, .86, .14, 0, math.pi / 2, 6) + circ(-.16, .86, .14, math.pi / 2, math.pi, 6)]
part('prize_5_0', mv([plate(pin, -.06, .08, 'gold', .015), plate([[(-.25, .2), (.25, .2), (.25, .8)] + circ(.14, .8, .11, 0, math.pi / 2, 6) + circ(-.14, .8, .11, math.pi / 2, math.pi, 6)], -.07, -.05, 'cream'), box(0, -.07, .15, .5, .03, .05, 'black', .005)] + [ball(-.2 + .08 * j + (.04 if r % 2 else 0), -.085, .36 + .075 * r, .013, 'goldpin', u=6, v=5) for r in range(6) for j in range(6 - r % 2)] + [box(-.2 + .08 * j, -.085, .25, .01, .03, .09, 'gold', 0) for j in range(6)] + [ball(-.2 + .08 * j, -.09, .15, .018, 'lampon' if j % 2 else 'lampoff', u=8, v=6) for j in range(6)] + [ball(.06, -.11, .55, .035, 'marble'), ball(.215, -.1, .24, .03, 'eye'), box(0, 0, .04, .56, .3, .08, 'darkred', .02)] + [plate([starpts(.07, 0, .88)], -.085, -.06, 'eye')], rx(-4)))
part('prize_5_1', mv([lathe([(0, .88), (.06, .78), (.13, .6), (.15, .42), (.13, .24), (.09, .16)], 'white', up(0), 24, True), lathe([(0, .885), (.062, .78), (.108, .68)], 'red', up(0), 24, True), lathe([(.145, .36), (.147, .33)], 'red', up(0), 24), lathe([(.07, .17), (.1, .1)], 'steel', up(0), 18), lathe([(.07, .1), (.05, .03), (0, -.1)], 'fxred', up(0), 12, True), lathe([(.045, .1), (.025, .04), (0, -.03)], 'signglow', up(0), 10, True), torus(.06, .014, 'gold', up(.5, 0, -.14), 18), lathe([(.055, 0), (.045, .015), (0, .02)], 'glass', up(.5, 0, -.13) @ FACE, 18)]
    + [o for k in range(4) for o in mv([plate([[(.1, .34), (.26, .16), (.26, .04), (.1, .17)]], -.014, .014, 'red', .004)], rz(45 + 90 * k))], Matrix.Translation((.0, 0, .12)) @ ry(14)) + [ball(-.33, .05, .8, .085, 'lilac', u=14, v=10), torus(.13, .01, 'goldpin', up(.8, -.33, .05) @ rx(70) @ ry(20), 24), ball(.4, -.03, .5, .045, 'sky', u=10, v=8), ball(0, 0, .03, .09, 'white', (1.5, 1.2, .5)), ball(-.14, 0, .03, .07, 'white', (1.3, 1.2, .5)), ball(.14, .02, .03, .07, 'white', (1.3, 1.2, .5))])
def feather(a, l, w, m, y=0): return mv([plate([[(0, -w * .4), (l * .5, -w), (l, 0), (l * .5, w), (0, w * .4)]], y - .008, y + .008, m, .002)], ry(-a))
FX = []
for s in (-1, 1):
    for k in range(7): FX += mv(feather(68 - 17 * k, .46 - .035 * k, .05, ('fxred', 'orange', 'signglow')[k % 3], .004 * k), (Matrix.Diagonal((s, 1, 1, 1)) @ Matrix.Translation((.07, .02, .55))))
    for k in range(3): FX += mv(feather(-62 - 10 * k, .44 - .06 * k, .035, ('signglow', 'fxred', 'orange')[k], .02), Matrix.Diagonal((s, 1, 1, 1)) @ Matrix.Translation((.01, .03, .4)))
part('prize_5_2', FX + [ball(0, 0, .5, .11, 'orange', (.9, .9, 1.5)), ball(0, -.05, .47, .075, 'signglow', (.9, .8, 1.4)), ball(0, -.03, .73, .075, 'orange'), lathe([(.025, 0), (0, .08)], 'goldpin', up(.72, 0, -.09) @ FACE, 8)] + eyes(.75, .032, -.09, .013) + [o for a in (-25, 0, 25) for o in mv(feather(90 + a, .16, .02, 'fxred'), up(.79))] + [lathe([(.16, 0), (.16, .03), (.05, .06), (.03, .2)], 'darkred', up(0), 20)])
cz = [(.3 * C_(a), .3 * S(a)) for a in np.linspace(0, TAU, 9)[:8] + math.pi / 8]
CR = [lathe([(.3, .22), (.32, .24), (.32, .32), (.3, .34), (.27, .34), (.27, .22)], 'gold', up(0), 32)] + [o for k in range(8) for a in [k * 45] for o in mv([plate([[(-.115, .32), (.115, .32), (0, .62 if k % 2 == 0 else .52)]], -.012, .012, 'gold', .004)], rz(a) @ Matrix.Translation((0, -.3, 0)))]
for k in range(8): a = k * TAU / 8 - TAU / 4; CR += [ball(.31 * C_(a), .31 * S(a), .65 if k % 2 == 0 else .55, .038, ('fxred', 'wormA', 'signglow', 'green')[k // 2 if k % 2 == 0 else (k // 2 + 1) % 4], u=10, v=8), ball(.325 * C_(a), .325 * S(a), .28, .03, ('eye', 'wormA')[k % 2], u=8, v=6)]
part('prize_5_3', mv(CR, up(.06)) + [ball(0, 0, .34, .25, 'lilac', (1, 1, .9), 18, 12), lathe([(.3, 0), (.34, .03), (.34, .09), (.27, .14)], 'darkred', up(0), 28), torus(.335, .012, 'gold', up(.06) @ rx(90), 28)] + [ball(.46 * C_(a), .46 * S(a), .42 + .1 * S(a + 1), .012 + .012 * (i % 3), ('bulb', 'wormA', 'fxpink')[i % 3], u=6, v=5) for i, a in enumerate(np.linspace(0, TAU, 23)[:22])])

# 太高的縮進櫃格
for n, o in PARTS.items():
    if n.startswith('prize_'):
        k = min(1, 1.04 / max(v.co.z for v in o.data.vertices), .56 / max(abs(v.co.x) for v in o.data.vertices)); o.data.transform(Matrix.Scale(k, 4))

# 禮物盒（盒蓋分開，中心在盒口）
part('gift_box', [box(0, 0, .32, .9, .9, .64, 'red', .02), box(0, 0, .32, .2, .92, .645, 'goldpin', .005), box(0, 0, .32, .92, .2, .645, 'goldpin', .005)])
part('gift_lid', [box(0, 0, .09, 1, 1, .18, 'red', .02), box(0, 0, .09, .2, 1.02, .186, 'goldpin', .005), box(0, 0, .09, 1.02, .2, .186, 'goldpin', .005)] + both(lambda s: mv([torus(.13, .035, 'goldpin', Matrix.Diagonal((1.25, 1, .8, 1)), 20)], Matrix.Translation((s * .16, 0, .27)) @ ry(s * -25))) + [ball(0, 0, .22, .07, 'goldpin')])
# 展示櫃：6 層 4 格。Unity 依 CASE_* 擺放獎品，和 Collection.cs 一致
CW, CH_ = 1.2, 1.5
W2, H6 = CW * 2, CH_ * 6
SC = [box(0, .42, H6 / 2, W2 * 2 + .3, .08, H6 + .3, 'casewood', .01)] + both(lambda s: [box(s * (W2 + .12), 0, H6 / 2, .16, .9, H6 + .34, 'darkred', .03), tube([(s * (W2 + .12), -.46, -.1), (s * (W2 + .12), -.46, H6 + .1)], .022, 'gold'), lathe([(.09, -.05), (.09, .1), (0, .2)], 'gold', up(H6 + .14, s * (W2 + .12), 0), 12, True)])
for r in range(6): z = r * CH_; SC += [box(0, 0, z - .03, W2 * 2 + .1, .86, .06, 'darkwood', .008), box(0, -.42, z - .16, W2 * 2 + .1, .05, .36, 'casefront', .01), tube([(-W2 - .03, -.45, z + .02), (W2 + .03, -.45, z + .02)], .014, 'gold')]
SC += [box(0, 0, H6 + .04, W2 * 2 + .5, .98, .12, 'darkred', .03), plate([[(-1.5, H6 + .1), (1.5, H6 + .1), (1.3, H6 + .72)] + circ(0, H6 + .55, 1.3, .13, math.pi - .13, 12)[:0] + [(-1.3, H6 + .72)]], -.44, -.3, 'darkred', .03)] + [ball(-W2 + .2 * i, -.46, H6 + .1, .035, 'bulb', u=8, v=6) for i in range(25) if abs(-W2 + .2 * i) > 1.55]
part('showcase', SC)
for i, s in enumerate(('收藏櫃', '收藏柜', 'Prize Cabinet', '景品棚', '수집장')): sign('case_%d' % i, s, i == 2, .44, 2.3, .42, 0, -.47, H6 + .41, .03, .008)
