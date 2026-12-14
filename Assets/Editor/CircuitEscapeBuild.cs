using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

public static class CircuitEscapeBuild
{
    public static void BuildWindows()
    {
        const string scenePath = "Assets/Scenes/CircuitEscape.unity";
        if (!File.Exists(scenePath))
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene), scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        PlayerSettings.productName = "Circuit Escape";
        var output = Environment.GetEnvironmentVariable("CIRCUIT_OUTPUT") ?? "Build/Windows";
        Directory.CreateDirectory(output);
        var report = BuildPipeline.BuildPlayer(new[] { scenePath }, Path.Combine(output, "Circuit Escape.exe"),
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Build result: " + report.summary.result);

    }
}
