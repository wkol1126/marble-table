using System.Collections.Generic;
using System.Threading.Tasks;
using Marble.Core;
using UnityEngine;

namespace Marble.View
{
    /// <summary>音效與背景音樂，全部即時合成。音樂在背景執行緒算好再播，換等級時換成更快、更多聲部的版本。</summary>
    public sealed class Sfx
    {
        readonly AudioSource fx, bgm; readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>(); Task<float[]> job; int jobLevel = -1, level = -1; float creakAt;
        public bool Sound, Music;

        public Sfx(GameObject o)
        {
            fx = o.AddComponent<AudioSource>(); bgm = o.AddComponent<AudioSource>(); bgm.loop = true; bgm.volume = 0; fx.playOnAwake = bgm.playOnAwake = false; fx.spatialBlend = bgm.spatialBlend = 0;
            Sound = PlayerPrefs.GetInt("sound", 1) == 1; Music = PlayerPrefs.GetInt("music", 1) == 1;
        }
        public void ToggleSound() { Sound = !Sound; PlayerPrefs.SetInt("sound", Sound ? 1 : 0); PlayerPrefs.Save(); if (!Sound) fx.Stop(); else Play("on", new Tone(660, .12, .1)); }
        public void ToggleMusic() { Music = !Music; PlayerPrefs.SetInt("music", Music ? 1 : 0); PlayerPrefs.Save(); }

        static AudioClip Clip(string n, float[] d) { var c = AudioClip.Create(n, d.Length, 1, Synth.Rate, false); c.SetData(d, 0); return c; }
        AudioClip Get(string key, Tone[] t) { AudioClip c; if (!cache.TryGetValue(key, out c)) cache[key] = c = Clip(key, Synth.Render(t)); return c; }
        void Play(string key, params Tone[] t) { Play(key, 1, t); }
        void Play(string key, float vol, Tone[] t) { if (Sound) fx.PlayOneShot(Get(key, t), vol); }
        /// <summary>依序播一串音：f 是頻率、gap 是間隔。</summary>
        void Run(string key, double d, double v, Wave w, double gap, params double[] f) { var t = new Tone[f.Length]; for (int i = 0; i < f.Length; i++) t[i] = new Tone(f[i], d, v, w, i * gap); Play(key, 1, t); }
        static double[] Ladder(int n, double f, double q) { var a = new double[n]; for (int i = 0; i < n; i++) a[i] = f * System.Math.Pow(q, i); return a; }

