using System;
using System.Collections.Generic;

namespace Marble.Core
{
    public enum Wave { Sine, Square, Saw, Triangle }
    public struct Tone { public double F, D, V, At; public Wave W; public Tone(double f, double d, double v, Wave w = Wave.Sine, double at = 0) { F = f; D = d; V = v; W = w; At = at; } }

    /// <summary>用程式合成音效與背景音樂，不需要音檔。輸出單聲道取樣。</summary>
    public static class Synth
    {
        public const int Rate = 44100;

        static double Osc(Wave w, double p)
        {
            p -= Math.Floor(p);
            switch (w) { case Wave.Sine: return Math.Sin(p * 2 * Math.PI); case Wave.Square: return p < .5 ? 1 : -1; case Wave.Saw: return 2 * p - 1; default: return p < .25 ? 4 * p : p < .75 ? 2 - 4 * p : 4 * p - 4; }
        }
        public static float[] Render(params Tone[] L)
        {
            double end = 0; foreach (var t in L) end = Math.Max(end, t.At + t.D); var o = new float[(int)(end * Rate) + 400];
            foreach (var t in L)
            {
                int s = (int)(t.At * Rate), n = (int)(t.D * Rate); double k = Math.Pow(.0005 / t.V, 1.0 / n), g = t.V;
                for (int i = 0; i < n; i++, g *= k) o[s + i] += (float)(Osc(t.W, t.F * i / Rate) * g * Math.Min(1, Math.Min(i, n - i) / 40.0));
            }
            return o;
        }

        // 二階濾波器：0 低通、1 帶通、2 高通
        sealed class Biquad
        {
            readonly double a, b, c, d, e; double x1, x2, y1, y2;
            public Biquad(int kind, double f)
            {
                double w = 2 * Math.PI * Math.Min(f, Rate * .45) / Rate, q = kind == 1 ? 1 : 1.122, al = Math.Sin(w) / (2 * q), cs = Math.Cos(w), a0 = 1 + al;
                if (kind == 0) { a = c = (1 - cs) / 2 / a0; b = (1 - cs) / a0; } else if (kind == 1) { a = al / a0; b = 0; c = -al / a0; } else { a = c = (1 + cs) / 2 / a0; b = -(1 + cs) / a0; }
                d = -2 * cs / a0; e = (1 - al) / a0;
            }
            public double Run(double x) { double y = a * x + b * x1 + c * x2 - d * y1 - e * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; return y; }
        }
        /// <summary>在 at 秒混入一段濾過的雜訊（掌聲、噴氣、撞擊）。kind：0 低通、1 帶通、2 高通。</summary>
        public static float[] Noise(float[] o, double at, double d, double v, int kind, double f, double atk = .01)
        {
            int s = (int)(at * Rate), n = (int)(d * Rate), a = Math.Max(1, (int)(atk * Rate)); if (o.Length < s + n) Array.Resize(ref o, s + n); var q = new Biquad(kind, f); var r = new Random(s + n); for (int i = 0; i < n; i++) o[s + i] += (float)(q.Run(r.NextDouble() * 2 - 1) * v * Env(i, n, a)); return o;
        }
        static double Env(int i, int n, int atk) { return i < atk ? (double)i / atk : Math.Pow(1e-3, (double)(i - atk) / Math.Max(1, n - atk)); }
        static void Note(float[] o, double t, int midi, double v, double d, Wave w, double lp)
        {
            int s = (int)(t * Rate), n = (int)(d * Rate); double f = 440 * Math.Pow(2, (midi - 69) / 12.0); var q = new Biquad(0, lp);
            for (int i = 0; i < n; i++) o[(s + i) % o.Length] += (float)(q.Run(Osc(w, f * i / Rate)) * v * Env(i, n, 350));
        }
        static void Hit(float[] o, double t, double v, double d, int kind, double f, Random r)
        {
            int s = (int)(t * Rate), n = (int)(d * Rate); var q = new Biquad(kind, f); for (int i = 0; i < n; i++) o[(s + i) % o.Length] += (float)(q.Run(r.NextDouble() * 2 - 1) * v * Env(i, n, 88));
        }
        static void Kick(float[] o, double t, double v)
        {
            int s = (int)(t * Rate), n = (int)(.2 * Rate); double p = 0; for (int i = 0; i < n; i++) { p += 120 * Math.Pow(45 / 120.0, Math.Min(1, i / (.12 * Rate))) / Rate; o[(s + i) % o.Length] += (float)(Math.Sin(p * 2 * Math.PI) * v * Env(i, n, 130)); }
        }

