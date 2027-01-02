using Marble.Core;
using UnityEngine;

namespace Marble.View
{
    /// <summary>開寶盒的演出（模型在 blender/chest.py）：落地、搖晃漏光、掀蓋、財寶噴出、強化珠升起，最後飛進下方的按鈕。</summary>
    public sealed class TreasureChest
    {
        static readonly Color[] Tone = { Color.white, new Color(.7f, .4f, 1), new Color(.15f, .95f, .65f), new Color(1, .5f, .15f) }; static readonly Color Warm = new Color(1, .84f, .35f);
        const float Land = .34f, Beat = 1.15f;
        readonly Art art; readonly Sfx sfx; readonly Transform cam, root, lid; readonly Transform[] loot = new Transform[34]; readonly Vector4[] seed; readonly InkSheet back, mid, front; readonly Light lamp;
        Transform ball; Power kind; float startAt, openAt, closeAt; int beat; bool landed; Vector3 flyFrom; float flySize;
        public bool On { get { return root.gameObject.activeSelf || ball != null; } }
        /// <summary>要不要把後面的檯面壓暗；強化珠飛回按鈕時就不用。</summary>
        public bool Dim { get { return root.gameObject.activeSelf; } }

        public TreasureChest(Art a, Transform camera, Sfx s)
        {
            art = a; cam = camera; sfx = s; root = new GameObject("Chest").transform; root.SetParent(cam, false); art.Spawn("chest_body", root, Vector3.zero); lid = art.Spawn("chest_lid", root, new Vector3(0, .96f, .76f));
            seed = new Vector4[loot.Length]; for (int i = 0; i < loot.Length; i++) { loot[i] = art.Spawn(i % 5 == 4 ? "chest_gem_" + i / 5 % 3 : "slot_coin", root, Vector3.zero, 1, false); seed[i] = new Vector4(Random.value, Random.value, Random.value, Random.value); }
            back = new InkSheet("ChestRays", cam, art, false, 3010); mid = new InkSheet("ChestBeam", cam, art, false, 3020); front = new InkSheet("ChestSparkle", cam, art, true, 3060);
            lamp = new GameObject("ChestLight").AddComponent<Light>(); lamp.type = LightType.Point; lamp.transform.SetParent(root, false); lamp.transform.localPosition = new Vector3(0, 1.7f, -1.3f); lamp.shadows = LightShadows.None; Hide();
        }
        void Hide() { root.gameObject.SetActive(false); back.Show(false); mid.Show(false); front.Show(false); }
        public void Kill() { Hide(); if (ball != null) Object.Destroy(ball.gameObject); ball = null; }

        public void Drop() { Kill(); startAt = Time.time; openAt = closeAt = 0; beat = 0; landed = false; root.gameObject.SetActive(true); back.Show(true); mid.Show(true); front.Show(true); }
        public void Open(Power k) { kind = k; openAt = Time.time; ball = art.Spawn(new[] { "", "ball_clone", "ball_navi", "ball_drill" }[(int)k], cam, new Vector3(0, 0, -5), 1, false); }
        public void Close() { closeAt = Time.time; if (ball != null) { flyFrom = ball.localPosition; flySize = ball.localScale.x; } }

        /// <summary>寶盒下方的位置，用來放說明文字。</summary>
        public Vector3 Caption { get { return root.TransformPoint(new Vector3(0, -.32f, 0)); } }
        static float Back(float f) { f = Mathf.Clamp01(f) - 1; return 1 + 2.7f * f * f * f + 1.7f * f * f; }
        static Color A(Color c, float a) { c.a = a; return c; }

