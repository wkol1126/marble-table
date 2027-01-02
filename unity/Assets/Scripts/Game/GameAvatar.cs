using Marble.Core;
using UnityEngine;
using static Marble.Core.Lang;

namespace Marble.View
{
    /// <summary>GameMain 的頭像部分：解鎖、選擇視窗、畫圓形頭像。</summary>
    public sealed partial class GameMain
    {
        static readonly Color[] FaceBack = { Hex(0x0f5a63), Hex(0xff9d5c), Hex(0xffd24a), Hex(0x47b7ea), Hex(0xc4161c), Hex(0x7cc77d), Hex(0x2d8c94), Hex(0xb9a0ff), Hex(0x18265c) }, TierRim = { Hex(0xff8ac6), Hex(0xff5a3a), Hex(0xe8b47a), Hex(0x5ce8ff), Hex(0xff5fa2), Hex(0xd48bff) };
        Avatars avs; Texture2D faces, round; bool avOpen; int gotAv; string avMsg = "";

        void InitAvatars()
        {
            avs = new Avatars(col); faces = Resources.Load<Texture2D>("avatars"); const int n = 128; round = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(63 - Mathf.Sqrt((x - 63.5f) * (x - 63.5f) + (y - 63.5f) * (y - 63.5f)))); round.SetPixels(px); round.Apply();
            // 頭像功能之前就有紀錄的玩家補一款；破紀錄後直接關掉遊戲的，下次開啟時補領
            if (!avs.Load(PlayerPrefs.GetString("avatars", "")) && best > 0) avs.Pending = true; ClaimAvatar(); gotAv = 0;
        }
        void SaveAvatars() { PlayerPrefs.SetString("avatars", avs.Save()); PlayerPrefs.Save(); }
        void ClaimAvatar() { gotAv = avs.Claim(g.U); SaveAvatars(); }
        void OpenAvatars() { power = -1; GUI.FocusControl(""); editing = false; avOpen = true; avMsg = ""; }
        void CloseAvatars() { avOpen = false; avs.Fresh = 0; SaveAvatars(); }

        /// <summary>圓形頭像。沒解鎖的只有黑影。</summary>
        void Face(Rect r, int k, bool own = true)
        {
            k = Avatars.Valid(k); bool prize = k >= Avatars.Roles; var rim = !own ? Hex(0x3b6a70) : !prize ? Color.white : (k - Avatars.Roles) % 4 == 3 ? Gold : TierRim[Avatars.TierOf(k)]; var back = !own ? Hex(0x1b525c) : prize ? Color.Lerp(Hex(0x0a2b36), rim, .3f) : FaceBack[k];
            GUI.color = rim; GUI.DrawTexture(r, round); float b = r.width * .045f; GUI.color = back; GUI.DrawTexture(new Rect(r.x + b, r.y + b, r.width - 2 * b, r.height - 2 * b), round);
            const float q = 170f / 1024; float m = r.width * .09f; GUI.color = own ? Color.white : Hex(0x02181b); GUI.DrawTextureWithTexCoords(new Rect(r.x + m, r.y + m, r.width - 2 * m, r.height - 2 * m), faces, new Rect(k % 6 * q, 1 - (k / 6 + 1) * q, q, q)); GUI.color = Color.white;
        }
        /// <summary>自己的頭像按鈕；有新解鎖時右上角有紅點。</summary>
        bool FaceButton(Rect r, bool down) { Face(r, avs.Mine); if (avs.Fresh > 0) { GUI.color = new Color(1, .25f, .2f); float d = r.width * .32f; GUI.DrawTexture(new Rect(r.xMax - d * .8f, r.y - d * .2f, d, d), round); GUI.color = Color.white; } return down && r.Contains(Event.current.mousePosition); }

        void AvatarGUI(float u, float W, float H, float w, float x, bool down)
        {
            Fill(new Rect(0, 0, W, H), new Color(.02f, .05f, .06f, .94f)); float y = Mathf.Max(2 * u, H / 2 - 77 * u), a = x + 5 * u, b = w - 10 * u, s = b / 6; int mine = avs.Mine;
            Text(new Rect(a, y, b * .7f, 11 * u), T("選擇頭像"), 8 * u, Gold, TextAnchor.MiddleLeft); if (Button(new Rect(a + b - 20 * u, y + u, 20 * u, 9 * u), T("關閉"), 4.4f * u, Hex(0x7a2416), Gold, down)) { CloseAvatars(); return; } y += 13 * u;
            Face(new Rect(a, y, 13 * u, 13 * u), mine); Text(new Rect(a + 16 * u, y, b - 16 * u, 13 * u), avMsg != "" ? avMsg : T("使用中：{0}", T(Avatars.NameOf(mine))), 4.8f * u, Color.white, TextAnchor.MiddleLeft); y += 15.5f * u;
            for (int k = 0; k < Avatars.All; k++)
            {
                bool role = k < Avatars.Roles; int i = role ? k : k - Avatars.Roles;
                if (i == 0)
                {
                    if (!role) y += 2 * s + 2 * u; Text(new Rect(a, y, b, 6 * u), T(role ? "夜市角色" : "獎品頭像") + "　" + (role ? avs.OwnedRoles + "/" + (Avatars.Roles - 1) : col.Owned + "/" + Collection.All), 4.6f * u, Gold, TextAnchor.MiddleLeft); y += 6 * u;
                    Text(new Rect(a, y, b, 5 * u), T(role ? "每次打破本機最高紀錄，就隨機解鎖一款。" : "收藏櫃拿到哪款獎品，就解鎖哪款頭像。"), 3.4f * u, new Color(1, 1, 1, .7f), TextAnchor.MiddleLeft); y += 6.5f * u;
                }
                var r = new Rect(a + i % 6 * s + .8f * u, y + i / 6 * s + .8f * u, s - 1.6f * u, s - 1.6f * u); bool own = avs.Own(k); if (k == mine || k > 0 && k == avs.Fresh) { GUI.color = k == mine ? Gold : new Color(1, .25f, .2f); GUI.DrawTexture(new Rect(r.x - .8f * u, r.y - .8f * u, r.width + 1.6f * u, r.height + 1.6f * u), round); GUI.color = Color.white; }
                Face(r, k, own); if (!down || !r.Contains(Event.current.mousePosition)) continue;
                if (avs.Choose(k)) { avMsg = ""; if (askName) ranks.SetAvatar(k); SaveAvatars(); SaveRanks(); sfx.Tick(); } else avMsg = role ? T("打破本機最高紀錄就能解鎖") : T("這是「{0}」級的獎品，拿到就解鎖", T(Collection.Tier[Avatars.TierOf(k)]));
            }
            y += 4 * s + 1.5f * u; if (ranks.Draft == null) Text(new Rect(a, y, b, 5 * u), T("線上排行榜的頭像，下次破自己的紀錄時才會更新。"), 3.4f * u, new Color(1, 1, 1, .7f));
        }
    }
}
