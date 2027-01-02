using Marble.Core;
using UnityEngine;

namespace Marble.View
{
    /// <summary>立體的吃角子老虎機（模型在 blender/slot.py）。只管畫面，結果由 Game.Spin 決定。</summary>
    public sealed class SlotMachine
    {
        static readonly float[] X = { -1.14f, 0, 1.14f };
        readonly Art art; readonly Transform cam, root, lever, rays; readonly Transform[] reel = new Transform[3], button = new Transform[3], mark = new Transform[3], title = new Transform[2], ball = new Transform[Game.Jack], coin = new Transform[36]; readonly Transform[] on, off; readonly Light lamp; readonly Vector4[] seed;
        readonly float[] from = new float[3], to = new float[3], end = new float[3]; float openAt, stopAt, closeAt = -9, size = 1, bump; int hit;
        /// <summary>畫面上看得到（包含關閉時縮小的過程）。</summary>
        public bool On { get { return root.gameObject.activeSelf; } }

        public SlotMachine(Art a, Transform camera)
        {
            art = a; cam = camera; root = new GameObject("Slot").transform; root.SetParent(cam, false); art.Spawn("slot_body", root, Vector3.zero);
            for (int i = 0; i < 2; i++) title[i] = art.Spawn("slot_title_" + i, root, Vector3.zero, 1, false);
            for (int i = 0; i < 3; i++) { reel[i] = art.Spawn("slot_reel", root, new Vector3(X[i], 0, .78f)); art.Spawn("slot_ring", root, new Vector3(X[i], -.98f, -.3f)); button[i] = art.Spawn("slot_button", root, new Vector3(X[i], -.98f, -.3f)); mark[i] = art.Spawn("slot_mark", root, new Vector3(X[i], 0, 0), 1, false); }
            art.Spawn("slot_hub", root, new Vector3(1.98f, -.15f, .3f)); lever = art.Spawn("slot_lever", root, new Vector3(2.02f, -.15f, .3f));
            on = new Transform[24]; off = new Transform[24]; for (int i = 0; i < 24; i++) { var p = i < 11 ? new Vector3(-1.6f + .32f * i, 1.83f, -.34f) : i == 11 ? new Vector3(1.6f, 1.51f, -.34f) : i < 23 ? new Vector3(1.6f - .32f * (i - 12), 1.19f, -.34f) : new Vector3(-1.6f, 1.51f, -.34f); on[i] = art.Spawn("slot_bulb_on", root, p, 1, false); off[i] = art.Spawn("slot_bulb_off", root, p, 1, false); } // 繞招牌一圈，順時針
            rays = art.Spawn("slot_rays", cam, new Vector3(0, 0, 9.3f), 1, false); for (int i = 0; i < ball.Length; i++) ball[i] = art.Spawn("marble", root, Vector3.zero, 2); seed = new Vector4[coin.Length]; for (int i = 0; i < coin.Length; i++) { coin[i] = art.Spawn("slot_coin", cam, Vector3.zero, 1, false); seed[i] = new Vector4(Random.value, Random.value, Random.value, Random.value); }
            lamp = new GameObject("SlotLight").AddComponent<Light>(); lamp.type = LightType.Point; lamp.transform.SetParent(root, false); lamp.transform.localPosition = new Vector3(0, .5f, -2.6f); lamp.shadows = LightShadows.None;
            Hide();
        }
        void Hide() { root.gameObject.SetActive(false); rays.gameObject.SetActive(false); foreach (var c in coin) c.gameObject.SetActive(false); }

        public void Open() { openAt = Time.time; stopAt = 0; closeAt = -9; hit = 0; bump = 0; root.gameObject.SetActive(true); }
        public void Close() { closeAt = Time.time; }

        /// <summary>轉輪 i 在時間 t 停在第幾個圖案（小數是還在轉）。</summary>
        float At(int i, float t)
        {
            if (stopAt <= 0) return (t - openAt) * (13 + i * 2) + i * 2; float f = Mathf.Clamp01((t - stopAt) / (end[i] - stopAt)), e = 1 - f; float p = to[i] + (from[i] - to[i]) * e * e * e;
            if (f >= 1) { float k = t - end[i]; p += .1f * Mathf.Exp(-k * 11) * Mathf.Sin(k * 38); } return p; // 停下時齒輪卡住的回彈
        }
        /// <summary>拉下拉桿：ends 是三個轉輪停下的時間。</summary>
        public void Stop(int[] result, float[] ends)
        {
            float t = Time.time; for (int i = 0; i < 3; i++) { from[i] = At(i, t); end[i] = ends[i]; int k = Mathf.CeilToInt(from[i] + (13 + i * 2) * (ends[i] - t) / 3); while ((k % Game.Symbols + Game.Symbols) % Game.Symbols != result[i]) k++; to[i] = k; } stopAt = t;
        }
        /// <summary>第 i 個轉輪停了：機台震一下。</summary>
        public void Hit(int i) { hit = i + 1; bump = Time.time; }

        /// <summary>機台底部下方的位置，用來放說明文字。</summary>
        public Vector3 Caption { get { return root.TransformPoint(new Vector3(0, -2.4f, -.3f)); } }

