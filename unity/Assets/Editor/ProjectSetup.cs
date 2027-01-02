using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>第一次開啟專案時建立場景與基本設定；選單「夜市彈珠王」可以直接輸出。</summary>
[InitializeOnLoad]
public static class ProjectSetup
{
    const string Scene = "Assets/Scenes/Main.unity";
    static ProjectSetup() { EditorApplication.delayCall += Setup; EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("shots", false)) { SessionState.SetBool("shots", false); EditorApplication.delayCall += Shots; } }; }

    static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Scene)) return;
        PlayerSettings.productName = "夜市彈珠王";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory("Assets/Scenes");
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(s, Scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("夜市彈珠王：場景已建立，按 Play 就能玩。");
    }

    // 預覽典禮：要先按 Play。畫面上的名字和分數是範例
    const string P = "夜市彈珠王/預覽/";
    static void Show(bool hall, int rank) { var g = Object.FindFirstObjectByType<Marble.View.GameMain>(); if (g != null) g.Preview(hall, rank); }
    [MenuItem(P + "頒獎台：第一名（開香檳）")] static void First() { Show(false, 0); }
    [MenuItem(P + "頒獎台：第二名")] static void Second() { Show(false, 1); }
    [MenuItem(P + "頒獎台：第三名")] static void Third() { Show(false, 2); }
    [MenuItem(P + "名人堂")] static void Fame() { Show(true, 2); }
    [MenuItem(P + "頒獎台：第一名（開香檳）", true), MenuItem(P + "頒獎台：第二名", true), MenuItem(P + "頒獎台：第三名", true), MenuItem(P + "名人堂", true)] static bool Playing() { return Application.isPlaying; }

    // 試用強化珠：送一顆並選好，直接發射就能看特效
    static void Give(Marble.Core.Power k) { var g = Object.FindFirstObjectByType<Marble.View.GameMain>(); if (g != null && !g.Give(k)) Debug.Log("等彈珠落定、輪到下一發時再按。"); }
    [MenuItem(P + "試用分身珠")] static void Clone() { Give(Marble.Core.Power.Clone); }
    [MenuItem(P + "試用導航珠")] static void Navi() { Give(Marble.Core.Power.Navi); }
    [MenuItem(P + "試用迴旋珠")] static void Drill() { Give(Marble.Core.Power.Drill); }
    static void Slot(bool win) { var g = Object.FindFirstObjectByType<Marble.View.GameMain>(); if (g != null && !g.TrySlot(win)) Debug.Log("等彈珠落定、輪到下一發時再按。"); }
    static int box;
    [MenuItem(P + "試用開寶盒（三種輪流）")] static void Box() { var g = Object.FindFirstObjectByType<Marble.View.GameMain>(); if (g == null) return; if (g.TryChest((Marble.Core.Power)(box % 3 + 1))) box++; else Debug.Log("等彈珠落定、輪到下一發時再按。"); }
    [MenuItem(P + "試用老虎機")] static void SlotAny() { Slot(false); }
    [MenuItem(P + "試用老虎機（保證中獎）")] static void SlotWin() { Slot(true); }
    [MenuItem(P + "試用開寶盒（三種輪流）", true), MenuItem(P + "試用老虎機", true), MenuItem(P + "試用老虎機（保證中獎）", true), MenuItem(P + "試用分身珠", true), MenuItem(P + "試用導航珠", true), MenuItem(P + "試用迴旋珠", true)] static bool CanGive() { return Application.isPlaying; }

    // 商店截圖：沒在 Play 就先按 Play，再由遊戲自己擺好三個畫面
    [MenuItem("夜市彈珠王/拍 3 張商店截圖")]
    static void Shots()
    {
        if (!EditorApplication.isPlaying) { SessionState.SetBool("shots", true); EditorApplication.isPlaying = true; return; }
        EditorApplication.ExecuteMenuItem("Window/General/Game");
#if UNITY_6000_0_OR_NEWER
        PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "Store");
