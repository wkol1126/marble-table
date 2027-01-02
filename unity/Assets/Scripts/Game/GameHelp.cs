using Marble.Core;
using UnityEngine;
using static Marble.Core.Lang;

namespace Marble.View
{
    /// <summary>遊戲說明：玩法、得分、機關、特殊珠四頁，文字和網頁版共用。圖示 help.png 由 Blender 模型算出來，和檯面上的東西一樣。</summary>
    public sealed partial class GameMain
    {
        static readonly string[] HelpTab = { "玩法", "得分", "機關", "特殊珠" };
        static readonly string[,] Gear = { { "分裂釘", "分裂成 3 顆，各自得分和補球" }, { "爆炸釘", "碎成 6 顆，每顆半分、照樣補球" }, { "磁吸釘", "吸住後往隨機方向射出" }, { "彈射釘", "跳起飛越 3 排釘子，可用 3 次" }, { "黃金釘", "彈珠變金色，得分 2 倍" }, { "蟲洞", "同字母互通，金框直達亮燈槽" }, { "黑洞", "碰到就被吸走，彈珠直接消失" }, { "飛靶", "護罩關閉時打中，可玩拉霸" } };
        static readonly string[] Rate = { "單數或偶數槽", "每隔 3 槽", "每隔 7 槽", "只有 1 槽" }, Ball3 = { "射出後變成 5 顆，各自得分和補球", "雷達隨機鎖定亮燈槽，自動轉向", "高速旋轉推開釘子，筆直落下" };
        bool helpOpen; int helpTab; Texture2D helpPic;

