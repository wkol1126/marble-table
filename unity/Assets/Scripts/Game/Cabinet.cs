using Marble.Core;
using UnityEngine;

namespace Marble.View
{
    /// <summary>3D 收藏櫃：六層四格，放在離彈珠檯很遠的地方，打開時鏡頭移過去。沒拿到的只有黑影。</summary>
    public sealed class Cabinet
    {
        // 和 blender/prizes.py 的 CW、CH_ 相同
        const float W = 1.2f, H = 1.5f; static readonly Vector3 Home = new Vector3(200, 0, 0);
        readonly Art art; readonly Transform root; readonly Transform[] item = new Transform[Collection.All]; readonly bool[] shown = new bool[Collection.All];
        public readonly Bounds Box = new Bounds(Home + new Vector3(0, 4.65f, 0), new Vector3(5.3f, 10.1f, .9f));
        public Transform Zoom { get; private set; } public int Picked { get; private set; } Quaternion turn; float spin; bool owned; Transform title; int titleLang = -1;

        public Cabinet(Art a) { art = a; Picked = -1; root = new GameObject("Showcase").transform; root.position = Home; art.Spawn("showcase", root, Vector3.zero); root.gameObject.SetActive(false); }
        static Vector3 Cell(int i) { return new Vector3((i % 4 - 1.5f) * W, (5 - i / 4) * H, 0); }

        public void Open(Collection c)
        {
            root.gameObject.SetActive(true);
            if (titleLang != Lang.Now) { if (title != null) Object.Destroy(title.gameObject); title = art.Spawn("case_" + Lang.Now, root, Vector3.zero); titleLang = Lang.Now; }
            for (int i = 0; i < Collection.All; i++)
            {
                bool own = c.Count(i / 4, i % 4) > 0; if (item[i] != null && shown[i] == own) continue; if (item[i] != null) Object.Destroy(item[i].gameObject);
                item[i] = art.Spawn("prize_" + i / 4 + "_" + i % 4, root, Cell(i) + new Vector3(0, .01f, 0)); if (!own) art.Silhouette(item[i]); shown[i] = own;
            }
        }
        public void Close() { Unzoom(); root.gameObject.SetActive(false); }
        public void Frame(float t) { for (int i = 0; i < item.Length; i++) if (item[i] != null) item[i].localRotation = Quaternion.Euler(0, shown[i] ? 18 + 24 * Mathf.Sin(t * .8f + i * .7f) : 18, 0); if (Zoom != null) { spin = Mathf.MoveTowards(spin, 40, Time.deltaTime * 60); turn = Quaternion.Euler(0, spin * Time.deltaTime, 0) * turn; Zoom.localRotation = Quaternion.Euler(-10, 0, 0) * turn; } }

        /// <summary>螢幕位置對到哪一格，沒有則 -1。</summary>
        public int Hit(Camera cam, Vector2 screen)
        {
            var r = cam.ScreenPointToRay(screen); if (Mathf.Abs(r.direction.z) < 1e-4f) return -1; var p = r.GetPoint((Home.z - .3f - r.origin.z) / r.direction.z) - Home;
            int x = Mathf.FloorToInt(p.x / W + 2), y = Mathf.FloorToInt((p.y + .34f) / H); return x < 0 || x > 3 || y < 0 || y > 5 ? -1 : (5 - y) * 4 + x;
        }
        /// <summary>標籤用的世界座標：每格木板正面的中央。</summary>
        public static Vector3 Label(int i) { return Home + Cell(i) + new Vector3(0, -.16f, -.45f); }
        public static Vector3 RowTitle(int tier) { return Home + new Vector3(-2 * W, (5 - tier) * H + 1.03f, .3f); }

        public void Pick(int i, Camera cam)
        {
            Unzoom(); Picked = i; owned = shown[i]; Zoom = art.Spawn("prize_" + i / 4 + "_" + i % 4, cam.transform, new Vector3(0, -.62f, 7), 1.3f, false); if (!owned) art.Silhouette(Zoom); turn = Quaternion.Euler(0, 20, 0); spin = 40;
        }
        public void Unzoom() { if (Zoom != null) Object.Destroy(Zoom.gameObject); Zoom = null; Picked = -1; }
        public void Drag(float dx) { turn = Quaternion.Euler(0, -dx * .5f, 0) * turn; spin = -Mathf.Clamp(dx * 20, -400, 400); }
    }
}
