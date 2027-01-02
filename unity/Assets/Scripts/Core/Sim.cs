using System;
using System.Collections.Generic;

namespace Marble.Core
{
    public enum Ev { Nail, Split, Burst, Magnet, Bump, Gold, Chest, Worm, Out, Hole, Shield, Target, Clone, Push, Thud, Fling, Click, Land }

    public sealed class SimEvent
    {
        public double T, X, Y, V, Nx, Ny; public Ev K; public int R, J, Id, I, Left; public bool Lucky; public Ball B;
    }

    public sealed class Ball
    {
        public Power Pw; public double X, Y, Vx, Vy, Wx, Wy, S, R, M, T0, T1 = double.PositiveInfinity, Lo, Hi, LastT = -1, Rx, Ry, Rt, Fin = double.NaN, Sunk = double.NaN, GoldAt = double.PositiveInfinity;
        public bool Gold, Lane, Full; public int Bin = -1, Last = -1, Kick;
        /// <summary>每 1 毫秒一點：x0, y0, x1, y1…</summary>
        public readonly List<double> Path = new List<double>();
        /// <summary>起跳與進蟲洞的時刻，畫面用來做跳高與縮放。</summary>
        public readonly List<double> Jumps = new List<double>(), Warps = new List<double>();
        internal Hold Hd; internal bool HasFrom; internal Vec From;
        internal readonly HashSet<Ball> Sib = new HashSet<Ball>(); internal readonly HashSet<int> Pushed = new HashSet<int>();
        public bool Alive { get { return double.IsPositiveInfinity(T1); } }
        public bool Landed { get { return Alive && !Lane && Bin >= 0 && !double.IsNaN(Fin); } }
    }

    internal sealed class Hold { public int Kind; public double T, X, Y, C, A0, A1, V, D, A, S, Vx, Vy, Dy; public Vec P, Z; public bool ZSlot; }

    public sealed class SimResult { public List<Ball> Balls; public List<SimEvent> Events; public double T; }

    /// <summary>一次發射的完整計算。結果是每顆的路徑與事件，畫面照時間播放。由網頁版 launch() 逐行移植，結果相同。</summary>
    public sealed class Sim
    {
        const int MAG = 1, JUMP = 2, WORM = 3, HOLE = 4;
        sealed class Pair { public int I, Left; public Vec[] E; public bool[] Slot; }

        readonly Rng u; readonly double dt, v0; readonly List<Ball> balls = new List<Ball>(); readonly List<SimEvent> ev = new List<SimEvent>();
        readonly Dictionary<int, SpecialPin> S = new Dictionary<int, SpecialPin>(); readonly List<Pair> W = new List<Pair>();
        readonly List<Vec> HO = new List<Vec>(), AV = new List<Vec>(); readonly Target tg; readonly Navi navi; readonly Power pw;
        bool tgOn; double shT = -1, t; readonly double gA, fA, yTop, tip, jit;

        public static SimResult Launch(double v0, IList<SpecialPin> sp, IList<Hole[]> wh, IList<Hole> bh, Target tg, SpecialPin box, Power pw, Navi navi, Rng u, double dt = 1e-4)
        {
            return new Sim(v0, sp, wh, bh, tg, box, pw, navi, u, dt).Run();
        }

        Sim(double v0, IList<SpecialPin> sp, IList<Hole[]> wh, IList<Hole> bh, Target tg, SpecialPin box, Power pw, Navi navi, Rng u, double dt)
        {
            this.v0 = v0; this.u = u; this.dt = dt; this.tg = tg; this.pw = pw; this.navi = navi; tgOn = tg != null;
            foreach (var h in bh) { HO.Add(Board.At(h)); AV.Add(Board.At(h)); }
            foreach (var w in wh) foreach (var h in w) if (h.Slot < 0) AV.Add(Board.At(h));
            for (int i = 0; i < wh.Count; i++) W.Add(new Pair { I = i, Left = Board.WMAX, E = new[] { Board.At(wh[i][0]), Board.At(wh[i][1]) }, Slot = new[] { wh[i][0].Slot >= 0, wh[i][1].Slot >= 0 } });
            double th = Board.Angle * Math.PI / 180; gA = Board.G * Mth.Sin(th); fA = Board.Mu * Board.G * Mth.Cos(th);
            yTop = Board.Y0 - Board.R - Board.SPR; tip = Board.Y0 + Board.HT; jit = Board.Jit * Math.PI / 180;
            foreach (var s in sp) { var c = s.Copy(); c.Left = c.K == Pin.Bump ? 3 : 1; S[c.R * Board.M + c.J] = c; }
            if (box != null) S[box.R * Board.M + box.J] = new SpecialPin { R = box.R, J = box.J, K = Pin.Chest, Left = 1 };
        }

