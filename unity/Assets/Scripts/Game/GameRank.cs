using System.Collections;
using System.Collections.Generic;
using System.Text;
using Marble.Core;
using UnityEngine;
using UnityEngine.Networking;
using static Marble.Core.Lang;

namespace Marble.View
{
    /// <summary>GameMain 的排行榜部分：連線、上榜名字、排行榜視窗、頒獎台與名人堂。</summary>
    public sealed partial class GameMain
    {
        static readonly Color Silver = Hex(0xc3cfdc), Bronze = Hex(0xd9803a); static readonly Board3[] Tabs = { Board3.Week, Board3.Hall, Board3.Local };
        Ranks ranks; Stage stage; bool rankOpen, editing, askName, famed, talking, again; float talkAt = -999, stageAt; int won; Board3 wonAt, tab; string nameText = ""; GUIStyle field; bool dirty; float imeAt = -9;

        void InitRanks()
        {
            ranks = new Ranks(() => System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) { ReadOnly = Application.isEditor || TestHud.On }; ranks.Load(PlayerPrefs.GetString("ranks", "")); SaveRanks(); stage = new Stage(art, sfx, view); Sync();
        }
        void SaveRanks() { PlayerPrefs.SetString("ranks", ranks.Save()); PlayerPrefs.Save(); }

        // ---------- 連線 ----------
        void Sync() { if (talking) again = true; else StartCoroutine(Talk()); }
        IEnumerator Talk()
        {
            talking = true;
            do
            {
                again = false; talkAt = Time.realtimeSinceStartup;
                foreach (var r in ranks.Sync())
                    using (var q = new UnityWebRequest(Ranks.Host + r.Path, "POST"))
                    {
                        q.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(r.Body)); q.downloadHandler = new DownloadHandlerBuffer(); q.SetRequestHeader("Content-Type", "application/json"); q.timeout = 8; yield return q.SendWebRequest();
                        bool got = q.result == UnityWebRequest.Result.Success || q.result == UnityWebRequest.Result.ProtocolError; r.Status = got ? (int)q.responseCode : 0; r.Text = got ? q.downloadHandler.text : "";
                    }
                SaveRanks();
            } while (again);
            talking = false;
        }

        // ---------- 結算：上榜與典禮 ----------
        bool Honored { get { return won > 0 && (wonAt == Board3.Hall || wonAt == Board3.Week && won <= 3); } }
        void RankOver()
        {
            ClaimAvatar(); ranks.Enter(g.Score, T("玩家"), avs.Mine); won = ranks.Place(out wonAt); nameText = ranks.Name; dirty = false; askName = won > 0 || ranks.Draft != null; famed = false; stageAt = Honored ? Time.time + OpenSec + 2.8f : 0; SaveRanks();
        }
        void RankRestart() { stage.Close(); stageAt = won = 0; askName = editing = false; if (ranks.Submit()) { SaveRanks(); Sync(); } else if (Time.realtimeSinceStartup - talkAt > 300) Sync(); }
        /// <summary>離開前把還沒送出的成績送出（名字照目前輸入的）。</summary>
        void SendScore() { if (dirty) { dirty = false; nameText = Ranks.Clean(nameText); ranks.Rename(nameText, T("玩家")); } editing = askName = false; if (ranks.Submit()) { SaveRanks(); Sync(); } }
        void SendName() { if (dirty) { dirty = false; nameText = Ranks.Clean(nameText); ranks.Rename(nameText, T("玩家")); SaveRanks(); } GUI.FocusControl(""); Input.imeCompositionMode = IMECompositionMode.Auto; editing = false; askName = false; if (Honored && !famed) OpenStage(); if (ranks.Submit()) { SaveRanks(); Sync(); } }
        void OpenStage()
        {
            stageAt = 0; if (famed) return; famed = true; Row me; var L = ranks.List(Board3.Hall, out me); bool hall = me != null; if (!hall) L = ranks.List(Board3.Week, out me); int i = me == null ? -1 : L.IndexOf(me); if (i < 0 || !hall && i > 2) return;
            stage.Open(hall, hall ? L : L.GetRange(0, Mathf.Min(3, L.Count)), i); HideGift(true); Frame();
        }
        /// <summary>編輯器選單用：直接播放典禮，名字和分數是範例，不影響遊戲與排行榜。rank 從 0 起。</summary>
        public void Preview(bool hall, int rank)
        {
            if (cabOpen) CloseCab(); rankOpen = setOpen = helpOpen = quitAsk = avOpen = false; power = -1; var L = new List<Row>(); for (int i = 0; i < (hall ? Ranks.Top : 3); i++) L.Add(new Row { N = i == rank ? T("你") : T("玩家") + " " + (i + 1), S = hall ? 48900 - i * 2300 : 14600 - i * 3200, A = i == rank && avs.Mine > 0 ? avs.Mine : i * 4 + 1 });
            stage.Open(hall, L, rank); HideGift(true); Frame();
        }
        void CloseStage() { stage.Close(); HideGift(false); Frame(); }
        void HideGift(bool hide) { if (show != null) show.gameObject.SetActive(!hide); if (gift != null) gift.gameObject.SetActive(!hide); }
        void RankFrame()
        {
            if (!editing && Input.imeCompositionMode != IMECompositionMode.Auto) Input.imeCompositionMode = IMECompositionMode.Auto; // 離開名字欄就還原，否則空白鍵會被輸入法攔走
            if (stage.On) { if (stage.Frame()) Shake(.07f, .25f); } else if (stageAt > 0 && Time.time > stageAt && !editing && !cabOpen && !rankOpen && !avOpen) OpenStage();
        }
        void TapStage(bool button)
        {
            if (stage.T < .5f && !stage.Done) return; if (!stage.Done) { stage.Skip(); return; }
            if (!stage.Hall && stage.Rank == 0) { if (!stage.Popped || !button) { stage.Spray(); return; } if (stage.PopAge < .8f) return; } CloseStage();
        }
        string RankText(Board3 k, int n) { return k == Board3.Hall ? T("名人堂第 {0} 名", n) : k == Board3.Week ? T("本週第 {0} 名", n) : T("本機第 {0} 名", n); }

