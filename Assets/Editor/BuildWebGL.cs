using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildWebGL
{
    public static void Build()
    {
        const string scenePath = "Assets/Scenes/Main.unity";
        const string output = "Builds/WebGL";
        if (!System.IO.Directory.Exists("Assets/Scenes")) System.IO.Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("Five In A Row");
        go.AddComponent<FiveInARow.GameView>();
        go.AddComponent<FiveInARow.YandexBridge>();
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        PlayerSettings.productName = "Пять в ряд";
        PlayerSettings.companyName = "Клепатель Игрищ";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.WebGL, "com.klepatel.fiveinarow");
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = output,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"WebGL build failed: {report.summary.totalErrors} errors");
        Debug.Log($"WEBGL_BUILD_OK {report.summary.totalSize} bytes {report.summary.totalTime}");
    }
}