        SimEvent Emit(Ev k, double x = 0, double y = 0, double v = 0) { var e = new SimEvent { T = t, K = k, X = x, Y = y, V = v }; ev.Add(e); return e; }

        Ball Add(double x, double y, double vx, double vy, double r, bool gold, Power p)
        {
            double q = r / Board.R;
            var b = new Ball { Pw = p, X = x, Y = y, Vx = vx, Vy = vy, R = r, M = q * q * q, Gold = gold, T0 = t, Rx = x, Ry = y, Rt = t, GoldAt = gold ? t : double.PositiveInfinity };
            b.Path.Add(x); b.Path.Add(y); balls.Add(b); return b;
        }

        double Hit(Ball b, double nx, double ny, double vmin = .02)
        {
            double vn = b.Vx * nx + b.Vy * ny; if (vn >= 0) return 0;
            double e = vn < -vmin ? Board.E : 0, J = -(1 + e) * vn, tx = -ny, ty = nx, k = b.Vx * tx + b.Vy * ty - b.S, f = Math.Max(-Board.MUN * J, Math.Min(Board.MUN * J, -k / 3.5));
            b.Vx += J * nx + f * tx; b.Vy += J * ny + f * ty; b.S -= 2.5 * f; return vn < -vmin ? -vn : 0;
        }

        void Scatter(Ball b, double nx, double ny)
        {
            double a = jit * u.Gauss(), c = Mth.Cos(a), s = Mth.Sin(a), X = b.Vx * c - b.Vy * s, Y = b.Vx * s + b.Vy * c, k = Math.Min(0, X * nx + Y * ny);
            b.Vx = X - 2 * k * nx; b.Vy = Y - 2 * k * ny;
        }

        int AliveCount() { int n = 0; foreach (var b in balls) if (b.Alive) n++; return n; }

        bool Trigger(Ball b, SpecialPin s, double nx, double ny, double px, double py)
        {
            int kids = s.K == Pin.Split ? 3 : s.K == Pin.Burst ? 6 : 0; if (kids > 0 && AliveCount() + kids - 1 > Board.MAXB) return false;
            s.Left--; var e = Emit((Ev)((int)Ev.Split + (int)s.K), px, py); e.R = s.R; e.J = s.J; e.Left = s.Left;
            double a0 = Mth.Atan2(ny, nx);
            if (kids > 0)
            {
                b.T1 = t; bool burst = s.K == Pin.Burst; double r = burst ? Math.Min(b.R, Board.SMALL) : b.R; var L = new List<Ball>();
                for (int i = 0; i < kids; i++)
                {
                    double a = a0 + (burst ? (i - 2.5) * .55 : (i - 1) * .95) + (u.Next() - .5) * .3, v = burst ? .5 + u.Next() * .7 : .65 + u.Next() * .35;
                    L.Add(Add(b.X, b.Y, v * Mth.Cos(a), v * Mth.Sin(a), r, b.Gold, b.Pw));
                }
                Siblings(L); return true;
            }
            if (s.K == Pin.Magnet)
            {
                double a1 = a0 + (u.Next() < .5 ? -1 : 1) * (4 * Math.PI + u.Next() * 2 * Math.PI);
                b.Hd = new Hold { Kind = MAG, T = t, X = px, Y = py, C = b.R + Board.SPR, A0 = a0, A1 = a1, V = 1.1 + u.Next() * .9 };
            }
            else if (s.K == Pin.Bump)
            {
                double lim = Board.W - 2 * Board.R, x1 = Math.Max(-lim, Math.Min(lim, b.X + Math.Max(-Board.P, Math.Min(Board.P, b.Vx * Board.JTIME * .4)) + (u.Next() - .5) * 3 * Board.P)), y1 = py + (Board.JROWS + .5) * Board.H;
                b.Hd = new Hold { Kind = JUMP, T = t, X = b.X, Y = b.Y, Vx = (x1 - b.X) / Board.JTIME, Dy = y1 - b.Y }; b.Jumps.Add(t);
            }
            else if (s.K == Pin.Gold) { if (!b.Gold) b.GoldAt = t; b.Gold = true; }
            return false;
        }

