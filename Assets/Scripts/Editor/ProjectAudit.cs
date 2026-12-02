using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SaveEnergyEG.QA
{
    public static class ProjectAudit
    {
        private static readonly string[] ExpectedScenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/LevelSelection.unity",
            "Assets/Scenes/Level1_LivingRoom.unity",
            "Assets/Scenes/Level2_Kitchen.unity",
            "Assets/Scenes/Level3_Bedroom.unity"
        };

        public static string RunFullAudit()
        {
            var sb = new StringBuilder();
            var issues = new List<string>();
            var setup = EditorSceneManager.GetSceneManagerSetup();

            sb.AppendLine("=== SAVE ENERGY EG: FULL PROJECT QA AUDIT ===");
            sb.AppendLine("Unity Version: " + Application.unityVersion);
            sb.AppendLine("Product Name: " + PlayerSettings.productName);
            sb.AppendLine("Company Name: " + PlayerSettings.companyName);
            sb.AppendLine("Active Build Target: " + EditorUserBuildSettings.activeBuildTarget);
            sb.AppendLine("Resolution: " + PlayerSettings.defaultScreenWidth + "x" + PlayerSettings.defaultScreenHeight +
                          ", FullscreenMode: " + PlayerSettings.fullScreenMode +
                          ", Resizable: " + PlayerSettings.resizableWindow +
                          ", RunInBackground: " + PlayerSettings.runInBackground);

            // 1. Build Settings check
            var buildScenes = EditorBuildSettings.scenes;
            if (buildScenes.Length != ExpectedScenes.Length)
            {
                issues.Add($"Build Settings count mismatch: expected {ExpectedScenes.Length}, found {buildScenes.Length}");
            }
            for (int i = 0; i < Mathf.Min(buildScenes.Length, ExpectedScenes.Length); i++)
            {
                if (!buildScenes[i].enabled || buildScenes[i].path != ExpectedScenes[i])
                {
                    issues.Add($"Build Scene[{i}] mismatch: enabled={buildScenes[i].enabled}, path={buildScenes[i].path}");
                }
            }
            sb.AppendLine("[CHECK] Build Settings scenes: " + buildScenes.Length);

            var validSceneNames = ExpectedScenes.Select(Path.GetFileNameWithoutExtension).ToHashSet();

            try
            {
                foreach (var scenePath in ExpectedScenes)
                {
                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    string sName = scene.name;
                    sb.AppendLine($"\n--- Auditing Scene: {sName} ---");

                    var roots = scene.GetRootGameObjects();
                    var allTransforms = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();

                    // Missing scripts
                    int missingScripts = 0;
                    foreach (var t in allTransforms)
                    {
                        int c = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                        if (c > 0)
                        {
                            missingScripts += c;
                            issues.Add($"{sName}: Missing script on '{t.name}' ({c})");
                        }
                    }

                    // EventSystem check
                    var eventSystems = roots.SelectMany(r => r.GetComponentsInChildren<EventSystem>(true)).ToArray();
                    if (eventSystems.Length != 1)
                    {
                        issues.Add($"{sName}: Expected 1 EventSystem, found {eventSystems.Length}");
                    }
                    else if (eventSystems[0].GetComponent<InputSystemUIInputModule>() == null)
                    {
                        issues.Add($"{sName}: EventSystem missing InputSystemUIInputModule");
                    }

                    // Camera check
                    var cams = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).ToArray();
                    if (cams.Length == 0 || Camera.main == null)
                    {
                        issues.Add($"{sName}: Main Camera missing");
                    }

                    // Fonts & TMP overflow check
                    var tmps = roots.SelectMany(r => r.GetComponentsInChildren<TextMeshProUGUI>(true)).ToArray();
                    int missingFonts = 0;
                    foreach (var tmp in tmps)
                    {
                        if (tmp.font == null)
                        {
                            missingFonts++;
                            issues.Add($"{sName}: Null TMP font on '{tmp.name}'");
                        }
                        else if (tmp.gameObject.activeInHierarchy && !string.IsNullOrEmpty(tmp.text))
                        {
                            tmp.ForceMeshUpdate();
                            if (tmp.isTextOverflowing)
                            {
                                sb.AppendLine($"  [WARN-TEXT] {sName}: Text overflow on '{tmp.transform.parent?.name}/{tmp.name}': \"{tmp.text}\" (rect={tmp.rectTransform.rect.size})");
                            }
                        }
                    }

                    // Buttons & scene transition targets
                    var buttons = roots.SelectMany(r => r.GetComponentsInChildren<Button>(true)).ToArray();
                    foreach (var btn in buttons)
                    {
                        int pCount = btn.onClick.GetPersistentEventCount();
                        if (pCount == 0)
                        {
                            issues.Add($"{sName}: Button '{btn.name}' has 0 persistent onClick listeners");
                            continue;
                        }
                        for (int p = 0; p < pCount; p++)
                        {
                            var target = btn.onClick.GetPersistentTarget(p);
                            string method = btn.onClick.GetPersistentMethodName(p);
                            if (target == null || string.IsNullOrEmpty(method))
                            {
                                issues.Add($"{sName}: Button '{btn.name}' has broken persistent listener #{p}");
                            }
                            if (method == "LoadScene")
                            {
                                var so = new SerializedObject(btn);
                                var calls = so.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                                if (calls != null && p < calls.arraySize)
                                {
                                    var strArg = calls.GetArrayElementAtIndex(p).FindPropertyRelative("m_Arguments.m_StringArgument")?.stringValue;
                                    if (string.IsNullOrEmpty(strArg) || !validSceneNames.Contains(strArg))
                                    {
                                        issues.Add($"{sName}: Button '{btn.name}' LoadScene argument '{strArg}' is not in Build Settings!");
                                    }
                                }
                            }
                        }
                    }

                    // Canvas bounds check for visible active UI elements inside Content / HUD
                    var canvas = GameObject.Find("Save Energy EG UI");
                    if (canvas != null)
                    {
                        var canvasRect = canvas.GetComponent<RectTransform>();
                        // Check MenuNavigation references
                        var nav = canvas.GetComponent<MenuNavigation>();
                        if (nav == null)
                        {
                            issues.Add($"{sName}: MenuNavigation missing on 'Save Energy EG UI'");
                        }
                        else
                        {
                            var soNav = new SerializedObject(nav);
                            if (soNav.FindProperty("firstSelected")?.objectReferenceValue == null &&
                                (sName == "MainMenu" || sName == "LevelSelection"))
                            {
                                issues.Add($"{sName}: MenuNavigation.firstSelected is null");
                            }
                            if (sName == "MainMenu")
                            {
                                CheckPropNotNull(soNav, "howToPlayPanel", sName, "MenuNavigation", issues);
                                CheckPropNotNull(soNav, "closeHelpButton", sName, "MenuNavigation", issues);
                                CheckPropNotNull(soNav, "helpButton", sName, "MenuNavigation", issues);
                                CheckPropNotNull(soNav, "menuContent", sName, "MenuNavigation", issues);
                            }
                        }
                    }
                    else
                    {
                        issues.Add($"{sName}: 'Save Energy EG UI' canvas missing");
                    }

                    // Gameplay specific checks
                    if (sName.StartsWith("Level") && sName != "LevelSelection")
                    {
                        var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                        if (player == null) issues.Add($"{sName}: PlayerController missing");
                        else
                        {
                            if (player.GetComponent<Rigidbody>() == null) issues.Add($"{sName}: Player missing Rigidbody");
                            if (player.GetComponent<CapsuleCollider>() == null) issues.Add($"{sName}: Player missing CapsuleCollider");
                        }

                        var apps = UnityEngine.Object.FindObjectsByType<EnergyAppliance>(FindObjectsInactive.Include);
                        if (apps.Length == 0) issues.Add($"{sName}: No EnergyAppliance objects found");
                        foreach (var app in apps)
                        {
                            var soApp = new SerializedObject(app);
                            CheckPropNotNull(soApp, "onVisual", sName, app.name, issues);
                            CheckPropNotNull(soApp, "offVisual", sName, app.name, issues);
                            CheckPropNotNull(soApp, "promptRoot", sName, app.name, issues);
                            CheckPropNotNull(soApp, "promptText", sName, app.name, issues);
                            CheckPropNotNull(soApp, "feedbackRoot", sName, app.name, issues);
                            CheckPropNotNull(soApp, "feedbackText", sName, app.name, issues);
                        }

                        if (sName == "Level1_LivingRoom")
                        {
                            var lvl = UnityEngine.Object.FindAnyObjectByType<LivingRoomLevel>();
                            if (lvl == null) issues.Add($"{sName}: LivingRoomLevel missing");
                            else CheckLevelFields(new SerializedObject(lvl), sName, "LivingRoomLevel", issues,
                                "player", "scoreText", "timerText", "savedText", "consumptionText",
                                "victoryPanel", "gameOverPanel", "victorySummary", "gameOverSummary", "victoryFirstButton", "gameOverFirstButton");
                        }
                        else if (sName == "Level2_Kitchen")
                        {
                            var lvl = UnityEngine.Object.FindAnyObjectByType<KitchenLevel>();
                            if (lvl == null) issues.Add($"{sName}: KitchenLevel missing");
                            else CheckLevelFields(new SerializedObject(lvl), sName, "KitchenLevel", issues,
                                "player", "refrigerator", "scoreText", "timerText", "savedText", "consumptionText", "missionProgressText",
                                "warningBanner", "warningBannerText", "victoryPanel", "gameOverPanel", "victorySummary", "gameOverSummary",
                                "victoryFirstButton", "gameOverFirstButton");
                        }
                        else if (sName == "Level3_Bedroom")
                        {
                            var lvl = UnityEngine.Object.FindAnyObjectByType<BedroomLevel>();
                            if (lvl == null) issues.Add($"{sName}: BedroomLevel missing");
                            else CheckLevelFields(new SerializedObject(lvl), sName, "BedroomLevel", issues,
                                "player", "scoreText", "timerText", "savedText", "consumptionText", "missionProgressText",
                                "victoryPanel", "gameOverPanel", "victorySummary", "gameOverSummary", "victoryFirstButton", "gameOverFirstButton");
                        }
                    }

                    sb.AppendLine($"  Buttons={buttons.Length}, TMPTexts={tmps.Length}, EventSystems={eventSystems.Length}, MissingScripts={missingScripts}, MissingFonts={missingFonts}");
                }
            }
            finally
            {
                if (setup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }

            // TMP Resources check for standalone build
            if (!File.Exists(Path.Combine(Application.dataPath, "UI/TextMesh Pro/Resources/TMP Settings.asset")))
            {
                issues.Add("Missing TMP Settings.asset under Assets/UI/TextMesh Pro/Resources/");
            }
            if (!File.Exists(Path.Combine(Application.dataPath, "UI/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset")))
            {
                issues.Add("Missing LiberationSans SDF.asset under Resources");
            }

            sb.AppendLine("\n=== AUDIT SUMMARY ===");
            if (issues.Count == 0)
            {
                sb.AppendLine("ZERO SCENE/REFERENCE ISSUES FOUND!");
            }
            else
            {
                sb.AppendLine($"FOUND {issues.Count} ISSUE(S):");
                foreach (var iss in issues) sb.AppendLine("  [ISSUE] " + iss);
            }

            return sb.ToString();
        }

        public static void RunAndLog()
        {
            string report = RunFullAudit();
            var checks = new StringBuilder();
            checks.AppendLine("\n=== CURRENT MISSION RULES ===");
            bool missionFailure = false;
            for (int room = 0; room < 3; room++)
            for (int variant = 0; variant < 3; variant++)
            {
                var run = new Phase9MissionRules(Phase9MissionCatalog.Get(room, variant));
                run.Tick(600f);
                int[] order = room == 2 ? new[] { 2, 3, 4, 0, 1, 6, 7 } : room == 1 ? new[] { 1, 0, 3, 2 } : new[] { 3, 0, 1, 2 };
                float at = 601f;
                foreach (int device in order)
                    if ((run.Spec.OffMask & (1 << device)) != 0) run.Toggle(device, at++);
                bool passed = !run.IsTimed && !run.Ended && run.CanFinish && run.TryFinish();
                checks.AppendLine((passed ? "[PASS] " : "[FAIL] ") + run.Spec.Id + " can finish without a countdown");
                missionFailure |= !passed;
            }
            report += checks.ToString();
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "current-audit.txt"));
            File.WriteAllText(path, report);
            Debug.Log(report);
            if (missionFailure || !report.Contains("ZERO SCENE/REFERENCE ISSUES FOUND!"))
                EditorApplication.Exit(1);
        }

        private static void CheckPropNotNull(SerializedObject so, string propName, string scene, string objName, List<string> issues)
        {
            var p = so.FindProperty(propName);
            if (p == null || p.objectReferenceValue == null)
            {
                issues.Add($"{scene}: {objName}.{propName} is null");
            }
        }

        private static void CheckLevelFields(SerializedObject so, string scene, string typeName, List<string> issues, params string[] fields)
        {
            foreach (var f in fields)
            {
                CheckPropNotNull(so, f, scene, typeName, issues);
            }
        }

        public static string ConfigureReleasePlayerSettings()
        {
            PlayerSettings.companyName = "SaveEnergyEG";
            PlayerSettings.productName = "Save Energy EG";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
            return "PlayerSettings configured for Windows x86_64 release: Save Energy EG (borderless full screen).";
        }
    }
}
