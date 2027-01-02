using System.Collections.Generic;
using Marble.Core;
using UnityEngine;
using static Marble.Core.Lang;

namespace Marble.View
{
    /// <summary>遊戲進入點。按下 Play 會自動建立，任何場景都可以執行，不需要手動擺物件。</summary>
    public sealed partial class GameMain : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            foreach (var o in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var c in o.GetComponentsInChildren<Camera>()) c.gameObject.SetActive(false);
                foreach (var l in o.GetComponentsInChildren<Light>()) l.gameObject.SetActive(false);
            }
            new GameObject("夜市彈珠王").AddComponent<GameMain>();
        }

        static readonly string[] PrizeName = Collection.Tier, PowerName = { "", "分身珠", "導航珠", "迴旋珠" }, PowerShort = { "", "分身", "導航", "迴旋" };
        static readonly string[] PowerNote = { "", "射出後變成 5 顆", "雷達隨機鎖定亮燈槽", "高速旋轉推開釘子" };
        static readonly Color[] Back = { Hex(0x07494d), Hex(0x143c7c), Hex(0x4a2473), Hex(0x613810), Hex(0x1d1a26) }; static readonly Color Gold = Hex(0xffd23f), Red = new Color(1, .29f, .21f), Green = new Color(.27f, 1, .47f), Cyan = new Color(.28f, .85f, 1);
        static Color Hex(int v) { return new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f); }

        sealed class Pop { public string S; public Vector3 P; public float At; public int Tier; }
        Game g; Art art; BoardView view; Sfx sfx; Camera cam; string msg = ""; float power = -1, held, shake, shakeUntil, overAt, freeze; int level, best; bool newBest; double clickAt = -1;
        readonly List<Pop> pops = new List<Pop>(); Transform show, gift, lid; TreasureChest chest; readonly Collection col = new Collection(); Cabinet cab; bool cabOpen, fresh, revealed; int kind, unlocked, drum; ParticleSystem confetti; Vector2 dragAt; bool setOpen, quitAsk, quitting, space, tutWeak; int tut, tutShots; double lastV = -1; float tutAt, hintAt, sureAt; bool dragging; float cabAt; float openAt, stopAt, doneAt; bool stopped, opened; int reelHit; Vector3 camPos; Quaternion camRot; Vector2Int shown; GUIStyle label; Texture2D dot, gems; SlotMachine slot; float tickAt; bool rig; int boxTry; GameObject veil; Material sky; Crowd crowd;

        void Awake()
        {
            if (TestHud.On) gameObject.AddComponent<TestHud>(); Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; best = PlayerPrefs.GetInt("best", 0);
            Lang.Load(Resources.Load<TextAsset>("lang").text); int lg = System.Array.IndexOf(Codes, PlayerPrefs.GetString("lang", "")); Now = lg >= 0 ? lg : SystemLang(); tut = PlayerPrefs.GetInt("tut", 0) == 1 ? 0 : 1;
            art = new Art(); view = new BoardView(art); view.Sign(); sfx = new Sfx(gameObject); cab = new Cabinet(art); col.Load(PlayerPrefs.GetString("collection", "")); ApplySkin(); cam = new GameObject("Camera").AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); cam.fieldOfView = 26; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Back[0]; cam.allowHDR = true;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.5f, .5f, .55f); RenderSettings.ambientEquatorColor = new Color(.42f, .38f, .36f); RenderSettings.ambientGroundColor = new Color(.22f, .18f, .18f);
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = Room(); RenderSettings.reflectionIntensity = 1;
            QualitySettings.shadowDistance = 60; QualitySettings.shadows = ShadowQuality.All; QualitySettings.antiAliasing = 4;
            Lamp(LightType.Directional, new Vector3(38, 28, 0), new Color(1, .94f, .84f), .95f, true); Lamp(LightType.Directional, new Vector3(-10, -50, 0), new Color(.55f, .75f, 1), .25f, false);
            veil = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(veil.GetComponent<Collider>()); veil.name = "Veil"; veil.transform.SetParent(cam.transform, false); veil.transform.localPosition = new Vector3(0, 0, 9.5f); veil.transform.localScale = new Vector3(40, 40, 1); veil.GetComponent<Renderer>().sharedMaterial = art.Glow(new Color(.03f, .02f, .05f, .8f)); veil.SetActive(false);
            var back = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(back.GetComponent<Collider>()); back.name = "Night"; back.transform.SetParent(cam.transform, false); back.transform.localPosition = new Vector3(0, 0, 60); back.transform.localScale = new Vector3(70, 35, 1); sky = art.Glow(Back[0], Night()); sky.renderQueue = 1000; back.GetComponent<Renderer>().sharedMaterial = sky;
            crowd = new Crowd(art, cam.transform); slot = new SlotMachine(art, cam.transform); chest = new TreasureChest(art, cam.transform, sfx); confetti = view.NewSparks(cam.transform, 400, .25f);
            dot = new Texture2D(1, 1); dot.SetPixel(0, 0, Color.white); dot.Apply();
            g = new Game((uint)System.Environment.TickCount); g.OnEvent = OnEvent; g.OnSettled = OnSettled; g.OnReady = OnReady; g.OnOver = OnOver; InitAvatars(); InitRanks(); if (!Resume()) Restart();
        }
        // ---------- 關掉後接著玩 ----------
        /// <summary>每回開始、落定、切到背景和離開時存檔；第一行是這一局有沒有破紀錄。</summary>
        void SaveRun() { if (g == null || g.L == null && g.Phase != Phase.Over) return; string s = g.Save(); if (s == "") PlayerPrefs.DeleteKey("run"); else PlayerPrefs.SetString("run", (newBest ? 1 : 0) + "\n" + s); PlayerPrefs.Save(); }
        bool Resume()
        {
            var p = PlayerPrefs.GetString("run", "").Split('\n'); if (p.Length != 2) return false; newBest = p[0] == "1"; level = 99; if (!g.Load(p[1])) { newBest = false; return false; }
            if (g.Phase == Phase.Ready) { view.Led.Note("WELCOME BACK", Gold, 1.6f); msg = T("歡迎回來，從 {0} 分接著玩", g.Score.ToString("N0")); hintAt = Time.time + 3.5f; } else view.Build(g.L); return true;
        }
        void OnApplicationPause(bool on) { if (on) SaveRun(); }
        void OnApplicationQuit() { SaveRun(); }

        /// <summary>金屬反射用的環境：上方暖色燈光、四周暗、下方木色。</summary>
        static Cubemap Room()
        {
            const int n = 64; var c = new Cubemap(n, TextureFormat.RGBA32, true); var px = new Color[n * n];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = (x + .5f) / n * 2 - 1, v = 1 - (y + .5f) / n * 2; var d = f == 0 ? new Vector3(1, v, -u) : f == 1 ? new Vector3(-1, v, u) : f == 2 ? new Vector3(u, 1, -v) : f == 3 ? new Vector3(u, -1, v) : f == 4 ? new Vector3(u, v, 1) : new Vector3(-u, v, -1); d.Normalize();
                    var k = d.y > 0 ? Color.Lerp(new Color(.42f, .4f, .42f), new Color(.95f, .88f, .75f), d.y) : Color.Lerp(new Color(.42f, .4f, .42f), new Color(.3f, .2f, .13f), -d.y * 1.6f);
                    if (Vector3.Dot(d, new Vector3(-.5f, .55f, -.67f)) > .93f || Vector3.Dot(d, new Vector3(.6f, .35f, -.72f)) > .96f) k = Color.white; px[y * n + x] = k;
                }
                c.SetPixels(px, (CubemapFace)f);
            }
            c.Apply(true); return c;
        }
        /// <summary>背景：夜空漸層加上遠處攤位的模糊燈光。白底灰階，用材質顏色跟著等級換色。</summary>
        static Texture2D Night()
        {
            const int w = 512, h = 256; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color[w * h]; var r = new System.Random(11);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float v = y / (float)h; px[y * w + x] = Color.white * (.95f - .6f * v); }
            var lamp = new[] { new Color(1.5f, .95f, .5f), new Color(1.5f, .55f, .4f), new Color(1.2f, 1.1f, .9f), new Color(.7f, 1.2f, 1.25f) };
            for (int i = 0; i < 80; i++)
            {
                float cx = (float)r.NextDouble() * w, cy = h * (.3f + .3f * (float)r.NextDouble()), q = 2.5f + 6.5f * (float)r.NextDouble(), a = .1f + .22f * (float)r.NextDouble(); var c = lamp[r.Next(4)];
                for (int y = (int)(cy - q); y <= cy + q + 1; y++) for (int x = (int)(cx - q); x <= cx + q + 1; x++) { if (x < 0 || y < 0 || x >= w || y >= h) continue; float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); px[y * w + x] += c * (a * Mathf.Clamp01(q - d)); }
            }
            for (int i = 0; i < px.Length; i++) { px[i].a = 1; } t.SetPixels(px); t.Apply(); return t;
        }
        static void Lamp(LightType k, Vector3 rot, Color c, float power, bool shadow) { var l = new GameObject("Light").AddComponent<Light>(); l.type = k; l.transform.rotation = Quaternion.Euler(rot); l.color = c; l.intensity = power; l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowStrength = .6f; l.shadowBias = .01f; l.shadowNormalBias = .1f; }

        static int SystemLang()
        {
            switch (Application.systemLanguage) { case SystemLanguage.ChineseTraditional: return 0; case SystemLanguage.ChineseSimplified: return 1; case SystemLanguage.Chinese: return Detect(System.Globalization.CultureInfo.CurrentUICulture.Name.StartsWith("zh") ? System.Globalization.CultureInfo.CurrentUICulture.Name : "zh"); case SystemLanguage.Japanese: return 3; case SystemLanguage.Korean: return 4; default: return 2; }
        }
        void SetLang(int i) { Now = i; PlayerPrefs.SetString("lang", Codes[i]); PlayerPrefs.Save(); view.Sign(); if (g.Phase == Phase.Ready) Hint(); else msg = ""; }

        void ApplySkin() { var s = col.Skin < 0 ? null : Collection.Skins[col.Skin]; art.Skin(s); Color a = Color.white, b = a; if (s != null) { ColorUtility.TryParseHtmlString(s[1], out a); ColorUtility.TryParseHtmlString(s[2], out b); } view.Comet = s == null ? null : new[] { a, b }; }
        void SaveCol() { PlayerPrefs.SetString("collection", col.Save()); PlayerPrefs.Save(); }
        static void Kill(ref Transform t) { if (t != null) Destroy(t.gameObject); t = null; }
        void Restart() { if (avs.Pending) ClaimAvatar(); RankRestart(); Kill(ref show); chest.Kill(); Kill(ref gift); Kill(ref lid); confetti.Clear(); power = -1; level = 0; newBest = false; pops.Clear(); g.Start(); view.Led.Note("START!", Gold, 1.2f); }

        // ---------- 遊戲事件 ----------
        void OnReady()
        {
            view.Build(g.L); var L = g.L;
            if (g.Level > level) view.Led.Note("LEVEL " + (g.Level + 1), Green, 1.3f); else if (L.Mv != 0) view.Led.Note("MOVING", Gold, 1.3f); else if (L.Lucky) view.Led.Note("LUCKY WARP", Gold, 1.3f); else if (L.Tg != null) { view.Led.Note("TARGET", Gold, 1.3f); sfx.Cue(); } else if (L.Box != null) view.Led.Note("TREASURE", Gold, 1.3f);
            level = g.Level; hintAt = 0; Hint(); tutAt = Time.time; SaveRun();
            if (tut == 2) { if (g.Shots > tutShots) tut = 3; else tutWeak = lastV >= 0 && lastV < Board.VMAX * .465; }
        }
        void Hint()
        {
            var L = g.L; string v = L.Worth.ToString("N0");
            msg = L.Mv > 0 ? T("燈號會往右移動，射中 {0} 分、彈珠 +{1}", v, L.Gain) : L.Mv < 0 ? T("燈號會往左移動，射中 {0} 分、彈珠 +{1}", v, L.Gain) : L.N == 16 ? T("射進第 {0} 槽，得 {1} 分、彈珠 +{2}", L.Off + 1, v, L.Gain) : T("每顆進亮燈槽，得 {0} 分、彈珠 +{1}", v, L.Gain);
        }
        static int Tier(int v) { return Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(v / 200f, 2)), 0, 5); }
        void Shake(float a, float sec) { shake = a; shakeUntil = Time.time + sec; }
        void OnEvent(SimEvent e)
        {
            switch (e.K)
            {
                case Ev.Nail: if (e.V > .35) view.Burst(e.X, e.Y, new Color(1, .96f, .85f), 2, 1.1f, .035f); sfx.Nail(e.V * 1.5); return;
                case Ev.Click: if (System.Math.Abs(e.T - clickAt) > .03) { clickAt = e.T; sfx.Click(e.V); } return;
                case Ev.Land: Landed(e); return;
                case Ev.Push: view.Burst(e.X, e.Y, Gold, 4, 1.6f, .05f); break;
                case Ev.Worm: msg = e.Lucky ? T("幸運蟲洞！直達亮燈槽") : T("蟲洞 {0}！從另一端吐出", e.I == 0 ? "A" : "B"); view.Led.Note(e.Lucky ? "LUCKY!" : "WORMHOLE", Cyan, .8f); view.Burst(e.X, e.Y, e.I == 0 ? Cyan : new Color(.94f, .22f, .6f), 14, 1.2f); break;
                case Ev.Out: view.Burst(e.X, e.Y, e.I == 0 ? Cyan : new Color(.94f, .22f, .6f), 14, 1.4f); break;
                case Ev.Hole: msg = T("黑洞！彈珠被吸走，消失了"); view.Led.Note("BLACK HOLE", Red, .9f); view.Burst(e.X, e.Y, new Color(1, .7f, .2f), 12, .9f); break;
                case Ev.Shield: msg = T("被保護罩擋住了，等它關閉再打"); view.Led.Note("BLOCKED", Cyan, .7f); view.Burst(e.X, e.Y, Cyan, 14, 1.8f); break;
                case Ev.Target: msg = T("打中飛靶！"); view.Burst(e.X, e.Y, Color.white, 26, 2.6f, .1f); Open(); break;
                case Ev.Chest: msg = T("撿到寶盒！"); view.Used(e.X, e.Y); view.Burst(e.X, e.Y, Gold, 30, 2.4f, .1f); Open(); chest.Drop(); break;
                case Ev.Clone: msg = T("分身！一顆變五顆"); view.Led.Note("CLONE x5", new Color(.75f, .55f, 1), .9f); view.Burst(e.X, e.Y, new Color(.75f, .55f, 1), 30, 2.4f); break;
                case Ev.Thud: view.Burst(e.X, e.Y, new Color(1, .9f, .7f), 12, 1.4f); break;
                case Ev.Split: case Ev.Burst: case Ev.Magnet: case Ev.Bump: case Ev.Gold:
                    int k = (int)e.K - (int)Ev.Split; if (e.Left <= 0) view.Used(e.R, e.J); view.Burst(e.X, e.Y, BoardView.PinColor[k], e.K == Ev.Burst ? 40 : 18, e.K == Ev.Burst ? 3 : 1.8f, .09f); if (e.K == Ev.Burst) Shake(.05f, .26f);
                    view.Led.Note(new[] { "SPLIT!", "BOOM!", "CAUGHT", "BIG JUMP", "SCORE x2" }[k], BoardView.PinColor[k] * 1.3f, .8f); msg = T(new[] { "分裂釘！分裂成 3 顆", "爆炸釘！碎成 6 顆，每顆半分", "磁吸釘！吸住後隨機射出", "彈射釘！飛越 3 排釘子", "黃金釘！得分 2 倍" }[k]); break;
            }
            sfx.Event(e.K);
        }
        void Landed(SimEvent e)
        {
            int v = (int)e.V; if (v <= 0) { sfx.Land(); return; } int t = Tier(v); sfx.Score(t); pops.Add(new Pop { S = "+" + v.ToString("N0"), P = Art.P(e.X, Board.Y5 - .01, .3f), At = Time.time, Tier = t });
            view.Burst(e.X, Board.Floor - .01, e.B.Gold ? Gold : Red, 14 + 11 * t, 1.6f + .4f * t, .08f + .015f * t); view.Led.Note("+" + v, e.B.Gold ? Gold : Red, 1); if (t > 1) { Shake(.015f * t, .2f + .055f * t); freeze = .025f * t; }
            if (g.Score > best) { if (!avs.Pending) { avs.Pending = true; SaveAvatars(); } newBest = best > 0; best = g.Score; PlayerPrefs.SetInt("best", best); PlayerPrefs.Save(); }
        }
        void OnSettled(bool inside)
        {
            if (!inside) return; SaveRun();
            if (g.RoundHit > 0) { msg = g.RoundSeen > 1 ? T("{0} 顆中 {1} 顆，得 {2} 分，彈珠加 {3} 顆", g.RoundSeen, g.RoundHit, g.RoundPts.ToString("N0"), g.RoundAdd) : T("命中！得 {0} 分，彈珠加 {1} 顆", g.RoundPts.ToString("N0"), g.RoundAdd); view.Led.Note("BALLS +" + g.RoundAdd, Green, .9f); if (g.RoundHit > 1) { int t = Mathf.Max(1, Tier(g.RoundPts)); pops.Clear(); pops.Add(new Pop { S = "+" + g.RoundPts.ToString("N0"), P = Art.P(0, .09, .6f), At = Time.time, Tier = t + 1 }); sfx.Score(t); } }
            else { msg = g.RoundSeen == 0 ? T("彈珠被黑洞吸走，沒有得分") : g.RoundSeen > 1 ? T("{0} 顆都沒中", g.RoundSeen) : T("沒有落在亮燈的槽"); view.Led.Note("MISS", Red, 1); sfx.Lost(); }
        }
        // 結算：先累加分數，禮物盒搖晃後掀開，獎品升起。抽到什麼在這裡就決定並存檔，中途關掉遊戲也不會不見
        const float OpenSec = 1.7f;
        void OnOver()
        {
            PlayerPrefs.DeleteKey("run"); overAt = Time.time; msg = ""; revealed = false; drum = 0; kind = col.Draw(g.Prize, g.U, out fresh, out unlocked); SaveCol(); ApplySkin(); view.Led.Note("GAME OVER", Gold, 2); RankOver();
            gift = art.Spawn("gift_box", cam.transform, new Vector3(0, -.75f, 7), .9f, false); lid = art.Spawn("gift_lid", cam.transform, new Vector3(0, -.17f, 7), .9f, false);
        }
        void Reveal()
        {
            revealed = true; show = art.Spawn("prize_" + g.Prize + "_" + kind, cam.transform, new Vector3(0, -.6f, 7), 1, false); sfx.Prize(g.Prize); if (kind == 3 || g.Prize == 5) sfx.Rare();
            int n = 60 + g.Prize * 18 + (kind == 3 ? 60 : 0);
            for (int i = 0; i < n; i++) { float a = Random.Range(-1.1f, 1.1f), v = Random.Range(1.2f, 3.6f); confetti.Emit(new ParticleSystem.EmitParams { position = cam.transform.TransformPoint(new Vector3(0, -.2f, 6.9f)), velocity = cam.transform.TransformVector(new Vector3(Mathf.Sin(a) * v, Mathf.Cos(a) * v, Random.Range(-.6f, .3f))), startColor = kind == 3 && i % 2 == 0 ? Gold : Color.HSVToRGB(Random.value, .6f, 1), startSize = Random.Range(.03f, .07f), startLifetime = Random.Range(1f, 2.2f) }, 1); }
        }
        void Ceremony(float t)
        {
            float k = t - overAt; if (!revealed && k >= OpenSec) Reveal(); if (!revealed && k > .5f && k < OpenSec && (int)(k * 12) != drum) { drum = (int)(k * 12); sfx.Drum(drum); }
            float drop = Mathf.Max(0, 1 - k / .4f), shake = !revealed && k > .5f ? Mathf.Sin(k * 55) * 4 * (k - .5f) : 0, f = Mathf.Clamp01((k - OpenSec) / .7f), e = 1 - (1 - f) * (1 - f);
            gift.localPosition = new Vector3(0, -.75f + drop * 3 - e * .32f, 7); gift.localRotation = Quaternion.Euler(-10, 28, shake);
            lid.localPosition = new Vector3(e * 1.5f, -.17f + drop * 3 + e * 1.6f - f * f * 2.4f, 7 - e * .4f); lid.localRotation = Quaternion.Euler(-10 - e * 60, 28 + e * 80, shake - e * 130); if (f >= 1 && lid.gameObject.activeSelf) lid.gameObject.SetActive(false);
            if (show != null) { show.localPosition = new Vector3(0, -.62f + e * .42f, 6.9f); show.localScale = Vector3.one * (1.15f * (e + .18f * Mathf.Sin(f * Mathf.PI))); show.localRotation = Quaternion.Euler(-8, 20 + k * 45, 0); gift.localScale = Vector3.one * (.9f * (1 - .35f * e)); }
        }

        // ---------- 收藏櫃 ----------
        void OpenCab() { power = -1; cabOpen = true; cabAt = Time.time; cab.Open(col); if (show != null) show.gameObject.SetActive(false); if (gift != null) gift.gameObject.SetActive(false); Frame(); }
        void CloseCab() { cabOpen = false; cab.Close(); if (show != null) show.gameObject.SetActive(true); if (gift != null) gift.gameObject.SetActive(true); Frame(); }
        void CabGUI(Event e, float u, float W, float H, float w, float x, bool down)
        {
            if (cab.Zoom == null)
            {
                float s = cam.WorldToScreenPoint(Cabinet.Label(1)).x - cam.WorldToScreenPoint(Cabinet.Label(0)).x, q = s * .135f;
                for (int i = 0; i < Collection.All; i++) { int n = col.Count(i / 4, i % 4); var p = cam.WorldToScreenPoint(Cabinet.Label(i)); Text(new Rect(p.x - s / 2, H - p.y - q * 1.15f, s, q * 1.2f), n > 0 ? T(Collection.Name[i / 4][i % 4]) : "？？？", q, n == 0 ? Color.gray : i % 4 == 3 ? Gold : Color.white); if (n > 0) Text(new Rect(p.x - s / 2, H - p.y + q * .05f, s, q), "×" + n, q * .8f, new Color(1, 1, 1, .7f)); }
                for (int i = 0; i < 6; i++) { var p = cam.WorldToScreenPoint(Cabinet.RowTitle(i)); Text(new Rect(p.x, H - p.y - q / 2, s * 3, q), T(Collection.Tier[i]) + "　" + col.OwnedIn(i) + "/4　" + (i == 0 ? T("未滿 {0} 分", "2,000") : T("{0} 分以上", Game.PrizeMin[i].ToString("N0"))), q * .82f, col.Full(i) ? Gold : new Color(1, .93f, .8f, .85f), TextAnchor.MiddleLeft); }
                Text(new Rect(x + 3 * u, 1.5f * u, w * .6f, 8 * u), T("已收藏 {0}／{1}，點獎品放大", col.Owned, Collection.All), 4 * u, Gold, TextAnchor.MiddleLeft);
                if (Button(new Rect(x + 3 * u, H - 11 * u, w - 6 * u, 9 * u), T("彈珠外觀：{0}", T(col.Skin < 0 ? "經典" : Collection.Skins[col.Skin][0])) + "　" + T(Skins() > 0 ? "按一下更換" : "集滿一級 4 款就解鎖"), 4 * u, new Color(0, 0, 0, .5f), Skins() > 0 ? Color.white : Color.gray, down)) { if (Skins() > 0) { col.NextSkin(); SaveCol(); ApplySkin(); sfx.Tick(); } return; }
            }
            else
            {
                int i = cab.Picked, n = col.Count(i / 4, i % 4); bool own = n > 0; Text(new Rect(x, H * .13f, w, 12 * u), own ? T(Collection.Name[i / 4][i % 4]) : "？？？", 10 * u, i % 4 == 3 ? Gold : Color.white, TextAnchor.MiddleCenter, true);
                Text(new Rect(x, H * .13f + 12 * u, w, 7 * u), T(Collection.Tier[i / 4]) + (i % 4 == 3 ? "　" + T("稀有") : ""), 5 * u, Gold, TextAnchor.MiddleCenter, true); Text(new Rect(x, H * .78f, w, 7 * u), own ? T("拿到 {0} 次，左右拖曳可以轉動", n) : T("未取得"), 4.5f * u, Color.white, TextAnchor.MiddleCenter, true);
            }
            if (Button(new Rect(x + w - 19 * u, 1.5f * u, 16 * u, 8 * u), T(cab.Zoom != null ? "返回" : "關閉"), 4 * u, new Color(0, 0, 0, .5f), Color.white, down)) { if (cab.Zoom != null) cab.Unzoom(); else CloseCab(); return; }
            if (down) { dragging = true; dragAt = e.mousePosition; }
            if (e.type == EventType.MouseDrag && dragging && cab.Zoom != null) cab.Drag(e.delta.x / u * 2);
            if (e.rawType == EventType.MouseUp && dragging) { dragging = false; if ((e.mousePosition - dragAt).magnitude < 2 * u) { if (cab.Zoom != null) cab.Unzoom(); else if (Time.time - cabAt > .3f) { int i = cab.Hit(cam, new Vector2(e.mousePosition.x, H - e.mousePosition.y)); if (i >= 0) { cab.Pick(i, cam); sfx.Tick(); } } } }
        }
        int Skins() { int n = 0; for (int i = 0; i < 6; i++) if (col.Full(i)) n++; return n; }

        // ---------- 老虎機與寶盒 ----------
        void Open() { power = -1; openAt = Time.time; stopped = opened = false; stopAt = doneAt = 0; reelHit = 0; if (g.Over == Overlay.Slot) { slot.Open(); sfx.SlotOpen(); } }
        /// <summary>編輯器選單用：直接掉下一個寶盒。</summary>
        public bool TryChest(Power k) { if (g.Phase != Phase.Ready || g.Over != Overlay.None) return false; g.Over = Overlay.Chest; g.Loot = k; Open(); chest.Drop(); return true; }
        /// <summary>編輯器選單用：直接打開老虎機；win 是保證中獎。</summary>
        public bool TrySlot(bool win) { if (g.Phase != Phase.Ready || g.Over != Overlay.None) return false; g.Over = Overlay.Slot; g.Reels = null; rig = win; Open(); return true; }
        void Tap()
        {
            float t = Time.time; if (t - openAt < .45f) return;
            if (g.Over == Overlay.Slot)
            {
                if (!stopped) { stopped = true; stopAt = t; g.Spin(); if (rig) g.Reels = new[] { 0, 0, 0 }; rig = false; slot.Stop(g.Reels, new[] { ReelEnd(0), ReelEnd(1), ReelEnd(2) }); sfx.Lever(); } else if (doneAt > 0 && t - doneAt > .6f) CloseSlot();
            }
            else if (!opened) { opened = true; openAt = t; chest.Open(g.Loot); sfx.ChestOpen(); }
            else if (t - openAt > .9f) { chest.Close(); g.CloseChest(); msg = T("得到{0}，任何一回合都能用", T(PowerName[(int)g.Loot])); }
        }
        bool Reach { get { return g.Reels != null && g.Reels[0] == g.Reels[1]; } }
        bool Jackpot { get { return Reach && g.Reels[1] == g.Reels[2]; } }
        float ReelEnd(int i) { return stopAt + .55f + i * .42f + (i == 2 && Reach ? 1.1f : 0); }
        void CloseSlot() { msg = Jackpot ? T("大獎！獲得 {0} 顆彈珠", Game.Jack) : T("沒有中獎，下次再來"); g.CloseSlot(); slot.Close(); }
        void Overlays()
        {
            float t = Time.time;
            if (g.Over == Overlay.Slot && !stopped && t - tickAt > .085f) { tickAt = t; sfx.Tick(); }
            if (g.Over == Overlay.Slot && stopped)
            {
                while (reelHit < 3 && t >= ReelEnd(reelHit)) { slot.Hit(reelHit); sfx.Reel(reelHit++); if (reelHit == 2 && Reach) sfx.Reach(); }
                if (reelHit == 3 && doneAt == 0) { doneAt = t; if (Jackpot) { sfx.Jackpot(); Shake(.06f, .4f); } else sfx.NoLuck(); } if (doneAt > 0 && t - doneAt > (Jackpot ? 3.6f : 1.3f)) CloseSlot();
            }
            slot.Frame(cam, g.Over == Overlay.Slot || slot.On ? doneAt : 0, Reach, Jackpot);
            float cu = U; chest.Frame(cam, new Vector2((Screen.width - Mathf.Min(Screen.width, 100 * cu)) / 2 + (6.5f + ((int)g.Loot - 1) * 18.95f) * cu, 22 * cu));
            veil.SetActive(slot.On || !cabOpen && !stage.On && (chest.Dim || g.Phase == Phase.Over) || cab.Zoom != null);
            if (gift != null && !cabOpen && !stage.On) Ceremony(t); if (cabOpen) cab.Frame(t);
        }

        // ---------- 每格 ----------
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); if (cabOpen || setOpen || helpOpen || quitAsk || rankOpen || avOpen || stage.On) { } else if (freeze > 0) freeze -= dt; else if (g.Over == Overlay.None) g.Tick(dt);
            if (power >= 0) { power = Mathf.Min(1, held += dt * (float)(Board.RATE / Board.VMAX)); sfx.Creak(power); }
            if (hintAt > 0 && Time.time > hintAt) { hintAt = 0; if (g.Phase == Phase.Ready && g.Sel == Power.None) Hint(); }
            Overlays(); RankFrame(); view.Frame(g, Mathf.Max(0, power)); view.Led.Draw(g.Score, g.Balls); pops.RemoveAll(p => Time.time - p.At > 1.3f);
            sfx.Update(g.Level, g.Phase == Phase.Over ? 0 : g.Over != Overlay.None ? .35f : 1); cam.backgroundColor = Color.Lerp(cam.backgroundColor, Back[g.Level], dt * 3); var night = cam.backgroundColor * 1.5f + new Color(.04f, .04f, .04f); sky.SetColor("_Color", night); crowd.Frame(cam, night, !cabOpen);
            if (shown.x != Screen.width || shown.y != Screen.height) { shown = new Vector2Int(Screen.width, Screen.height); Frame(); }
            cam.transform.position = camPos + (Time.time < shakeUntil ? Random.insideUnitSphere * shake : Vector3.zero);
        }
        float U { get { return Mathf.Min(Screen.width / 100f, Screen.height / 170f); } }
        /// <summary>把整台機器放進按鈕以上的畫面，任何長寬比都適用。範圍就是檯子模型的外框，外框有改要一起改。</summary>
        void Frame()
        {
            camRot = Quaternion.Euler(3, -4, 0); cam.transform.rotation = camRot; cam.ResetAspect(); var box = cabOpen ? cab.Box : stage.On ? stage.Box : new Bounds(new Vector3(.13f, -.305f, -.075f), new Vector3(4.94f, 6.13f, 1.15f)); if (cabOpen || stage.On) { camRot = Quaternion.Euler(cabOpen ? 1 : 3, 0, 0); cam.transform.rotation = camRot; } float d = 16; var at = box.center; float u = U, y0 = (cabOpen ? 13 : stage.On ? 18 : 33) * u / Screen.height, y1 = 1 - (!cabOpen && stage.On ? 26 : 11) * u / Screen.height;
            for (int k = 0; k < 14; k++)
            {
                cam.transform.position = at - camRot * Vector3.forward * d; Vector2 lo = Vector2.one * 9, hi = Vector2.one * -9;
                for (int i = 0; i < 8; i++) { var v = cam.WorldToViewportPoint(box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1))); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
                float h = 2 * d * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad); var off = (lo + hi) / 2 - new Vector2(.5f, (y0 + y1) / 2); at += camRot * new Vector3(off.x * h * cam.aspect, off.y * h, 0); d *= Mathf.Max((hi.x - lo.x) / .97f, (hi.y - lo.y) / (y1 - y0));
            }
            camPos = at - camRot * Vector3.forward * d; cam.transform.position = camPos;
        }

        // ---------- 介面 ----------
        void Press() { if (cabOpen || setOpen || helpOpen || quitAsk || rankOpen || avOpen || editing) return; if (stage.On) { TapStage(true); return; } if (tut == 1 || tut == 3) { if (g.Phase == Phase.Ready && Time.time - tutAt > .4f) TutNext(); return; } if (g.Phase == Phase.Over) { if (Time.time - overAt > OpenSec + .8f) { if (Honored && !famed) OpenStage(); else Restart(); } return; } if (g.Over != Overlay.None) { Tap(); return; } if (power < 0 && g.CanCharge()) { power = held = 0; } }
        void Release() { if (power < 0) return; double v = held * Board.VMAX; power = -1; lastV = v; hintAt = 0; sfx.Launch(); var k = g.Sel; g.Fire(v); msg = T("發射！"); if (k == Power.None) return;
            msg = T("{0}，發射！", T(PowerName[(int)k])); view.Led.Note(new[] { "", "CLONE x5", "RADAR LOCK", "POWER SPIN" }[(int)k], Gold, .9f); sfx.Power(k);
        }
        /// <summary>編輯器選單用：送一顆強化珠並選好，直接發射就能看特效。</summary>
        public bool Give(Power k) { if (g.Phase != Phase.Ready || g.Over != Overlay.None) return false; g.Bag[(int)k]++; if (g.Sel != k) g.Pick(k); return true; }
        void OnApplicationFocus(bool on) { if (!on) { power = -1; dragging = space = false; SaveRun(); } }

        void Fill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, dot); GUI.color = Color.white; }
        void Text(Rect r, string s, float size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool edge = false)
        {
            label.fontSize = Mathf.Max(8, (int)size); label.alignment = a; label.wordWrap = false; float fit = label.CalcSize(new GUIContent(s)).x; if (fit > r.width) label.fontSize = Mathf.Max(8, (int)(label.fontSize * r.width / fit)); if (edge) { label.normal.textColor = new Color(.15f, .03f, .02f, c.a); float o = Mathf.Max(1, size * .05f); for (int i = 0; i < 8; i++) GUI.Label(new Rect(r.x + Mathf.Cos(i * .785f) * o, r.y + Mathf.Sin(i * .785f) * o, r.width, r.height), s, label); }
            label.normal.textColor = c; GUI.Label(r, s, label);
        }
        /// <summary>強化珠圖示，和網頁版相同；沒有這種珠子時變淡。</summary>
        void PowerIcon(Rect r, int k, float a) { if (gems == null) gems = Resources.Load<Texture2D>("powers"); GUI.color = new Color(1, 1, 1, a); GUI.DrawTextureWithTexCoords(r, gems, new Rect(k * .25f, 0, .25f, 1)); GUI.color = Color.white; }
        bool Button(Rect r, string s, float size, Color back, Color ink, bool hit)
        {
            Fill(r, back); Text(r, s, size, ink); return hit && r.Contains(Event.current.mousePosition);
        }
        // ---------- 設定 ----------
        void SetGUI(float u, float W, float H, float w, float x, bool down)
        {
            Fill(new Rect(0, 0, W, H), new Color(.02f, .05f, .06f, .86f)); float y = Mathf.Max(4 * u, H / 2 - 60 * u), a = x + 8 * u, b = w - 16 * u; Color off = new Color(1, 1, 1, .14f), ink = Hex(0x3a2000);
            Text(new Rect(a, y, b, 12 * u), T("設定"), 8 * u, Gold); y += 16 * u;
            if (Button(new Rect(a, y, b, 11 * u), T("音樂") + "　" + T(sfx.Music ? "開" : "關"), 5 * u, sfx.Music ? Gold : off, sfx.Music ? ink : Color.white, down)) sfx.ToggleMusic(); y += 13 * u;
            if (Button(new Rect(a, y, b, 11 * u), T("音效") + "　" + T(sfx.Sound ? "開" : "關"), 5 * u, sfx.Sound ? Gold : off, sfx.Sound ? ink : Color.white, down)) sfx.ToggleSound(); y += 16 * u;
            Text(new Rect(a, y, b, 6 * u), T("語言"), 4.5f * u, Color.white, TextAnchor.MiddleLeft); y += 8 * u;
            for (int i = 0; i < 5; i++) if (Button(new Rect(a + i % 3 * (b + 2 * u) / 3, y + i / 3 * 11 * u, (b - 4 * u) / 3, 9.5f * u), Names[i], 4.2f * u, Now == i ? Gold : off, Now == i ? ink : Color.white, down) && Now != i) SetLang(i); y += 27 * u;
            if (Button(new Rect(a, y, b * .48f, 11 * u), T("遊戲說明"), 4.6f * u, Hex(0x1c5a8a), Color.white, down)) { OpenHelp(); return; }
            if (Button(new Rect(a + b * .52f, y, b * .48f, 11 * u), T("重看新手引導"), 4.6f * u, off, Color.white, down)) { setOpen = false; tut = 1; tutWeak = false; lastV = -1; Restart(); } y += 15 * u;
            if (TestHud.On) // 真機測試版：不必等運氣就能看到這些動畫
            {
                float c = (b - 4 * u) / 3; Color test = Hex(0x1f6b4a); bool any = false;
                if (Button(new Rect(a, y, c, 11 * u), T("試老虎機"), 4.2f * u, test, Color.white, down)) any = TrySlot(true);
                if (Button(new Rect(a + c + 2 * u, y, c, 11 * u), T("試寶盒"), 4.2f * u, test, Color.white, down)) { any = TryChest((Power)(boxTry % 3 + 1)); if (any) boxTry++; }
                if (Button(new Rect(a + 2 * (c + 2 * u), y, c, 11 * u), T("試頒獎台"), 4.2f * u, test, Color.white, down)) { Preview(false, 0); any = true; }
                if (any) { setOpen = false; return; } y += 13 * u;
            }
            if (CanQuit) { if (Button(new Rect(a, y, b, 11 * u), T("離開遊戲"), 4.6f * u, off, Color.white, down)) { setOpen = false; AskQuit(); } y += 15 * u; }
            if (Button(new Rect(a, y, b, 12 * u), T("關閉"), 5 * u, Hex(0x7a2416), Gold, down)) setOpen = false;
        }

        // ---------- 離開遊戲 ----------
        /// <summary>iPhone 不允許 App 自己關閉，網頁也關不掉，這兩種就不顯示按鈕。</summary>
        static bool CanQuit { get { return Application.platform != RuntimePlatform.IPhonePlayer && Application.platform != RuntimePlatform.WebGLPlayer; } }
        void AskQuit() { if (!CanQuit) return; power = -1; space = dragging = false; quitAsk = true; }
        void QuitGUI(Event e, float u, float W, float H, float w, float x, bool down)
        {
            Fill(new Rect(0, 0, W, H), new Color(.02f, .05f, .06f, .86f)); float a = x + 8 * u, b = w - 16 * u, y = H / 2 - 30 * u;
            if (quitting) { Text(new Rect(a, y, b, 60 * u), T("正在離開…"), 6 * u, Color.white); return; }
            Text(new Rect(a, y, b, 12 * u), T("要離開遊戲嗎？"), 8 * u, Gold); y += 15 * u;
            Text(new Rect(a, y, b, 8 * u), g.Phase == Phase.Over ? T("紀錄和收藏都已保存") : T("進度會保存，下次可以接著玩"), 4.6f * u, Color.white); y += 15 * u;
            if (Button(new Rect(a, y, b * .48f, 13 * u), T("離開"), 5.4f * u, Hex(0x7a2416), Gold, down)) StartCoroutine(Quit());
            else if (Button(new Rect(a + b * .52f, y, b * .48f, 13 * u), T("繼續玩"), 5.4f * u, Gold, Hex(0x3a2000), down) || e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) quitAsk = false;
        }
        /// <summary>先存檔；成績還沒送出就送出，最多等 3 秒，送不完的下次開啟會補送。</summary>
        System.Collections.IEnumerator Quit()
        {
            quitting = true; SaveRun(); SendScore(); float end = Time.realtimeSinceStartup + 3; while (talking && Time.realtimeSinceStartup < end) yield return null;
            PlayerPrefs.Save();
#if UNITY_EDITOR
            quitting = quitAsk = false; UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- 新手引導：1 看目標、2 真的發射一次、3 看獎品 ----------
        void TutNext() { tutAt = Time.time; if (tut == 1) { tut = 2; tutShots = g.Shots; tutWeak = false; lastV = -1; } else TutEnd(); }
        void TutEnd() { tut = 0; PlayerPrefs.SetInt("tut", 1); PlayerPrefs.Save(); }
        float Para(Rect r, string s, float size, Color c, bool draw)
        {
            label.fontSize = Mathf.Max(8, (int)size); label.alignment = TextAnchor.UpperLeft; label.wordWrap = true; label.normal.textColor = c; float h = label.CalcHeight(new GUIContent(s), r.width); if (draw) GUI.Label(new Rect(r.x, r.y, r.width, h), s, label); label.wordWrap = false; return h;
        }
        bool TutGUI(float u, float W, float H, float w, float x, bool down, Rect goal, Rect fire)
        {
            Rect r = tut == 2 ? fire : goal;
            if (tut == 1) { var p = cam.WorldToScreenPoint(Art.P(-Board.W, Board.Y5, .1f)); var q = cam.WorldToScreenPoint(Art.P(Board.W, Board.Floor, .2f) + Vector3.down * .34f); r = Rect.MinMaxRect(p.x - u, H - p.y - u, q.x + u, H - q.y + u); }
            var dim = new Color(0, 0, 0, .58f); Fill(new Rect(0, 0, W, r.y), dim); Fill(new Rect(0, r.yMax, W, H - r.yMax), dim); Fill(new Rect(0, r.y, r.x, r.height), dim); Fill(new Rect(r.xMax, r.y, W - r.xMax, r.height), dim);
            float k = .7f * u * (1 + .35f * Mathf.Sin(Time.time * 6)); Fill(new Rect(r.x - k, r.y - k, r.width + 2 * k, k), Gold); Fill(new Rect(r.x - k, r.yMax, r.width + 2 * k, k), Gold); Fill(new Rect(r.x - k, r.y, k, r.height), Gold); Fill(new Rect(r.xMax, r.y, k, r.height), Gold);
            bool touch = Application.isMobilePlatform; string a, b;
            if (tut == 1) { a = T("讓彈珠掉進亮紅燈的槽"); b = T("掉進去就得分，還會多拿彈珠。"); }
            else if (tut == 3) { a = g.RoundHit > 0 ? T("命中了！彈珠變多了") : T("沒中沒關係，再試幾次"); b = T("彈珠用完就結算，分數越高，獎品越好。"); }
            else if (power > .5f) { a = T("就是現在，放開！"); b = T("按越久射得越遠。力道條過了斜線區就放開。"); }
            else if (tutWeak) { a = T("力道太小，彈珠掉回來了"); b = T("彈珠還給你了。再按久一點，過了斜線區才放開。"); }
            else { a = touch ? T("按住黃色按鈕，再放開") : T("按住空白鍵或黃色按鈕"); b = T("按越久射得越遠。力道條過了斜線區就放開。"); }
            float bw = w - 10 * u, bx = x + 5 * u, tx = bx + 5 * u, tw = bw - 10 * u; var z = new Rect(tx, 0, tw, 0); float h1 = Para(z, a, 5.4f * u, Color.black, false), h2 = Para(z, b, 4.1f * u, Color.black, false), bh = 9 * u + h1 + 1.5f * u + h2 + 15 * u, by = r.y - bh - 4 * u; if (by < 2 * u) by = Mathf.Min(r.yMax + 4 * u, H - bh - 2 * u);
            Fill(new Rect(bx - .6f * u, by - .6f * u, bw + 1.2f * u, bh + 1.2f * u), Gold); Fill(new Rect(bx, by, bw, bh), Hex(0xfff6e0)); Text(new Rect(tx, by + 2 * u, tw, 6 * u), T("新手引導 {0}／3", tut), 3.4f * u, Hex(0xb0331a), TextAnchor.MiddleLeft);
            float y = by + 8.5f * u; z.y = y; Para(z, a, 5.4f * u, Hex(0x3a1a08), true); z.y = y + h1 + 1.5f * u; Para(z, b, 4.1f * u, Hex(0x6a4a30), true); y = by + bh - 12 * u; bool used = false;
            if (Button(new Rect(tx, y, 24 * u, 9 * u), T("略過"), 4 * u, new Color(0, 0, 0, .1f), Hex(0x6a4a30), down)) { TutEnd(); used = true; }
            else if (tut != 2 && Button(new Rect(tx + tw - 36 * u, y, 36 * u, 9 * u), tut == 1 ? T("下一步") : T("開始玩"), 4.4f * u, Hex(0xd0301c), Color.white, down)) { TutNext(); used = true; }
            return used;
        }

        void OnGUI()
        {
            if (label == null) label = new GUIStyle(GUI.skin.label) { richText = false, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
            var e = Event.current; float u = U, W = Screen.width, H = Screen.height, w = Mathf.Min(W, 100 * u), x = (W - w) / 2; bool down = e.type == EventType.MouseDown && e.button == 0, used = false;
            if (cabOpen) { if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { if (cab.Zoom != null) cab.Unzoom(); else CloseCab(); e.Use(); return; } CabGUI(e, u, W, H, w, x, down); if (down) e.Use(); return; }
            if (avOpen) { if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) CloseAvatars(); else AvatarGUI(u, W, H, w, x, down); if (down) e.Use(); return; }
            if (rankOpen) { if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) rankOpen = false; RankGUI(u, W, H, w, x, down); if (down) e.Use(); return; }
            if (setOpen) { if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) setOpen = false; SetGUI(u, W, H, w, x, down); if (down) e.Use(); return; }
            if (helpOpen) { HelpGUI(e, u, W, H, w, x, down); if (down || e.type == EventType.KeyDown) e.Use(); return; }
            if (quitAsk) { QuitGUI(e, u, W, H, w, x, down); if (down || e.type == EventType.KeyDown) e.Use(); return; }
            if (!editing && !stage.On && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { AskQuit(); e.Use(); return; } // 電腦的 Esc、Android 的返回鍵
            if (!editing && e.type == EventType.KeyDown && e.keyCode == KeyCode.Space) { if (!space) { space = true; Press(); } e.Use(); return; } if (e.rawType == EventType.KeyUp && e.keyCode == KeyCode.Space) space = false;
            if (e.rawType == EventType.KeyUp && e.keyCode == KeyCode.Space || e.rawType == EventType.MouseUp && e.button == 0) { if (power >= 0) { Release(); return; } }
            if (stage.On) { StageGUI(u, W, H, w, x, down); if (down) e.Use(); return; }
            bool modal = g.Over != Overlay.None || g.Phase == Phase.Over;
            if (!modal)
            {
                bool tip = tut > 0 && g.Phase == Phase.Ready, shoot = down && !(tip && tut != 2), hit = down; if (tip) down = false; // 引導時只有引導的按鈕能按，第 2 步另外開放發射
                // 上排：下一個獎品、聲音開關
                int p = g.Prize; if (FaceButton(new Rect(x + 2.5f * u, 1 * u, 9 * u, 9 * u), down)) { OpenAvatars(); used = true; } Text(new Rect(x + 13 * u, 2 * u, w * .47f, 7 * u), p < 5 ? T("再 {0} 分拿到{1}", (Game.PrizeMin[p + 1] - g.Score).ToString("N0"), T(PrizeName[p + 1])) : T("已經拿到最高獎：傳說獎品！"), 4 * u, Gold, TextAnchor.MiddleLeft);
                if (Button(new Rect(x + w - 37 * u, 1.5f * u, 16 * u, 8 * u), T("設定"), 3.6f * u, new Color(0, 0, 0, .35f), Color.white, down)) { power = -1; setOpen = true; used = true; }
                if (Button(new Rect(x + w - 20 * u, 1.5f * u, 17 * u, 8 * u), sureAt > Time.time ? T("確定重來？") : T("重新開始"), 3.6f * u, sureAt > Time.time ? Red : new Color(0, 0, 0, .35f), Color.white, down)) { if (g.Shots > 0 && sureAt <= Time.time) sureAt = Time.time + 3; else { sureAt = 0; Restart(); } used = true; } // 已有進度時要按第二下確認
                // 下排：訊息、特殊珠、力道、發射
                Text(new Rect(x, H - 33 * u, w, 7 * u), msg, 4.3f * u, Color.white, TextAnchor.MiddleCenter, true);
                for (int k = 1; k < 4; k++) { var r = new Rect(x + 3 * u + (k - 1) * 18.95f * u, H - 25.5f * u, 18.2f * u, 7 * u); bool sel = g.Sel == (Power)k; bool hitPw = Button(r, "", 3.5f * u, sel ? Gold : new Color(0, 0, 0, g.Bag[k] > 0 ? .5f : .22f), Color.white, down); PowerIcon(new Rect(r.x + .5f * u, r.y + .4f * u, 6.2f * u, 6.2f * u), k, g.Bag[k] > 0 ? 1 : .35f); Text(new Rect(r.x + 7.1f * u, r.y, r.width - 7.6f * u, r.height), T(PowerShort[k]) + " ×" + g.Bag[k], 3.5f * u, sel ? Color.black : g.Bag[k] > 0 ? Color.white : Color.gray); if (hitPw) { if (power < 0) { g.Pick((Power)k); if (g.Sel == (Power)k) msg = T("裝上{0}：{1}", T(PowerName[k]), T(PowerNote[k])); else if (g.Sel == Power.None) msg = T("換回一般彈珠"); } used = true; } }
                if (Button(new Rect(x + 59.85f * u, H - 25.5f * u, 18.2f * u, 7 * u), T("排行榜"), 3.5f * u, Hex(0x1c5a8a), Color.white, down)) { OpenRank(); used = true; }
                if (Button(new Rect(x + 78.8f * u, H - 25.5f * u, 18.2f * u, 7 * u), T("收藏") + " " + col.Owned + "/" + Collection.All, 3.5f * u, Hex(0x7a2416), Gold, down)) { OpenCab(); used = true; }
                var bar = new Rect(x + 3 * u, H - 17.5f * u, w - 6 * u, 2.2f * u); Fill(bar, new Color(0, 0, 0, .5f)); Fill(new Rect(bar.x, bar.y, bar.width * .465f, bar.height), new Color(1, 1, 1, .18f)); if (power > 0) Fill(new Rect(bar.x, bar.y, bar.width * power, bar.height), Color.Lerp(Gold, Red, power));
                var fire = new Rect(x + 3 * u, H - 14.5f * u, w - 6 * u, 12 * u); Fill(new Rect(fire.x, fire.yMax - u, fire.width, u), Hex(0xb88a00)); if (Button(new Rect(fire.x, fire.y, fire.width, fire.height - u), T(power >= 0 ? "放開發射！" : "按住蓄力，放開發射"), 5.2f * u, power >= 0 ? Hex(0xff9d3f) : Gold, Hex(0x3a2000), shoot)) { Press(); used = true; }
                foreach (var q in pops) { float t = Time.time - q.At, s = (5 + 2.2f * q.Tier) * u * (t < .15f ? .5f + t / .15f * .7f : Mathf.Max(1, 1.2f - (t - .15f))); var v = cam.WorldToScreenPoint(q.P); Text(new Rect(v.x - W, H - v.y - t * 9 * u - 50, 2 * W, 100), q.S, s, new Color(1, .88f, .3f, Mathf.Clamp01((1.3f - t) * 3)), TextAnchor.MiddleCenter, true); }
                if (tip && TutGUI(u, W, H, w, x, hit, new Rect(x + 2 * u, 1.5f * u, w * .58f, 8 * u), new Rect(bar.x, bar.y - u, bar.width, fire.yMax - bar.y + 2 * u))) used = true;
            }
            else
            {
                if (g.Over == Overlay.Slot)
                {
                    float cy = H - cam.WorldToScreenPoint(slot.Caption).y; bool hot = doneAt > 0 && Jackpot || doneAt == 0 && reelHit == 2 && Reach;
                    Text(new Rect(x, cy, w, 9 * u), doneAt > 0 ? Jackpot ? T("大獎！獲得 {0} 顆彈珠", Game.Jack) : T("沒有中獎，下次再來") : reelHit == 2 && Reach ? T("前兩個相同…！") : stopped ? T("轉輪停下中") : T("三個相同送 {0} 顆，按一下停輪", Game.Jack), (hot ? 6.5f : 5) * u, hot ? Gold : Color.white, TextAnchor.MiddleCenter, true);
                }
                else if (g.Over == Overlay.Chest) Text(new Rect(x, H - cam.WorldToScreenPoint(chest.Caption).y, w, 14 * u), opened ? T("得到{0}！", T(PowerName[(int)g.Loot])) + "\n" + T(PowerNote[(int)g.Loot]) : T("撿到寶盒！按一下打開"), 5.5f * u, Color.white, TextAnchor.MiddleCenter, true);
                else
                {
                    Text(new Rect(x, H * .14f, w, 12 * u), revealed ? T(g.Prize == 5 ? "傳說！{0}" : kind == 3 ? "稀有！{0}" : "獲得{0}！", T(Collection.Name[g.Prize][kind])) : "", 9 * u, Gold, TextAnchor.MiddleCenter, true); if (revealed && fresh) Text(new Rect(x, H * .14f + 11 * u, w, 7 * u), unlocked >= 0 ? T("集滿{0}！解鎖「{1}」彈珠，已換上", T(Collection.Tier[unlocked]), T(Collection.Skins[unlocked][0])) : T("新收藏 {0}／{1}", col.Owned, Collection.All), 5 * u, Green, TextAnchor.MiddleCenter, true); Text(new Rect(x, H * .66f, w, 12 * u), T("{0} 分", ((int)(g.Score * Mathf.Clamp01((Time.time - overAt) / 1.1f))).ToString("N0")), 11 * u, Color.white, TextAnchor.MiddleCenter, true);
                    Text(new Rect(x, H * .66f + 12 * u, w, 7 * u), (newBest ? T("打破最高分！") : T("最高紀錄 {0} 分", best.ToString("N0"))) + (gotAv > 0 ? "　" + T("解鎖新頭像：{0}", T(Avatars.NameOf(gotAv))) : ""), 5 * u, newBest ? Gold : Color.white, TextAnchor.MiddleCenter, true);
                    if (revealed)
                    {
                        if (CanQuit && Button(new Rect(x + w - 20 * u, 1.5f * u, 17 * u, 8 * u), T("離開"), 3.6f * u, new Color(0, 0, 0, .35f), Color.white, down)) { AskQuit(); e.Use(); return; }
                        bool name = NameGUI(e, u, x, w, H * .66f + 19.5f * u, down); if (e.type == EventType.Used) return; var again = new Rect(x + 56 * u, H - 15 * u, 40 * u, 12 * u); Button(again, T("再玩一局"), 5.6f * u, Gold, Hex(0x3a2000), false);
                        if (Button(new Rect(x + 4 * u, H - 15 * u, 24.5f * u, 12 * u), T("收藏櫃"), 4.6f * u, Hex(0x7a2416), Gold, down)) { OpenCab(); e.Use(); return; }
                        if (Button(new Rect(x + 30 * u, H - 15 * u, 24.5f * u, 12 * u), T("排行榜"), 4.6f * u, Hex(0x1c5a8a), Color.white, down)) { OpenRank(); e.Use(); return; }
                        if (down) { if (name) return; GUI.FocusControl(""); editing = false; if (askName && !again.Contains(e.mousePosition)) { e.Use(); return; } } // 有名字欄時，只有按鈕能進下一局，避免誤觸
                    }
                }
                if (down) { Press(); used = true; }
            }
            if (used) e.Use();
        }
    }
}
