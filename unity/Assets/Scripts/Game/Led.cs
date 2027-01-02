using System.Collections.Generic;
using UnityEngine;

namespace Marble.View
{
    /// <summary>點陣記分板，字型和網頁版相同（5×7）。</summary>
    public sealed class Led
    {
        const int Cols = 126, Rows = 20, Px = 6;
        static readonly Dictionary<char, int[]> F = new Dictionary<char, int[]>();
        static readonly Color32 Red = new Color32(255, 74, 54, 255), Amber = new Color32(255, 200, 50, 255), Green = new Color32(70, 255, 120, 255), Off = new Color32(44, 16, 14, 255), Back = new Color32(14, 6, 6, 255);
        readonly Texture2D tex = new Texture2D(Cols * Px, Rows * Px, TextureFormat.RGBA32, true); readonly Color32[] buf = new Color32[Cols * Px * Rows * Px]; string last; string note; Color32 noteC; float until;

        static Led()
        {
            const string S = "0:14,17,19,21,25,17,14 1:4,12,4,4,4,4,14 2:14,17,1,2,4,8,31 3:31,2,4,2,1,17,14 4:2,6,10,18,31,2,2 5:31,16,30,1,1,17,14 6:6,8,16,30,17,17,14 7:31,1,2,4,8,8,8 8:14,17,17,14,17,17,14 9:14,17,17,15,1,2,12 "
              + "A:14,17,17,31,17,17,17 B:30,17,17,30,17,17,30 C:14,17,16,16,16,17,14 D:30,17,17,17,17,17,30 E:31,16,16,30,16,16,31 F:31,16,16,30,16,16,16 G:14,17,16,23,17,17,14 H:17,17,17,31,17,17,17 I:14,4,4,4,4,4,14 J:7,2,2,2,2,18,12 K:17,18,20,24,20,18,17 L:16,16,16,16,16,16,31 M:17,27,21,21,17,17,17 N:17,25,21,19,17,17,17 O:14,17,17,17,17,17,14 P:30,17,17,30,16,16,16 Q:14,17,17,17,21,18,13 R:30,17,17,30,20,18,17 S:15,16,16,14,1,1,30 T:31,4,4,4,4,4,4 U:17,17,17,17,17,17,14 V:17,17,17,17,17,10,4 W:17,17,17,21,21,27,17 X:17,17,10,4,10,17,17 Y:17,17,10,4,4,4,4 Z:31,1,2,4,8,16,31 "
              + "+:0,4,4,31,4,4,0 !:4,4,4,4,4,0,4 .:0,0,0,0,0,0,4 x:0,0,17,10,4,10,17";
            foreach (var e in S.Split(' ')) { var a = e.Substring(2).Split(','); var g = new int[7]; for (int i = 0; i < 7; i++) g[i] = int.Parse(a[i]); F[e[0]] = g; }
        }
        public Texture Texture { get { return tex; } }
        public void Note(string s, Color c, float sec = 1) { note = s; noteC = c; until = Time.time + sec; }
        public void Clear() { note = null; }

        void Dot(int x, int y, Color32 c)
        {
            if (x < 0 || x >= Cols) return;
            for (int j = 0; j < Px; j++) for (int i = 0; i < Px; i++) { bool edge = (i == 0 || i == Px - 1) && (j == 0 || j == Px - 1) || i == Px - 1 || j == Px - 1; buf[(Rows * Px - 1 - y * Px - j) * Cols * Px + x * Px + i] = edge ? Back : c; }
        }
        void Write(string s, int x, Color32 c, int kx = 1, int ky = 1)
        {
            foreach (char h in s) { int[] g; if (F.TryGetValue(h, out g)) for (int r = 0; r < 7; r++) for (int b = 0; b < 5; b++) if ((g[r] >> (4 - b) & 1) != 0) for (int q = 0; q < kx * ky; q++) Dot(x + b * kx + q % kx, 3 + (ky == 1 ? 4 : 0) + r * ky + q / kx, c); x += 6 * kx; }
        }
        public void Draw(int score, int balls)
        {
            bool on = note != null && Time.time < until; bool blink = on && (int)(Time.time * 6) % 4 == 3; string key = on ? note + blink : score + "/" + balls; if (key == last) return; last = key;
            for (int y = 0; y < Rows; y++) for (int x = 0; x < Cols; x++) Dot(x, y, Off);
            if (on) { if (!blink) { int k = note.Length * 12 <= Cols ? 2 : 1; Write(note, (Cols - note.Length * 6 * k + k) / 2, noteC, k, k); } }
            else { string s = score.ToString("0000"), b = balls.ToString(); Write("SCORE", 1, Red); Write(s, s.Length > 4 ? 38 : 32, Amber, s.Length > 4 ? 1 : 2, 2); Write("BALLS", 83, Green); Write(b, 114, Green, b.Length > 1 ? 1 : 2, 2); }
            tex.SetPixels32(buf); tex.Apply(true);
        }
    }
}
