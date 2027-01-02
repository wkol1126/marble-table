#if UNITY_EDITOR
using System.Collections;
using Marble.Core;
using UnityEngine;

namespace Marble.View
{
    /// <summary>商店截圖：自動擺好三個畫面（分身珠落下、老虎機中獎、打開寶盒）並存檔。只在編輯器裡有。</summary>
    public sealed partial class GameMain
    {
        public bool Shooting { get; private set; }
        public void TakeShots(string folder, System.Action done) { if (!Shooting) StartCoroutine(Shoot(folder, done)); }
        IEnumerator Shoot(string folder, System.Action done)
        {
            Shooting = true; System.IO.Directory.CreateDirectory(folder); tut = 0; setOpen = helpOpen = quitAsk = rankOpen = avOpen = false; if (cabOpen) CloseCab(); yield return new WaitForSecondsRealtime(1); // 等畫面換好解析度
            for (int go = 0; go < 4; go++) // 找畫面上珠子最多的瞬間；沒射進盤面就再射一次
            {
                yield return Settle(); Give(Power.Clone); yield return new WaitForSeconds(.3f); held = power = .74f + .06f * go; Release(); yield return null;
                double best = 0; int most = 0; if (g.Shot != null) for (double t = 0; t < 8; t += .02) { int n = 0; foreach (var b in g.Shot.Balls) { if (t < b.T0 || t >= b.T1 || b.Path.Count < 2) continue; int i = Mathf.Min((int)((t - b.T0) * 1000), b.Path.Count / 2 - 1); double y = b.Path[i * 2 + 1]; if (b.Path[i * 2] < Board.Xd && y > Board.Y0 && y < Board.Y5) n++; } if (n > most) { most = n; best = t; } }
                if (most < 4 && go < 3) continue; while (g.Phase == Phase.Fly && g.Over == Overlay.None && g.Time < best) yield return null; yield return Snap(folder, 1); break;
            }
            yield return Settle(); if (TrySlot(true)) { yield return new WaitForSeconds(1); Tap(); while (g.Over == Overlay.Slot && doneAt == 0) yield return null; yield return new WaitForSeconds(2.1f); yield return Snap(folder, 2); }
            yield return Settle(); if (TryChest(Power.Navi)) { yield return new WaitForSeconds(1.3f); Tap(); yield return new WaitForSeconds(1.05f); yield return Snap(folder, 3); Tap(); }
            Shooting = false; done();
        }
        /// <summary>等到輪到下一發；中途遇到老虎機、寶盒或結算就自動按過去。</summary>
        IEnumerator Settle()
        {
            while (g.Phase != Phase.Ready || g.Over != Overlay.None || slot.On || chest.On || stage.On) { if (stage.On) stage.Close(); else if (g.Phase == Phase.Over) Restart(); else if (g.Over != Overlay.None) Tap(); yield return new WaitForSeconds(.25f); }
            yield return new WaitForSeconds(1.5f);
        }
        static IEnumerator Snap(string folder, int n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); var o = new Texture2D(t.width, t.height, TextureFormat.RGB24, false); o.SetPixels32(t.GetPixels32()); System.IO.File.WriteAllBytes(folder + "/screenshot-" + n + ".png", o.EncodeToPNG()); Destroy(t); Destroy(o); } // 去掉透明度
    }
}
#endif
