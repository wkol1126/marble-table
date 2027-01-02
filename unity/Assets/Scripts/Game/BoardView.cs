using System.Collections.Generic;
using Marble.Core;
using UnityEngine;

namespace Marble.View
{
    /// <summary>檯面上的 3D 物件：固定的檯子與釘子，以及每回重新擺放的特殊釘、蟲洞、黑洞、飛靶。</summary>
    public sealed class BoardView
    {
        static readonly string[] PinName = { "pin_split", "pin_burst", "pin_magnet", "pin_bump", "pin_gold", "chest" };
        static readonly string[] BallName = { "marble", "ball_clone", "ball_navi", "ball_drill" };
        public static readonly Color[] PinColor = { new Color(.55f, .3f, .94f), new Color(1, .42f, .08f), new Color(.16f, .36f, .9f), new Color(.06f, .65f, .36f), new Color(1, .72f, 0) };
        public readonly Transform Root; public readonly Led Led = new Led(); readonly Art art; readonly ParticleSystem ps;
        readonly Transform[] nails = new Transform[Board.N * Board.M], on = new Transform[Board.NS], off = new Transform[Board.NS]; readonly List<Transform> lanterns = new List<Transform>();
        readonly Dictionary<int, Transform> pins = new Dictionary<int, Transform>(); readonly List<Transform> temp = new List<Transform>(), spin = new List<Transform>(); readonly List<Moved> moved = new List<Moved>();
        readonly Transform plunger, target, wingL, wingR, shield; readonly List<Actor> actors = new List<Actor>(); readonly PowerFx fx = new PowerFx(); readonly Mesh[] inks = new Mesh[2]; readonly List<Color> tint = new List<Color>(); readonly HashSet<SimEvent> pushed = new HashSet<SimEvent>(); readonly List<Transform> back = new List<Transform>(); float backAt; double lastT;
        /// <summary>集滿外觀的拖尾顏色；經典彈珠是 null。</summary>
        public Color[] Comet;
        sealed class Moved { public Transform T; public Vector3 From, To; public float At; }
        sealed class Actor { public Ball B; public Transform T; public bool Gold; public Vector3 Last; public Quaternion Rot = Quaternion.identity; }

