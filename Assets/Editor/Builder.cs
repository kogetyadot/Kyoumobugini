using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Builder
{
    const string Scene = "Assets/Game/Main.unity";

    [MenuItem("今日も無事に/プロジェクト設定を適用")]
    public static void Setup()
    {
        PlayerSettings.productName = "今日も無事に。"; PlayerSettings.companyName = "KyoumoBujini"; PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.colorSpace = ColorSpace.Gamma; // 絵の色をそのまま出す
        PlayerSettings.runInBackground = true;
        PlayerSettings.WebGL.template = "PROJECT:Bujini";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true; // サーバー設定がなくても動くように
        PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
        PlayerSettings.stripEngineCode = true;
        if (!System.IO.File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(s, Scene); }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        AssetDatabase.SaveAssets();
    }

    [MenuItem("今日も無事に/Web版をビルド")]
    public static void Web()
    {
        Setup();
        var at = new Bujini.Atlas(); at.Build(); Debug.Log($"Atlas: {at.Used}/{Bujini.Atlas.Size}");
        Debug.Log("Balance:\n" + Balance.Run());
        var r = BuildPipeline.BuildPlayer(new[] { Scene }, "Build/Web", BuildTarget.WebGL, BuildOptions.None);
        Debug.Log($"Web build: {r.summary.result} {r.summary.totalSize / 1048576f:0.0}MB {r.summary.totalTime}");
        if (Application.isBatchMode && r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
