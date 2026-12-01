using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class ConvertAndVerify3D
    {
        public static void RunAll()
        {
            var sb = new StringBuilder();
            bool anyFailure = false;

            try
            {
                sb.AppendLine("=== STEP 1: URP 3D SETUP ===");
                sb.AppendLine(Urp3DSetup.Configure());

                sb.AppendLine("\n=== STEP 2: BUILD 3D SCENES ===");
                LivingRoomSceneBuilder.Build();
                sb.AppendLine("[OK] LivingRoomSceneBuilder.Build()");
                KitchenSceneBuilder.Build();
                sb.AppendLine("[OK] KitchenSceneBuilder.Build()");
                BedroomSceneBuilder.Build();
                sb.AppendLine("[OK] BedroomSceneBuilder.Build()");

                sb.AppendLine("\n=== STEP 3: CONFIGURE RELEASE PLAYER SETTINGS ===");
                sb.AppendLine(QA.ProjectAudit.ConfigureReleasePlayerSettings());

                sb.AppendLine("\n=== STEP 4: PROJECT AUDIT ===");
                string audit = QA.ProjectAudit.RunFullAudit();
                sb.AppendLine(audit);
                if (!audit.Contains("ZERO SCENE/REFERENCE ISSUES FOUND")) anyFailure = true;

                sb.AppendLine("\n=== STEP 5: LEVEL 1 VERIFICATION ===");
                string l1 = PlayModeGameplayVerifier.RunAllTests();
                sb.AppendLine(l1);
                if (!l1.Contains("100% SUCCESS")) anyFailure = true;

                sb.AppendLine("\n=== STEP 6: LEVEL 2 KITCHEN VERIFICATION ===");
                string l2 = KitchenVerificationTest.RunAllTests();
                sb.AppendLine(l2);
                if (!l2.Contains("100% SUCCESS")) anyFailure = true;

                sb.AppendLine("\n=== STEP 7: LEVEL 3 BEDROOM VERIFICATION ===");
                string l3 = BedroomVerificationTest.RunAllTests();
                sb.AppendLine(l3);
                if (!l3.Contains("100% SUCCESS")) anyFailure = true;

                sb.AppendLine("\n=== STEP 8: PHASE 10 VERIFICATION ===");
                string p10 = Phase10VerificationTest.RunAllTests();
                sb.AppendLine(p10);
                if (!p10.Contains("100% SUCCESS")) anyFailure = true;

                sb.AppendLine("\n=== STEP 9: RE-AUDIT AFTER ALL SCENE RESTORES ===");
                string audit2 = QA.ProjectAudit.RunFullAudit();
                sb.AppendLine(audit2);
                if (!audit2.Contains("ZERO SCENE/REFERENCE ISSUES FOUND")) anyFailure = true;
            }
            catch (Exception ex)
            {
                anyFailure = true;
                sb.AppendLine("\n[EXCEPTION] " + ex);
            }

            string logPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "VERIFICATION_LOG.txt"));
            File.WriteAllText(logPath, sb.ToString());
            Debug.Log(sb.ToString());

            if (anyFailure)
            {
                EditorApplication.Exit(1);
            }
        }

        public static void BuildWindows3D()
        {
            string buildDir = @"D:\SaveEnergyEG_3D_Build";
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "Save Energy EG.exe");

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            string reportText = $"Build Result: {summary.result}\n" +
                                $"Output: {summary.outputPath}\n" +
                                $"Total Size: {summary.totalSize} bytes\n" +
                                $"Total Time: {summary.totalTime.TotalSeconds:F1}s\n" +
                                $"Errors: {summary.totalErrors}, Warnings: {summary.totalWarnings}\n";

            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "BUILD_REPORT_3D.txt"));
            File.WriteAllText(reportPath, reportText);
            Debug.Log("[Save Energy EG 3D] " + reportText);

            if (summary.result != BuildResult.Succeeded || summary.totalErrors > 0)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
