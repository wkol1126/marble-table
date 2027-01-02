using System.Collections.Generic;
using Marble.Core;
using UnityEngine;

namespace Marble.View
{
    /// <summary>頒獎台（本週前三名）和名人堂的 3D 舞台，離彈珠檯很遠，播放時鏡頭移過去。時間點和網頁版相同。</summary>
    public sealed class Stage
    {
        public const float PodiumEnd = 3.4f, HallEnd = 4.9f, Slam = 1.95f, Title = 4.1f; static readonly Vector3 Home = new Vector3(400, 0, 0);
        // 和 blender/ceremony.py 的 HIGH 相同；編號 0 是冠軍
        static readonly float[] High = { 1.5f, 1.1f, .8f }, X = { 0, -2.05f, 2.05f }, Appear = { 1.3f, 1, .7f }; public static readonly float[] CupAt = { 2.9f, 2.4f, 1.9f };
        readonly Art art; readonly Sfx sfx; readonly ParticleSystem foam, paper; Transform root; readonly Transform[] block = new Transform[3], man = new Transform[3], cup = new Transform[3], arm = new Transform[6], leaf = new Transform[22], veil = new Transform[2]; int face; Transform bottle, medal, ball, plaque, lit; float t0, sprayTill, popAt; int beat; double owed;
        public bool On { get; private set; } public bool Hall { get; private set; } public int Rank { get; private set; } public List<Row> Rows { get; private set; } public bool Popped { get { return popAt > 0; } } public float PopAge { get { return Time.time - popAt; } }
        public Bounds Box { get { return Hall ? new Bounds(Home + new Vector3(0, 3.45f, 0), new Vector3(7.5f, 8.1f, 2)) : new Bounds(Home + new Vector3(0, 2.4f, 0), new Vector3(7.1f, 6.1f, 2.6f)); } }
        public float T { get { return Time.time - t0; } } public bool Done { get { return T >= (Hall ? HallEnd : PodiumEnd); } }

        public Stage(Art a, Sfx s, BoardView v) { art = a; sfx = s; foam = v.NewSparks(null, 900, .55f); paper = v.NewSparks(null, 500, .12f); }
        static float Ease(float x) { x = Mathf.Clamp01(x); return 1 - (1 - x) * (1 - x) * (1 - x); }
        static float Pop(float x) { x = Mathf.Clamp01(x) - 1; return 1 + 2.7f * x * x * x + 1.7f * x * x; }
        static Vector3 Flat(float k) { return Vector3.one * Mathf.Max(.0001f, k); }