        /// <summary>彈簧繃緊的短聲，p 是蓄力比例 0–1。</summary>
        public static float[] Creak(double p, int seed)
        {
            var r = new Random(seed); int n = (int)(.09 * Rate); var o = new float[n]; double f = (420 + 620 * p) * (.94 + r.NextDouble() * .12); var q = new Biquad(1, f * 1.7);
            for (int i = 0; i < n; i++) { double t = (double)i / Rate; o[i] = (float)((q.Run(r.NextDouble() * 2 - 1) * .12 + .02 * Math.Sin(6.283 * f * t * (1 + t)) + .008 * Math.Sin(6.283 * 2.76 * f * t)) * Env(i, n, 200)); }
            return o;
        }

        // 復古彈珠台：16 小節循環，和網頁版同一首
        const string Ch = "0123012323412300";
        static readonly int[][] Chords = { new[] { 48, 60, 64, 67 }, new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 }, new[] { 43, 59, 62, 67 }, new[] { 40, 59, 64, 67 } };
        const string Mel = "E5 1 G5 1 E5 1 D5 1 C5 2 G4 2|A4 1 C5 1 E5 1 C5 1 A4 4|A4 1 C5 1 F5 1 E5 1 C5 2 A4 2|B4 1 D5 1 G5 2 D5 4|E5 1 G5 1 E5 1 D5 1 C5 2 G4 2|A4 1 C5 1 E5 2 G5 2 E5 2|F5 1 E5 1 C5 1 A4 1 C5 2 A4 2|G4 1 A4 1 B4 1 D5 1 G4 2|A4 2 C5 1 A4 1 C5 4|B4 2 D5 1 B4 1 D5 4|G5 1 E5 1 B4 2 E5 4|E5 1 C5 1 A4 2 C5 4|C5 1 C5 1 A4 1 F4 1 A4 4|D5 1 D5 1 B4 1 G4 1 B4 4|C5 2 E5 2 G5 2 E5 2|C5 4";
        /// <summary>算出整個循環；尾音會繞回開頭，所以接縫聽不出來。level 0–4：越高越快、聲部越多。</summary>
        public static float[] Music(int level, double vol = .5)
        {
            double b = 60 / (126 * (1 + .03 * level)); var o = new float[(int)(64 * b * Rate)]; var rnd = new Random(1); var bars = Mel.Split('|');
            for (int i = 0; i < 16; i++)
            {
                double t = i * 4 * b; var c = Chords[Ch[i] - '0']; int r = c[0];
                for (int j = 0; j < 4; j++)
                {
                    Note(o, t + j * b, j % 2 == 1 ? r + 12 : r, .13, b * .42, Wave.Triangle, 900); if (level > 3) Note(o, t + (j + .5) * b, r + 12, .08, b * .3, Wave.Triangle, 900);
                    if (j % 2 == 1) Hit(o, t + j * b, .05, .09, 1, 1800, rnd); else Kick(o, t + j * b, .2);
                    Hit(o, t + (j + .5) * b, .022, .035, 2, 7500, rnd); if (level > 1) { Hit(o, t + (j + .25) * b, .012, .025, 2, 8500, rnd); Hit(o, t + (j + .75) * b, .012, .025, 2, 8500, rnd); }
                }
                for (int j = 0; j < 16; j++) Note(o, t + j * b / 4, c[1 + new[] { 0, 1, 2, 1 }[j % 4]] + 12, .018, b * .22, Wave.Square, 2600);
                var w = bars[i].Split(' '); double q = t;
                for (int k = 0; k < w.Length; k += 2)
                {
                    int n = new[] { 9, 11, 0, 2, 4, 5, 7 }[w[k][0] - 'A'] + 12 * (w[k][1] - '0' + 1); double d = (w[k + 1][0] - '0') / 2.0;
                    Note(o, q, n, .055, d * b * .85, Wave.Square, 3000); Note(o, q, n, .06, d * b * .9, Wave.Triangle, 8000); if (level > 2) Note(o, q, n - 12, .03, d * b * .85, Wave.Square, 1800); q += d * b;
                }
            }
            for (int i = 0; i < o.Length; i++) o[i] *= (float)vol; return o;
        }
    }
}
