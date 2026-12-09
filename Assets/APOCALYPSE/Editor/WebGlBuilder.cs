using UnityEditor;
using UnityEngine;
using UnityEditor.Build.Reporting;

namespace Apocalypse.EditorTools
{
    public static class WebGlBuilder
    {
        public static void Build()
        {
            var scenes = new[]
            {
                "Assets/APOCALYPSE/Scenes/MainMenu/MainMenu.unity",
                "Assets/APOCALYPSE/Scenes/City/City.unity",
                "Assets/APOCALYPSE/Scenes/Hospital/Hospital.unity",
                "Assets/APOCALYPSE/Scenes/Subway/Subway.unity",
            };
            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/WebGL",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var summary = report.summary;
            Debug.Log($"[APOCALYPSE] WebGL result={summary.result} size={summary.totalSize} errors={summary.totalErrors}");
            EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