        /// <summary>rank 從 0 起；rows 是那份榜現在的樣子。</summary>
        public void Open(bool hall, List<Row> rows, int rank)
        {
            Close(); On = true; Hall = hall; Rows = rows; Rank = rank; t0 = Time.time; popAt = sprayTill = 0; beat = 0; owed = 0; root = new GameObject("Stage").transform; root.position = Home;
            if (hall)
            {
                art.Spawn("hall_back", root, Vector3.zero); for (int i = 0; i < 10; i++) if (i != rank) art.Spawn("hall_cell", root, Cell(i)); else { art.Spawn("hall_cell", root, Cell(i)); lit = art.Spawn("hall_lit", root, Cell(i) + Vector3.back * .03f, .0001f); }
                for (int i = 0; i < 2; i++) veil[i] = art.Spawn("curtain", root, new Vector3(i == 0 ? -2.75f : 2.75f, 0, 0)); medal = art.Spawn("medal", root, new Vector3(0, 9, -.15f)); face = Avatars.Valid(rows[rank].A); ball = face == 0 ? art.Spawn("marble", root, new Vector3(0, 9, -.25f), .6f / (float)(Board.R * Art.K)) : Bust(face, root, new Vector3(0, 9, -.3f), .66f); plaque = art.Spawn("plaque", root, new Vector3(0, 1.3f, -.25f), .0001f);
                for (int i = 0; i < 22; i++) { float s = i < 11 ? -1 : 1, a = (-78 + i % 11 * 15.5f) * Mathf.Deg2Rad; leaf[i] = art.Spawn("leaf", root, new Vector3(s * 1.32f * Mathf.Cos(a), 3.35f + 1.32f * Mathf.Sin(a), -.2f), .0001f); leaf[i].localRotation = Quaternion.Euler(0, 0, s * (a * Mathf.Rad2Deg - 28)); }
                sfx.Hall();
            }
            else
            {
                art.Spawn("podium_back", root, Vector3.zero);
                for (int i = 0; i < 3; i++)
                {
                    block[i] = art.Spawn("podium_" + i, root, new Vector3(X[i], 0, 0)); if (i >= rows.Count) continue; man[i] = art.Spawn("racer_" + i, root, Vector3.zero, .0001f); Head(man[i], i, rows[i].A); cup[i] = art.Spawn("cup_" + i, root, Vector3.zero, .0001f);
                    for (int k = 0; k < 2; k++) arm[i * 2 + k] = art.Spawn("racer_arm_" + i, man[i], new Vector3(k == 0 ? -.3f : .3f, .93f, 0));
                }
                bottle = art.Spawn("bottle", root, Vector3.zero, .0001f); sfx.Fanfare();
            }
            Frame();
        }
        /// <summary>頭像的立體模型，中心在 at、半徑約 size。</summary>
        Transform Bust(int k, Transform parent, Vector3 at, float size)
        {
            if (k < Avatars.Roles) return art.Spawn("avatar_" + k, parent, at, size); var hold = new GameObject("Face").transform; hold.SetParent(parent, false); hold.localPosition = at; art.Spawn("prize_" + Avatars.TierOf(k) + "_" + (k - Avatars.Roles) % 4, hold, new Vector3(0, -.52f * size * 1.7f, 0), size * 1.7f); return hold;
        }
        /// <summary>頒獎台角色的頭：經典彈珠是戴帽子的賽車手，其餘換成玩家的頭像。</summary>
        void Head(Transform body, int i, int k) { k = Avatars.Valid(k); if (k == 0) art.Spawn("racer_head_" + i, body, new Vector3(0, 1.3f, 0)); else Bust(k, body, new Vector3(0, 1.37f, 0), .4f); }
        static Vector3 Cell(int i) { return new Vector3(-2.7f + i * .6f, 6.55f, .3f); }
        public void Close()
        {
            On = false; if (root != null) Object.Destroy(root.gameObject); root = null; foam.Clear(); paper.Clear(); for (int i = 0; i < 3; i++) block[i] = man[i] = cup[i] = null; for (int i = 0; i < 6; i++) arm[i] = null; bottle = medal = ball = plaque = lit = null;
        }
        /// <summary>動畫還沒完就直接跳到結尾。</summary>
        public void Skip() { t0 = Time.time - (Hall ? HallEnd : PodiumEnd); beat = 9; }
        public void Spray() { if (popAt <= 0) { popAt = Time.time; sfx.Cork(); } else sfx.Spray(); sprayTill = Mathf.Min(Time.time + 3.2f, Mathf.Max(Time.time, sprayTill) + 1.5f); }

        /// <summary>每格呼叫；傳回 true 表示金牌剛撞上牆，畫面要震動。</summary>
        public bool Frame() { return Hall ? HallFrame(T) : Podium(T); }

