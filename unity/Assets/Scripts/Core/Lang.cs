using System;
using System.Collections.Generic;

namespace Marble.Core
{
    /// <summary>多語言。程式裡一律寫繁中並包 T("…")，翻譯由 unity/build_lang.py 產生。</summary>
    public static class Lang
    {
        public static readonly string[] Codes = { "zh-Hant", "zh-Hans", "en", "ja", "ko" }, Names = { "繁體中文", "简体中文", "English", "日本語", "한국어" };
        static readonly Dictionary<string, string[]> dic = new Dictionary<string, string[]>();
        /// <summary>目前語言在 Codes 的位置。</summary>
        public static int Now;

        public static void Load(string text)
        {
            dic.Clear(); foreach (var l in text.Split('\n')) { var w = l.TrimEnd('\r').Split('\t'); if (w.Length == 5) dic[w[0]] = w; }
        }
        public static int Count { get { return dic.Count; } }
        public static bool Has(string s) { return dic.ContainsKey(s); }
        public static string T(string s, params object[] a)
        {
            string[] w; string r = dic.TryGetValue(s, out w) ? w[Now] : s; for (int i = 0; i < a.Length; i++) r = r.Replace("{" + i + "}", Convert.ToString(a[i])); return r;
        }
        /// <summary>由語言代碼（如 zh-TW、ja-JP）選語言；沒有支援的用英文。</summary>
        public static int Detect(string code)
        {
            code = (code ?? "").ToLowerInvariant(); if (code.StartsWith("zh")) return code.Contains("hant") || code.Contains("tw") || code.Contains("hk") || code.Contains("mo") ? 0 : 1;
            return code.StartsWith("ja") ? 3 : code.StartsWith("ko") ? 4 : 2;
        }
    }
}
