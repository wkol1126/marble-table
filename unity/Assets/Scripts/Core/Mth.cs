using System;

namespace Marble.Core
{
    /// <summary>數學函式。比對測試時換成只用四則運算的版本，讓 JS 和 C# 算出完全相同的位元。</summary>
    public static class Mth
    {
#if PARITY
        static double Red(double x) { double k = Math.Floor(x / (2 * Math.PI) + .5); return x - k * (2 * Math.PI); }
        public static double Sin(double x)
        {
            x = Red(x); double t = x, s = x, q = x * x;
            for (int i = 1; i < 16; i++) { t = -t * q / ((2 * i) * (2 * i + 1)); s += t; }
            return s;
        }
        public static double Cos(double x) { return Sin(x + Math.PI / 2); }
        static double At(double z)
        {
            z = z / (1 + Math.Sqrt(1 + z * z)); z = z / (1 + Math.Sqrt(1 + z * z));
            double q = z * z, t = z, s = 0;
            for (int i = 0; i < 24; i++) { s += t / (2 * i + 1); t = -t * q; }
            return 4 * s;
        }
        public static double Atan2(double y, double x)
        {
            if (x == 0 && y == 0) return 0;
            if (Math.Abs(x) >= Math.Abs(y)) { double a = At(y / x); return x > 0 ? a : y >= 0 ? a + Math.PI : a - Math.PI; }
            return (y > 0 ? Math.PI / 2 : -Math.PI / 2) - At(x / y);
        }
        public static double Log(double x)
        {
            int k = 0; while (x < .75) { x *= 2; k--; } while (x > 1.5) { x /= 2; k++; }
            double z = (x - 1) / (x + 1), q = z * z, t = z, s = 0;
            for (int i = 0; i < 24; i++) { s += t / (2 * i + 1); t *= q; }
            return 2 * s + k * 0.6931471805599453;
        }
#else
        public static double Sin(double x) { return Math.Sin(x); }
        public static double Cos(double x) { return Math.Cos(x); }
        public static double Atan2(double y, double x) { return Math.Atan2(y, x); }
        public static double Log(double x) { return Math.Log(x); }
#endif
        public static double Len(double a, double b) { return Math.Sqrt(a * a + b * b); }
        public static double Round(double x) { return Math.Floor(x + .5); }
        public static double Clamp(double v, double lo, double hi) { return Math.Max(lo, Math.Min(hi, v)); }
    }

    /// <summary>和網頁版測試用的 rng 相同（mulberry32），同一個種子得到同一串亂數。</summary>
    public sealed class Rng
    {
        uint a;
        public Rng(uint seed) { a = seed; }
        public double Next()
        {
            unchecked
            {
                a += 0x6D2B79F5u;
                uint t = (a ^ a >> 15) * (1u | a);
                t = t + (t ^ t >> 7) * (61u | t) ^ t;
                return (t ^ t >> 14) / 4294967296.0;
            }
        }
        public int Int(int n) { return (int)Math.Floor(Next() * n); }
        public double Gauss()
        {
            double r = Math.Sqrt(-2 * Mth.Log(1 - Next()));
            return r * Mth.Cos(2 * Math.PI * Next());
        }
    }
}