        static void Siblings(List<Ball> L) { foreach (var a in L) foreach (var c in L) if (a != c) a.Sib.Add(c); }

        void Step(Ball b, double d)
        {
            double r = b.R, gs = gA * d, fm = fA * d, ox = b.Vx, oy = b.Vy; b.Vy += gs; double sx = b.Vx - b.Wx, sy = b.Vy - b.Wy, sl = Mth.Len(sx, sy);
            if (sl > 0) { double k = Math.Min(sl / 3.5, fm) / sl; b.Vx -= k * sx; b.Vy -= k * sy; b.Wx += 2.5 * k * sx; b.Wy += 2.5 * k * sy; }
            b.X += (b.Vx + ox) / 2 * d; b.Y += (b.Vy + oy) / 2 * d;
            if (b.Pw != Power.None && b.X < Board.Xd && Steer(b, d)) return;
            int r0 = (int)Math.Floor((b.Y - Board.Y0) / Board.H); double cm = r + Board.CHR;
            for (int i = Math.Max(0, r0); i <= Math.Min(Board.N - 1, r0 + 1); i++)
            {
                var a = Board.Rows[i]; double py = Board.Y0 + i * Board.H; if (Math.Abs(b.Y - py) > cm) continue; int j0 = (int)Mth.Round((b.X - a[0]) / Board.P);
                for (int j = Math.Max(0, j0 - 1); j <= Math.Min(Board.M - 1, j0 + 1); j++)
                {
                    int id = i * Board.M + j; SpecialPin s; S.TryGetValue(id, out s);
                    double c = r + (s != null ? s.K == Pin.Chest ? s.Left > 0 ? Board.CHR : Board.Nail / 2 : Board.SPR : Board.Nail / 2), dx = b.X - a[j], dy = b.Y - py, e2 = dx * dx + dy * dy;
                    bool sweep = b.Pw == Power.Drill && i < Board.N - 1 && (s == null || s.K == Pin.Magnet || s.K == Pin.Bump); if (e2 >= (sweep ? cm * cm : c * c)) continue;
                    double l = Math.Sqrt(e2); if (l == 0) l = 1e-9; double nx = dx / l, ny = dy / l;
                    if (sweep) { if (b.Pushed.Add(id)) { var q = Emit(Ev.Push, a[j], py); q.Id = id; q.Nx = -dx / l; q.Ny = -dy / l; } continue; }
                    b.X += nx * (c - l); b.Y += ny * (c - l); double h = Hit(b, nx, ny);
                    if (h > 0) { if (jit != 0) Scatter(b, nx, ny); if (id != b.Last || t - b.LastT > .002) Emit(Ev.Nail, a[j], py, h); }
                    b.Last = id; b.LastT = t;
                    if (s != null && s.K == Pin.Chest) { if (s.Left > 0) { s.Left = 0; Emit(Ev.Chest, a[j], py); } }
                    else if (s != null && s.Left > 0) { if (Trigger(b, s, nx, ny, a[j], py)) return; if (b.Hd != null) return; }
                }
            }
            if (b.HasFrom && Mth.Len(b.X - b.From.X, b.Y - b.From.Y) > Board.WCAP + .003) b.HasFrom = false;
            if (!b.HasFrom) foreach (var w in W) if (w.Left > 0) for (int e = 0; e < 2; e++)
            {
                if (w.Slot[e]) continue; var a = w.E[e]; if (!(Mth.Len(b.X - a.X, b.Y - a.Y) < Board.WCAP)) continue;
                w.Left--; b.Warps.Add(t); var z = w.E[1 - e]; b.Hd = new Hold { Kind = WORM, T = t, P = a, Z = z, ZSlot = w.Slot[1 - e], Vx = b.Vx, Vy = b.Vy };
                var q = Emit(Ev.Worm, a.X, a.Y); q.Lucky = w.Slot[1 - e]; q.I = w.I; q.Left = w.Left;
                var o = Emit(Ev.Out, z.X, z.Y); o.T = t + Board.WTIME; o.I = w.I; return;
            }
            if (tgOn && b.Y < Board.TGY + Board.TGH + Board.SHR + r)
            {
                var g = Board.TargetAt(tg, t); double dx = b.X - g.X, dy = b.Y - g.Y, l = Mth.Len(dx, dy); if (l == 0) l = 1e-9;
                if (Board.ShieldPhase(tg, t) < Board.SHON)
                {
                    if (l < Board.SHR + r)
                    {
                        double nx = dx / l, ny = dy / l, o = Math.Min(Board.SHR + r - l, 2 * d); b.X += nx * o; b.Y += ny * o;
                        if (Hit(b, nx, ny) > 0 && t - shT > .12) { shT = t; Emit(Ev.Shield, g.X + nx * Board.SHR, g.Y + ny * Board.SHR); }
                    }
                }
                else if (l < Board.TGR + r) { tgOn = false; Emit(Ev.Target, g.X, g.Y); }
            }
            foreach (var a in HO)
            {
                double dx = b.X - a.X, dy = b.Y - a.Y, l = Mth.Len(dx, dy); if (!(l < Board.BCAP)) continue;
                b.Hd = new Hold { Kind = HOLE, T = t, X = a.X, Y = a.Y, D = l, A = Mth.Atan2(dy, dx), S = b.Vx * dy - b.Vy * dx > 0 ? -1 : 1 }; b.Sunk = t; Emit(Ev.Hole, a.X, a.Y); return;
            }
            if ((b.Bin < 0 || b.Full) && b.Y > Board.Y5 && b.X < Board.Xd) { b.Full = false; SlotIn(b); }
            else if (b.Bin >= 0 && !b.Full && b.Y < Board.Y5 - Board.Nail) { b.Bin = -1; b.Fin = double.NaN; }
            if (b.X < -Board.W + r) { b.X = -Board.W + r; Hit(b, 1, 0); } else if (b.X > Board.Wr - r) { b.X = Board.Wr - r; Hit(b, -1, 0); }
            if (b.Y < Board.Top + r) { b.Y = Board.Top + r; Hit(b, 0, 1); }
            bool right = b.X > Board.Ax && b.Y < Board.Ay;
            if (right || (b.X < Board.Bx && b.Y < Board.By))
            {
                double cx = right ? Board.Ax : Board.Bx, cy = right ? Board.Ay : Board.By, Mx = Board.Arc - r, dx = b.X - cx, dy = b.Y - cy, l = Mth.Len(dx, dy);
                if (l > Mx)
                {
                    double vr = (b.Vx * dx + b.Vy * dy) / l;
                    if (vr > .1) { double k = (l - Mx) / vr; b.X -= b.Vx * k; b.Y -= b.Vy * k; dx = b.X - cx; dy = b.Y - cy; l = Mth.Len(dx, dy); }
                    b.X = cx + dx / l * Mx; b.Y = cy + dy / l * Mx; Hit(b, -dx / l, -dy / l, .1);
                }
            }
            {
                double dx = b.X - Board.Xd, lim = r + Board.HT;
                if (b.Y > tip) { if (Math.Abs(dx) < lim) { int k = dx < 0 ? -1 : 1; b.X = Board.Xd + k * lim; Hit(b, k, 0); } }
                else { double dy = b.Y - tip, l = Mth.Len(dx, dy); if (l < lim) { b.X = Board.Xd + dx / l * lim; b.Y = tip + dy / l * lim; Hit(b, dx / l, dy / l); } }
            }
            double deep = Board.Y5 + r + Board.Nail / 2;
            if (b.Bin >= 0 && b.Y > deep) { if (b.X < b.Lo) { b.X = b.Lo; Hit(b, 1, 0); } else if (b.X > b.Hi) { b.X = b.Hi; Hit(b, -1, 0); } if (double.IsNaN(b.Fin)) b.Fin = t; }
            if (b.Y > Board.Floor - r) { b.Y = Board.Floor - r; Hit(b, 0, -1); if (b.X > Board.Xd && t > .03 && double.IsNaN(b.Fin)) { b.Fin = t; b.Lane = true; } }
        }