        /// <summary>slot 是這種強化珠的按鈕在螢幕上的位置，珠子最後飛到那裡。</summary>
        public void Frame(Camera c, Vector2 slot)
        {
            if (!On) return; float t = Time.time, z = 8, high = 2 * z * Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad), wide = high * c.aspect, size = Mathf.Min(wide * .7f / 2.5f, high * .36f / 1.9f), k = t - startAt, o = openAt > 0 ? t - openAt : -1;
            if (closeAt > 0)
            {
                float f = (t - closeAt) / .42f, e = f * f * (3 - 2 * f); if (f >= 1) { Kill(); return; } Dismiss((t - closeAt) / .16f);
                if (ball != null) { var goal = cam.InverseTransformPoint(c.ScreenToWorldPoint(new Vector3(slot.x, slot.y, 7.5f))); ball.localPosition = Vector3.Lerp(flyFrom, goal, e) + new Vector3(.5f * Mathf.Sin(e * Mathf.PI), 0, 0); ball.localScale = Vector3.one * Mathf.Lerp(flySize, 1.2f * size, e); ball.localRotation = BoardView.Facing(kind, .5f); } return;
            }

            // 盒身：落下、壓扁、每隔一會兒跳一下；打開前先蹲低
            float y = k < Land ? 2.4f * (1 - k / Land * (k / Land)) : .22f * Mathf.Exp(-(k - Land) * 9) * Mathf.Abs(Mathf.Sin((k - Land) * 13)), squash = k < Land ? .06f : -.16f * Mathf.Exp(-(k - Land) * 10) * Mathf.Cos((k - Land) * 22), tilt = 0, gape = 0;
            if (!landed && k >= Land) { landed = true; sfx.ChestLand(); }
            if (o < 0 && k > .85f)
            {
                float p = (k - .85f) % Beat; int n = (int)((k - .85f) / Beat) + 1; if (n != beat) { beat = n; sfx.Rattle(); }
                if (p < .46f) { float q = Mathf.Sin(p / .46f * Mathf.PI); tilt = 4.5f * Mathf.Sin(p * 48) * q; y += .13f * Mathf.Abs(Mathf.Sin(p * 24)) * q; gape = 11 * q; }
            }
            if (o >= 0) { squash += o < .1f ? -1.4f * o : -.14f * Mathf.Exp(-(o - .1f) * 9) * Mathf.Cos((o - .1f) * 30); gape = o < .08f ? 0 : 106 * Back((o - .08f) / .38f) + 5 * Mathf.Exp(-(o - .08f) * 5) * Mathf.Sin(o * 30); }
            root.localPosition = new Vector3(0, -.2f * high + y * size, z); root.localScale = new Vector3(1 - squash * .5f, 1 + squash, 1 - squash * .5f) * size; root.localRotation = Quaternion.Euler(-15, 14 + (o < 0 ? 0 : -8 * Mathf.Clamp01(o * 3)), tilt); lid.localRotation = Quaternion.Euler(gape, 0, 0);

            float glow = o >= 0 ? Mathf.Clamp01((o - .06f) / .2f) : gape / 11 * .35f; var tone = o >= 0 ? Color.Lerp(Warm, Tone[(int)kind], Mathf.Clamp01((o - .2f) / .4f)) : Warm; lamp.range = 5 * size; lamp.intensity = .5f + 1.5f * glow; lamp.color = Color.Lerp(Warm, tone, .5f);
            for (int i = 0; i < loot.Length; i++)
            {
                var s = seed[i]; float q = o - .12f - s.w * .16f; var p = new Vector3((s.x - .5f) * 1.4f + (s.x - .5f) * 3.4f * q, .8f + (4.2f + 2.6f * s.y) * q - 5.2f * q * q, -.1f - (.3f + 1.1f * s.z) * q); bool show = o >= 0 && q > 0 && p.y > -2.6f;
                if (loot[i].gameObject.activeSelf != show) loot[i].gameObject.SetActive(show); if (!show) continue; loot[i].localPosition = p; loot[i].localRotation = Quaternion.Euler(s.w * 360 + q * (300 + 400 * s.z), s.x * 360 + q * 220, s.y * 90);
            }

            // 強化珠：從盒裡升起，停在上方輕輕漂浮
            var mouth = new Vector3(0, -.2f * high + .92f * size, z); var top = new Vector3(0, .27f * high, 7.5f); float up = Back((o - .24f) / .5f); var at = Vector3.LerpUnclamped(mouth, top, o < .24f ? 0 : up); if (o > .74f) at.y += .03f * size * Mathf.Sin((o - .74f) * 3);
            if (ball != null) { ball.gameObject.SetActive(o > .24f); ball.localPosition = at; ball.localScale = Vector3.one * 8.6f * size * Mathf.Clamp01((o - .2f) / .4f); ball.localRotation = BoardView.Facing(kind, .5f); }
            Light(mouth, at, tone, glow, o, t, size, high);
        }
        void Dismiss(float f) { if (f >= 1) { Hide(); return; } root.localScale *= Mathf.Max(.6f, 1 - f * .25f); back.Show(false); mid.Show(false); front.Show(false); }