        bool Podium(float t)
        {
            for (int i = 0; i < 3; i++)
            {
                float up = Mathf.Max(.01f, Ease((t - Appear[i] + .5f) / .5f)); block[i].localScale = new Vector3(1, up, 1); if (man[i] == null) continue;
                float show = t > Appear[i] ? Pop((t - Appear[i]) / .35f) : 0, lift = Ease((t - CupAt[i] + .35f) / .45f), jump = i == Rank && t > PodiumEnd ? Mathf.Abs(Mathf.Sin((t - PodiumEnd) * 5)) * .16f : 0; var foot = new Vector3(X[i], High[i] * up + jump, -.1f); man[i].localPosition = foot; man[i].localScale = Flat(show * 1.1f); man[i].localRotation = Quaternion.Euler(0, Mathf.Sin(t * 1.4f + i) * 8 * lift, 0);
                for (int k = 0; k < 2; k++) { float s = k == 0 ? -1 : 1, a = Mathf.Lerp(155, 14 + 5 * Mathf.Sin(t * 6 + i), lift); arm[i * 2 + k].localRotation = Quaternion.Euler(0, 0, -s * a); }
                float c = t > CupAt[i] ? Pop((t - CupAt[i]) / .35f) : 0; cup[i].position = arm[i * 2].TransformPoint(new Vector3(0, .5f, 0)); cup[i].localScale = Flat(c);
                if (i == 0) { var hand = arm[1].TransformPoint(new Vector3(0, .36f, -.06f)); bool spray = Time.time < sprayTill; bottle.position = hand; bottle.localScale = Flat(c); bottle.localRotation = Quaternion.Euler(spray ? -18 : 0, 0, spray ? Mathf.Sin(t * 9) * 22 : -6); if (spray) Foam(); }
            }
            while (beat < 3 && t > CupAt[2 - beat]) { sfx.Cheer(beat++); } if (t > CupAt[0]) Paper(t < CupAt[0] + 3 || Popped && Time.time - popAt < 4 ? 70 : 14, 5.2f); return false;
        }
        void Foam()
        {
            var mouth = bottle.TransformPoint(new Vector3(0, .82f, 0)); owed += Time.deltaTime * 260; for (; owed >= 1; owed--) { var v = (bottle.up + Random.insideUnitSphere * .22f) * Random.Range(3.6f, 5.6f); v.z -= Random.Range(0, 1.2f); foam.Emit(new ParticleSystem.EmitParams { position = mouth, velocity = v, startColor = Color.Lerp(Color.white, new Color(1, .9f, .6f), Random.value), startSize = Random.Range(.05f, .16f), startLifetime = Random.Range(.7f, 1.6f) }, 1); }
        }
        float paperDebt;
        void Paper(float rate, float top)
        {
            paperDebt += Time.deltaTime * rate; for (; paperDebt >= 1; paperDebt--) paper.Emit(new ParticleSystem.EmitParams { position = Home + new Vector3(Random.Range(-3.3f, 3.3f), top, Random.Range(-1.4f, .6f)), velocity = new Vector3(Random.Range(-.4f, .4f), Random.Range(-1.2f, -.3f), 0), startColor = Hall ? Color.Lerp(new Color(1, .8f, .2f), new Color(1, .96f, .7f), Random.value) : Color.HSVToRGB(Random.value, .6f, 1), startSize = Random.Range(.06f, .13f), startLifetime = Random.Range(1.8f, 3) }, 1);
        }
        bool HallFrame(float t)
        {
            float open = Mathf.Lerp(1, .2f, Mathf.SmoothStep(0, 1, (t - .4f) / 1.3f)) * .77f, drop = Mathf.Clamp01((t - 1.6f) / (Slam - 1.6f)), y = Mathf.Lerp(9, 3.35f, drop * drop) + (t > Slam ? .12f * Mathf.Exp(-(t - Slam) * 7) * Mathf.Abs(Mathf.Sin((t - Slam) * 18)) : 0);
            veil[0].localScale = new Vector3(open, 1, 1); veil[1].localScale = new Vector3(-open, 1, 1); medal.gameObject.SetActive(t > 1.6f); ball.gameObject.SetActive(t > 1.6f); medal.localPosition = new Vector3(0, y, -.15f); ball.localPosition = new Vector3(0, y, face == 0 ? -.25f : -.3f); ball.localRotation = face == 0 ? Quaternion.Euler(20, t * 40, 0) : Quaternion.Euler(0, 14 * Mathf.Sin(t * 1.6f), 0);
            for (int i = 0; i < 22; i++) { float a = 2.15f + i % 11 * .095f; leaf[i].localScale = Flat(t > a ? Pop((t - a) / .3f) : 0); } plaque.localScale = Flat(t > 3.1f ? Pop((t - 3.1f) / .4f) : 0);
            lit.localScale = Flat(t > 4.4f ? Pop((t - 4.4f) / .35f) * (1 + .05f * Mathf.Sin(t * 5)) : 0); if (t > Title) Paper(t < Title + 3 ? 60 : 12, 6.1f); if (beat == 0 && t >= Slam) { beat = 1; return true; } return false;
        }
        // 文字位置（世界座標）
        public static Vector3 NameAt(int i) { return Home + new Vector3(X[i], -.29f, -1.45f); }
        public static Vector3 ScoreAt(int i) { return Home + new Vector3(X[i], -.51f, -1.45f); }
        public static Vector3 PlaqueAt(float dy) { return Home + new Vector3(0, 1.3f + dy, -.36f); }
    }
}