        void StageGUI(float u, float W, float H, float w, float x, bool down)
        {
            float t = stage.T, s = cam.WorldToScreenPoint(Stage.NameAt(0) + Vector3.right).x - cam.WorldToScreenPoint(Stage.NameAt(0)).x; int n = stage.Rank + 1;
            if (stage.Hall)
            {
                var v = stage.Rows[stage.Rank]; float a = Mathf.Clamp01((t - 3.3f) / .3f); var p = cam.WorldToScreenPoint(Stage.PlaqueAt(.16f)); var q = cam.WorldToScreenPoint(Stage.PlaqueAt(-.26f)); var ink = new Color(1, .95f, .75f, a);
                Text(new Rect(p.x - 1.55f * s, H - p.y - .35f * s, 3.1f * s, .7f * s), v.N, .46f * s, ink, TextAnchor.MiddleCenter, true); Text(new Rect(q.x - 1.5f * s, H - q.y - .2f * s, 3 * s, .4f * s), T("{0} 分", v.S.ToString("N0")), .27f * s, ink, TextAnchor.MiddleCenter, true);
                if (t > Stage.Title) { float z = 1 + 1.2f * Mathf.Pow(1 - Mathf.Clamp01((t - Stage.Title) / .28f), 3); Text(new Rect(x, 3 * u, w, 13 * u), T("名人堂"), 11 * u * z, Gold, TextAnchor.MiddleCenter, true); Text(new Rect(x, 16 * u, w, 8 * u), RankText(Board3.Hall, n), 5.5f * u, Color.white, TextAnchor.MiddleCenter, true); }
            }
            else
            {
                for (int i = 0; i < stage.Rows.Count; i++) { float a = Mathf.Clamp01((t - Stage.CupAt[i] + 1) / .3f); var c = i == stage.Rank ? Gold : Color.white; c.a = a; var p = cam.WorldToScreenPoint(Stage.NameAt(i)); var q = cam.WorldToScreenPoint(Stage.ScoreAt(i)); Text(new Rect(p.x - .98f * s, H - p.y - .2f * s, 1.96f * s, .4f * s), stage.Rows[i].N, .21f * s, c); Text(new Rect(q.x - .98f * s, H - q.y - .15f * s, 1.96f * s, .3f * s), stage.Rows[i].S.ToString("N0"), .17f * s, c); }
                Text(new Rect(x, 17 * u, w, 8 * u), stage.Popped ? T("點畫面，繼續噴香檳") : T("本週第 {0} 名", n), 5 * u, Color.white, TextAnchor.MiddleCenter, true);
                float k = (t - Stage.CupAt[stage.Rank]) / .35f; if (k > 0) Text(new Rect(x, 3 * u, w, 14 * u), T(new[] { "冠軍！", "亞軍！", "季軍！" }[stage.Rank]), 12 * u * (1 + .8f * Mathf.Pow(1 - Mathf.Clamp01(k), 3)), stage.Rank == 0 ? Gold : stage.Rank == 1 ? Silver : Bronze, TextAnchor.MiddleCenter, true);
            }
            bool hit = false; if (stage.Done) hit = Button(new Rect(x + 24 * u, H - 15 * u, 52 * u, 11.5f * u), !stage.Hall && n == 1 && !stage.Popped ? T("開香檳！") : T("繼續"), 5.5f * u, Gold, Hex(0x3a2000), down);
            if (down) TapStage(hit);
        }

