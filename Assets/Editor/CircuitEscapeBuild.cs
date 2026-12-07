using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

public static class CircuitEscapeBuild
{
    public static void BuildWindows()
    {
        const string scenePath = "Assets/CircuitEscape.unity";
        if (!File.Exists(scenePath))
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene), scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        PlayerSettings.productName = "Circuit Escape";
        Directory.CreateDirectory("Build/Windows");
        var report = BuildPipeline.BuildPlayer(new[] { scenePath }, "Build/Windows/Circuit Escape.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Build result: " + report.summary.result);
    }
}
