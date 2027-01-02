using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>第一次開啟專案時建立場景與基本設定；選單「夜市彈珠王」可以直接輸出。</summary>
[InitializeOnLoad]
public static class ProjectSetup
{
    const string Scene = "Assets/Scenes/Main.unity";
    static ProjectSetup() { EditorApplication.delayCall += Setup; }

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

    [MenuItem("夜市彈珠王/輸出 Windows 版")]
    public static void BuildWindows() { Build(BuildTarget.StandaloneWindows64, "Builds/Windows/MarbleKing.exe", BuildTargetGroup.Standalone); }

    [MenuItem("夜市彈珠王/輸出 Android 版 (APK)")]
    public static void BuildAndroid() { Build(BuildTarget.Android, "Builds/Android/MarbleKing.apk", BuildTargetGroup.Android); }

    static void Build(BuildTarget target, string path, BuildTargetGroup group)
    {
        Setup();
        EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
        PlayerSettings.applicationIdentifier = "com.nightmarket.marbleking"; // 上架前可以改，上架後就不能再改
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var r = BuildPipeline.BuildPlayer(new[] { Scene }, path, target, BuildOptions.None);
        Debug.Log("輸出結果：" + r.summary.result + "，位置：" + Path.GetFullPath(path));
        if (r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
    }
}
