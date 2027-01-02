using System;
using System.Collections.Generic;
using System.Linq;

namespace Marble.Core
{
    /// <summary>
    /// 玩家頭像，編號和網頁版、線上紀錄相同，只能往後加：0 經典彈珠、1–8 夜市角色、9–32 獎品（9 + 等級 × 4 + 款式）。
    /// 每破一次本機最高紀錄，該局結束時隨機解鎖一款夜市角色；獎品頭像靠收藏解鎖。
    /// </summary>
    public sealed class Avatars
    {
        public static readonly string[] Role = { "經典彈珠", "珍珠奶茶", "香雞排", "金魚", "醒獅", "柴犬", "夜市老闆", "黑貓", "天燈" };
        public static readonly int Roles = Role.Length, All = Role.Length + Collection.All;
        readonly SortedSet<int> won = new SortedSet<int>(); readonly Collection col; int pick;
        /// <summary>這一局已破紀錄、還沒領；Fresh 是剛解鎖、還沒看過的那款（0 是沒有）。</summary>
        public bool Pending; public int Fresh;

        public Avatars(Collection c) { col = c; }
        public static int Valid(int k) { return k >= 0 && k < All ? k : 0; }
        public static string NameOf(int k) { k = Valid(k); return k < Roles ? Role[k] : Collection.Name[(k - Roles) / Collection.Kinds][(k - Roles) % Collection.Kinds]; }
        public static int TierOf(int k) { return (k - Roles) / Collection.Kinds; }
        public bool Own(int k) { return k == 0 || (k < Roles ? won.Contains(k) : k < All && col.Count(TierOf(k), (k - Roles) % Collection.Kinds) > 0); }
        /// <summary>使用中的頭像；選到沒解鎖的會當作經典彈珠。</summary>
        public int Mine { get { return Own(pick) ? pick : 0; } }
        public int OwnedRoles { get { return won.Count; } }
        public bool Choose(int k) { if (k != Valid(k) || !Own(k)) return false; pick = k; return true; }
        /// <summary>領取破紀錄的獎勵，傳回解鎖的編號；沒破紀錄或已全滿則為 0。</summary>
        public int Claim(Rng u) { if (!Pending) return 0; Pending = false; var L = Enumerable.Range(1, Roles - 1).Where(k => !won.Contains(k)).ToList(); if (L.Count == 0) return 0; Fresh = L[u.Int(L.Count)]; won.Add(Fresh); return Fresh; }

        public string Save() { return pick + "|" + (Pending ? 1 : 0) + "|" + Fresh + "|" + string.Join(",", won); }
        /// <summary>沒有存檔時傳回 false（頭像功能之前就有紀錄的玩家由外層補一款）。</summary>
        public bool Load(string s)
        {
            won.Clear(); pick = Fresh = 0; Pending = false; var p = (s ?? "").Split('|'); if (p.Length != 4) return false; int v;
            foreach (var w in p[3].Split(',')) if (int.TryParse(w, out v) && v > 0 && v < Roles) won.Add(v); if (int.TryParse(p[0], out v)) pick = Valid(v); Pending = p[1] == "1"; if (int.TryParse(p[2], out v) && won.Contains(v)) Fresh = v; return true;
        }
    }
}
