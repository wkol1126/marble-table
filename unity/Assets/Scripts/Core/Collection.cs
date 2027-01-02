using System;

namespace Marble.Core
{
    /// <summary>收藏櫃：六級、每級四款獎品。名稱順序和機率與網頁版相同，只能往後加，不能改順序。</summary>
    public sealed class Collection
    {
        public const int Tiers = 6, Kinds = 4, All = Tiers * Kinds;
        public static readonly string[] Tier = { "糖果", "玩具小汽車", "絨毛玩偶", "戰鬥機器人", "絢爛煙火", "傳說獎品" };
        public static readonly string[][] Name = {
            new[] { "棒棒糖", "牛奶糖", "棉花糖", "彩虹糖罐" }, new[] { "跑車", "消防車", "挖土機", "黃金賽車" }, new[] { "小熊", "兔子", "企鵝", "獨角獸" },
            new[] { "紅色戰士", "藍色守衛", "恐龍機甲", "合體機器人" }, new[] { "牡丹煙火", "柳葉煙火", "愛心煙火", "巨龍煙火" }, new[] { "黃金彈珠檯", "太空火箭", "火焰鳳凰", "銀河王冠" } };
        /// <summary>集滿一級解鎖的彈珠外觀：名稱、主色、花紋色。</summary>
        public static readonly string[][] Skins = { new[] { "糖果", "#ff8ac6", "#ffffff" }, new[] { "賽車", "#ff5a3a", "#ffd23f" }, new[] { "小熊", "#e8b47a", "#ff8a9c" }, new[] { "機甲", "#5ce8ff", "#2f7de0" }, new[] { "煙火", "#ffd23f", "#ff5fa2" }, new[] { "傳說", "#d48bff", "#ffd23f" } };
        static readonly double[] Odds = { .5, .3, .15, .05 }, Easy = { .3, .3, .3, .1 };

        readonly int[] got = new int[All]; readonly int[] last = { -1, -1, -1, -1, -1, -1 };
        /// <summary>選用的彈珠外觀，-1 是經典。</summary>
        public int Skin = -1;
        public int Count(int tier, int kind) { return got[tier * Kinds + kind]; }
        public int Owned { get { int n = 0; foreach (int v in got) if (v > 0) n++; return n; } }
        public int OwnedIn(int tier) { int n = 0; for (int j = 0; j < Kinds; j++) if (Count(tier, j) > 0) n++; return n; }
        public bool Full(int tier) { return OwnedIn(tier) == Kinds; }

        /// <summary>抽一款並記錄。前四級越右邊越稀有；煙火和傳說較平均，一般款不會連續重複。fresh 是第一次拿到，unlocked 是剛解鎖的外觀（沒有則 -1）。</summary>
        public int Draw(int tier, Rng u, out bool fresh, out int unlocked)
        {
            bool easy = tier > 3; var o = easy ? Easy : Odds; double x = u.Next(); int j = 0; while (j < 3 && (x -= o[j]) >= 0) j++;
            if (easy && j < 3) while (j == last[tier]) j = u.Int(3); last[tier] = j;
            fresh = got[tier * Kinds + j]++ == 0; unlocked = fresh && Full(tier) ? tier : -1; if (unlocked >= 0) Skin = unlocked; return j;
        }
        /// <summary>換下一個已解鎖的外觀，最後回到經典。</summary>
        public void NextSkin() { do { Skin++; if (Skin >= Tiers) { Skin = -1; return; } } while (!Full(Skin)); }

        public string Save() { return Skin + "|" + string.Join(",", got); }
        public void Load(string s)
        {
            Array.Clear(got, 0, All); Skin = -1; if (string.IsNullOrEmpty(s)) return; var p = s.Split('|'); if (p.Length != 2) return;
            var a = p[1].Split(','); for (int i = 0; i < All && i < a.Length; i++) { int v; if (int.TryParse(a[i], out v) && v > 0) got[i] = v; }
            int k; if (int.TryParse(p[0], out k) && k >= 0 && k < Tiers && Full(k)) Skin = k;
        }
    }
}
