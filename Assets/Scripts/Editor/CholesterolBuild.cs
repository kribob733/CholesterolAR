using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class CholesterolBuild
{
    [MenuItem("Cholesterol AR/Build Game APK")]
    public static void Build()
    {
        Directory.CreateDirectory("Builds");
        const string output = "Builds/CholesterolAR.apk";
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Cholesterol.unity" },
            output, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Android build failed: " + report.summary.result);
        Debug.Log("Cholesterol: APK saved to " + Path.GetFullPath(output));
    }
}
