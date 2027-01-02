using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Marble.Core
{
    /// <summary>一次網路請求。由外層送出後填入 Status（0 是連不上）和 Text。</summary>
    public sealed class Req { public string Path, Body, Text = ""; public int Status; }
    public sealed class Row { public string Id, N, T = ""; public int S, A; }
    /// <summary>準備上傳的一局：W 是週次；Net、Wk 表示兩份榜是否處理完；K 是被拒絕的次數。</summary>
    public sealed class Entry { public string N; public int S, W, K, A; public bool Net, Wk; }
    public enum Board3 { Week, Hall, Local }

    /// <summary>
    /// 排行榜，和網頁版共用同一個 Firestore、規則相同：名人堂是歷來前十名，每週榜在台灣時間週一 00:00 換週。
    /// 同一台裝置的同一個名字只算最高分。連不上時保留上次看到的名次，分數排隊等下次。
    /// </summary>
    public sealed class Ranks
    {
        public const string Host = "https://firestore.googleapis.com/v1/", Doc = "projects/marble-table-cb90b/databases/(default)/documents"; public const int Top = 10, NameMax = 8; const long WeekMs = 604800000, Zone = 288000000;
        readonly Func<long> clock; long skew; public string Dev = "", Name = ""; public List<Row> Hall, Week; int weekNo, lastNo; Row last; public readonly List<Row> Local = new List<Row>(); public Row Mine; readonly List<Entry> queue = new List<Entry>(); public Entry Draft;
        /// <summary>上次連線成功；資料庫沒有每週榜時 WeekOff 為真。</summary>
        public bool Ok = true, Loading, WeekOff; bool fail;
        /// <summary>試玩模式：照樣讀榜、播典禮，但分數一律不上傳，也不排隊。</summary>
        public bool ReadOnly;

        public Ranks(Func<long> nowMs) { clock = nowMs; Dev = Guid.NewGuid().ToString("N").Substring(0, 16); }

        // ---------- 週次：以伺服器時間為準 ----------
        public int WeekNow { get { return (int)((clock() + skew + Zone) / WeekMs); } }
        public double DaysLeft { get { return ((WeekNow + 1L) * WeekMs - Zone - clock() - skew) / 864e5; } }
        public bool WeekOn { get { return !WeekOff && Week != null; } }
        public Row Champion { get { return lastNo == WeekNow - 1 ? last : null; } }
        public int Waiting { get { return queue.Count; } }

        static string Hex(string s) { var b = new StringBuilder(); foreach (var v in Encoding.UTF8.GetBytes(s)) b.Append(v.ToString("x2")); return b.ToString(); }
        public string Uid(string n) { return Dev + "-" + Hex(n); }
        public bool Own(Row r) { return r == Mine || r.Id != null && r.Id.StartsWith(Dev + "-"); }
        /// <summary>去掉控制字元，最多 8 個字，不切斷表情符號。</summary>
        public static string Clean(string s) { s = new string((s ?? "").Where(c => !char.IsControl(c)).ToArray()); if (s.Length > NameMax) s = s.Substring(0, char.IsHighSurrogate(s[NameMax - 1]) ? NameMax - 1 : NameMax); return s; }

        List<Row> Raw(Board3 k) { return k == Board3.Local ? Local : k == Board3.Hall ? Hall ?? Empty : weekNo == WeekNow ? Week ?? Empty : Empty; } static readonly List<Row> Empty = new List<Row>();
        bool Fits(Board3 k, int s, string n) { var L = Raw(k); string id = Uid(n); return L.Count(v => v.S >= s) < Top && !L.Any(v => v.Id == id && v.S >= s); }
        /// <summary>某一份榜現在的樣子，含還沒送出的這一局；me 是這一局那一列。</summary>
        public List<Row> List(Board3 k, out Row me)
        {
            var L = Raw(k).ToList(); me = null; if (k == Board3.Local) { me = Mine; return L; } var d = Draft;
            if (d != null && (k == Board3.Hall || d.W == WeekNow)) { string id = Uid(d.N); if (!L.Any(v => v.Id == id && v.S >= d.S)) { me = new Row { Id = id, N = d.N, S = d.S, A = d.A }; L.RemoveAll(v => v.Id == id); int i = L.FindIndex(v => d.S > v.S); L.Insert(i < 0 ? L.Count : i, me); } }
            if (L.Count > Top) L.RemoveRange(Top, L.Count - Top); if (me != null && !L.Contains(me)) me = null; return L;
        }
        /// <summary>這一局的名次（從 1 起），依名人堂、本週、本機的順序找；都沒進則為 0。</summary>
        public int Place(out Board3 k)
        {
            Row me; if (Draft != null) { if (Hall != null) { var L = List(k = Board3.Hall, out me); if (me != null) return L.IndexOf(me) + 1; } if (WeekOn) { var L = List(k = Board3.Week, out me); if (me != null) return L.IndexOf(me) + 1; } }
            k = Board3.Local; return Mine == null ? 0 : Local.IndexOf(Mine) + 1;
        }
        /// <summary>一局結束：先進本機前三名，可能上線上榜時留一份等玩家打名字。</summary>
        public void Enter(int score, string noName, int avatar = 0)
        {
            Mine = null; if (score <= 0) return; string n = Name == "" ? noName : Name;
            if (Local.Count < 3 || score > Local[2].S) { Mine = new Row { N = n, S = score, A = avatar }; int i = Local.FindIndex(v => score > v.S); Local.Insert(i < 0 ? Local.Count : i, Mine); if (Local.Count > 3) Local.RemoveAt(3); }
            // 同名已有更高分、但仍是前三名的水準時也留著，讓同一台裝置的另一個人可以改名上榜
            Func<Board3, bool> can = k => Fits(k, score, n) || Raw(k).Count(v => v.S >= score) < 3; if (can(Board3.Hall) || !WeekOff && can(Board3.Week)) Draft = new Entry { N = n, S = score, W = WeekNow, A = avatar };
        }
        public void Rename(string s, string noName) { s = Clean(s); Name = s.Trim(); string n = Name == "" ? noName : Name; if (Mine != null) Mine.N = n; if (Draft != null) Draft.N = n; }
        /// <summary>還沒送出前換頭像，這一局跟著換。</summary>
        public void SetAvatar(int k) { if (Draft != null) Draft.A = k; if (Mine != null) Mine.A = k; }
        /// <summary>把這一局排進上傳佇列；傳回有沒有東西要送。</summary>
        public bool Submit() { if (Draft == null) return false; if (ReadOnly) { Draft = null; return false; } queue.Add(Draft); Draft = null; if (queue.Count > 5) queue.RemoveAt(0); return true; }

        // ---------- 連線 ----------
        /// <summary>更新兩份榜並送出排隊的分數。逐一傳回請求，外層送出並填好結果後再取下一個。</summary>
        public IEnumerable<Req> Sync()
        {
            Loading = true; fail = false; int sent = 0; if (ReadOnly) queue.Clear(); foreach (var r in Pull()) yield return r;
            if (!fail) foreach (var r in Push()) { yield return r; if (r.Status == 200) sent++; }
            if (!fail && sent > 0) foreach (var r in Pull()) yield return r;
            Ok = !fail; Loading = false;
        }
        static Req Ask(string sub, int limit) { return new Req { Path = Doc + sub + ":runQuery", Body = "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"scores\"}],\"orderBy\":[{\"field\":{\"fieldPath\":\"s\"},\"direction\":\"DESCENDING\"}],\"limit\":" + limit + "}}" }; }
        IEnumerable<Req> Pull()
        {
            List<Row> L; var q = Ask("", Top); yield return q; if (!Read(q, out L)) { fail = true; yield break; } Hall = L;
            int w = WeekNow; q = Ask("/weeks/" + w, Top); yield return q; if (q.Status == 403) { WeekOff = true; Week = null; yield break; } if (!Read(q, out L)) { fail = true; yield break; } Week = L; weekNo = w; WeekOff = false;
            if (lastNo != w - 1) { q = Ask("/weeks/" + (w - 1), 1); yield return q; if (!Read(q, out L)) { fail = true; yield break; } last = L.Count > 0 ? L[0] : null; lastNo = w - 1; }
        }
        IEnumerable<Req> Push()
        {
            foreach (var v in queue.ToArray())
            {
                string id = Uid(v.N);
                for (int i = 0; i < 2; i++)
                {
                    bool wk = i == 1; if (wk ? v.Wk : v.Net) continue; var L = Raw(wk ? Board3.Week : Board3.Hall); bool done = wk && (WeekOff || v.W != WeekNow) || L.Count(x => x.S >= v.S) >= Top || L.Any(x => x.Id == id && x.S >= v.S);
                    if (!done)
                    {
                        var q = Write(v, id, wk, v.A); yield return q; if (q.Status == 403 && v.A > 0) { q = Write(v, id, wk, 0); yield return q; } // 資料庫規則不收頭像時，改送不帶頭像的分數
                        if (q.Status == 200) done = true; else if (q.Status == 0 || q.Status == 429 || q.Status >= 500) { fail = true; yield break; } else done = ++v.K > 4;
                    }
                    if (done) { if (wk) v.Wk = true; else v.Net = true; }
                }
                if (v.Net && v.Wk) queue.Remove(v);
            }
        }
        static Req Write(Entry v, string id, bool wk, int a) { return new Req { Path = Doc + ":commit", Body = "{\"writes\":[{\"update\":{\"name\":" + Json.Quote(Doc + (wk ? "/weeks/" + v.W : "") + "/scores/" + id) + ",\"fields\":{\"n\":{\"stringValue\":" + Json.Quote(v.N) + "},\"s\":{\"integerValue\":\"" + v.S + "\"}" + (a > 0 ? ",\"a\":{\"integerValue\":\"" + a + "\"}" : "") + "}},\"updateTransforms\":[{\"fieldPath\":\"t\",\"setToServerValue\":\"REQUEST_TIME\"}]}]}" }; }
        bool Read(Req q, out List<Row> L)
        {
            L = new List<Row>(); if (q.Status != 200) return false;
            try
            {
                foreach (var e in (List<object>)Json.Parse(q.Text))
                {
                    var o = (Dictionary<string, object>)e; object v; if (o.TryGetValue("readTime", out v)) skew = Ms((string)v) - clock(); if (!o.TryGetValue("document", out v)) continue;
                    var d = (Dictionary<string, object>)v; var f = (Dictionary<string, object>)d["fields"]; string id = (string)d["name"]; Func<string, string, string> g = (k, t) => { object c; return f.TryGetValue(k, out c) ? Convert.ToString(((Dictionary<string, object>)c)[t], CultureInfo.InvariantCulture) : "0"; };
                    L.Add(new Row { Id = id.Substring(id.LastIndexOf('/') + 1), N = Clean(g("n", "stringValue")), S = int.Parse(g("s", "integerValue"), CultureInfo.InvariantCulture), A = int.Parse(g("a", "integerValue"), CultureInfo.InvariantCulture), T = g("t", "timestampValue") });
                }
            }
            catch (Exception) { return false; }
            L = L.OrderByDescending(r => r.S).ThenBy(r => r.T, StringComparer.Ordinal).ToList(); return true;
        }
        static long Ms(string s) { var t = DateTime.ParseExact(s.Substring(0, 19), "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal); return (t.Ticks - 621355968000000000L) / 10000; }

        // ---------- 存檔：每行一筆，欄位用 Tab 分開（名字已去掉控制字元） ----------
        public string Save()
        {
            var b = new StringBuilder(); Action<object[]> w = a => b.Append(string.Join("\t", a)).Append('\n'); w(new object[] { "me", Dev, Name }); foreach (var r in Local) w(new object[] { "local", r.S, r.N, r.A });
            foreach (var r in Hall ?? Empty) w(new object[] { "hall", r.S, r.N, r.Id, r.A, r.T }); foreach (var r in Week ?? Empty) w(new object[] { "week", r.S, r.N, r.Id, r.A, r.T }); if (Hall != null) w(new object[] { "seen", weekNo, WeekOn ? 1 : 0 }); if (last != null) w(new object[] { "last", last.S, last.N, lastNo, last.A });
            foreach (var q in queue) w(new object[] { "wait", q.S, q.N, q.W, q.Net ? 1 : 0, q.Wk ? 1 : 0, q.K, q.A }); if (Draft != null) w(new object[] { "wait", Draft.S, Draft.N, Draft.W, 0, 0, 0, Draft.A }); return b.ToString();
        }
        static int Opt(string[] a, int i) { return a.Length > i ? int.Parse(a[i]) : 0; } // 舊存檔沒有頭像欄
        /// <summary>讀回存檔。上次還在打名字就關掉的那一局會直接排隊上傳。</summary>
        public void Load(string s)
        {
            foreach (var l in (s ?? "").Split('\n'))
            {
                var a = l.Split('\t'); try
                {
                    switch (a[0])
                    {
                        case "me": if (a[1].Length == 16) Dev = a[1]; Name = a[2]; break;
                        case "local": Local.Add(new Row { S = int.Parse(a[1]), N = a[2], A = Opt(a, 3) }); break;
                        case "hall": case "week": var r = new Row { S = int.Parse(a[1]), N = a[2], Id = a[3], A = int.Parse(a[4]), T = a[5] }; if (a[0] == "hall") (Hall = Hall ?? new List<Row>()).Add(r); else (Week = Week ?? new List<Row>()).Add(r); break;
                        case "seen": Hall = Hall ?? new List<Row>(); weekNo = int.Parse(a[1]); if (a[2] == "1") Week = Week ?? new List<Row>(); break;
                        case "last": last = new Row { S = int.Parse(a[1]), N = a[2], A = Opt(a, 4) }; lastNo = int.Parse(a[3]); break;
                        case "wait": queue.Add(new Entry { S = int.Parse(a[1]), N = a[2], W = int.Parse(a[3]), Net = a[4] == "1", Wk = a[5] == "1", K = int.Parse(a[6]), A = Opt(a, 7) }); break;
                    }
                }
                catch (Exception) { }
            }
        }
    }

    /// <summary>最小的 JSON 讀取器：物件是 Dictionary、陣列是 List，其餘是字串、double、bool、null。</summary>
    public static class Json
    {
        public static string Quote(string s) { var b = new StringBuilder("\""); foreach (char c in s) if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c < 32) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); return b.Append('"').ToString(); }
        public static object Parse(string s) { int i = 0; var v = Value(s, ref i); Skip(s, ref i); if (i != s.Length) throw new FormatException(); return v; }
        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Value(string s, ref int i)
        {
            Skip(s, ref i); char c = s[i];
            if (c == '{') { var d = new Dictionary<string, object>(); i++; Skip(s, ref i); if (s[i] == '}') { i++; return d; } for (; ; ) { Skip(s, ref i); string k = Str(s, ref i); Skip(s, ref i); if (s[i++] != ':') throw new FormatException(); d[k] = Value(s, ref i); Skip(s, ref i); if (s[i] == ',') { i++; continue; } if (s[i++] != '}') throw new FormatException(); return d; } }
            if (c == '[') { var a = new List<object>(); i++; Skip(s, ref i); if (s[i] == ']') { i++; return a; } for (; ; ) { a.Add(Value(s, ref i)); Skip(s, ref i); if (s[i] == ',') { i++; continue; } if (s[i++] != ']') throw new FormatException(); return a; } }
            if (c == '"') return Str(s, ref i); int p = i; while (i < s.Length && ",]} \n\r\t".IndexOf(s[i]) < 0) i++; string w = s.Substring(p, i - p); return w == "true" ? true : w == "false" ? false : w == "null" ? null : (object)double.Parse(w, CultureInfo.InvariantCulture);
        }
        static string Str(string s, ref int i)
        {
            if (s[i++] != '"') throw new FormatException(); var b = new StringBuilder(); for (; ; ) { char c = s[i++]; if (c == '"') return b.ToString(); if (c != '\\') { b.Append(c); continue; } c = s[i++]; if (c == 'u') { b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; } else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c == 'b' ? '\b' : c == 'f' ? '\f' : c); }
        }
    }
}
