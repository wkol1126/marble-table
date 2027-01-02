using System;

namespace Marble.Core
{
    public enum Pin { Split, Burst, Magnet, Bump, Gold, Chest }
    public enum Power { None, Clone, Navi, Drill }

    public sealed class SpecialPin { public int R, J, Left; public Pin K; public SpecialPin Copy() { return (SpecialPin)MemberwiseClone(); } }
    /// <summary>蟲洞或黑洞的位置。Slot ≥ 0 表示出口在落槽裡（幸運蟲洞）。</summary>
    public struct Hole { public int R, J, Slot; public Hole(int r, int j) { R = r; J = j; Slot = -1; } public static Hole InSlot(int s) { return new Hole { Slot = s }; } }
    public struct Vec { public double X, Y; public Vec(double x, double y) { X = x; Y = y; } }
    public sealed class Target { public int K; public double S, T; }
    public sealed class Navi { public int I, Mv; public double MvT; }

    /// <summary>檯面尺寸，單位公尺；x 向右、y 沿斜面向下，第一排釘子 y = Y0。數值和網頁版相同。</summary>
    public static class Board
    {
        public const double G = 9.81, D = .016, R = D / 2, MUN = .1, HEAD = .05, SLOT = .05, VMAX = 4, LANE = 1.5 * D, HT = .001, RATE = 4;
        public const int SUB = 10, N = 10, M = 15, NS = M + 1;
        public const double Arc = .06, Angle = 30, Nail = .002, E = .65, Mu = .3, Jit = 5;
        public const double WCAP = .005, WVIS = .0072, WTIME = .3, SPR = .0045, SMALL = R / 2, BCAP = .0075, BVIS = .0088, BTIME = .5;
        public const int WMAX = 6, MAXB = 14, JROWS = 3, CLONES = 5;
        public const double TGR = .0045, TGX = -.012, TGY = -.004, TGW = .118, TGH = .018, SHR = .012, SHP = 2, SHON = 1;
        public const double JTIME = .5, CHR = .0065, LSTEP = .8, NV = .3, NK = 250, NC = 18, NA = 25, NT = .4;

        public static readonly double P = 1.5 * D, H = P * .8660254, Y0 = 2 * D, Y5 = Y0 + (N - 1) * H, W = (M + 1) / 2.0 * P, Xd = W + HT,
            Wr = W + 2 * HT + LANE, Floor = Y5 + SLOT, Top = -HEAD, Ax = Wr - Arc, Ay = Top + Arc, Bx = -W + Arc, By = Top + Arc, X0 = W + 2 * HT + LANE / 2, Ys = Floor - R;
        public static readonly double[][] Rows = MakeRows();

        static double[][] MakeRows()
        {
            var a = new double[N][];
            for (int r = 0; r < N; r++)
            {
                a[r] = new double[M];
                for (int j = 0; j < M; j++) a[r][j] = (j - (M - 1) / 2.0) * P + (r == N - 1 ? 0 : r % 2 != 0 ? .25 : -.25) * P;
            }
            return a;
        }
        public static double SlotL(int i) { return i > 0 ? Rows[N - 1][i - 1] : -W; }
        public static double SlotR(int i) { return i < M ? Rows[N - 1][i] : W; }
        public static double SlotX(int i) { return (SlotL(i) + SlotR(i)) / 2; }
        public static Vec At(Hole h) { return h.Slot >= 0 ? new Vec(SlotX(h.Slot), Y5 + R + Nail) : new Vec(Rows[h.R][h.J] + P / 2, Y0 + h.R * H); }

        public static double ShieldPhase(Target o, double dt) { return (o.T + dt) % SHP; }
        static double Rnd(double s, double i) { double v = Mth.Sin(s * 91.7 + i * 127.1) * 43758.5453; return v - Math.Floor(v); }
        static double TX(double s, double n) { return (n % 2 != 0 ? 1 : -1) * (.15 + .85 * Rnd(s, n)); }
        static double TV(double s, double n) { return 2 * Rnd(s, n + .5) - 1; }
        /// <summary>飛靶位置只由飛法、種子和時間決定，發射時就能先算好。</summary>
        public static Vec TargetAt(Target o, double dt)
        {
            double t = o.T + dt, s = o.S * 6.283, x, y;
            if (o.K == 0) { x = Mth.Sin(t * 1.7 + s + .5 * Mth.Sin(t * 2.3)); y = Mth.Sin(t * 7.5 + s); }
            else if (o.K == 1) { x = Mth.Sin(t * 2.3 + s); y = Mth.Sin(t * 4.6 + s * 2); }
            else if (o.K == 2) { x = .82 * Mth.Sin(t * 1.1 + s) + .18 * Mth.Cos(t * 8); y = Mth.Sin(t * 8); }
            else
            {
                double q = t / .62, i = Math.Floor(q), f = Math.Min(1, (q - i) / .5), e = f * f * (3 - 2 * f);
                x = TX(o.S, i) + (TX(o.S, i + 1) - TX(o.S, i)) * e; y = TV(o.S, i) + (TV(o.S, i + 1) - TV(o.S, i)) * e;
            }
            return new Vec(TGX + TGW * x, TGY + TGH * y);
        }
    }
}
