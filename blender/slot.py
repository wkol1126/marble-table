# 吃角子老虎機。由 build_models.py 執行。原點在中間窗口的中心，面向 -Y，寬約 4.4、高約 4.1
# 轉輪的圖案順序和網頁版 sym() 相同：7、櫻桃、鈴鐺、星星、鑽石、彈珠
def rr(l, r, b, t, q, n=6): return circ(r - q, t - q, q, 0, math.pi / 2, n) + circ(l + q, t - q, q, math.pi / 2, math.pi, n) + circ(l + q, b + q, q, math.pi, 1.5 * math.pi, n) + circ(r - q, b + q, q, 1.5 * math.pi, TAU, n)
def rim(l, r, b, t, q, w, m, y): return tube([(x, y, z) for x, z in rr(l, r, b, t, q)], w, m, True)
def grow(p, k): return [(x * k, z * k) for x, z in p]
WX = (-1.14, 0, 1.14); WIN = lambda x: rr(x - .5, x + .5, -.66, .66, .1)
part('slot_body', [plate([rr(-1.95, 1.95, -2.05, 1.02, .22)] + [WIN(x) for x in WX], -.3, -.14, 'enamel', .025), plate([rr(-1.95, 1.95, -2.05, 1.02, .22), rr(-1.8, 1.8, -.9, .9, .1)], -.16, 1.55, 'enamel', .02), box(0, 1.56, 0, 3.7, .06, 1.9, 'black', 0), rim(-1.9, 1.9, -2.0, .97, .2, .045, 'gold', -.31)]
    + [rim(x - .52, x + .52, -.68, .68, .12, .042, 'gold', -.32) for x in WX] + [rim(x - .47, x + .47, -.63, .63, .08, .016, 'steel', -.33) for x in WX]
    + [plate([rr(x - .5, x + .5, a, b, .02)], -.318, -.314, 'shade') for x in WX for a, b in ((.3, .66), (.44, .66), (.56, .66), (-.66, -.36), (-.66, -.48), (-.66, -.58))] + [plate([[(x - .34, .64), (x - .02, .64), (x - .24, -.64), (x - .46, -.64), (x - .46, -.2)]], -.326, -.322, 'shine') for x in WX]
    + both(lambda s: [plate([[(s * 1.86, .13), (s * 1.86, -.13), (s * 1.69, 0)]], -.36, -.3, 'lampon', .008), lathe([(.07, 0), (.07, .05), (.045, .07), (0, .075)], 'steel', at(s * 1.72, -1.84, -.3) @ FACE, 16), plate([starpts(.17, s * .57, -.98)], -.35, -.3, 'gold', .012), box(s * 1.25, .4, -2.1, .7, 1.5, .1, 'black', .03)])
    # 招牌
    + [plate([rr(-1.78, 1.78, 1.04, 1.98, .2)], -.3, .7, 'enamel', .03), plate([rr(-1.66, 1.66, 1.13, 1.89, .14)], -.34, -.29, 'black', .01), rim(-1.72, 1.72, 1.08, 1.94, .18, .04, 'gold', -.32)]
    # 出珠口與托盤
    + [plate([rr(-.62, .62, -1.6, -1.27, .1)], -.325, -.29, 'void', .005), rim(-.64, .64, -1.62, -1.25, .11, .03, 'gold', -.33), box(0, -.64, -1.92, 3.1, .72, .07, 'steel', .02), box(0, -1.0, -1.83, 3.1, .07, .24, 'steel', .025)] + both(lambda s: [box(s * 1.53, -.64, -1.83, .07, .76, .24, 'steel', .025)]))
part('slot_title_0', [text('LUCKY SLOT', .6, 'signglow', at(0, 1.51, -.37), .03, .006)]); part('slot_title_1', [text('JACKPOT!', .66, 'markglow', at(0, 1.51, -.37), .03, .006)])
part('slot_bulb_on', [lathe([(.06, 0), (.055, .035), (.03, .055), (0, .06)], 'bulb', FACE, 14, True), lathe([(.072, -.01), (.072, .012)], 'gold', FACE, 14)]); part('slot_bulb_off', [lathe([(.06, 0), (.055, .035), (.03, .055), (0, .06)], 'bulboff', FACE, 14, True), lathe([(.072, -.01), (.072, .012)], 'gold', FACE, 14)])
part('slot_button', [lathe([(.15, -.02), (.15, .05), (.12, .09), (0, .1)], 'symred', FACE, 24, True)]); part('slot_ring', [torus(.19, .035, 'gold', Matrix(), 28), lathe([(.18, -.01), (.18, .01)], 'black', FACE, 24)])
part('slot_mark', [rim(-.54, .54, -.7, .7, .13, .034, 'markglow', -.36)])
part('slot_lever', [lathe([(.13, -.12), (.13, .14)], 'gold', ry(90), 20), tube([(.06, 0, 0), (.1, -.02, .5), (.1, -.02, 1.02)], .055, 'steel', res=4), ball(.1, -.02, 1.12, .17, 'symred', u=20, v=14), torus(.06, .03, 'gold', up(.96, .1, -.02) @ rx(90), 16)]); part('slot_hub', [lathe([(.2, -.08), (.2, .03), (.16, .06)], 'steel', ry(90), 24)])
part('slot_coin', [lathe([(.1, -.014), (.11, -.008), (.11, .008), (.1, .014)], 'gold', FACE, 20), plate([starpts(.055)], -.02, .02, 'goldpin')])
part('slot_rays', [plate([[(0, 0), (7 * math.cos(a - .17), 7 * S(a - .17)), (7 * math.cos(a + .17), 7 * S(a + .17))]], 0, .002, 'rayA' if i % 2 else 'rayB') for i, a in enumerate(np.linspace(0, TAU, 18, False))])