        void Light(Vector3 mouth, Vector3 at, Color tone, float glow, float o, float t, float size, float high)
        {
            back.Ink.Clear(); mid.Ink.Clear(); front.Ink.Clear(); float rise = Mathf.Clamp01((o - .25f) / .45f);
            if (rise > 0)
            {
                var p = at; p.z = 9.25f; p.y *= 9.25f / at.z; float r = high * .62f * rise; back.Ink.Disc(p, r * .75f, A(tone, .55f), A(tone, 0));
                for (int i = 0; i < 12; i++) { float a = t * .35f + i * Mathf.PI / 6, b = -t * .22f + i * Mathf.PI / 6 + .2f, w = .09f + .035f * Mathf.Sin(t * 2 + i * 2.1f); back.Ink.Fan(p, r * 1.25f, a - w, a + w, A(Color.Lerp(tone, Color.white, .55f), .5f), A(tone, 0), A(tone, 0)); back.Ink.Fan(p, r, b - w * .6f, b + w * .6f, A(Warm, .45f), A(Warm, 0), A(Warm, 0)); }
            }
            // 盒口往上的光柱：三層疊出柔和的邊緣，前緣會被盒身擋住
            if (glow > 0) for (int l = 0; l < 3; l++)
            {
                const int n = 8; var q = new Vector3[n]; float len = (o >= 0 ? 2.6f * glow : .5f + 1.2f * glow) * size, w0 = (1.02f - .2f * l) * size, w1 = (1.5f - .38f * l) * size; for (int i = 0; i < n; i++) q[i] = mouth + new Vector3(0, len * i / (n - 1) - .1f * size, 0);
                mid.Ink.Strip(q, i => Mathf.Lerp(w0, w1, i / (n - 1f)), i => A(Color.Lerp(Color.white, l == 2 ? Warm : tone, .35f + .65f * i / (n - 1f)), glow * (o >= 0 ? .3f : .7f) * (1 - i / (n - 1f))));
            }
            if (o < 0) { front.Ink.Clear(); Up(); return; }
            float f = Mathf.Clamp01((o - .1f) / .3f); if (o > .1f && f < 1) { float e = 1 - (1 - f) * (1 - f); front.Ink.Disc(mouth, (.4f + 1.5f * e) * size, A(Color.white, .9f * (1 - f)), A(Warm, 0)); }
            float g = Mathf.Clamp01((o - .62f) / .5f); if (g > 0 && g < 1) { float e = 1 - (1 - g) * (1 - g); front.Ink.Ring(at, (.7f + 1.2f * e) * size, .05f * size * (1 - g), A(tone, 1 - g)); front.Ink.Ring(at, (.7f + 1.2f * e) * size, .018f * size * (1 - g), A(Color.white, 1 - g)); }
            // 珠子周圍閃爍的星光
            if (rise > .6f) for (int i = 0; i < 14; i++)
            {
                var s = seed[i]; float ph = (t * (.7f + .5f * s.x) + s.y) % 1, a = s.z * 6.28f + Mathf.Floor(t * (.7f + .5f * s.x) + s.y) * 2.4f, d = (.85f + .7f * s.w) * size, v = Mathf.Sin(ph * Mathf.PI) * .17f * size; var p = at + new Vector3(Mathf.Cos(a) * d, Mathf.Sin(a) * d, 0);
                foreach (var ax in new[] { Vector3.up, Vector3.right }) front.Ink.Strip(new[] { p - ax * v, p, p + ax * v }, j => j == 1 ? v * .2f : 0, j => j == 1 ? Color.white : A(Color.Lerp(tone, Color.white, .4f), .7f));
            }
            Up();
        }
        void Up() { back.Upload(); mid.Upload(); front.Upload(); }
    }
}