        /// <summary>特殊珠的飛行控制；回傳 true 表示這顆已經分身消失。</summary>
        bool Steer(Ball b, double d)
        {
            if (b.Pw == Power.Clone)
            {
                if (!(b.X < Board.Xd - Board.R - Board.HT)) return false;
                b.T1 = t; Emit(Ev.Clone, b.X, b.Y); double V = Mth.Len(b.Vx, b.Vy), A = Mth.Atan2(b.Vy, b.Vx); var L = new List<Ball>();
                for (int i = 0; i < Board.CLONES; i++) { double v = V * (.45 + .24 * i + .12 * u.Next()), a = A + (i - 2) * .13; L.Add(Add(b.X, b.Y, v * Mth.Cos(a), v * Mth.Sin(a), b.R, b.Gold, Power.None)); }
                Siblings(L); return true;
            }
            if (b.Pw == Power.Drill) { if (b.Y > Board.Y0 - 2 * Board.R && b.Bin < 0) { b.Vx -= b.Vx * 9 * d; b.Vy -= Math.Max(0, b.Vy - .3) * 16 * d; } }
            else if (b.Bin < 0 && (b.Y > Board.Y0 - .03 || b.Vy > 0))
            {
                int i = LockAt(navi, t + Math.Max(0, Board.Y5 - b.Y) / Board.NV); double ax = Board.NK * (Board.SlotX(i) - b.X) - Board.NC * b.Vx;
                foreach (var a in AV) { double dx = b.X - a.X, dy = a.Y - b.Y; if (dy > -.01 && dy < .045 && Math.Abs(dx) < .02) ax += (dx < 0 ? -1 : 1) * 1200 * (.022 - Math.Abs(dx)); }
                b.Vx += Math.Max(-Board.NA, Math.Min(Board.NA, ax)) * d; b.Vy -= Math.Max(0, b.Vy - Board.NT) * 12 * d;
            }
            return false;
        }

