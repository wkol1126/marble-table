using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Marble.Core;

static class Program
{
    static string Hx(double v) { return ((ulong)BitConverter.DoubleToInt64Bits(v)).ToString("x16"); }
    static string Hl(Hole h) { return h.Slot >= 0 ? "s" + h.Slot : h.R + "," + h.J; }
    static int Main(string[] a)
    {
        var want = File.ReadAllLines(a[0]); int N = int.Parse(a[1]); var got = new List<string>();
        for (int i = 0; i < N; i++)
        {
            int score = new[] { 0, 2500, 6000, 10000, 20000 }[i % 5]; var r = new Rng((uint)(i + 1)); var o = Layout.Draw(score, 0, 0, r);
            got.Add(string.Join(" ", "L", o.N, o.Off, o.Mv, o.Tg != null ? o.Tg.K + "," + Hx(o.Tg.S) + "," + Hx(o.Tg.T) : "-", string.Join(";", o.Sp.Select(s => (int)s.K + "," + s.R + "," + s.J)), string.Join(";", o.Wh.Select(w => Hl(w[0]) + "/" + Hl(w[1]))), string.Join(";", o.Bh.Select(Hl)), o.Box != null ? o.Box.R + "," + o.Box.J : "-"));
            var pw = (Power)(i % 7 < 4 ? 0 : i % 7 - 3); double v = 1.9 + 2.1 * r.Next(); var nv = pw == Power.Navi ? new Navi { I = o.Off, Mv = o.Mv } : null;
            var x = Sim.Launch(v, o.Sp, o.Wh, o.Bh, o.Tg, o.Box, pw, nv, r);
            got.Add(string.Join(" ", "S", Hx(x.T), x.Balls.Count, x.Events.Count, string.Join(",", x.Events.Select(e => (int)e.K)), Hx(x.Events.Aggregate(0.0, (q, e) => q + e.T + e.X + e.V))));
            foreach (var b in x.Balls) { double s = 0; foreach (var p in b.Path) s += p; got.Add(string.Join(" ", "B", b.Path.Count, Hx(s), Hx(b.X), Hx(b.Y), b.Bin, b.Lane ? 1 : 0, b.Gold ? 1 : 0, b.Alive ? "-" : Hx(b.T1), double.IsNaN(b.Fin) ? "-" : Hx(b.Fin))); }
        }
        int bad = 0; for (int i = 0; i < Math.Max(want.Length, got.Count); i++) { string w = i < want.Length ? want[i] : "∅", g = i < got.Count ? got[i] : "∅"; if (w == g) continue; if (bad++ < 4) Console.WriteLine("✗ 第 " + (i + 1) + " 行\n  網頁 " + w.Substring(0, Math.Min(220, w.Length)) + "\n  C#   " + g.Substring(0, Math.Min(220, g.Length))); }
        Console.WriteLine(bad == 0 ? "✓ 和網頁版逐位元相同：" + N + " 回抽籤、" + N + " 次發射、" + got.Count(s => s[0] == 'B') + " 顆彈珠" : "✗ 不同的行數 " + bad + "／" + got.Count);

        // 整局：自動玩到結束，確認不會卡住、彈珠帳目正確
        int games = 60, stuck = 0, neg = 0, slots = 0, chests = 0; var scores = new List<int>();
        for (int g = 0; g < games; g++)
        {
            var G = new Game((uint)(g * 7919 + 5)); bool over = false; G.OnOver = () => over = true; G.Start(); double t = 0; bool miss = false;
            while (!over && t < 3600) { if (G.Over == Overlay.Slot) { slots++; G.Spin(); G.CloseSlot(); } else if (G.Over == Overlay.Chest) { chests++; G.CloseChest(); } if (G.CanCharge()) { if (G.BagCount > 0) for (int k = 1; k < 4; k++) if (G.Bag[k] > 0) G.Pick((Power)k); G.Fire(miss ? 1.0 : 2.2 + 1.6 * G.U.Next()); miss = G.Shots % 9 == 8 && !miss; } G.Tick(1 / 60.0); t += 1 / 60.0; if (G.Balls < 0) neg++; }
            if (!over) stuck++; scores.Add(G.Score);
        }
        scores.Sort(); Console.WriteLine((stuck + neg == 0 ? "✓" : "✗") + " 自動玩 " + games + " 局：卡住 " + stuck + "、負數彈珠 " + neg + "、老虎機 " + slots + "、寶盒 " + chests + "、中位數 " + scores[games / 2] + " 分、最高 " + scores[games - 1]);
        // 接著玩：每個時機存檔再讀回，內容相同，而且能玩到結束；飛行中存檔要退還彈珠
        int runs = 0, flew = 0, lost = 0; for (int g = 0; g < 40; g++)
        {
            var G = new Game((uint)(g * 131 + 7)); G.Start(); var u = new Rng((uint)g + 1); bool done = false; G.OnOver = () => done = true; if (G.Load(G.Save())) lost++;
            for (int f = 0; f < 20000 && !done; f++)
            {
                if (G.Over == Overlay.Slot) { G.Spin(); G.CloseSlot(); } else if (G.Over == Overlay.Chest) G.CloseChest(); if (G.CanCharge()) { for (int k = 1; k < 4; k++) if (G.Bag[k] > 0 && G.Sel == Power.None) G.Pick((Power)k); G.Fire(2 + u.Next() * 2); }
                G.Tick(.05); if (done || u.Next() > .01) continue; string s = G.Save(); bool fly = G.Phase == Phase.Fly, res = G.Phase == Phase.Result; var R = new Game((uint)(f + 99)); bool end2 = false; R.OnOver = () => end2 = true; runs++;
                if (!R.Load(s)) { if (!(fly && G.Shots == 1)) lost++; continue; } if (fly) { flew++; if (R.Shots != G.Shots - 1 || R.Score > G.Score || R.Balls + R.BagCount < 1) lost++; } else if (R.Score != G.Score || R.Shots != G.Shots || R.Balls != G.Balls || R.BagCount != G.BagCount) lost++;
                if (!res && R.Save() != s || res && !(end2 || R.Phase == Phase.Ready)) lost++; if (res && end2 != (G.Balls + G.BagCount == 0)) lost++; if (fly && u.Next() > .1) continue; G = R; G.OnOver = () => done = true; if (end2) done = true;
            }
            if (!done) lost++;
        }
        var bj = new Game(3); bj.Start(); foreach (var junk in new[] { null, "", "1;2", "x;;;;;;;;;;;;;", "1;100;5;1;0;0,0,0;0;0;3,0,0,0;;;;;", "1;100;5;1;0;0,0,0;0;0;2,0,0,0;;99,1,1,1;;;", "1;100;0;1;0;0,0,0;0;0;2,0,0,0;;;;;", "1;100;5;1;0;0,0,0;2;0;2,0,0,0;;;;;" }) if (bj.Load(junk) || bj.Score != 0 || bj.Balls != 5) lost++; if (!bj.Load("1;100;5;1;0;0,0,0;0;0;2,0,0,0;;;;;") || bj.Score != 100) lost++;
        Console.WriteLine((lost == 0 ? "✓" : "✗ " + lost) + " 接著玩：存讀 " + runs + " 次（飛行中 " + flew + " 次）"); stuck += lost;
        // 音樂：長度、音量和網頁版相近（網頁版等級 1：30.5 秒、RMS 0.0152、峰值 0.254）
        bool loud = true; for (int l = 0; l < 5; l += 4) { var m = Synth.Music(l); double q = 0, pk = 0; foreach (var v in m) { q += v * v; pk = Math.Max(pk, Math.Abs(v)); } q = Math.Sqrt(q / m.Length); if (!(q > .008 && q < .03 && pk < .6)) loud = false; Console.WriteLine("  音樂等級 " + (l + 1) + "：" + (m.Length / (double)Synth.Rate).ToString("0.0") + " 秒、RMS " + q.ToString("0.0000") + "、峰值 " + pk.ToString("0.000")); }
        Console.WriteLine((loud ? "✓" : "✗") + " 背景音樂音量");
        // 收藏櫃：機率、不連續重複、存讀檔、解鎖
        bool cab = true; var ru = new Rng(9); var want2 = new[] { new[] { .5, .3, .15, .05 }, new[] { .3, .3, .3, .1 } };
        for (int t = 0; t < 6; t++) { var c = new Collection(); int prev = -1; bool f; int k, unl = 0; for (int i = 0; i < 20000; i++) { int j = c.Draw(t, ru, out f, out k); if (k >= 0) { unl++; if (k != t || c.Skin != t) cab = false; } if (t > 3 && j < 3 && j == prev) cab = false; prev = j; } for (int j = 0; j < 4; j++) if (Math.Abs(c.Count(t, j) / 20000.0 - want2[t > 3 ? 1 : 0][j]) > .012) cab = false; if (unl != 1 || c.Owned != 4) cab = false; var d = new Collection(); d.Load(c.Save()); if (d.Save() != c.Save()) cab = false; d.NextSkin(); if (d.Skin != -1) cab = false; d.NextSkin(); if (d.Skin != t) cab = false; }
        foreach (var junk in new[] { "", "x", "9|1,2", "3|a,b,-4", "|" }) { var d = new Collection(); d.Load(junk); if (d.Skin != -1) cab = false; }
        Console.WriteLine((cab ? "✓" : "✗") + " 收藏櫃：機率、解鎖、存讀檔");
        // 翻譯：每個語言都有內容、代入的數字都出現
        Lang.Load(File.ReadAllText(a[2])); bool lang = Lang.Count > 90; foreach (var l in File.ReadAllLines(a[2])) { var w = l.Split('\t'); for (int i = 0; i < 5; i++) { Lang.Now = i; string s = Lang.T(w[0], "\u0001", "\u0002", "\u0003", "\u0004"); if (s.Length == 0 || s.Contains("{")) { lang = false; Console.WriteLine("  " + w[0]); } } }
        foreach (var n in Collection.Name.SelectMany(q => q).Concat(Collection.Tier)) if (!Lang.Has(n)) lang = false; if (Lang.Detect("zh-TW") != 0 || Lang.Detect("zh-CN") != 1 || Lang.Detect("ja-JP") != 3 || Lang.Detect("ko-KR") != 4 || Lang.Detect("fr") != 2 || Lang.Detect(null) != 2) lang = false;
        Console.WriteLine((lang ? "✓" : "✗") + " 翻譯 " + Lang.Count + " 句、語言判斷"); bool rank = RankTests.All(a.Length > 3 && File.Exists(a[3]) ? File.ReadAllText(a[3]) : null); Console.WriteLine((rank ? "✓" : "✗") + " 排行榜與頭像：換週、上傳、離線補送、解鎖、存讀檔（假伺服器）");
        return bad + stuck + neg == 0 && loud && cab && lang && rank ? 0 : 1;
    }
}