        public void Nail(double v) { int k = Random.Range(0, 8); Play("nail" + k, Mathf.Min(1, (float)v), new[] { new Tone(1500 + k * 115, .06, .12, Wave.Triangle) }); }
        public void Click(double v) { Play("click", Mathf.Min(1, (float)v), new[] { new Tone(2600, .04, .08) }); }
        public void Creak(float p) { if (!Sound || Time.time < creakAt) return; int k = Mathf.Min(7, (int)(p * 8)); string n = "creak" + k; AudioClip c; if (!cache.TryGetValue(n, out c)) cache[n] = c = Clip(n, Synth.Creak(k / 7.0, k)); fx.PlayOneShot(c, .45f); creakAt = Time.time + (p >= 1 ? .3f : .11f - .05f * p); }
        public void Launch() { Play("launch", new Tone(140, .16, .2, Wave.Square)); }
        public void Power(Power k) { if (k == Marble.Core.Power.Drill) Run("drill", .09, .06, Wave.Saw, .05, 180, 208, 236, 264, 292, 320, 348, 376, 404, 432); else if (k == Marble.Core.Power.Navi) Run("radar", .09, .08, Wave.Sine, .16, 1400, 1400, 1400); }
        public void Lost() { Play("lost", new Tone(196, .18, .12, Wave.Triangle), new Tone(147, .3, .12, Wave.Triangle, .15)); }
        public void Land() { Play("land", new Tone(180, .12, .08, Wave.Triangle)); }
        public void Score(int tier)
        {
            var t = new List<Tone>(); int[] n = { 0, 4, 7, 12, 16, 19 }; for (int i = 0; i < Mathf.Min(6, 3 + tier); i++) t.Add(new Tone(523 * System.Math.Pow(2, n[i] / 12.0), .25 + tier * .03, .12, Wave.Triangle, i * .075));
            if (tier > 1) { t.Add(new Tone(62, .18 + tier * .05, .16 + tier * .025)); t.Add(new Tone(93, .18 + tier * .05, .1 + tier * .02)); } Play("score" + tier, 1, t.ToArray());
        }
        public void Event(Ev k)
        {
            switch (k)
            {
                case Ev.Split: Run("split", .12, .12, Wave.Triangle, .06, 660, 880, 1100); break;
                case Ev.Burst: Run("burst", .35, .2, Wave.Saw, 0, 90, 130, 70); break;
                case Ev.Magnet: Run("magnet", .1, .07, Wave.Sine, .1, 220, 265, 310, 355, 400, 445, 490, 535, 580); break;
                case Ev.Bump: Run("bump", .07, .11, Wave.Triangle, .035, Ladder(8, 300, 1.1487)); break;
                case Ev.Gold: Run("gold", .3, .12, Wave.Triangle, .09, 988, 1319); break;
                case Ev.Worm: Run("worm", .09, .09, Wave.Sine, .035, 900, 760, 620, 480, 340); break;
                case Ev.Out: Run("out", .09, .09, Wave.Sine, .03, 380, 550, 720, 890); break;
                case Ev.Hole: Run("hole", .12, .13, Wave.Saw, .05, Ladder(9, 520, .78)); break;
                case Ev.Shield: Play("shield", new Tone(1976, .12, .14, Wave.Triangle), new Tone(2960, .22, .08, Wave.Sine, .03)); break;
                case Ev.Target: Play("target", new Tone(1200, .1, .18, Wave.Square), new Tone(110, .25, .25)); break;
                case Ev.Clone: Run("clone", .13, .11, Wave.Triangle, .06, Ladder(5, 660, 1.1487)); break;
                case Ev.Push: Play("push", new Tone(600, .07, .07, Wave.Triangle), new Tone(3300, .05, .03)); break;
                case Ev.Thud: Play("thud", new Tone(130, .14, .24), new Tone(900, .05, .1, Wave.Triangle)); break;
                case Ev.Fling: Play("fling", new Tone(300, .2, .16, Wave.Saw)); break;
                case Ev.Chest: Run("chest", .14, .1, Wave.Triangle, .07, 523, 659, 784, 1047); break;
            }
        }
        public void Cue() { Run("cue", .08, .085, Wave.Sine, .045, Ladder(9, 700, 1.1041)); }
        public void Reel(int i) { Play("reel" + i, new Tone(180, .1, .2, Wave.Square), new Tone(620 + i * 160, .12, .12, Wave.Triangle)); }
        public void SlotOpen() { Run("slotopen", .1, .1, Wave.Square, .07, Ladder(4, 440, 1.1892)); }
        public void Lever() { Play("lever", new Tone(330, .08, .14, Wave.Square), new Tone(95, .16, .22, Wave.Sine, .1), new Tone(2100, .04, .05, Wave.Triangle, .12)); }
        public void Reach() { var f = new double[10]; for (int i = 0; i < 10; i++) f[i] = 500 + i * 55; Run("reach", .09, .08, Wave.Square, .14, f); }
        public void NoLuck() { Play("noluck", new Tone(294, .16, .12, Wave.Triangle), new Tone(220, .3, .12, Wave.Triangle, .15)); }
        /// <summary>中獎：上行旋律、長和弦，再加上彈珠掉進托盤的清脆聲。</summary>
        public void Jackpot()
        {
            var t = new List<Tone>(); int[] n = { 0, 4, 7, 12, 7, 12, 16, 19, 16, 19, 24 }; for (int i = 0; i < 11; i++) { t.Add(new Tone(Up(523, n[i]), .2, .1, Wave.Square, i * .09)); t.Add(new Tone(Up(262, n[i]), .2, .08, Wave.Triangle, i * .09)); }
            foreach (int k in new[] { 0, 4, 7, 12 }) t.Add(new Tone(Up(523, k), 1.1, .07, Wave.Triangle, 1.05)); for (int i = 0; i < 22; i++) t.Add(new Tone(1568 + i % 3 * 420, .08, .04, Wave.Square, 1.1 + i * .085)); for (int i = 0; i < 3; i++) t.Add(new Tone(65, .3, .22, Wave.Sine, i * .36)); for (int i = 0; i < Game.Jack; i++) t.Add(new Tone(2600 + i % 3 * 240, .06, .08, Wave.Triangle, .87 + i * .16)); Play("jackpot", 1, t.ToArray());
        }
        public void ChestLand() { Mix("chestland", () => Synth.Noise(Synth.Render(new[] { new Tone(95, .2, .3), new Tone(1900, .07, .05, Wave.Triangle, .01), new Tone(2500, .06, .04, Wave.Triangle, .07) }), 0, .16, .25, 0, 700)); }
        public void Rattle() { Mix("rattle", () => { var t = new List<Tone>(); for (int i = 0; i < 6; i++) { t.Add(new Tone(210 + i % 2 * 60, .05, .1, Wave.Triangle, i * .07)); t.Add(new Tone(2300 + i % 3 * 310, .05, .035, Wave.Triangle, .02 + i * .07)); } return Synth.Render(t.ToArray()); }); }
        /// <summary>開寶盒：鎖彈開、蓋子掀起的風聲、金幣嘩啦聲，接上行琶音和亮晶晶的尾音。</summary>
        public void ChestOpen()
        {
            Mix("chestopen", () =>
            {
                var t = new List<Tone> { new Tone(1250, .05, .14, Wave.Square), new Tone(160, .14, .2, Wave.Sine, .03) }; int[] n = { 0, 4, 7, 12, 16, 19, 24, 28 }; for (int i = 0; i < 8; i++) t.Add(new Tone(Up(392, n[i]), .32, .08, Wave.Triangle, .16 + i * .055)); foreach (int k in new[] { 0, 7, 12, 16 }) t.Add(new Tone(Up(523, k), 1.3, .06, Wave.Triangle, .66));
                for (int i = 0; i < 16; i++) t.Add(new Tone(2500 + i * 7 % 5 * 260, .06, .035, Wave.Triangle, .14 + i * .045)); for (int i = 0; i < 9; i++) t.Add(new Tone(Up(2093, n[i % 4]), .2, .022, Wave.Sine, .75 + i * .09)); return Synth.Noise(Synth.Render(t.ToArray()), .05, .45, .14, 1, 1500, .12);
            });
        }
        public void Prize(int p) { Run("prize" + p, .28, .1, Wave.Triangle, .13, p == 0 ? new double[] { 523, 659, 784, 1047 } : p < 3 ? new double[] { 523, 523, 659, 784, 1047, 784, 1047 } : new double[] { 784, 1047, 988, 1047, 1175, 1319, 1568, 1319, 1568, 2093 }); }