# 轉輪：軸沿 X，半徑 0.78；第 k 個圖案在正面往上轉 k × 60 度的地方
DR = .78
def sym(k):
    f = lambda p, y, h, m, b=.01: plate([p], -DR - y - h, -DR - y, m, b); ink = lambda p, s=1.13: plate([grow(p, s)], -DR - .02, -DR + .13, 'symink', .006); r = .4
    if k == 0: p = [(-.72, .85), (.75, .85), (.75, .5), (.12, -.9), (-.42, -.9), (.1, .38), (-.42, .38), (-.42, .18), (-.72, .18)]; p = [(x * r, z * r) for x, z in p]; return [ink(p, 1.15), f(p, .02, .05, 'symred', .014)]
    if k == 1: return [o for x, z in ((-.17, -.15), (.18, -.19)) for o in (ball(x, -DR, z, .19, 'symink', (1, .2, 1)), ball(x, -DR - .03, z, .168, 'symred', (1, .45, 1), 20, 12), ball(x - .055, -DR - .1, z + .07, .032, 'white', (1, .4, 1), 8, 6))] + [tube([(x, -DR - .03, z + .15), (x * .7 + .04, -DR - .03, .12), (.12, -DR - .03, .34)], .024, 'symgreen') for x, z in ((-.17, -.15), (.18, -.19))] + [ball(-.02, -DR - .03, .3, .15, 'symgreen', (1, .25, .5), 14, 8)]
    if k == 2: q = [(.0, .36), (.11, .33), (.18, .24), (.21, .08), (.24, -.08), (.33, -.2), (.33, -.24)]; p = [(-x, z) for x, z in q[::-1]] + q[1:]; return [ink(p), f(p, .02, .06, 'symgold', .02), ball(0, -DR - .02, -.28, .085, 'symink', (1, .5, 1)), ball(0, -DR - .05, -.28, .07, 'symgold', (1, .6, 1)), box(0, -DR - .085, -.14, .5, .02, .035, 'symink', .004), ball(-.09, -DR - .08, .13, .035, 'white', (.7, .3, 1.9), 8, 6)]
    if k == 3: p = starpts(.39); return [ink(p), f(p, .02, .06, 'symgold', .02), f(starpts(.2), .08, .015, 'symlight', .004)]
    if k == 4: p = [(-.21, .27), (.21, .27), (.38, .06), (0, -.35), (-.38, .06)]; return [ink(p), f(p, .02, .035, 'symblue', .008), f([(-.13, .24), (.13, .24), (.17, .07), (-.17, .07)], .05, .03, 'symlight', .008), f([(-.15, .03), (.15, .03), (0, -.28)], .05, .025, 'symsky', .008)]
    return [ball(0, -DR, 0, .37, 'symink', (1, .2, 1), 28, 12), ball(0, -DR - .01, 0, .335, 'symteal', (1, .32, 1), 28, 14), tube([(x, -DR - .125 + .35 * (x * x + z * z), z) for x, z in ((-.2, -.16), (-.1, -.12), (0, -.02), (.1, .1), (.22, .14))], .05, 'symgold'), ball(-.13, -DR - .07, .15, .05, 'white', (1.3, .4, .8), 10, 6)]
part('slot_reel', [lathe([(DR - .03, -.5), (DR, -.47), (DR, .47), (DR - .03, .5)], 'reel', ry(90), 60, True)] + both(lambda s: [lathe([(DR + .012, -.018), (DR + .012, .018)], 'symred', at(s * .455, 0) @ ry(90), 60)])
    + [o for k in range(6) for o in mv(sym(k), rx(-60 * k))] + [o for k in range(6) for o in mv([box(0, -DR, 0, .7, .012, .012, 'gold', 0)], rx(-60 * k - 30))])
