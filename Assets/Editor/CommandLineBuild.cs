using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class CommandLineBuild
    {
        public static void BuildWindows()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "D:/SaveEnergyEG_3D_Build/Save Energy EG.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[CommandLineBuild] Result={summary.result} Size={summary.totalSize} Time={summary.totalTime.TotalSeconds:F1}s Errors={summary.totalErrors}");
            if (summary.result != BuildResult.Succeeded)
                throw new Exception($"Build failed: {summary.result} (errors={summary.totalErrors})");
        }
    }
}
