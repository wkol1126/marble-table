using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Marble.Core;

/// <summary>排行榜測試：用記憶體裡的假伺服器，照 firestore.rules 檢查每一筆寫入，不會連到正式資料庫。</summary>
static class RankTests
{
    sealed class Server
    {
        public long Now; public bool Down, NoWeeks, NoFace; public string LastBody; public int Code, Writes, Refused; readonly Dictionary<string, (string n, int s, string t)> db = new Dictionary<string, (string, int, string)>();
        static string Iso(long ms) { return DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.ffffff") + "Z"; }
        public void Put(string path, string n, int s) { db[path] = (n, s, Iso(Now)); }
        public void Answer(Req q)
        {
            if (Down) { q.Status = 0; return; } if (Code > 0 && q.Path.EndsWith(":commit")) { q.Status = Code; return; } var body = (Dictionary<string, object>)Json.Parse(q.Body);
            if (q.Path.EndsWith(":runQuery"))
            {
                string dir = q.Path.Substring(Ranks.Doc.Length).Replace(":runQuery", "") + "/scores/"; if (NoWeeks && dir.StartsWith("/weeks")) { q.Status = 403; q.Text = "{}"; return; } int lim = (int)(double)((Dictionary<string, object>)body["structuredQuery"])["limit"]; if (lim > 10) { q.Status = 403; return; }
                var L = db.Where(p => p.Key.StartsWith(dir)).OrderByDescending(p => p.Value.s).Take(lim).Select(p => "{\"document\":{\"name\":" + Json.Quote(Ranks.Doc + p.Key) + ",\"fields\":{\"n\":{\"stringValue\":" + Json.Quote(p.Value.n) + "},\"s\":{\"integerValue\":\"" + p.Value.s + "\"},\"t\":{\"timestampValue\":\"" + p.Value.t + "\"}}},\"readTime\":\"" + Iso(Now) + "\"}").ToList();
                if (L.Count == 0) L.Add("{\"readTime\":\"" + Iso(Now) + "\"}"); q.Status = 200; q.Text = "[" + string.Join("\n,\n", L) + "]"; return;
            }
            var w = (Dictionary<string, object>)((List<object>)body["writes"])[0]; var u = (Dictionary<string, object>)w["update"]; var f = (Dictionary<string, object>)u["fields"]; var tr = (Dictionary<string, object>)((List<object>)w["updateTransforms"])[0]; string path = ((string)u["name"]).Substring(Ranks.Doc.Length), id = path.Substring(path.LastIndexOf('/') + 1);
            string n = (string)((Dictionary<string, object>)f["n"])["stringValue"]; int s = int.Parse((string)((Dictionary<string, object>)f["s"])["integerValue"]); var m = Regex.Match(path, "^/weeks/([0-9]{4})/scores/"); bool ok = Regex.IsMatch(id, "^[0-9a-f]{16}-[0-9a-f]{2,64}$") && f.Keys.All(k => k == "n" || k == "s" || k == "a" && !NoFace) && (string)tr["fieldPath"] == "t" && (string)tr["setToServerValue"] == "REQUEST_TIME" && n.Length >= 1 && n.Length <= 8 && s > 0 && s <= 300000 && s % 100 == 0;
            if (m.Success) { long t = Now + 288000000, k = int.Parse(m.Groups[1].Value); ok &= !NoWeeks && t >= k * 604800000 && t < (k + 1) * 604800000; } else ok &= path.StartsWith("/scores/"); if (db.ContainsKey(path)) ok &= s > db[path].s;
            if (!ok) { Refused++; q.Status = 403; return; } Writes++; LastBody = q.Body; db[path] = (n, s, Iso(Now)); q.Status = 200; q.Text = "{}";
        }
    }
    static int bad; static void Is(bool v, string what) { if (!v) { bad++; Console.WriteLine("  ✗ " + what); } }
    static void Run(Ranks r, Server s) { foreach (var q in r.Sync()) s.Answer(q); }