        // ---------- 頒獎台與名人堂 ----------
        void Mix(string key, System.Func<float[]> make) { if (!Sound) return; AudioClip c; if (!cache.TryGetValue(key, out c)) cache[key] = c = Clip(key, make()); fx.PlayOneShot(c); }
        static double Up(double f, int n) { return f * System.Math.Pow(2, n / 12.0); }
        public void Fanfare()
        {
            Mix("fanfare", () => { var t = new List<Tone>(); double[,] a = { { 0, .1, .16 }, { 0, .28, .16 }, { 0, .46, .16 }, { 5, .64, .5 }, { 9, 1.16, .3 }, { 12, 1.48, .9 } }; for (int i = 0; i < 6; i++) foreach (int k in new[] { 0, 4, 7 }) t.Add(new Tone(Up(392, (int)a[i, 0] + k), a[i, 2], .05, Wave.Saw, a[i, 1])); return Synth.Noise(Synth.Render(t.ToArray()), .6, 3.4, .06, 1, 1100, .9); });
        }
        public void Cheer(int i) { Run("cheer" + i, .25, .09, Wave.Triangle, .07, Up(523, i * 4), Up(659, i * 4), Up(784, i * 4)); }
        public void Cork() { Mix("cork", () => { var t = new List<Tone> { new Tone(150, .16, .35), new Tone(640, .07, .2, Wave.Square) }; int[] n = { 0, 4, 7, 12, 16, 19, 24 }; for (int i = 0; i < 7; i++) t.Add(new Tone(Up(523, n[i]), .3, .09, Wave.Triangle, .25 + i * .07)); return Synth.Noise(Synth.Noise(Synth.Noise(Synth.Render(t.ToArray()), 0, .09, .4, 2, 900), .1, 2.6, .08, 1, 1200, .4), 0, 1.3, .1, 2, 3200, .05); }); }
        public void Spray() { Mix("spray", () => Synth.Noise(new float[1], 0, 1.3, .12, 2, 3200, .05)); }
        public void Hall()
        {
            Mix("hall", () =>
            {
                double s = Stage.Slam, e = Stage.Title; var t = new List<Tone> { new Tone(62, .5, .3, Wave.Sine, .05), new Tone(80, .45, .4, Wave.Sine, s), new Tone(1568, 1.2, .05, Wave.Sine, s) }; int[] up = { 0, 4, 7, 12, 16, 19, 24, 28, 31 }; for (int i = 0; i < 9; i++) { t.Add(new Tone(Up(262, up[i]), .6, .08, Wave.Triangle, 2.15 + i * .095)); t.Add(new Tone(2300 + i % 3 * 420, .05, .03, Wave.Square, 3.1 + i * .1)); }
                int[] c = { 0, 7, 12, 16, 5, 9, 12, 17, 7, 12, 16, 24 }; for (int i = 0; i < 12; i++) t.Add(new Tone(Up(196, c[i]), i > 7 ? 2.4 : .8, .055, Wave.Saw, e + i / 4 * .55)); for (int i = 0; i < 4; i++) t.Add(new Tone(Up(523, new[] { 12, 16, 19, 24 }[i]), .7, .06, Wave.Sine, e + 1.2 + i * .09));
                return Synth.Noise(Synth.Noise(Synth.Render(t.ToArray()), .45, 1.3, .09, 0, 500, .4), s, .18, .35, 0, 900);
            });
        }

