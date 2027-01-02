using UnityEngine;

namespace Marble.View
{
    /// <summary>真機測試版才有：左上角顯示流暢度和機型，截圖就能回報。最慢一格取最近 5 秒。</summary>
    public sealed class TestHud : MonoBehaviour
    {
#if MARBLE_TEST
        public static readonly bool On = true;
#else
        public static readonly bool On = false;
#endif
        float at, slow, slowNow, slowAt; int frames; string line = ""; GUIStyle style;
        void Update()
        {
            float dt = Time.unscaledDeltaTime; frames++; slowNow = Mathf.Max(slowNow, dt); if (Time.unscaledTime - slowAt > 5) { slow = slowNow; slowNow = 0; slowAt = Time.unscaledTime; }
            if (Time.unscaledTime - at < .5f) return; float fps = frames / (Time.unscaledTime - at); frames = 0; at = Time.unscaledTime;
            line = "TEST " + Application.version + "  " + fps.ToString("0") + " FPS  max " + (Mathf.Max(slow, slowNow) * 1000).ToString("0") + " ms\n" + Screen.width + "x" + Screen.height + "  " + SystemInfo.deviceModel + "  " + SystemInfo.graphicsDeviceType;
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return; if (style == null) style = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset() };
            float u = Mathf.Min(Screen.width / 100f, Screen.height / 170f); style.fontSize = Mathf.Max(8, (int)(2.6f * u)); GUI.depth = -10; var r = new Rect((Screen.width - 100 * u) / 2 + 3 * u, 10.5f * u, 94 * u, 8 * u);
            style.normal.textColor = new Color(0, 0, 0, .8f); GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), line, style); style.normal.textColor = new Color(.6f, 1, .7f, .9f); GUI.Label(r, line, style);
        }
    }
}
