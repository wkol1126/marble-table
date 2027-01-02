// 背景人群的剪影圖。需要 Playwright。用法：node unity/build_crowd.js
// 輸出 Resources/crowd.png：2048×1024，每格 128×204，16 欄 5 列；每人佔 8 格：0–5 是走半步（左右腳對稱，可循環），6、7 是站著
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
function draw() {
  const W = 128, H = 204, U = 186, K = 4, out = document.createElement('canvas'); out.width = 2048; out.height = 1024; const O = out.getContext('2d'); let c;
  const line = (p, w) => { c.lineWidth = w; c.beginPath(); p.forEach((q, i) => i ? c.lineTo(q[0], q[1]) : c.moveTo(q[0], q[1])); c.stroke(); };
  const disc = (x, y, r, ry) => { c.beginPath(); c.ellipse(x, y, r, ry || r, 0, 0, 7); c.fill(); };
  const poly = p => { c.beginPath(); p.forEach((q, i) => i ? c.lineTo(q[0], q[1]) : c.moveTo(q[0], q[1])); c.closePath(); c.fill(); c.lineWidth = .022; c.stroke(); };
  // 圓滑的封閉輪廓：p 是控制點
  const blob = p => { const m = (a, b) => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2], n = p.length; c.beginPath(); c.moveTo(...m(p[n - 1], p[0])); p.forEach((q, i) => c.quadraticCurveTo(...q, ...m(q, p[(i + 1) % n]))); c.closePath(); c.fill(); c.lineWidth = .02; c.stroke(); };
  // 單位是身高，腳在 y=0，往上為正，面向 +x
  function person(f, o = {}) {
    const walk = f < 6, p = walk ? f / 6 * Math.PI : 0, s = o.s || 1, fat = o.fat || 1; c.save(); c.translate(o.x || 0, 0); c.scale(s, s);
    const legs = [0, Math.PI].map((q, i) => { if (!walk) { const t = (i ? -.1 : .07) * (f == 7 ? .6 : 1); return { t, b: 0 }; } return { t: .31 * Math.cos(p + q), b: .7 * Math.max(0, -Math.sin(p + q)) }; });
    const drop = Math.max(...legs.map(l => .245 * Math.cos(l.t) + .235 * Math.cos(l.t - l.b))), hip = drop + .02, lean = walk ? .025 : f == 7 ? .012 : 0, hx = 0, sx = lean, sh = hip + .31;
    for (const l of legs) { const k = [hx + .245 * Math.sin(l.t), hip - .245 * Math.cos(l.t)], a = [k[0] + .235 * Math.sin(l.t - l.b), k[1] - .235 * Math.cos(l.t - l.b)], r = -(l.t - l.b) * .5; line([[hx, hip], k], .082 * fat); line([k, a], .058 * fat); line([a, [a[0] + .065 * Math.cos(r), a[1] - .006 - .05 * Math.sin(r)]], .036); }
    if (o.dress) blob([[sx - .05, sh - .06], [sx + .05, sh - .06], [sx + .06, sh - .2], [hx + .12, hip - .06], [hx + .165 + .015 * Math.cos(p * 2), hip - .2], [hx + .05, hip - .2], [hx - .05, hip - .2], [hx - .165 - .015 * Math.cos(p * 2), hip - .2], [hx - .12, hip - .06], [sx - .06, sh - .2]]);
    blob([[sx - .03, sh + .05], [sx + .035, sh + .05], [sx + .085 * fat, sh - .005], [sx + .102 * fat, sh - .09], [sx + .08 * fat, sh - .2], [hx + .092 * fat, hip - .02], [hx + .06 * fat, hip - .07], [hx - .065 * fat, hip - .07], [hx - .1 * fat, hip - .02], [sx - .088 * fat, sh - .19], [sx - .112 * fat, sh - .09], [sx - .088 * fat, sh - .005]]);
    line([[sx, sh - .02], [sx + .012, sh + .05]], .06); const hy = sh + .1, x = sx + .018; disc(x, hy, .057, .068); disc(x + .05, hy - .012, .016);
    if (o.hair == 'tail') { disc(x - .012, hy + .014, .064, .066); line([[x - .06, hy + .03], [x - .11, hy - .01], [x - .1 - (walk ? .02 * Math.cos(p * 2) : 0), hy - .09]], .032); }
    if (o.hair == 'long') { disc(x - .014, hy + .012, .066, .068); blob([[x - .09, hy + .05], [x + .02, hy + .04], [x + .0, hy - .17], [x - .1, hy - .18]]); }
    if (o.hair == 'bun') { disc(x - .01, hy + .014, .062, .065); disc(x - .045, hy + .078, .033); }
    if (o.hair == 'short') disc(x - .01, hy + .02, .062, .06);
    if (o.cap) { disc(x - .004, hy + .03, .062, .05); line([[x + .02, hy + .022], [x + .1, hy + .012]], .018); }
    if (o.hat) { line([[x - .085, hy + .018], [x + .09, hy + .018]], .02); poly([[x - .055, hy + .02], [x + .055, hy + .02], [x + .042, hy + .082], [x - .042, hy + .082]]); }
    if (o.pack) blob([[sx - .03, sh + .01], [sx - .15, sh + .005], [sx - .175, sh - .12], [sx - .165, sh - .25], [sx - .03, sh - .25]]);
    const arm = (e, h) => { line([[sx, sh - .035], e], .05 * fat); line([e, h], .04 * fat); disc(h[0], h[1], .022); }, sw = q => { const t = walk ? -.36 * Math.cos(p + q) : (q ? -.06 : .08), e = [sx + .15 * Math.sin(t), sh - .035 - .15 * Math.cos(t)], b = t + (walk ? .35 : .15); return [e, [e[0] + .14 * Math.sin(b), e[1] - .14 * Math.cos(b)]]; };
    const bob = walk ? 0 : f == 7 ? .014 : 0; arm(...(o.back || sw(Math.PI)));
    if (o.hold == 'food') { const h = [sx + .125, sh + .03 + bob * 2]; arm([sx + .1, sh - .14], h); line([h, [h[0] + .015, h[1] + .1]], .012); for (const k of [.04, .07, .1]) disc(h[0] + .01, h[1] + k, .021); }
    else if (o.hold == 'phone') { const h = [sx + .19, sh + .07 + bob]; arm([sx + .12, sh - .1], h); c.save(); c.translate(h[0] + .01, h[1] + .035); c.rotate(-.15); c.fillRect(-.012, -.045, .022, .09); c.restore(); }
    else if (o.hold == 'bag') { const a = sw(0), h = a[1]; arm(...a); line([h, [h[0], h[1] - .05]], .01); poly([[h[0] - .05, h[1] - .05], [h[0] + .05, h[1] - .05], [h[0] + .058, h[1] - .17], [h[0] - .058, h[1] - .17]]); }
    else if (o.hold == 'balloon') { const h = [sx + .1, sh - .02]; arm([sx + .1, sh - .13], h); const bx = h[0] + .02 + .03 * (f == 7), by = h[1] + .52; line([h, [h[0] + .03, h[1] + .2], [bx, by - .15]], .009); disc(bx, by, .125, .15); poly([[bx - .02, by - .165], [bx + .02, by - .165], [bx, by - .14]]); }
    else arm(...(o.front || sw(0))); c.restore(); return { sx: sx * s, sh: sh * s, hy: hy * s };
  }
  const P = [
    f => person(f, { cap: 1, fat: 1.08 }), f => person(f, { s: .94, dress: 1, hair: 'tail', hold: 'bag' }), f => person(f, { hair: 'short', pack: 1 }),
    f => { person(f, { x: -.09, s: .96, hair: 'bun', front: [[.09, .66], [.15, .53]] }); person(f, { x: .17, s: .56, hair: 'short', back: [[-.06, .88], [-.12, .96]] }); },
    f => { c.scale(.86, .86); person(f, { fat: 1.12, hair: 'short', front: [[.13, .83], [.09, .93]] }); const y = .5 + .29 + (f < 6 ? .01 * Math.cos(f / 3 * Math.PI) : .006 * (f - 6)); line([[-.03, y + .06], [.07, y + .04], [.1, y - .1]], .05); blob([[-.085, y + .03], [.045, y + .03], [.045, y + .22], [-.075, y + .22]]); line([[-.01, y + .19], [.07, y + .13]], .035); disc(-.008, y + .285, .056, .06); disc(-.018, y + .3, .057, .05); },
    f => { c.scale(.62, .62); person(f, { hair: 'bun', dress: 1, hold: 'balloon' }); }, f => person(f, { s: .95, hair: 'long', hold: 'food' }), f => person(f, { s: .98, hair: 'short', hold: 'phone', fat: .96 }),
    f => { person(f, { x: -.1, s: 1, hair: 'short' }); person(f, { x: .1, s: .92, hair: 'long', dress: 1, back: [[-.07, .66], [-.12, .7]] }); }, f => person(f, { s: .9, hat: 1, fat: 1.25, hold: 'bag' })];
  const mk = (w, h) => { const a = document.createElement('canvas'); a.width = w; a.height = h; return a; };
  for (let i = 0; i < 10; i++) for (let f = 0; f < 8; f++) {
    const a = mk(W * K, H * K); c = a.getContext('2d'); c.lineCap = c.lineJoin = 'round'; c.fillStyle = c.strokeStyle = '#fff'; c.setTransform(U * K, 0, 0, -U * K, W * K / 2, (H - 6) * K); P[i](f); c.setTransform(1, 0, 0, 1, 0, 0);
    // 身體是深灰，上緣留一道燈光照到的暖色
    c.globalCompositeOperation = 'source-in'; c.fillStyle = '#4c4a50'; c.fillRect(0, 0, W * K, H * K);
    const r = mk(W * K, H * K), q = r.getContext('2d'); q.drawImage(a, 0, 0); q.globalCompositeOperation = 'destination-out'; q.drawImage(a, 0, 2.2 * K); q.globalCompositeOperation = 'source-in'; q.fillStyle = '#ffd9a0'; q.fillRect(0, 0, W * K, H * K);
    c.globalCompositeOperation = 'source-atop'; c.filter = `blur(${.7 * K}px)`; c.drawImage(r, 0, 0); c.filter = 'none';
    O.imageSmoothingQuality = 'high'; O.filter = 'blur(.8px)'; O.drawImage(a, (i * 8 + f) % 16 * W, Math.floor((i * 8 + f) / 16) * H, W, H);
  }
  return out.toDataURL();
}
(async () => { const b = await chromium.launch(), p = await b.newPage(), url = await p.evaluate(draw); fs.writeFileSync(path.join(__dirname, 'Assets/Resources/crowd.png'), Buffer.from(url.split(',')[1], 'base64')); await b.close(); })();