        // ---------- 結算畫面的名字欄 ----------
        static bool Composing() { try { return !string.IsNullOrEmpty(Input.compositionString); } catch (System.Exception) { return false; } }
        /// <summary>傳回 true 表示這次點擊落在名字欄。</summary>
        bool NameGUI(Event e, float u, float x, float w, float y, bool down)
        {
            if (askName && FaceButton(new Rect(x + 3.5f * u, y + 6.5f * u, 11 * u, 11 * u), down)) { OpenAvatars(); e.Use(); return true; }
            if (won > 0) Text(new Rect(x, y, w, 6.5f * u), RankText(wonAt, won), 5 * u, Cyan, TextAnchor.MiddleCenter, true); if (!askName) { editing = false; return false; }
            if (field == null) { field = new GUIStyle(GUI.skin.textField) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, richText = false, padding = new RectOffset() }; field.normal.background = field.focused.background = field.hover.background = field.active.background = field.onNormal.background = dot; field.normal.textColor = field.focused.textColor = field.hover.textColor = field.active.textColor = Hex(0x3a1a08); }
            var r = new Rect(x + 16 * u, y + 7.5f * u, 46 * u, 9 * u); var b = new Rect(x + 64 * u, r.y, 20 * u, r.height); field.fontSize = Mathf.Max(8, (int)(4.6f * u)); field.padding.left = field.padding.right = (int)(2.5f * u);
            // 輸入法選字時完全不動內容，選完才截短、改榜上的名字；名字靠左，選字時字和候選字視窗才不會跟著重新置中而跳動
            bool ime = Composing(); if (ime) imeAt = Time.unscaledTime;
            if (editing && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && Time.unscaledTime - imeAt > .25f) { e.Use(); SendName(); return true; }
            Fill(new Rect(r.x - .5f * u, r.y - .5f * u, r.width + u, r.height + u), Gold); GUI.skin.settings.cursorColor = Hex(0x3a1a08); GUI.SetNextControlName("nm"); GUI.backgroundColor = Hex(0xfff6e0); string v = GUI.TextField(r, nameText, 24, field); GUI.backgroundColor = Color.white; if (e.type == EventType.Repaint || down) { bool on = GUI.GetNameOfFocusedControl() == "nm"; if (on != editing) { editing = on; Input.imeCompositionMode = on ? IMECompositionMode.On : IMECompositionMode.Auto; } }
            if (v != nameText) { nameText = v; dirty = true; }
            if (dirty && !ime && e.type == EventType.Repaint) { dirty = false; nameText = Ranks.Clean(nameText); ranks.Rename(nameText, T("玩家")); won = ranks.Place(out wonAt); SaveRanks(); }
            if (nameText == "" && !ime) Text(r, T("輸入名字"), 4.4f * u, new Color(.35f, .2f, .1f, .5f)); Text(new Rect(x, r.yMax + .6f * u, w, 4.5f * u), ranks.ReadOnly ? T("試玩模式，分數不會上傳") : T("名字會公開顯示"), 3.2f * u, new Color(1, 1, 1, .7f));
            if (Button(b, T("送出"), 4.4f * u, Hex(0xd0301c), Color.white, down)) { SendName(); e.Use(); return true; } return r.Contains(e.mousePosition);
        }

        // ---------- 排行榜視窗 ----------
        void OpenRank() { power = -1; rankOpen = true; tab = Board3.Week; Sync(); }
        void RankGUI(float u, float W, float H, float w, float x, bool down)
        {
            Fill(new Rect(0, 0, W, H), new Color(.02f, .05f, .06f, .92f)); float y = Mathf.Max(2 * u, H / 2 - 76 * u), a = x + 5 * u, b = w - 10 * u; Row me; if (tab == Board3.Week && ranks.WeekOff) tab = Board3.Hall; var L = ranks.List(tab, out me);
            Text(new Rect(a, y, b * .7f, 11 * u), T("排行榜"), 8 * u, Gold, TextAnchor.MiddleLeft); if (Button(new Rect(a + b - 20 * u, y + u, 20 * u, 9 * u), T("關閉"), 4.4f * u, Hex(0x7a2416), Gold, down)) { rankOpen = false; return; } y += 14 * u;
            for (int i = 0; i < 3; i++) { bool on = tab == Tabs[i]; if (Tabs[i] == Board3.Week && ranks.WeekOff) continue; if (Button(new Rect(a + i * (b + 2 * u) / 3, y, (b - 4 * u) / 3, 9.5f * u), T(new[] { "本週", "名人堂", "本機" }[i]), 4.8f * u, on ? Gold : new Color(1, 1, 1, .14f), on ? Hex(0x3a2000) : Color.white, down) && !on) { tab = Tabs[i]; if (tab != Board3.Local) Sync(); return; } } y += 12 * u;
            double d = ranks.DaysLeft; string s = tab == Board3.Local ? T("只存在這台裝置。") : ranks.Loading ? T("更新中…") : !ranks.Ok ? L.Count > 0 ? T("連不上網路，這是上次看到的名次。") : T("連不上網路，請稍後再試。") : tab == Board3.Hall ? L.Count > 0 ? T("進前十名可留名，同名只算最高分。") : T("還沒有人上榜，來當第一名！") : (L.Count > 0 ? "" : T("本週還沒有人上榜，來當第一名！") + " ") + (d > 1 ? T("再 {0} 天重新開始", Mathf.CeilToInt((float)d)) : T("再 {0} 小時重新開始", Mathf.Max(1, Mathf.CeilToInt((float)d * 24))));
            Text(new Rect(a, y, b, 6 * u), s, 3.9f * u, new Color(1, 1, 1, .75f), TextAnchor.MiddleLeft); y += 8 * u;
            var c = tab == Board3.Week ? ranks.Champion : null; if (c != null) { Fill(new Rect(a, y, b, 8.5f * u), new Color(1, .82f, .25f, .16f)); Text(new Rect(a + 2 * u, y, b * .34f, 8.5f * u), T("上週冠軍"), 3.8f * u, Gold, TextAnchor.MiddleLeft); Face(new Rect(a + b * .37f, y + .4f * u, 7.7f * u, 7.7f * u), c.A); Text(new Rect(a + b * .37f + 9.5f * u, y, b * .36f - 9 * u, 8.5f * u), c.N, 4.4f * u, Color.white, TextAnchor.MiddleLeft); Text(new Rect(a + b * .74f, y, b * .26f - 2 * u, 8.5f * u), c.S.ToString("N0"), 4.4f * u, Gold, TextAnchor.MiddleRight); y += 10.5f * u; }
            for (int i = 0; i < (tab == Board3.Local ? 3 : Ranks.Top); i++, y += 9.6f * u)
            {
                var v = i < L.Count ? L[i] : null; bool mine = v != null && (v == me || tab != Board3.Local && ranks.Own(v)); Fill(new Rect(a, y, b, 8.8f * u), mine ? new Color(.27f, 1, .47f, .2f) : new Color(1, 1, 1, v == null ? .04f : .09f)); var m = i == 0 ? Gold : i == 1 ? Silver : Bronze; if (i < 3) Fill(new Rect(a, y, 9 * u, 8.8f * u), m); Text(new Rect(a, y, 9 * u, 8.8f * u), (i + 1).ToString(), 5 * u, i < 3 ? Hex(0x2a1608) : Color.white);
                if (v == null) { Text(new Rect(a + 12 * u, y, 20 * u, 8.8f * u), "—", 4.6f * u, Color.gray, TextAnchor.MiddleLeft); continue; }
                Face(new Rect(a + 10.5f * u, y + .4f * u, 8 * u, 8 * u), v.A); Text(new Rect(a + 20.5f * u, y, b - 58.5f * u, 8.8f * u), v.N, 4.8f * u, Color.white, TextAnchor.MiddleLeft); if (mine) Text(new Rect(a + b - 37 * u, y, 10 * u, 8.8f * u), T("你"), 3.8f * u, Green); Text(new Rect(a + b - 26 * u, y, 24 * u, 8.8f * u), v.S.ToString("N0"), 5 * u, Gold, TextAnchor.MiddleRight);
            }
        }
    }
}