        /// <summary>reach 是前兩個相同；doneAt 大於 0 表示全部停下，win 是中獎。</summary>
        public void Frame(Camera c, float doneAt, bool reach, bool win)
        {
            if (!On) return; float t = Time.time, z = 8, high = 2 * z * Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad), wide = high * c.aspect; win &= doneAt > 0; float w = win ? t - doneAt : 0;
            size = Mathf.Min(wide * .94f / 4.5f, high * .6f / 4.15f); float k = Mathf.Clamp01((t - openAt) / .34f) - 1, pop = .4f + .6f * (1 + 2.7f * k * k * k + 1.7f * k * k);
            if (closeAt > 0) { pop = 1 - (t - closeAt) / .16f; if (pop <= 0) { Hide(); return; } } else if (win) pop = 1 + .018f * Mathf.Sin(w * 14);
            float q = t - bump, jolt = bump > 0 && q < .25f ? .05f * Mathf.Exp(-q * 14) * Mathf.Cos(q * 60) : 0; root.localScale = Vector3.one * size * pop; root.localPosition = new Vector3(-.1f * size, high * .05f - jolt * size, z); root.localRotation = Quaternion.Euler(3, 5 * Mathf.Sin((t - openAt) * .9f), win ? 1.2f * Mathf.Sin(w * 9) : 0);

            for (int i = 0; i < 3; i++)
            {
                reel[i].localRotation = Quaternion.Euler(-60 * At(i, t), 0, 0); button[i].localPosition = new Vector3(X[i], -.98f, -.3f + (hit > i ? .075f : 0));
                bool m = win ? (int)(t * 8) % 2 == 0 : reach && hit == 2 && i < 2 && (int)(t * 6) % 2 == 0; if (mark[i].gameObject.activeSelf != m) mark[i].gameObject.SetActive(m);
            }
            float pull = stopAt > 0 ? t - stopAt : 9; lever.localRotation = Quaternion.Euler(-68 * (pull < .14f ? pull / .14f : Mathf.Clamp01(1 - (pull - .14f) / .5f)), 0, 0);
            bool big = win && (int)(w * 5) % 4 != 3; title[0].gameObject.SetActive(!win); title[1].gameObject.SetActive(big);
            int step = (int)(t * (win ? 14 : stopAt > 0 ? 9 : 5)); for (int i = 0; i < 24; i++) { bool lit = win ? (i + step) % 2 == 0 : (i - step % 4 + 4) % 4 < 2; if (on[i].gameObject.activeSelf != lit) { on[i].gameObject.SetActive(lit); off[i].gameObject.SetActive(!lit); } else if (off[i].gameObject.activeSelf == lit) off[i].gameObject.SetActive(!lit); }
            lamp.range = 6 * size; lamp.intensity = win ? 1.5f + .6f * Mathf.Sin(w * 16) : .8f; lamp.color = win ? Color.HSVToRGB(.02f + .12f * Mathf.Repeat(w * .8f, 1), .45f, 1) : new Color(1, .9f, .72f);

            // 中獎：八顆彈珠從出珠口滾進托盤，金幣從天而降，背後是旋轉的光芒
            for (int i = 0; i < ball.Length; i++)
            {
                float f = (w - .45f - i * .16f) / .42f; bool show = win && f > 0; if (ball[i].gameObject.activeSelf != show) ball[i].gameObject.SetActive(show); if (!show) continue;
                int slot = (i * 3) % 8; float tx = -1.19f + .34f * slot, g = Mathf.Clamp01(f), b = f > 1 ? .12f * Mathf.Exp(-(f - 1) * 3) * Mathf.Abs(Mathf.Sin((f - 1) * 7)) : 0;
                ball[i].localPosition = new Vector3(Mathf.Lerp(0, tx, g), -1.43f - .3f * g * g + .14f * Mathf.Sin(g * Mathf.PI) + b, Mathf.Lerp(-.3f, -.72f, g)); ball[i].localRotation = Quaternion.Euler(-200 * g, 40 * i, -tx * 300 * g);
            }
            bool rain = win && closeAt < 0; if (rays.gameObject.activeSelf != rain) rays.gameObject.SetActive(rain); if (rain) { rays.localRotation = Quaternion.Euler(0, 0, w * 28); rays.localScale = Vector3.one * Mathf.Min(1, w * 5); }
            for (int i = 0; i < coin.Length; i++)
            {
                if (coin[i].gameObject.activeSelf != rain) coin[i].gameObject.SetActive(rain); if (!rain) continue; var s = seed[i]; float d = s.z < .6f ? 8.9f : 5.6f, hh = high * d / z, y = hh * (.56f + s.y * .9f) - hh * (.32f + .2f * s.w) * w - hh * .1f * w * w; // 大部分在機台後面，少數飄過前面
                coin[i].localPosition = new Vector3((s.x - .5f) * hh * c.aspect * 1.05f, y, d); coin[i].localRotation = Quaternion.Euler(s.w * 360 + w * (200 + 260 * s.z), s.x * 360 + w * 150, 0); coin[i].localScale = Vector3.one * size * (d < 7 ? .75f : 1);
            }
        }
    }
}
