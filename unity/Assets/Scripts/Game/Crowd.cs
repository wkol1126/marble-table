using UnityEngine;

namespace Marble.View
{
    /// <summary>一排路人。位置單位是螢幕高度：x 以畫面中央為 0，y 以底部為 0。只算網格，不碰場景。</summary>
    public sealed class CrowdRow
    {
        struct Man { public float X, V, Size, Phase, Lift; public int Who; public bool Flip; }
        public const float Span = 2.8f; const float Cw = 128f / 2048, Ch = 204f / 2048, Aspect = 128f / 204;
        readonly Man[] men; readonly float ground, tall; public readonly Vector3[] V; public readonly Vector2[] Uv; public readonly int[] Tri;
        public CrowdRow(int count, float ground, float tall, int seed)
        {
            this.ground = ground; this.tall = tall; men = new Man[count]; V = new Vector3[count * 4]; Uv = new Vector2[count * 4]; Tri = new int[count * 6]; var r = new System.Random(seed); int last = -1, prev = -1;
            for (int i = 0; i < count; i++)
            {
                int who; do who = r.Next(10); while (who == last || who == prev); prev = last; last = who; bool stand = r.NextDouble() < .5; float size = .93f + .14f * (float)r.NextDouble(); bool left = r.Next(2) == 0; // 同一排不連續出現同一個人
                men[i] = new Man { X = (i + .8f * (float)r.NextDouble()) * Span / count, V = stand ? 0 : (left ? -1 : 1) * tall * size * (.08f + .06f * (float)r.NextDouble()), Size = size, Phase = (float)r.NextDouble() * 20, Lift = -.02f * (float)r.NextDouble() * tall, Who = who, Flip = left };
                int a = i * 4, b = i * 6; Tri[b] = a; Tri[b + 1] = a + 1; Tri[b + 2] = a + 2; Tri[b + 3] = a + 2; Tri[b + 4] = a + 1; Tri[b + 5] = a + 3;
            }
        }
        public void Update(float t)
        {
            for (int i = 0; i < men.Length; i++)
            {
                var m = men[i]; float h = tall * m.Size, w = h * Aspect, x = Mathf.Repeat(m.X + m.V * t, Span) - Span / 2, q = t + m.Phase, y = ground + m.Lift, sway; int f;
                if (m.V != 0) { float step = Mathf.Abs(m.V) * q / (h * .27f); f = (int)(Mathf.Repeat(step, 1) * 14) % 14; sway = .004f * Mathf.Sin(step * Mathf.PI); } // 腳步跟著移動距離走，不會滑步
                else { f = Mathf.Repeat(q * .1f, 1) < .5f ? 14 : 15; sway = .014f * Mathf.Sin(q * .7f) + .005f * Mathf.Sin(q * 1.6f); }
                int cell = m.Who * 16 + f, a = i * 4; float u0 = cell % 16 * Cw + .0005f, u1 = u0 + Cw - .001f, v1 = 1 - cell / 16 * Ch - .0005f, v0 = v1 - Ch + .001f, s = sway * h; if (m.Flip) { float k = u0; u0 = u1; u1 = k; }
                V[a] = new Vector3(x - w / 2, y, 0); V[a + 1] = new Vector3(x - w / 2 + s, y + h, 0); V[a + 2] = new Vector3(x + w / 2, y, 0); V[a + 3] = new Vector3(x + w / 2 + s, y + h, 0);
                Uv[a] = new Vector2(u0, v0); Uv[a + 1] = new Vector2(u0, v1); Uv[a + 2] = new Vector2(u1, v0); Uv[a + 3] = new Vector2(u1, v1);
            }
        }
    }

    /// <summary>檯子後面逛夜市的人群剪影：遠、中、近三排，越近越暗、越大。圖由 unity/build_crowd.js 產生。</summary>
    public sealed class Crowd
    {
        /// <summary>各排的人數、腳底高度、身高（螢幕高度的比例）和明暗（乘上背景色）。</summary>
        public static readonly CrowdRow[] Rows = { new CrowdRow(34, .235f, .165f, 5), new CrowdRow(21, .135f, .235f, 12), new CrowdRow(11, .015f, .33f, 23) };
        public static readonly float[] Shade = { 1.18f, 1.08f, .98f };
        readonly Mesh[] mesh = new Mesh[3]; readonly Material[] mat = new Material[3]; readonly Transform root;

        public Crowd(Art art, Transform cam)
        {
            root = new GameObject("Crowd").transform; root.SetParent(cam, false); var tex = Resources.Load<Texture2D>("crowd");
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("Row" + i); g.transform.SetParent(root, false); var r = Rows[i]; r.Update(0); var m = mesh[i] = new Mesh { name = "Crowd" }; m.MarkDynamic(); m.vertices = r.V; m.uv = r.Uv; m.triangles = r.Tri; m.bounds = new Bounds(Vector3.zero, Vector3.one * 10); g.AddComponent<MeshFilter>().sharedMesh = m;
                mat[i] = art.Glow(Color.black, tex); mat[i].renderQueue = 1001 + i; var q = g.AddComponent<MeshRenderer>(); q.sharedMaterial = mat[i]; q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.receiveShadows = false;
            }
        }
        /// <summary>sky 是夜空現在的顏色，人群跟著各階段的底色一起變。</summary>
        public void Frame(Camera c, Color sky, bool on)
        {
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); if (!on) return; const float z = 58; float h = 2 * z * Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad); root.localPosition = new Vector3(0, -h / 2, z); root.localScale = new Vector3(h, h, 1);
            for (int i = 0; i < 3; i++) { Rows[i].Update(Time.time); mesh[i].vertices = Rows[i].V; mesh[i].uv = Rows[i].Uv; var k = sky * Shade[i]; k.a = 1; mat[i].SetColor("_Color", k); }
        }
    }
}
