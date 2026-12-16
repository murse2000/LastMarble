using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Release
{
    const string Path = "Assets/Inspection.unity";

    [MenuItem("Marble/Build macOS")]
    public static void Mac() => Build(false);
    public static void Verify() => Build(true);

    static void Build(bool check)
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        PlayerSettings.productName = "Last Marble";
        PlayerSettings.companyName = check ? "Marble Tests" : "Last Marble";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,check ? "com.lastmarble.check" : "com.lastmarble.inspection");
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
        var result = BuildPipeline.BuildPlayer(new[]{Path},check ? "Build/Check.app" : "Build/LastMarble.app",BuildTarget.StandaloneOSX,check ? BuildOptions.Development : BuildOptions.None);
        if (result.summary.result != BuildResult.Succeeded) throw new System.Exception("빌드 실패");
    }
}