        public static int LockAt(Navi v, double t) { int s = (int)Math.Floor((v.MvT + t) / Board.LSTEP); return ((v.I + v.Mv * s) % 16 + 16) % 16; }

        void SlotIn(Ball b)
        {
            double r = b.R; var bot = Board.Rows[Board.N - 1]; b.Bin = 0; while (b.Bin < Board.M && b.X > bot[b.Bin]) b.Bin++;
            b.Lo = b.Bin > 0 ? bot[b.Bin - 1] + r : -Board.W + r; b.Hi = b.Bin < Board.M ? bot[b.Bin] - r : Board.W - r;
        }

        // 塞滿的槽：停住 0.3 秒的彈珠直接算進那一格，疊得更高就推開，避免永遠掉不進去
        void Rest(Ball b)
        {
            if (!double.IsNaN(b.Fin) || b.Hd != null || t - b.Rt < .3) return; bool moved = Mth.Len(b.X - b.Rx, b.Y - b.Ry) > Board.R * .35; b.Rx = b.X; b.Ry = b.Y; b.Rt = t; if (moved) return;
            if (b.X > Board.Xd) { b.Fin = t; b.Lane = true; }
            else if (b.Y > Board.Y5 - 1.6 * Board.R || b.Kick > 2) { b.Full = true; SlotIn(b); b.Fin = t; }
            else { b.Kick++; b.Vx += (u.Next() < .5 ? -1 : 1) * (.25 + .2 * u.Next()); b.Vy -= .2; }
        }

        void Collide(Ball a, Ball b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, s = a.R + b.R, d2 = dx * dx + dy * dy;
            if (d2 >= s * s) { if (a.Sib.Count > 0 && a.Sib.Contains(b)) { a.Sib.Remove(b); b.Sib.Remove(a); } return; }
            if (a.Hd != null || b.Hd != null || a.Sib.Contains(b)) return;
            double l = Math.Sqrt(d2); if (l == 0) l = 1e-9; double nx = dx / l, ny = dy / l, M = a.M + b.M, o = s - l;
            a.X -= nx * o * b.M / M; a.Y -= ny * o * b.M / M; b.X += nx * o * a.M / M; b.Y += ny * o * a.M / M;
            double vn = (b.Vx - a.Vx) * nx + (b.Vy - a.Vy) * ny; if (vn >= 0) return; double e = vn < -.02 ? .85 : 0, J = -(1 + e) * vn * a.M * b.M / M;
            a.Vx -= J / a.M * nx; a.Vy -= J / a.M * ny; b.Vx += J / b.M * nx; b.Vy += J / b.M * ny; if (vn < -.05) Emit(Ev.Click, 0, 0, -vn);
        }