        public BoardView(Art a)
        {
            art = a; Root = new GameObject("Board").transform; art.Spawn("board", Root, Art.P(0, 0)); // 中心在原點
            art.Spawn("cabinet", Root, Vector3.zero);
            for (int r = 0; r < Board.N; r++) for (int j = 0; j < Board.M; j++) nails[r * Board.M + j] = art.Spawn("nail", Root, Art.P(Board.Rows[r][j], Board.Y0 + r * Board.H));
            float lz = -(float)Board.Floor * Art.K - .2f;
            for (int i = 0; i < Board.NS; i++) { var p = new Vector3((float)Board.SlotX(i) * Art.K, lz, -.28f); on[i] = art.Spawn("lamp_on", Root, p); off[i] = art.Spawn("lamp_off", Root, p); }
            float cx = (float)(Board.Wr - Board.W) / 2 * Art.K, half = (float)(Board.Wr + Board.W) / 2 * Art.K + .42f;
            foreach (float s in new[] { -half, half }) lanterns.Add(art.Spawn("lantern", Root, new Vector3(cx + s, .97f, -.3f), 1.15f));
            plunger = art.Spawn("plunger", Root, Art.P(Board.X0, Board.Floor));
            target = art.Spawn("target", Root, Vector3.zero, 1.25f); wingL = art.Spawn("wing_l", target, new Vector3(-.035f, 0, 0)); wingR = art.Spawn("wing_r", target, new Vector3(.035f, 0, 0)); shield = art.Spawn("shield", Root, Vector3.zero, 1, false);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.Destroy(q.GetComponent<Collider>()); q.name = "LED"; q.transform.SetParent(Root, false); q.transform.localPosition = new Vector3(cx, 1.06f, .015f); q.transform.localScale = new Vector3(4.03f, .64f, 1); q.GetComponent<Renderer>().sharedMaterial = art.Glow(Color.white, Led.Texture);
            ps = NewSparks(Root, 600, .35f);
            for (int i = 0; i < 2; i++)
            {
                var o = new GameObject(i == 0 ? "PowerFx" : "PowerFxTop"); o.transform.SetParent(Root, false); inks[i] = new Mesh { name = o.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; inks[i].MarkDynamic(); o.AddComponent<MeshFilter>().sharedMesh = inks[i];
                var q2 = o.AddComponent<MeshRenderer>(); var m = art.Glow(Color.white); m.renderQueue = 3050 + i; if (i == 1) m.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always); q2.sharedMaterial = m; q2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q2.receiveShadows = false;
            }
        }
        /// <summary>只手動噴發的粒子系統。</summary>
        public ParticleSystem NewSparks(Transform parent, int max, float gravity)
        {
            var ps = new GameObject("Sparks").AddComponent<ParticleSystem>(); ps.transform.SetParent(parent, false); ps.Stop(); var m = ps.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.gravityModifier = gravity;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false; var fade = ps.sizeOverLifetime; fade.enabled = true; fade.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0)); ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = art.Glow(Color.white, Disc()); ps.Play(); return ps;
        }
        static Texture2D Disc() { const int n = 32; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f; t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - d) * 3))); } t.Apply(); return t; }

        Transform sign;
        /// <summary>換上目前語言的立體招牌。</summary>
        public void Sign() { if (sign != null) Object.Destroy(sign.gameObject); sign = art.Spawn("sign_" + Lang.Now, Root, Vector3.zero); }

        public void Burst(double x, double y, Color c, int n, float speed, float size = .07f)
        {
            for (int i = 0; i < n; i++) { var d = Random.insideUnitSphere; d.z = -Mathf.Abs(d.z); ps.Emit(new ParticleSystem.EmitParams { position = Root.TransformPoint(Art.P(x, y, .12f)), velocity = d * speed, startColor = c, startSize = size * Random.Range(.5f, 1.2f), startLifetime = Random.Range(.35f, .9f) }, 1); }
        }

        /// <summary>依這一回的內容重新擺設檯面。</summary>
        public void Build(Layout L)
        {
            foreach (var t in temp) Object.Destroy(t.gameObject); temp.Clear(); spin.Clear(); pins.Clear(); foreach (var t in back) t.localScale = Vector3.one; back.Clear(); backAt = Time.time; foreach (var m in moved) { m.T.localPosition = m.From; m.T.localRotation = Quaternion.identity; if (!temp.Contains(m.T)) { m.T.localScale = Vector3.zero; back.Add(m.T); } } moved.Clear(); pushed.Clear(); lastT = 0; foreach (var a in actors) Object.Destroy(a.T.gameObject); actors.Clear();
            foreach (var n in nails) n.gameObject.SetActive(true);
            foreach (var s in L.Sp) Pin(s); if (L.Box != null) Pin(L.Box);
            for (int i = 0; i < L.Wh.Count; i++) foreach (var h in L.Wh[i]) Hole(h, i == 0 ? "worm_A" : "worm_B"); foreach (var h in L.Bh) Hole(h, "hole");
        }
        void Pin(SpecialPin s) { int id = s.R * Board.M + s.J; nails[id].gameObject.SetActive(false); var t = art.Spawn(PinName[(int)s.K], Root, Art.P(Board.Rows[s.R][s.J], Board.Y0 + s.R * Board.H)); temp.Add(t); pins[id] = t; }
        void Hole(Hole h, string n) { var p = Board.At(h); var t = art.Spawn(n, Root, Art.P(p.X, p.Y, h.Slot >= 0 ? .17f : 0)); temp.Add(t); spin.Add(t); }
        /// <summary>特殊釘用完：換回一般釘子。</summary>
        public void Used(int r, int j) { int id = r * Board.M + j; Transform t; if (!pins.TryGetValue(id, out t)) return; pins.Remove(id); t.gameObject.SetActive(false); nails[id].gameObject.SetActive(true); }
        public void Used(double x, double y) { int r = (int)Mth.Round((y - Board.Y0) / Board.H); Used(r, (int)Mth.Round((x - Board.Rows[r][0]) / Board.P)); }
        /// <summary>迴旋珠把釘子推開，回合結束才歸位。比彈珠早一點點掃開，像被氣流捲走。</summary>
        void Push(SimEvent e)
        {
            Transform t; if (!pins.TryGetValue(e.Id, out t)) t = nails[e.Id]; var p = t.localPosition; moved.Add(new Moved { T = t, From = p, To = p + new Vector3((float)e.Nx * .35f, -(float)e.Ny * .35f, -1.1f), At = Time.time });
        }

        public void Frame(Game g, float power)
        {
            float t = Time.time; var L = g.L; bool play = g.Phase != Phase.Over;
            for (int i = 0; i < Board.NS; i++) { bool lit = play && (L.Lit(i) || g.Won.Contains(i)); if (g.Won.Contains(i) && (int)(t * 8) % 2 == 0) lit = false; if (on[i].gameObject.activeSelf != lit) on[i].gameObject.SetActive(lit); if (off[i].gameObject.activeSelf == lit) off[i].gameObject.SetActive(!lit); }
            foreach (var s in spin) s.localRotation = Quaternion.Euler(0, 0, t * 140);
            foreach (var p in pins.Values) p.localScale = Vector3.one * (1.06f + .06f * Mathf.Sin(t * 4 + p.localPosition.x * 3));
            for (int i = 0; i < lanterns.Count; i++) lanterns[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f + i * 2) * 4);
            plunger.localScale = new Vector3(1, 1 - .6f * power, 1);
            if (back.Count > 0) { float f = Mathf.Clamp01((t - backAt) / .38f); foreach (var n in back) n.localScale = Vector3.one * (f * (2.2f - 1.2f * f)); if (f >= 1) back.Clear(); } // 被推開的釘子長回來
            if (g.Shot != null) foreach (var e in g.Shot.Events) if (e.K == Ev.Push && e.T - .07 <= g.Time && pushed.Add(e)) Push(e);
            foreach (var m in moved) { float f = Mathf.Clamp01((t - m.At) / .3f); m.T.localPosition = Vector3.Lerp(m.From, m.To, 1 - (1 - f) * (1 - f)); m.T.localRotation = Quaternion.Euler(0, 0, f * 200); if (f >= 1) m.T.gameObject.SetActive(false); }
            bool tg = play && L.Tg != null; target.gameObject.SetActive(tg); double ft = g.Phase == Phase.Fly ? g.Time : 0;
            if (tg)
            {
                var p = Board.TargetAt(L.Tg, ft); target.localPosition = Art.P(p.X, p.Y, .02f); float w = Mathf.Sin(t * 26) * 28; wingL.localRotation = Quaternion.Euler(0, w, 0); wingR.localRotation = Quaternion.Euler(0, -w, 0);
                double ph = Board.ShieldPhase(L.Tg, ft); shield.localPosition = Art.P(p.X, p.Y, .08f); shield.gameObject.SetActive(ph < Board.SHON && !(Board.SHON - ph < .3 && (int)(t * 20) % 2 == 0));
            }
            else shield.gameObject.SetActive(false);
            Balls(g); Powers(g, t);
        }
        void Powers(Game g, float t)
        {
            var idle = actors.Count == 1 && actors[0].B == null ? actors[0].T.localPosition : Vector3.zero; fx.Draw(g, t, idle, Comet);
            for (int i = 0; i < 2; i++) { var k = i == 0 ? fx.Depth : fx.Top; inks[i].Clear(); if (k.V.Count == 0) continue; tint.Clear(); bool lin = QualitySettings.activeColorSpace == ColorSpace.Linear; foreach (var c in k.C) tint.Add(lin ? c.linear : c); inks[i].SetVertices(k.V); inks[i].SetColors(tint); inks[i].SetTriangles(k.I, 0); }
            // 迴旋珠一路噴出火星
            if (g.Phase == Phase.Fly && g.Time > lastT) foreach (var b in g.Shot.Balls) if (b.Pw == Power.Drill && g.Time >= b.T0 && g.Time < b.T1)
            {
                int i = Mathf.Clamp((int)((g.Time - b.T0) * 1000), 0, b.Path.Count / 2 - 1); double x = b.Path[2 * i], y = b.Path[2 * i + 1]; if (x < Board.Xd && y > Board.Y0 - 2 * Board.R && y < Board.Y5 && Random.value < (g.Time - lastT) * 45) Burst(x, y, Random.value < .5f ? new Color(1, .5f, .1f) : new Color(1, .84f, .25f), 2, 1.5f, .05f);
            }
            lastT = g.Time;
        }

        /// <summary>發射通道裡的彈珠停在彈簧頂端，不會和彈簧重疊。</summary>
        Vector3 OnSpring(Vector3 p, float r)
        {
            if (p.x > (float)Board.Xd * Art.K) p.y = Mathf.Max(p.y, plunger.localPosition.y + .33f * plunger.localScale.y + r); return p;
        }

        /// <summary>強化珠正面永遠朝玩家，和按鈕圖示一樣；分身慢慢轉、雷達掃描、迴旋高速旋轉。</summary>
        public static Quaternion Facing(Power k, float speed = 1) { return Quaternion.Euler(0, 0, -Time.time * speed * (k == Power.Drill ? 1260 : k == Power.Navi ? 230 : 140)); }
        void Balls(Game g)
        {
            if (g.Shot == null)
            {
                if (actors.Count != 1 || actors[0].B != null || actors[0].T.name != BallName[(int)g.Sel]) { foreach (var a in actors) Object.Destroy(a.T.gameObject); actors.Clear(); if (g.Phase == Phase.Ready && g.Balls + g.BagCount > 0) actors.Add(new Actor { T = art.Spawn(BallName[(int)g.Sel], Root, Art.P(Board.X0, Board.Ys, .08f)) }); }
                if (actors.Count == 1) { actors[0].T.localPosition = OnSpring(Art.P(Board.X0, Board.Ys, .08f), .08f); if (g.Sel != Power.None) actors[0].T.localRotation = Facing(g.Sel, .5f); } return;
            }
            if (actors.Count == 1 && actors[0].B == null) { Object.Destroy(actors[0].T.gameObject); actors.Clear(); }
            double now = g.Time;
            foreach (var b in g.Shot.Balls)
            {
                var a = actors.Find(q => q.B == b); if (now < b.T0 || now >= b.T1) { if (a != null) { Object.Destroy(a.T.gameObject); actors.Remove(a); } continue; }
                bool gold = now >= b.GoldAt; var look = g.Fired == Power.Clone && b.T0 > 0 ? Power.Clone : b.Pw; // 分裂出來的也是紫色分身珠
                float r = (float)b.R * Art.K; int i = Mathf.Clamp((int)((now - b.T0) * 1000), 0, b.Path.Count / 2 - 1); double x = b.Path[i * 2], y = b.Path[i * 2 + 1];
                if (a == null || a.Gold != gold) { if (a != null) { Object.Destroy(a.T.gameObject); actors.Remove(a); } a = new Actor { B = b, Gold = gold, Last = Art.P(x, y, r), T = art.Spawn(gold ? "marble_gold" : BallName[(int)look], Root, Vector3.zero) }; actors.Add(a); }
                float s = (float)(b.R / Board.R), h = PowerFx.Height(b, now); if (!double.IsNaN(b.Sunk) && now > b.Sunk) s *= Mathf.Max(.02f, 1 - (float)((now - b.Sunk) / Board.BTIME));
                foreach (double j in b.Warps) if (now >= j && now < j + Board.WTIME) s *= Mathf.Max(.02f, Mathf.Abs(Mathf.Cos((float)((now - j) / Board.WTIME) * Mathf.PI)));
                var p = OnSpring(Art.P(x, y, h), r); var d = p - a.Last; d.z = 0; if (d.sqrMagnitude > 1e-8f && d.sqrMagnitude < .1f) a.Rot = Quaternion.AngleAxis(d.magnitude / r * Mathf.Rad2Deg, Vector3.Cross(d, Vector3.back).normalized) * a.Rot;
                a.Last = p; a.T.localPosition = p; a.T.localRotation = look != Power.None && !gold ? Facing(look) : a.Rot; a.T.localScale = Vector3.one * s;
            }
        }
    }
}