        public void Tick() { Play("tick", new Tone(1100, .03, .035, Wave.Square)); }
        public void Drum(int i) { Play("drum" + i % 4, new Tone(90 + i % 4 * 12, .09, .12)); }
        public void Rare() { var t = new Tone[14]; int[] n = { 0, 4, 7, 12 }; for (int i = 0; i < 14; i++) t[i] = new Tone(1568 * System.Math.Pow(2, n[i % 4] / 12.0), .12, .05, Wave.Triangle, i * .07); Play("rare", 1, t); }

        /// <summary>每格呼叫：want 是這時候的目標音量，0 為靜音。</summary>
        public void Update(int lv, float want)
        {
            if (!Music) want = 0;
            if (Music && job == null && lv != level) { jobLevel = lv; job = Task.Run(() => Synth.Music(lv)); }
            if (job != null && job.IsCompleted)
            {
                if (!job.IsFaulted) { float at = bgm.clip != null ? bgm.time / bgm.clip.length : 0; var old = bgm.clip; bgm.clip = Clip("bgm", job.Result); bgm.time = at * bgm.clip.length; bgm.Play(); if (old != null) Object.Destroy(old); }
                level = jobLevel; job = null;
            }
            bgm.volume = Mathf.MoveTowards(bgm.volume, want, Time.unscaledDeltaTime * 2); if (bgm.clip == null) return;
            if (bgm.volume <= 0 && want <= 0) { if (bgm.isPlaying) bgm.Pause(); } else if (!bgm.isPlaying) bgm.UnPause();
        }
    }
}