#endif
        var g = Object.FindFirstObjectByType<Marble.View.GameMain>(); string dir = Path.GetFullPath("Builds/Screenshots").Replace('\\', '/');
        if (g != null) g.TakeShots(dir, () => EditorUtility.RevealInFinder(dir + "/screenshot-1.png"));
    }

    // 測試版：分數不上傳、顯示流暢度、設定裡有試用按鈕；名稱和識別碼不同，可以和正式版同時安裝
    [MenuItem("夜市彈珠王/測試版/輸出 Android (APK)")] static void TestApk() { Build(BuildTarget.Android, "Builds/Test/MarbleKing-test.apk", true, false); }
    [MenuItem("夜市彈珠王/測試版/輸出並安裝到 USB 手機")] static void TestRun() { Build(BuildTarget.Android, "Builds/Test/MarbleKing-test.apk", true, true); }
    [MenuItem("夜市彈珠王/測試版/輸出 Windows")] static void TestWin() { Build(BuildTarget.StandaloneWindows64, "Builds/TestWindows/MarbleKing-test.exe", true, false); }

    [MenuItem("夜市彈珠王/正式版（會上傳分數）/輸出 Windows")] public static void BuildWindows() { Build(BuildTarget.StandaloneWindows64, "Builds/Windows/MarbleKing.exe", false, false); }
    [MenuItem("夜市彈珠王/正式版（會上傳分數）/輸出 Android (APK)")] public static void BuildAndroid() { Build(BuildTarget.Android, "Builds/Android/MarbleKing.apk", false, false); }

    const string Id = "com.nightmarket.marbleking", Name = "夜市彈珠王"; // 識別碼上架前可以改，上架後就不能再改
    static void Build(BuildTarget target, string path, bool test, bool run)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("先停止 Play", "輸出前請先按一次 Play 停止遊戲。", "好"); return; }
        bool phone = target == BuildTarget.Android; var group = phone ? BuildTargetGroup.Android : BuildTargetGroup.Standalone;
        if (!BuildPipeline.IsBuildTargetSupported(group, target)) { EditorUtility.DisplayDialog("缺少輸出模組", phone ? "請到 Unity Hub → Installs → 這個版本的齒輪 → Add modules，勾選 Android Build Support（含 OpenJDK 和 Android SDK & NDK Tools），裝完重開 Unity。" : "請到 Unity Hub → Installs → 這個版本的齒輪 → Add modules，加裝 Windows Build Support。", "好"); return; }
        Setup(); string id = test ? Id + ".test" : Id; var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/icon.png");
#if UNITY_6000_0_OR_NEWER
        var named = phone ? UnityEditor.Build.NamedBuildTarget.Android : UnityEditor.Build.NamedBuildTarget.Standalone;
        PlayerSettings.SetApplicationIdentifier(named, id); if (phone) PlayerSettings.SetScriptingBackend(named, ScriptingImplementation.IL2CPP); // 新手機只吃 64 位元，必須用 IL2CPP
        if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
#else
        PlayerSettings.SetApplicationIdentifier(group, id); if (phone) PlayerSettings.SetScriptingBackend(group, ScriptingImplementation.IL2CPP);
        if (icon != null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
#endif
        if (phone) { PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.renderOutsideSafeArea = false; EditorUserBuildSettings.buildAppBundle = false; } // 按鈕不會被瀏海或鏡頭孔擋住
        else { PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 540; PlayerSettings.defaultScreenHeight = 960; PlayerSettings.resizableWindow = true; }
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        try
        {
            PlayerSettings.productName = test ? Name + " 測試" : Name;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = path, target = target, targetGroup = group, options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None, extraScriptingDefines = test ? new[] { "MARBLE_TEST" } : new string[0] });
            bool ok = r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded; string msg = "輸出結果：" + r.summary.result + "，" + r.summary.totalSize / 1048576 + " MB，位置：" + Path.GetFullPath(path);
            if (ok) { Debug.Log(msg); EditorUtility.RevealInFinder(path); } else Debug.LogError(msg + "。請看上面第一行紅字。");
        }
        finally { PlayerSettings.productName = Name; AssetDatabase.SaveAssets(); }
    }
}
