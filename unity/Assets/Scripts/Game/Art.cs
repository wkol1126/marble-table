using System;
using System.Collections.Generic;
using UnityEngine;

namespace Marble.View
{
    /// <summary>載入 Blender 做的模型與材質。方向和比例用模型裡的 mk0／mkx／mkz／mky 標記換算，不受匯入設定影響。</summary>
    public sealed class Art
    {
#pragma warning disable 0649
        [Serializable] sealed class Mat { public string name, color; public float metal, smooth, glow, alpha; }
        [Serializable] sealed class Table { public Mat[] items; }
#pragma warning restore 0649

        /// <summary>檯面公尺換成場景單位。</summary>
        public const float K = 10;
        readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>(); readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        readonly Quaternion fix; readonly float size; readonly Transform root; readonly Shader glow;

        public Art()
        {
            var lit = Resources.Load<Shader>("Shaders/MarbleLit"); glow = Resources.Load<Shader>("Shaders/MarbleGlow");
            foreach (var m in JsonUtility.FromJson<Table>(Resources.Load<TextAsset>("materials").text).items)
            {
                Color c; ColorUtility.TryParseHtmlString(m.color, out c); Material q;
                if (m.alpha < 1) { c.a = m.alpha; q = new Material(glow); q.SetColor("_Color", c); }
                else { q = new Material(lit); q.SetColor("_Color", c); q.SetFloat("_Metallic", m.metal); q.SetFloat("_Glossiness", m.smooth); q.SetFloat("_Glow", m.glow); q.enableInstancing = true; } // 一百多根釘子合併繪製
                q.name = m.name; mats[m.name] = q;
            }
            mats["wood"].SetTexture("_MainTex", Resources.Load<Texture2D>("board"));
            root = Resources.Load<GameObject>("marble_table").transform;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) parts[t.name] = t;
            Vector3 o = Pos("mk0"), x = Pos("mkx") - o, up = Pos("mkz") - o, back = Pos("mky") - o;
            size = 1 / x.magnitude; fix = Quaternion.Inverse(Quaternion.LookRotation(back, up));
            if (Vector3.Dot((fix * x).normalized, Vector3.right) < .99f) Debug.LogError("模型左右相反，請確認 marble_table.fbx 的匯入設定是預設值");
        }
        Vector3 Pos(string n) { return root.InverseTransformPoint(parts[n].position); }

        /// <summary>還沒拿到的獎品：只看得出輪廓。</summary>
        public void Silhouette(Transform t) { foreach (var r in t.GetComponentsInChildren<Renderer>()) { var L = r.sharedMaterials; for (int i = 0; i < L.Length; i++) L[i] = mats["casefront"]; r.sharedMaterials = L; } }
        /// <summary>一般彈珠換色；空字串是經典藍色。</summary>
        public void Skin(string[] s) { Set("marble", s == null ? "#2f9fd8" : s[1]); Set("swirl", s == null ? "#fff2b0" : s[2]); }
        void Set(string n, string hex) { Color c; if (ColorUtility.TryParseHtmlString(hex, out c)) mats[n].SetColor("_Color", c); }

        public Material Glow(Color c, Texture t = null) { var m = new Material(glow); m.SetColor("_Color", c); if (t != null) m.SetTexture("_MainTex", t); return m; }

        /// <summary>產生一個零件。傳回的物件在零件中心，可以直接移動、旋轉、縮放。</summary>
        public Transform Spawn(string name, Transform parent, Vector3 at, float scale = 1, bool shadow = true)
        {
            var hold = new GameObject(name).transform; var src = parts[name]; var t = UnityEngine.Object.Instantiate(src.gameObject).transform; t.SetParent(hold, false);
            t.localPosition = Vector3.zero; t.localRotation = fix * (Quaternion.Inverse(root.rotation) * src.rotation); t.localScale = src.lossyScale / root.lossyScale.x * size;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                var L = r.sharedMaterials; for (int i = 0; i < L.Length; i++) { Material m; if (L[i] != null && mats.TryGetValue(L[i].name.Replace(" (Instance)", ""), out m)) L[i] = m; }
                r.sharedMaterials = L; r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            hold.SetParent(parent, false); hold.localPosition = at; hold.localScale = Vector3.one * scale; return hold;
        }
        /// <summary>檯面座標（公尺，y 向下）換成場景座標；h 是離開檯面的高度。</summary>
        public static Vector3 P(double x, double y, float h = 0) { return new Vector3((float)x * K, -(float)y * K, -h); }
    }
}
