using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Marble.Core
{
    public sealed class Stage { public int Min; public double[] W; public double Pm, Bh, Bx, Gain; }

    /// <summary>每一回的檯面：亮燈、特殊釘、蟲洞、黑洞、寶盒、飛靶。抽籤順序和網頁版 light() 相同。</summary>
    public sealed class Layout
    {
        public int N = 2, Off, Mv; public Target Tg; public SpecialPin Box;
        public List<SpecialPin> Sp = new List<SpecialPin>(); public List<Hole[]> Wh = new List<Hole[]>(); public List<Hole> Bh = new List<Hole>();

        public static readonly Stage[] Stages = {
            new Stage { Min = 0, W = new double[] { 8, 2, 0, 0 }, Pm = 0, Bh = .4, Bx = .4, Gain = 1.6 },
            new Stage { Min = 2000, W = new double[] { 4, 5, 1, 0 }, Pm = .05, Bh = .8, Bx = .3, Gain = .9 },
            new Stage { Min = 5000, W = new double[] { 2, 4, 3, 1 }, Pm = .1, Bh = 1.2, Bx = .2, Gain = .5 },
            new Stage { Min = 9000, W = new double[] { 0, 3, 4, 3 }, Pm = .1, Bh = 1.7, Bx = .15, Gain = .3 },
            new Stage { Min = 15000, W = new double[] { 0, 0, 4, 6 }, Pm = .1, Bh = 2, Bx = .1, Gain = .2 } };
        public static readonly int[] Gaps = { 2, 4, 8, 16 }, Adds = { 1, 2, 2, 3 };
        const double TGP = .2, LUCKY = .4;

        public static int StageOf(int score) { int i = Stages.Length - 1; while (score < Stages[i].Min) i--; return i; }
        public bool Lit(int i) { return (i + N) % N == Off; }
        public int Worth { get { return 100 * N * (Mv != 0 ? 2 : 1); } }
        public int Gain { get { return Adds[Array.IndexOf(Gaps, N)] * (Mv != 0 ? 2 : 1); } }
        public bool Lucky { get { foreach (var w in Wh) if (w[1].Slot >= 0) return true; return false; } }

        static int Holes(double e, Rng u) { return (int)Math.Floor(e) + (u.Next() < e % 1 ? 1 : 0); }
        static Pin Filler(Rng u) { return u.Int(2) == 0 ? Pin.Magnet : Pin.Bump; }
        static List<Pin> Mix(double e, Rng u)
        {
            var G = new List<Pin> { Pin.Split, Pin.Burst, Pin.Gold }; var K = new List<Pin> { Pin.Magnet, Pin.Bump }; int T = 5 + u.Int(2);
            for (int i = Holes(e, u); i > 0 && G.Count > 0; i--) { int k = u.Int(G.Count); K.Insert(0, G[k]); G.RemoveAt(k); }
            while (K.Count < T) K.Add(Filler(u)); return K;
        }
        static double Dist(Vec a, Vec b) { return Mth.Len(a.X - b.X, a.Y - b.Y); }
        static Vec PinAt(int r, int j) { return new Vec(Board.Rows[r][j], Board.Y0 + r * Board.H); }
        static bool Clear(Vec a, double gap, params List<Hole>[] sets) { foreach (var s in sets) foreach (var h in s) if (!(Dist(Board.At(h), a) > gap)) return false; return true; }

        /// <summary>抽出下一回。prevN、prevOff 是上一回的亮燈，不會連續兩回一樣。</summary>
        public static Layout Draw(int score, int prevN, int prevOff, Rng u)
        {
            var o = new Layout(); var D = Stages[StageOf(score)]; double sum = 0; foreach (var w in D.W) sum += w;
            do { double x = u.Next() * sum; int i = 0; while ((x -= D.W[i]) >= 0 && i < 3) i++; o.N = Gaps[i]; o.Off = u.Int(o.N); } while (o.N == prevN && o.Off == prevOff);
            if (u.Next() < TGP) { int k = u.Int(4); double s = u.Next(); o.Tg = new Target { K = k, S = s, T = u.Next() * 9 }; }
            if (u.Next() < D.Pm) o.Mv = u.Next() < .5 ? 1 : -1;
            var K = Mix(D.Gain, u); var used = new HashSet<int>();
            while (o.Sp.Count < K.Count)
            {
                var k = K[o.Sp.Count]; int r = 1 + u.Int(k == Pin.Bump ? 5 : 7), j = 1 + u.Int(13), id = r * 20 + j; bool near = false;
                foreach (var s in o.Sp) if (Mth.Len(Board.Rows[s.R][s.J] - Board.Rows[r][j], (s.R - r) * Board.H) < .03) near = true;
                if (used.Contains(id) || near) continue; used.Add(id); o.Sp.Add(new SpecialPin { R = r, J = j, K = k, Left = k == Pin.Bump ? 3 : 1 });
            }
            var pts = new List<Hole>(); int need = u.Next() < .5 ? 2 : 4;
            while (pts.Count < need)
            {
                int r = 1 + u.Int(7); var h = new Hole(r, u.Int(14)); bool ok = true; foreach (var s in o.Sp) if (s.R == h.R && (s.J == h.J || s.J == h.J + 1)) ok = false;
                if (ok && Clear(Board.At(h), .05, pts)) pts.Add(h);
            }
            for (int i = 0; i < pts.Count; i += 2) o.Wh.Add(new[] { pts[i], pts[i + 1] });
            if (o.Mv == 0 && u.Next() < LUCKY) { int w = u.Int(o.Wh.Count); o.Wh[w][1] = Hole.InSlot(o.Off + o.N * u.Int(Board.NS / o.N)); }
            int nb = Holes(D.Bh, u);
            for (int q = 0; q < 300 && o.Bh.Count < nb; q++)
            {
                int r = 1 + u.Int(7); var h = new Hole(r, u.Int(14)); var a = Board.At(h); bool ok = true; foreach (var s in o.Sp) if (Dist(PinAt(s.R, s.J), a) < .025) ok = false;
                if (ok && Clear(a, .05, pts, o.Bh)) o.Bh.Add(h);
            }
            if (u.Next() < D.Bx) for (int q = 0; q < 400 && o.Box == null; q++)
            {
                int r = 2 + u.Int(6), j = 1 + u.Int(13); var a = PinAt(r, j); bool ok = true; foreach (var s in o.Sp) if (Dist(PinAt(s.R, s.J), a) < .03) ok = false;
                if (ok && Clear(a, .028, pts, o.Bh)) o.Box = new SpecialPin { R = r, J = j, K = Pin.Chest, Left = 1 };
            }
            return o;
        }
    }

    public enum Phase { Ready, Fly, Result, Over }
    public enum Overlay { None, Slot, Chest }

    /// <summary>一局的狀態與規則，不含畫面。畫面每格呼叫 Tick，並讀取 OnEvent 送出的事件。</summary>
    public sealed class Game
    {
        public static readonly int[] PrizeMin = { 0, 2000, 5000, 9000, 15000, 25000 };
        public const int Jack = 8, Symbols = 6; const double WinP = 1.0 / 6, Step = .8;

        public readonly Rng U; public Layout L; public Phase Phase; public Overlay Over; public int Score, Balls, Level, Shots, Hits;
        public readonly int[] Bag = new int[4]; public Power Sel; public SimResult Shot; public double Time; public int RoundPts, RoundHit, RoundAdd, RoundSeen;
        public readonly HashSet<int> Won = new HashSet<int>(); public int[] Reels; public Power Loot; public double MvT;
        /// <summary>播放到的事件；Land 事件的 V 是這顆得到的分數，沒中是 0。</summary>
        public Action<SimEvent> OnEvent = delegate { };
        /// <summary>這一發結束：true 有進盤面，false 沒射進去（彈珠已還給玩家）。</summary>
        public Action<bool> OnSettled = delegate { };
        public Action OnReady = delegate { }, OnOver = delegate { };
        int ei; double end, wait; bool fail; Power fired; string before = "";

        /// <summary>這一發用的強化珠，和導航珠鎖定的槽（沒有就是 null）。畫面特效用。</summary>
        public Power Fired { get { return fired; } }
        public Navi Lock { get; private set; }

        public Game(uint seed) { U = new Rng(seed); }
        public int BagCount { get { return Bag[1] + Bag[2] + Bag[3]; } }
        public int Prize { get { int i = PrizeMin.Length - 1; while (Score < PrizeMin[i]) i--; return i; } }

        public void Start()
        {
            Score = Shots = Hits = Level = 0; Balls = 5; Array.Clear(Bag, 0, 4); Sel = Power.None; Over = Overlay.None; L = null; Next();
        }

        void Next()
        {
            if (Balls + BagCount <= 0) { Phase = Phase.Over; Shot = null; OnOver(); return; }
            L = Layout.Draw(Score, L == null ? 0 : L.N, L == null ? 0 : L.Off, U); MvT = 0; Ready();
        }
        void Ready() { Phase = Phase.Ready; Shot = null; Won.Clear(); Level = Layout.StageOf(Score); AutoPick(); OnReady(); }
        void AutoPick()
        {
            if (Sel != Power.None && Bag[(int)Sel] == 0) Sel = Power.None;
            if (Sel == Power.None && Balls < 1) for (int k = 1; k < 4; k++) if (Bag[k] > 0) { Sel = (Power)k; break; }
        }
        public void Pick(Power k) { if (Phase != Phase.Over && Over == Overlay.None && Bag[(int)k] > 0) Sel = Sel == k && Balls > 0 ? Power.None : k; }

        /// <summary>沒射進盤面的彈珠還在掉時，也可以直接重射。</summary>
        public bool CanCharge() { if (Phase == Phase.Fly && fail && Over == Overlay.None) Settle(); return Phase == Phase.Ready && Over == Overlay.None; }

        public void Fire(double v)
        {
            if (Phase != Phase.Ready || Over != Overlay.None) return; before = Snap(false); v = Math.Min(Board.VMAX, v); fired = Sel; if (fired != Power.None) Bag[(int)fired]--; else Balls--;
            Sel = Power.None; Shots++; RoundPts = RoundHit = RoundAdd = RoundSeen = 0; Won.Clear();
            var nv = fired == Power.Navi ? new Navi { I = L.Off + L.N * U.Int(Board.NS / L.N), Mv = L.Mv, MvT = MvT } : null; Lock = nv;
            Shot = Sim.Launch(v, L.Sp, L.Wh, L.Bh, L.Tg, L.Box, fired, nv, U);
            bool sunk = false, inside = false, land = false; int raw = Shot.Events.Count;
            foreach (var b in Shot.Balls)
            {
                if (!double.IsNaN(b.Sunk)) sunk = true; if (b.Bin >= 0 && !b.Lane) inside = true;
                if (b.Landed) { land = true; Shot.Events.Add(new SimEvent { T = b.Fin, K = Ev.Land, B = b, X = Board.SlotX(b.Bin), Y = Board.Floor }); }
            }
            StableSort(Shot.Events); fail = raw == 0 && !sunk && !inside; end = land || !sunk ? Shot.T - .5 : Shot.T; Time = 0; ei = 0; Phase = Phase.Fly;
        }
        static void StableSort(List<SimEvent> e) { for (int i = 1; i < e.Count; i++) { var x = e[i]; int j = i - 1; while (j >= 0 && e[j].T > x.T) { e[j + 1] = e[j]; j--; } e[j + 1] = x; } }

        public void Tick(double dt)
        {
            if (Over != Overlay.None || Phase == Phase.Over) return;
            if (L.Mv != 0 && Phase != Phase.Result) { MvT += dt; while (MvT >= Step) { MvT -= Step; L.Off = (L.Off + L.Mv + L.N) % L.N; } }
            if (Phase == Phase.Ready && L.Tg != null) L.Tg.T += dt;
            if (Phase == Phase.Fly)
            {
                double to = Time + dt;
                while (ei < Shot.Events.Count && Shot.Events[ei].T <= to)
                {
                    var e = Shot.Events[ei++]; Time = e.T; Apply(e); OnEvent(e); if (Over != Overlay.None) return; // 老虎機或寶盒打開時，彈珠停在半空
                }
                Time = to; if (Time >= end) Settle();
            }
            else if (Phase == Phase.Result && (wait -= dt) <= 0) Next();
        }

        void Apply(SimEvent e)
        {
            if (e.K == Ev.Land) Drop(e);
            else if (e.K == Ev.Target) { L.Tg.T += Time; L.Tg = null; Reels = null; Over = Overlay.Slot; }
            else if (e.K == Ev.Chest) { L.Box = null; double x = U.Next(); Loot = x < .5 ? Power.Drill : x < .85 ? Power.Clone : Power.Navi; Over = Overlay.Chest; }
            else if (e.K <= Ev.Gold && e.K >= Ev.Split) { foreach (var s in L.Sp) if (s.R == e.R && s.J == e.J) s.Left = e.Left; }
        }
        void Drop(SimEvent e)
        {
            var b = e.B; if (!L.Lit(b.Bin)) return; int v = (int)Math.Round(L.Worth * (b.R < Board.R ? .5 : 1) * (b.Gold ? 2 : 1)), a = L.Gain;
            RoundPts += v; RoundHit++; RoundAdd += a; Balls += a; Score += v; Won.Add(b.Bin); e.V = v;
        }
        void Settle()
        {
            Phase = Phase.Result; if (L.Tg != null) L.Tg.T += Time; bool sunk = false; RoundSeen = 0;
            foreach (var b in Shot.Balls) { if (b.Alive && !b.Lane && b.Bin >= 0) RoundSeen++; if (!double.IsNaN(b.Sunk)) sunk = true; }
            if (RoundSeen == 0 && !sunk)
            {
                if (fired != Power.None) { Bag[(int)fired]++; Sel = fired; } else Balls++;
                Shots--; OnSettled(false); Ready(); return;
            }
            if (RoundHit > 0) Hits++; wait = RoundHit > 0 ? 1.5 : 1.2; OnSettled(true);
        }

        // ---------- 關掉後接著玩 ----------
        static string D(double v) { return v.ToString("R", CultureInfo.InvariantCulture); }
        static string Pins(IEnumerable<SpecialPin> L) { return string.Join("/", L.Select(s => s.R + "," + s.J + "," + (int)s.K + "," + s.Left)); }
        static string H(Hole h) { return h.Slot >= 0 ? "-1," + h.Slot : h.R + "," + h.J; }
        string Snap(bool settled)
        {
            return string.Join(";", "1", Score, Balls, Shots, Hits, Bag[1] + "," + Bag[2] + "," + Bag[3], (int)Sel, settled ? 1 : 0, L.N + "," + L.Off + "," + L.Mv + "," + D(MvT), L.Tg == null ? "" : L.Tg.K + "," + D(L.Tg.S) + "," + D(L.Tg.T), Pins(L.Sp), string.Join("/", L.Wh.Select(w => H(w[0]) + "," + H(w[1]))), string.Join("/", L.Bh.Select(H)), L.Box == null ? "" : Pins(new[] { L.Box }));
        }
        /// <summary>目前進度。彈珠還在飛時存的是發射前的樣子（彈珠退還、得分不算）；一局結束後是空字串。</summary>
        public string Save() { return Phase == Phase.Over || L == null ? "" : Phase == Phase.Fly ? before : Snap(Phase == Phase.Result); }
        /// <summary>接著玩：檯面、分數、彈珠都和離開時相同。內容有問題或還沒開始打就傳回 false，狀態不變。</summary>
        public bool Load(string s)
        {
            Layout o; int[] n; double mt; int[] bag; try
            {
                var p = (s ?? "").Split(';'); if (p.Length != 14 || p[0] != "1") return false; Func<string, string[]> items = t => t == "" ? new string[0] : t.Split('/'); Func<string, int[]> ints = t => t.Split(',').Select(v => int.Parse(v, CultureInfo.InvariantCulture)).ToArray(); Func<string, double> num = t => double.Parse(t, CultureInfo.InvariantCulture);
                n = new[] { p[1], p[2], p[3], p[4], p[6], p[7] }.Select(v => int.Parse(v, CultureInfo.InvariantCulture)).ToArray(); bag = ints(p[5]); if (n.Any(v => v < 0) || bag.Length != 3 || bag.Any(v => v < 0) || n[2] == 0 || n[4] > 3 || n[5] == 0 && n[1] + bag.Sum() == 0 || n[4] > 0 && bag[n[4] - 1] == 0) return false;
                var q = p[8].Split(','); o = new Layout { N = int.Parse(q[0]), Off = int.Parse(q[1]), Mv = int.Parse(q[2]) }; mt = num(q[3]); if (o.N != 2 && o.N != 4 && o.N != 8 && o.N != 16 || o.Off < 0 || o.Off >= o.N || Math.Abs(o.Mv) > 1 || !(mt >= 0 && mt < Step)) return false;
                if (p[9] != "") { q = p[9].Split(','); o.Tg = new Target { K = int.Parse(q[0]), S = num(q[1]), T = num(q[2]) }; if (o.Tg.K < 0 || o.Tg.K > 3 || !(o.Tg.S >= 0 && o.Tg.S <= 1) || !(o.Tg.T >= 0 && o.Tg.T < 1e7)) return false; }
                Func<string, SpecialPin> pin = t => { var a = ints(t); if (a[0] < 0 || a[0] >= Board.Rows.Length || a[1] < 0 || a[1] >= Board.Rows[a[0]].Length || a[2] < 0 || a[2] > (int)Pin.Chest || a[3] < 0 || a[3] > 3) throw new FormatException(); return new SpecialPin { R = a[0], J = a[1], K = (Pin)a[2], Left = a[3] }; };
                Func<int, int, Hole> hole = (r, j) => { if (r == -1 ? j < 0 || j >= Board.NS : r < 0 || r >= Board.Rows.Length || j < 0 || j > 13) throw new FormatException(); return r == -1 ? Hole.InSlot(j) : new Hole(r, j); };
                foreach (var t in items(p[10])) o.Sp.Add(pin(t)); foreach (var t in items(p[11])) { var a = ints(t); o.Wh.Add(new[] { hole(a[0], a[1]), hole(a[2], a[3]) }); } foreach (var t in items(p[12])) { var a = ints(t); o.Bh.Add(hole(a[0], a[1])); } if (p[13] != "") o.Box = pin(p[13]);
            }
            catch (Exception) { return false; }
            Score = n[0]; Balls = n[1]; Shots = n[2]; Hits = n[3]; Array.Copy(bag, 0, Bag, 1, 3); Sel = (Power)n[4]; Over = Overlay.None; Reels = null; L = o; MvT = mt; if (n[5] == 1) Next(); else Ready(); return true;
        }

        /// <summary>停輪：三個一樣就送 8 顆。機率 1/6。</summary>
        public bool Spin()
        {
            int a = U.Int(Symbols); if (U.Next() < WinP) { Reels = new[] { a, a, a }; return true; }
            do Reels = new[] { U.Int(Symbols), U.Int(Symbols), U.Int(Symbols) }; while (Reels[0] == Reels[1] && Reels[1] == Reels[2]); return false;
        }
        public void CloseSlot() { if (Over != Overlay.Slot) return; if (Reels != null && Reels[0] == Reels[1] && Reels[1] == Reels[2]) Balls += Jack; Over = Overlay.None; }
        public void CloseChest() { if (Over != Overlay.Chest) return; Bag[(int)Loot]++; Over = Overlay.None; }
    }
}
