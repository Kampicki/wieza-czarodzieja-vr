using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Build gry na Windows (PC VR przez Quest Link / SteamVR). Menu: Wieza > Zbuduj .exe</summary>
public static class BuildPlayer
{
    [MenuItem("Wieża/Zbuduj .exe (Windows)")]
    public static void BuildWindows()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(scenes, "Build/WiezaCzarodzieja.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"[Build] {report.summary.result}  rozmiar={report.summary.totalSize / (1024 * 1024)} MB  bledy={report.summary.totalErrors}");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
