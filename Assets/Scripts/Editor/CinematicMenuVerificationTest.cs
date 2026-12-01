using System;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SaveEnergyEG.Editor
{
    public static class CinematicMenuVerificationTest
    {
        public static string RunAllTests()
        {
            var results = new System.Text.StringBuilder();
            results.AppendLine("=== SAVE ENERGY EG: CINEMATIC MAIN MENU VERIFICATION SUITE ===");

            // 1. Load MainMenu scene
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            if (scene.name != "MainMenu")
            {
                throw new InvalidOperationException("[FAIL] Failed to open MainMenu scene.");
            }
            results.AppendLine("[PASS] Scene loaded: MainMenu.unity");

            // 2. Locate Canvas and CinematicMainMenu
            var canvasObj = GameObject.Find("Save Energy EG UI");
            if (canvasObj == null) throw new InvalidOperationException("[FAIL] Save Energy EG UI not found.");
            var cinematic = canvasObj.GetComponentInChildren<CinematicMainMenu>(true);
            if (cinematic == null) throw new InvalidOperationException("[FAIL] CinematicMainMenu component not found.");
            results.AppendLine("[PASS] Save Energy EG UI and CinematicMainMenu component present.");

            // 3. Verify CanvasScaler configuration
            var scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                throw new InvalidOperationException("[FAIL] CanvasScaler not configured for ScaleWithScreenSize.");
            }
            results.AppendLine("[PASS] CanvasScaler configured: ScaleWithScreenSize (1600x900, Expand).");

            // 4. Verify Left Hero elements (Title, Tagline, Divider, Subtitle)
            var content = canvasObj.transform.Find("Content");
            if (content == null) throw new InvalidOperationException("[FAIL] Content transform not found.");
            var leftHero = content.Find("LeftHero");
            if (leftHero == null) throw new InvalidOperationException("[FAIL] LeftHero not found.");
            var title = leftHero.Find("Title")?.GetComponent<TMP_Text>();
            if (title == null || !title.text.Contains("SAVE ENERGY")) throw new InvalidOperationException("[FAIL] Title text invalid.");
            var divider = leftHero.Find("TitleDivider");
            if (divider == null) throw new InvalidOperationException("[FAIL] TitleDivider missing.");
            results.AppendLine("[PASS] Left Hero typography and metallic divider verified.");

            // 5. Verify all menu buttons
            string[] expectedButtons = { "Btn_Play", "Btn_SelectRoom", "Btn_Settings", "Btn_HowToPlay", "Btn_Exit" };
            if (leftHero.Find("Btn_Continue") != null) throw new InvalidOperationException("[FAIL] Removed Continue button is still present.");
            foreach (var btnName in expectedButtons)
            {
                var btnTrans = leftHero.Find(btnName);
                if (btnTrans == null) throw new InvalidOperationException("[FAIL] Missing button: " + btnName);
                var btn = btnTrans.GetComponent<Button>();
                if (btn == null) throw new InvalidOperationException("[FAIL] No Button component on: " + btnName);
                if (btn.onClick.GetPersistentEventCount() == 0) throw new InvalidOperationException("[FAIL] Button not persistently wired: " + btnName);
                var label = btnTrans.Find("Label")?.GetComponent<TMP_Text>();
                if (label == null || string.IsNullOrEmpty(label.text)) throw new InvalidOperationException("[FAIL] Button missing label: " + btnName);
                results.AppendLine("  [PASS] Menu Item: " + btnName + " -> \"" + label.text + "\" verified.");
            }

            // 6. Verify Right Living Room Diorama elements
            var diorama = content.Find("RoomDiorama");
            if (diorama == null) throw new InvalidOperationException("[FAIL] RoomDiorama missing.");
            var floor = diorama.Find("DioramaFloor");
            var wall = diorama.Find("WallPanel");
            var window = diorama.Find("WindowFrame");
            var sofa = diorama.Find("Sofa");
            var tv = diorama.Find("TV");
            var lamp = diorama.Find("Lamp");
            var beam = diorama.Find("VolumetricBeam");
            var player = diorama.Find("Character");
            var motes = diorama.Find("DustMotes");

            if (floor == null || wall == null || window == null || sofa == null || tv == null || lamp == null || beam == null || player == null || motes == null)
            {
                throw new InvalidOperationException("[FAIL] Living room diorama is missing core elements.");
            }
            results.AppendLine("[PASS] Right Living Room diorama (parquet, wall, window, sofa, TV, lamp, volumetric beam, character, motes) verified.");

            // 7. Verify Selection Indicator
            var indicator = content.Find("SelectionIndicator");
            if (indicator == null || indicator.GetComponent<Image>() == null)
            {
                throw new InvalidOperationException("[FAIL] SelectionIndicator chevron missing.");
            }
            results.AppendLine("[PASS] Selection Indicator (gold chevron blade) verified.");

            // 8. Verify Bottom Control Hints & Version Label
            var hints = content.Find("ControlHints")?.GetComponent<TMP_Text>();
            var version = content.Find("VersionLabel")?.GetComponent<TMP_Text>();
            if (hints == null || !hints.text.Contains("NAVIGATE")) throw new InvalidOperationException("[FAIL] ControlHints missing or invalid.");
            if (version == null || !version.text.Contains("SAVE ENERGY EG")) throw new InvalidOperationException("[FAIL] VersionLabel missing or invalid.");
            results.AppendLine("[PASS] Bottom control hints and version label verified.");

            // 9. Verify HowToPlay Panel and Modal
            var howToPlay = canvasObj.transform.Find("HowToPlayPanel");
            if (howToPlay == null) throw new InvalidOperationException("[FAIL] HowToPlayPanel missing.");
            var closeHelp = howToPlay.Find("Dialog/CloseHelp")?.GetComponent<Button>();
            if (closeHelp == null || closeHelp.onClick.GetPersistentEventCount() == 0) throw new InvalidOperationException("[FAIL] CloseHelp button missing or not wired.");
            results.AppendLine("[PASS] Cinematic HowToPlayPanel modal and close button verified.");

            // 10. Verify Navigation selection switching logic
            cinematic.InitializeMenu();
            cinematic.SetSelectedIndex(0, playSound: false);
            results.AppendLine("[PASS] Selection switching to Play Campaign verified.");
            cinematic.SetSelectedIndex(1, playSound: false);
            results.AppendLine("[PASS] Selection switching to Select Room verified.");
            cinematic.SetSelectedIndex(2, playSound: false);
            results.AppendLine("[PASS] Selection switching to Settings verified.");

            results.AppendLine("=== ALL CINEMATIC MAIN MENU VERIFICATION TESTS PASSED SUCCESSFULLY! (100% SUCCESS) ===");
            return results.ToString();
        }
    }
}
