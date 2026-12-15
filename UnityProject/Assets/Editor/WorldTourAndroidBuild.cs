using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Builds the Quest APK from the enabled Build Settings scenes, into a folder outside Git.
/// Batch mode: -buildTarget Android -executeMethod WorldTourAndroidBuild.Build -apk &lt;path&gt;
/// </summary>
public static class WorldTourAndroidBuild
{
    [MenuItem("VR World Tour/Build Quest APK")]
    public static void Build()
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-apk");
        string output = at >= 0 && at + 1 < args.Length ? args[at + 1] : "../Builds/VRWorldTour.apk";

        Debug.Log($"APK settings: backend={PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android)}, " +
                  $"arch={PlayerSettings.Android.targetArchitectures}, minSdk={PlayerSettings.Android.minSdkVersion}, " +
                  $"id={PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)}");
        BuildReport report = BuildPipeline.BuildPlayer(
            EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            output, BuildTarget.Android, BuildOptions.None);
        BuildSummary summary = report.summary;
        Debug.Log($"APK result={summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} " +
                  $"bytes={summary.totalSize} path={summary.outputPath}");
        if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