    public static bool All(string live)
    {
        long wall = 1798848000000; var s = new Server { Now = wall + 3600000 }; var r = new Ranks(() => wall); Row me; Board3 k; int W = (int)((s.Now + 288000000) / 604800000);
        for (int i = 0; i < 10; i++) s.Put("/scores/" + i.ToString("x16") + "-61", "老手" + i, 50000 - i * 2000); s.Put("/weeks/" + W + "/scores/00000000000000aa-61", "週一", 9000); s.Put("/weeks/" + (W - 1) + "/scores/00000000000000ab-61", "上週王", 30000);
        Run(r, s); Is(r.Ok && r.Hall.Count == 10 && r.Week.Count == 1 && r.Champion.N == "上週王", "讀取兩份榜和上週冠軍"); Is(r.WeekNow == W && r.DaysLeft > 0 && r.DaysLeft <= 7, "依伺服器時間算週次");
        r.Enter(12000, "玩家"); Is(r.Place(out k) == 1 && k == Board3.Week, "沒進名人堂，本週第一"); r.Rename("  小明\n ", "玩家"); Is(r.Draft.N == "小明", "名字去空白和換行"); Is(r.List(Board3.Week, out me)[0] == me && me.N == "小明", "還沒送出也看得到自己");
        Is(r.Submit(), "送出"); Run(r, s); Is(s.Writes == 1 && s.Refused == 0 && r.Waiting == 0 && r.Week[0].N == "小明" && r.Own(r.Week[0]), "只寫每週榜");
        r.Enter(8000, "玩家"); Is(r.Place(out k) == 2 && k == Board3.Local, "同名分數較低，不上線上榜"); r.Rename("弟弟", "玩家"); Is(r.Place(out k) == 3 && k == Board3.Week, "改名後可以上榜"); r.Submit(); Run(r, s); Is(s.Writes == 2 && r.Week.Count == 3, "另一個名字另外一筆");
        r.Enter(41000, "玩家"); Is(r.Place(out k) == 6 && k == Board3.Hall, "進名人堂第 6 名"); s.Down = true; r.Submit(); Run(r, s); Is(!r.Ok && r.Waiting == 1 && r.Hall.Count == 10, "離線時保留名次並排隊"); var b = new Ranks(() => wall); b.Load(r.Save()); Is(b.Dev == r.Dev && b.Name == "弟弟" && b.Waiting == 1 && b.Hall.Count == 10 && b.Local.Count == 3 && b.Champion.S == 30000, "存檔讀回"); s.Down = false; Run(b, s); Is(b.Ok && b.Waiting == 0 && s.Writes == 4 && b.Hall[5].N == "弟弟" && b.Hall.Count == 10 && b.Week[0].S == 41000, "恢復連線後補送兩份榜");
        b.Enter(45000, "玩家"); b.Submit(); s.Code = 503; Run(b, s); Is(!b.Ok && b.Waiting == 1, "伺服器忙碌會保留"); s.Code = 403; for (int i = 0; i < 12; i++) Run(b, s); Is(b.Waiting == 0, "一直被拒絕就放棄"); s.Code = 0;
        b.Enter(47000, "玩家"); b.Submit(); s.Now += 604800000; int writes = s.Writes; Run(b, s); Is(s.Writes == writes + 1 && s.Refused == 0 && b.Waiting == 0 && b.Week.Count == 0 && b.Champion.S == 41000, "換週後只補名人堂，新的一週是空的");
        b.Enter(20000, "玩家"); var c = new Ranks(() => wall); c.Load(b.Save()); Is(c.Waiting == 1 && c.Draft == null, "打名字途中關掉，下次自動送出"); Run(c, s); Is(c.Week.Count == 1 && c.Waiting == 0, "補送成功");
        var z = new Ranks(() => wall); z.Enter(0, "玩家"); Is(z.Draft == null && z.Place(out k) == 0, "0 分不上榜"); s.NoWeeks = true; Run(z, s); Is(z.Ok && !z.WeekOn && z.Hall.Count == 10, "沒有每週榜時只用名人堂"); Is(Ranks.Clean("1234567😀9") == "1234567" && Ranks.Clean("😀😀😀😀😀") == "😀😀😀😀", "不切斷表情符號"); z.Load("亂碼\nhall\tx\nme\t1"); z.Load(null);
        var q0 = new Ranks(() => wall); foreach (var q in q0.Sync()) { q.Status = 200; q.Text = "<html>"; } Is(!q0.Ok, "回應不是 JSON 時當作連不上");
        s.NoWeeks = false; writes = s.Writes; var t0 = new Ranks(() => wall); t0.Load("wait\t30000\t舊的\t" + W + "\t0\t0\t0"); t0.ReadOnly = true; Run(t0, s); t0.Enter(60000, "玩家"); Is(t0.Place(out k) == 1 && k == Board3.Hall, "試玩模式仍會算名次"); Is(!t0.Submit() && t0.Draft == null, "試玩模式不排隊"); Run(t0, s); Is(t0.Ok && t0.Hall.Count == 10 && t0.Waiting == 0 && s.Writes == writes, "試玩模式讀得到榜但不寫入");
        s.NoFace = false; s.NoWeeks = true; var f = new Ranks(() => wall); Run(f, s); f.Enter(70000, "玩家", 3); f.SetAvatar(7); Is(f.List(Board3.Hall, out me)[0].A == 7 && f.Local[0].A == 7, "送出前可以換頭像"); var f2 = new Ranks(() => wall); f2.Load(f.Save()); Is(f2.Local[0].A == 7, "頭像存檔"); f.Submit(); Run(f, s); Is(s.LastBody.Contains("\"a\":{\"integerValue\":\"7\"}"), "上傳頭像編號");
        f.Enter(71000, "玩家", 5); f.Submit(); s.NoFace = true; int w0 = s.Writes; Run(f, s); Is(s.Writes == w0 + 1 && !s.LastBody.Contains("\"a\"") && f.Waiting == 0, "規則不收頭像時照樣送分數");
        var col = new Collection(); var av = new Avatars(col); var u = new Rng(5); Is(!av.Load("") && av.Mine == 0 && av.Own(0) && !av.Own(1) && !av.Own(9) && !av.Choose(3) && !av.Choose(99) && av.Claim(u) == 0, "一開始只有彈珠"); for (int i = 0; i < 8; i++) { av.Pending = true; int k1 = av.Claim(u); Is(k1 > 0 && av.Own(k1) && av.Fresh == k1, "破紀錄解鎖"); } av.Pending = true; Is(av.OwnedRoles == 8 && av.Claim(u) == 0 && !av.Pending, "八款各一次"); col.Load("-1|0,0,0,0,0,1"); Is(av.Own(14) && !av.Own(13) && av.Choose(14) && Avatars.NameOf(14) == "消防車", "收藏解鎖獎品頭像");
        var a2 = new Avatars(col); Is(a2.Load(av.Save()) && a2.Mine == 14 && a2.OwnedRoles == 8, "頭像選擇讀回"); col.Load(""); Is(a2.Mine == 0, "沒解鎖就退回彈珠"); Is(Avatars.Valid(40) == 0 && Avatars.All == 33, "未知編號當作彈珠");
        if (live != null) { var v = new Ranks(() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()); var first = v.Sync().First(); first.Status = 200; first.Text = live; int step = 0; foreach (var q in v.Sync()) { q.Status = step++ == 0 ? 200 : 403; q.Text = live; } Is(v.Ok && v.Hall.Count > 0 && v.Hall.All(x => x.S > 0 && x.N.Length > 0), "讀懂正式資料庫的格式"); Console.WriteLine("  正式資料庫格式：" + v.Hall.Count + " 筆"); }
        return bad == 0;
    }
}
