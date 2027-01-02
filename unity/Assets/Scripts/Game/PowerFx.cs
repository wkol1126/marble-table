using System;
using System.Collections.Generic;
using Marble.Core;
using UnityEngine;

namespace Marble.View
{
    /// <summary>每格重畫的線條與色塊，全部面向鏡頭。先加的在下面。</summary>
    public sealed class Ink
    {
        public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<int> I = new List<int>();
        public void Clear() { V.Clear(); C.Clear(); I.Clear(); }
        int Add(Vector3 p, Color c) { V.Add(p); C.Add(c); return V.Count - 1; }
        void Tri(int a, int b, int c) { I.Add(a); I.Add(b); I.Add(c); }
        /// <summary>沿著 p 的帶子；w 是半寬，c 是顏色。</summary>
        public void Strip(IList<Vector3> p, Func<int, float> w, Func<int, Color> c)
        {
            var side = Vector3.right; for (int i = 0; i < p.Count; i++)
            {
                var d = p[Math.Min(p.Count - 1, i + 1)] - p[Math.Max(0, i - 1)]; var s = new Vector3(d.y, -d.x, 0); if (s.sqrMagnitude > 1e-10f) side = s.normalized;
                var q = side * w(i); var k = c(i); int a = Add(p[i] - q, k); Add(p[i] + q, k); if (i > 0) { Tri(a - 2, a - 1, a); Tri(a - 1, a + 1, a); }
            }
        }
        public void Line(Vector3 a, Vector3 b, float w, Color c) { Strip(new[] { a, b }, i => w, i => c); }
        /// <summary>弧線，角度單位是弧度；c2 是尾端的顏色。</summary>
        public void Arc(Vector3 o, float r, float w, float a0, float a1, Color c, Color c2)
        {
            int n = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(a1 - a0) * 6)); for (int i = 0; i <= n; i++) { float a = a0 + (a1 - a0) * i / n; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var k = Color.Lerp(c, c2, (float)i / n); int q = Add(o + d * (r - w), k); Add(o + d * (r + w), k); if (i > 0) { Tri(q - 2, q - 1, q); Tri(q - 1, q + 1, q); } }
        }
        public void Ring(Vector3 o, float r, float w, Color c) { Arc(o, r, w, 0, 2 * Mathf.PI, c, c); }
        /// <summary>圓或扇形，由中心的顏色漸變到邊緣。</summary>
        public void Fan(Vector3 o, float r, float a0, float a1, Color mid, Color edge0, Color edge1)
        {
            int m = Add(o, mid), n = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(a1 - a0) * 4)); for (int i = 0; i <= n; i++) { float a = a0 + (a1 - a0) * i / n; int q = Add(o + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * r, Color.Lerp(edge0, edge1, (float)i / n)); if (i > 0) Tri(m, q - 1, q); }
        }
        public void Disc(Vector3 o, float r, Color mid, Color edge) { Fan(o, r, 0, 2 * Mathf.PI, mid, edge, edge); }
    }

    /// <summary>三種強化珠的特效：分身珠的環繞光點與拖尾、導航珠的雷達與鎖定線、迴旋珠的螺旋氣流。規則不受影響。</summary>
    public sealed class PowerFx
    {
        static readonly Color Violet = new Color(.64f, .36f, 1), Lilac = new Color(.93f, .84f, 1), Green = new Color(0, .5f, .36f), Mint = new Color(.25f, 1, .7f), Ember = new Color(.76f, .2f, 0), Flame = new Color(1, .5f, .1f), Yellow = new Color(1, .84f, .25f);
        /// <summary>depth 會被立體物件擋住，top 永遠畫在最上面。</summary>
        public readonly Ink Depth = new Ink(), Top = new Ink();
        struct Spot { public Vector3 P, N; public float S; }
        readonly List<Spot> spots = new List<Spot>(); readonly List<Vector3> pts = new List<Vector3>();

        static Color A(Color c, float a) { c.a *= a; return c; }
        static Vector3 P(Ball b, int i, float h) { return new Vector3((float)b.Path[2 * i] * Art.K, -(float)b.Path[2 * i + 1] * Art.K, -h); }
        static int Index(Ball b, double t) { return Mathf.Clamp((int)((t - b.T0) * 1000), 0, b.Path.Count / 2 - 1); }

        /// <summary>球心離檯面的高度，跳起來時比較高。</summary>
        public static float Height(Ball b, double t) { float h = (float)b.R * Art.K; foreach (double j in b.Jumps) if (t >= j && t < j + Board.JTIME) h += Mathf.Sin((float)((t - j) / Board.JTIME) * Mathf.PI) * .75f; return h; }

        /// <summary>t 是動畫時間。idle 是停在彈簧上的那顆；comet 是集滿外觀的拖尾顏色，沒有就是 null。</summary>
        public void Draw(Game g, float t, Vector3 idle, Color[] comet)
        {
            Depth.Clear(); Top.Clear(); float r = (float)Board.R * Art.K;
            if (g.Shot == null) { if (g.Phase == Phase.Ready && g.Sel != Power.None) Aura(g.Sel, idle, r, t); return; }
            double now = g.Time; foreach (var b in g.Shot.Balls)
            {
                if (now < b.T0) continue; if (b.Pw == Power.Drill) Swirl(b, now, t, g.Phase == Phase.Fly); if (now >= b.T1) continue;
                if (!double.IsNaN(b.Sunk) && now > b.Sunk) continue; bool child = g.Fired == Power.Clone && b.T0 > 0, fly = g.Phase == Phase.Fly;
                if (child && fly) Tail(b, now, Violet, Lilac); else if (b.Pw == Power.None && fly && comet != null && now < b.GoldAt) Tail(b, now, comet[0], comet[1]);
                if (b.Pw == Power.None || !double.IsNaN(b.Fin) && now >= b.Fin || g.Phase != Phase.Fly) continue;
                var p = P(b, Index(b, now), Height(b, now)); if (b.Pw == Power.Navi && g.Lock != null) Radar(p, g.Lock, now, r, t); Aura(b.Pw, p, r, t);
            }
            // 分裂的瞬間：兩圈光環往外擴
            foreach (var e in g.Shot.Events) if (e.K == Ev.Clone && now >= e.T && now < e.T + .5) for (int i = 0; i < 2; i++) { float f = Mathf.Clamp01((float)(now - e.T) / .5f - i * .15f); if (f > 0) { var o = Art.P(e.X, e.Y, .2f); float q = r + (1 - (1 - f) * (1 - f)) * .75f; Top.Ring(o, q, .035f * (1 - f) + .006f, A(Violet, 1 - f)); Top.Ring(o, q, .012f * (1 - f) + .002f, A(Color.white, 1 - f)); } }
        }

        /// <summary>珠子周圍的光：分身是五顆小珠環繞、導航是雷達掃描、迴旋是刀風。</summary>
        void Aura(Power k, Vector3 p, float r, float t)
        {
            p.z -= r;
            if (k == Power.Clone) for (int i = 0; i < 5; i++) { float a = t * 4.5f + i * Mathf.PI * .4f; var o = p + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * r * 1.65f; Top.Arc(p, r * 1.65f, r * .09f, a, a - .75f, Violet, A(Violet, 0)); Top.Disc(o, r * .4f, Violet, Violet); Top.Disc(o, r * .26f, Color.white, Lilac); }
            else if (k == Power.Navi)
            {
                float q = t / .7f % 1, a = -t * 5; Top.Arc(p, r * 1.8f, r * .7f, a, a + 1, A(Mint, .75f), A(Mint, 0)); // 從珠子外圍開始，不蓋住花紋
                Top.Ring(p, r * 2.5f, r * .07f, A(Green, .8f)); Top.Ring(p, r * (1 + q * 2.4f), r * .17f, A(new Color(0, .66f, .47f), 1 - q));
            }
            else if (k == Power.Drill) for (int i = 0; i < 3; i++) { float a = -t * 17 + i * 2.094f; Top.Arc(p, r * 1.5f, r * .2f, a, a + 1.5f, Ember, A(Ember, 0)); Top.Arc(p, r * 1.5f, r * .1f, a, a + 1.4f, Yellow, A(Flame, 0)); }
        }

        /// <summary>連到鎖定槽的流動虛線和準星；剛鎖定時準星由大縮小。</summary>
        void Radar(Vector3 p, Navi v, double now, float r, float t)
        {
            int i = Sim.LockAt(v, now); var o = new Vector3((float)Board.SlotX(i) * Art.K, -(float)(Board.Y5 + Board.Floor) / 2 * Art.K, -.3f); float f = Mathf.Clamp01((float)now / .4f), s = (float)(Board.SlotR(1) - Board.SlotL(1)) * Art.K * .5f * (1 + 2.5f * (1 - f) * (1 - f) + .1f * Mathf.Sin(t * 9));
            p.z = -.3f; var d = o - p; float len = d.magnitude - s * .8f, at = r * 2.5f; d.Normalize();
            for (int k = 0; k < 2; k++)
            {
                var c = k == 0 ? new Color(1, 1, 1, .85f) : Green; float w = k == 0 ? .02f : .011f;
                for (float q = at - .16f + t * .5f % .16f; q < len; q += .16f) { float a = Mathf.Max(at, q), b = Mathf.Min(len, q + .09f); if (b > a) Top.Line(p + d * a, p + d * b, w, c); }
                Top.Ring(o, s * .8f, w, c); for (int j = 0; j < 4; j++) { var n = new Vector3(Mathf.Cos(j * Mathf.PI / 2), Mathf.Sin(j * Mathf.PI / 2), 0); Top.Line(o + n * s * .4f, o + n * s * 1.2f, w, c); }
            }
        }

        /// <summary>拖尾：最近 0.16 秒的路徑，越後面越細。</summary>
        void Tail(Ball b, double now, Color c, Color c2)
        {
            pts.Clear(); int i = Index(b, now); for (int k = 0; k < 20 && i - k * 8 >= 0; k++) { int j = i - k * 8; var p = P(b, j, Height(b, b.T0 + j * .001)); if (pts.Count > 0 && (p - pts[pts.Count - 1]).magnitude > .4f) break; pts.Add(p); } // 鑽過蟲洞就斷開
            int n = pts.Count; if (n < 2) return; float r = (float)b.R * Art.K; Depth.Strip(pts, k => r * .85f * (1 - (float)k / n), k => A(c, .8f * (1 - (float)k / n))); Depth.Strip(pts, k => r * .35f * (1 - (float)k / n), k => A(c2, .9f * (1 - (float)k / n)));
        }

        /// <summary>迴旋珠掃過的路：一條溝，兩股立體螺旋氣流繞著它轉，留到這一回結束。</summary>
        void Swirl(Ball b, double now, float t, bool fly)
        {
            float w = (float)Board.R * Art.K * 1.35f; int n = Index(b, Math.Min(now, b.T1)), last = b.Path.Count / 2 - 1; float s = 0; if (fly && now < b.T1) { var tip = P(b, n, 0); while (n > 0 && (P(b, n, 0) - tip).magnitude < w * 1.3f) n--; } // 氣流停在珠子後面，不蓋住花紋
             spots.Clear();
            for (int i = 0; i <= n; i += 2)
            {
                double x = b.Path[2 * i], y = b.Path[2 * i + 1]; if (x > Board.Xd || y < Board.Y0 - 2.2 * Board.R || y > Board.Y5 + .012) { Flush(w, t); continue; }
                var d = P(b, Math.Min(last, i + 8), 0) - P(b, Math.Max(0, i - 8), 0); if (d.sqrMagnitude < 1e-8f) continue; var p = P(b, i, 0); if (spots.Count > 0) { float l = (p - spots[spots.Count - 1].P).magnitude; s += l; if (l > .3f) Flush(w, t); }
                spots.Add(new Spot { P = p, N = new Vector3(d.y, -d.x, 0).normalized, S = s });
            }
            Flush(w, t);
        }
        void Flush(float w, float t)
        {
            int n = spots.Count; if (n < 3) { spots.Clear(); return; } Func<int, float> ends = i => Mathf.Clamp01(Mathf.Min(i, n - 1 - i) / 6f + .15f);
            foreach (var k in new[] { 0, 1 }) { pts.Clear(); foreach (var q in spots) pts.Add(q.P + new Vector3(0, 0, -.012f - .004f * k)); Depth.Strip(pts, i => w * (k == 0 ? 1.15f : .75f) * ends(i), i => k == 0 ? new Color(.48f, .16f, 0, .3f) : new Color(1, .85f, .6f, .4f)); }
            for (int front = 0; front < 2; front++) for (int h = 0; h < 2; h++)
            {
                pts.Clear(); var z = new float[n]; for (int i = 0; i < n; i++) { float a = spots[i].S * 20 + h * Mathf.PI - t * 14; z[i] = Mathf.Sin(a); pts.Add(spots[i].P + spots[i].N * w * Mathf.Cos(a) + new Vector3(0, 0, -w * (1.05f + z[i]))); }
                bool f = front == 1; Func<int, float> on = i => Mathf.Clamp01((f ? z[i] : -z[i]) * 4 + .5f); // 後半圈先畫、較淡，前半圈蓋在上面
                Depth.Strip(pts, i => w * .2f * ends(i), i => A(Ember, on(i) * (f ? .95f : .35f))); Depth.Strip(pts, i => w * .11f * ends(i), i => A(h == 0 ? Flame : Yellow, on(i) * (f ? 1 : .35f)));
            }
            spots.Clear();
        }
    }
}