        void OpenHelp() { power = -1; setOpen = false; helpOpen = true; helpTab = 0; }
        void HelpGUI(Event e, float u, float W, float H, float w, float x, bool down)
        {
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { helpOpen = false; return; }
            Fill(new Rect(0, 0, W, H), new Color(.02f, .05f, .06f, .93f)); float y = Mathf.Max(2 * u, H / 2 - 82 * u), a = x + 5 * u, b = w - 10 * u; Color soft = new Color(1, 1, 1, .8f), box = new Color(1, 1, 1, .08f);
            Text(new Rect(a, y, b * .7f, 11 * u), T("遊戲說明"), 8 * u, Gold, TextAnchor.MiddleLeft); if (Button(new Rect(a + b - 20 * u, y + u, 20 * u, 9 * u), T("關閉"), 4.4f * u, Hex(0x7a2416), Gold, down)) { helpOpen = false; return; } y += 14 * u;
            for (int i = 0; i < 4; i++) { bool on = helpTab == i; if (Button(new Rect(a + i * (b + 2 * u) / 4, y, (b - 6 * u) / 4, 9.5f * u), T(HelpTab[i]), 4.6f * u, on ? Gold : new Color(1, 1, 1, .14f), on ? Hex(0x3a2000) : Color.white, down) && !on) { helpTab = i; sfx.Tick(); return; } } y += 13 * u;
            if (helpTab == 0)
            {
                string[] s = { T("按住空白鍵或黃色按鈕蓄力，放開就發射。"), T("有一顆落在亮燈槽就算命中，全沒中才失去彈珠。"), T("燈號移動時，得分和增加的彈珠都雙倍，以落進槽的瞬間為準。"), T("分數越高，亮燈越少、黑洞越多。"), T("彈珠用完就結算，分數越高，獎品越好。"), T("離開遊戲會自動存檔，下次接著玩。") };
                for (int i = 0; i < s.Length; i++) { var q = new Rect(a + 13 * u, 0, b - 16 * u, 0); float h = Para(q, s[i], 4.5f * u, Color.white, false), full = Mathf.Max(13 * u, h + 6 * u); Fill(new Rect(a, y, b, full), box); Fill(new Rect(a, y, 9 * u, full), new Color(1, .82f, .25f, .22f)); Text(new Rect(a, y, 9 * u, full), (i + 1).ToString(), 6 * u, Gold); q.y = y + (full - h) / 2; Para(q, s[i], 4.5f * u, Color.white, true); y += full + 2 * u; }
            }
            else if (helpTab == 1)
            {
                Text(new Rect(a, y, b, 6 * u), T("亮燈得分（紅色是目前這一回合）"), 4.4f * u, Gold, TextAnchor.MiddleLeft); y += 8 * u;
                for (int i = 0; i < 4; i++, y += 11 * u)
                {
                    bool now = g.L != null && g.L.N == Layout.Gaps[i]; int m = now && g.L.Mv != 0 ? 2 : 1; Fill(new Rect(a, y, b, 10 * u), now ? new Color(.82f, .19f, .11f, .75f) : box);
                    Text(new Rect(a + 3 * u, y, b * .42f, 10 * u), T(Rate[i]) + (m > 1 ? " ×2" : ""), 4.5f * u, Color.white, TextAnchor.MiddleLeft); Text(new Rect(a + b * .47f, y, b * .53f - 3 * u, 10 * u), T("{0} 分・彈珠 +{1}", (100 * Layout.Gaps[i] * m).ToString("N0"), Layout.Adds[i] * m), 4.5f * u, Gold, TextAnchor.MiddleRight);
                }
                y += 4 * u; Text(new Rect(a, y, b, 6 * u), T("結算獎品"), 4.4f * u, Gold, TextAnchor.MiddleLeft); y += 8 * u;
                for (int i = 0; i < 6; i++, y += 11 * u) { bool now = g.Prize == i; Fill(new Rect(a, y, b, 10 * u), now ? new Color(1, .82f, .25f, .25f) : box); Text(new Rect(a + 3 * u, y, b * .5f, 10 * u), T(PrizeName[i]), 4.5f * u, Color.white, TextAnchor.MiddleLeft); Text(new Rect(a + b * .5f, y, b * .5f - 3 * u, 10 * u), i == 0 ? T("未滿 {0} 分", Game.PrizeMin[1].ToString("N0")) : T("{0} 分以上", Game.PrizeMin[i].ToString("N0")), 4.5f * u, Gold, TextAnchor.MiddleRight); }
            }
            else if (helpTab == 2) for (int i = 0; i < 8; i++) y += Item(new Rect(a, y, b, 14 * u), u, i, T(Gear[i, 0]), T(Gear[i, 1]), .87f) + 1.2f * u; // 字略小，英文每項兩行也放得下
            else
            {
                foreach (var s in new[] { T("碰到寶盒就能打開，隨機得到一顆特殊珠。"), T("特殊珠可以留著，想用的那一回合先按它的按鈕再發射。"), T("特殊珠不佔彈珠數，彈珠用完後還能繼續用。") }) y += Para(new Rect(a + u, y, b - 2 * u, 0), "・" + s, 4.3f * u, soft, true) + 2.5f * u;
                y += 2 * u; for (int k = 1; k < 4; k++) y += Item(new Rect(a, y, b, 19 * u), u, -k, T(PowerName[k]), T(Ball3[k - 1])) + 2 * u;
            }
        }
        /// <summary>一列圖示加說明，傳回高度。pic 是 help.png 的格子，負的是強化珠。</summary>
        float Item(Rect r, float u, int pic, string name, string note, float k = 1)
        {
            var q = new Rect(r.x + r.height + u, 0, r.width - r.height - 4 * u, 0); float h = Para(q, note, 4 * k * u, Color.white, false), all = 6.5f * k * u + h; r.height = Mathf.Max(r.height, all + 2 * k * u); float s = Mathf.Min(r.height, q.x - r.x - u) - 2 * u; Fill(r, new Color(1, 1, 1, .08f));
            var p = new Rect(r.x + u, r.y + (r.height - s) / 2, s, s); if (pic < 0) PowerIcon(p, -pic, 1); else { if (helpPic == null) helpPic = Resources.Load<Texture2D>("help"); GUI.DrawTextureWithTexCoords(p, helpPic, new Rect(pic % 4 * .25f, pic < 4 ? .5f : 0, .25f, .5f)); }
            float y = r.y + (r.height - all) / 2; Text(new Rect(q.x, y, q.width, 6 * k * u), name, 4.8f * k * u, Gold, TextAnchor.MiddleLeft); q.y = y + 6.5f * k * u; Para(q, note, 4 * k * u, new Color(1, 1, 1, .9f), true); return r.height;
        }
    }
}