        // 落地或吐出的瞬間若和別顆重疊，先視為同一批，分開後才互撞
        void Overlap(Ball b) { foreach (var c in balls) if (c != b && c.Alive && Mth.Len(c.X - b.X, c.Y - b.Y) < c.R + b.R) { c.Sib.Add(b); b.Sib.Add(c); } }

        void Held(Ball b)
        {
            var h = b.Hd;
            if (h.Kind == WORM)
            {
                double f = (t - h.T) / Board.WTIME; var at = f < .5 ? h.P : h.Z; b.X = at.X; b.Y = at.Y; if (f < 1) return;
                double sp = Mth.Len(h.Vx, h.Vy), v = Math.Max(.5, sp), a = (sp > .05 ? Mth.Atan2(h.Vy, h.Vx) : Math.PI / 2) + (u.Next() - .5) * .5;
                b.Vx = v * Mth.Cos(a); b.Vy = v * Mth.Sin(a); if (h.ZSlot) { b.Vx = 0; b.Vy = .5; }
                b.Wx = b.Wy = b.S = 0; b.Hd = null; b.From = h.Z; b.HasFrom = true; b.Last = -1; Overlap(b);
            }
            else if (h.Kind == HOLE) { double f = Math.Min(1, (t - h.T) / Board.BTIME), a = h.A + h.S * 9 * f * f, d = h.D * (1 - f); b.X = h.X + d * Mth.Cos(a); b.Y = h.Y + d * Mth.Sin(a); if (f >= 1) b.T1 = t; }
            else if (h.Kind == JUMP)
            {
                double s = Math.Min(Board.JTIME, t - h.T), f = s / Board.JTIME; b.X = h.X + h.Vx * s; b.Y = h.Y + h.Dy * f - .08 * f * (1 - f); if (s < Board.JTIME) return;
                b.Vx = h.Vx * .6; b.Vy = (h.Dy + .08) / Board.JTIME; b.Wx = b.Wy = b.S = 0; b.Hd = null; b.Last = -1; Emit(Ev.Thud, b.X, b.Y); Overlap(b);
            }
            else
            {
                double f = (t - h.T) / .9, m = Math.Min(1, f), a = h.A0 + (h.A1 - h.A0) * (m * m); b.X = h.X + h.C * Mth.Cos(a); b.Y = h.Y + h.C * Mth.Sin(a); if (f < 1) return;
                b.Vx = h.V * Mth.Cos(a); b.Vy = h.V * Mth.Sin(a); b.Wx = b.Wy = b.S = 0; b.Hd = null; Emit(Ev.Fling, h.X, h.Y);
            }
        }

        SimResult Run()
        {
            Add(Board.X0, Board.Ys, 0, -v0, Board.R, false, pw); var A = new List<Ball>();
            for (int n = 1; t < 14; n++)
            {
                t += dt; int N = balls.Count;
                for (int i = 0; i < N; i++)
                {
                    var b = balls[i]; if (!b.Alive) continue;
                    if (b.Hd != null) Held(b);
                    else if (b.Y < yTop) { for (int k = 0; k < Board.SUB && b.Alive && b.Hd == null; k++) Step(b, dt / Board.SUB); }
                    else Step(b, dt);
                }
                if (balls.Count > 1) { A.Clear(); foreach (var b in balls) if (b.Alive) A.Add(b); for (int i = 0; i < A.Count; i++) for (int j = i + 1; j < A.Count; j++) Collide(A[i], A[j]); }
                if (n % 10 != 0) continue;
                double last = 0; bool all = true;
                foreach (var b in balls) { if (!b.Alive) continue; b.Path.Add(b.X); b.Path.Add(b.Y); Rest(b); if (double.IsNaN(b.Fin)) all = false; else last = Math.Max(last, b.Fin); }
                if (all && t - last > .7) break;
            }
            return new SimResult { Balls = balls, Events = ev, T = t };
        }
    }
}
