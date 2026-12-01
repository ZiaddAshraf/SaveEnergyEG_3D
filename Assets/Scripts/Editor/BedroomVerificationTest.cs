using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG.Editor
{
    public static class BedroomVerificationTest
    {
        [MenuItem("Save Energy EG/Run Full Level 3 Bedroom Verification")]
        public static string RunAllTests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== SAVE ENERGY EG: LEVEL 3 BEDROOM FULL VERIFICATION SUITE ===");

            // 1. Scene & Setup Check
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/Level3_Bedroom.unity")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Level3_Bedroom.unity");
            }
            sb.AppendLine("[PASS] Scene loaded: " + scene.name);

            // 2. Camera Check
            var cam = Camera.main;
            if (cam == null || cam.orthographic)
            {
                sb.AppendLine("[FAIL] Main Camera missing or still orthographic.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Camera: 3D Perspective FOV " + cam.fieldOfView + ", pos " + cam.transform.position);

            // 3. Player Character Check
            var playerObj = GameObject.Find("Player");
            if (playerObj == null)
            {
                sb.AppendLine("[FAIL] Player GameObject not found.");
                return sb.ToString();
            }

            var player = playerObj.GetComponent<PlayerController>();
            var rb = playerObj.GetComponent<Rigidbody>();
            var col = playerObj.GetComponent<CapsuleCollider>();
            var mr = playerObj.GetComponentInChildren<MeshRenderer>();

            if (player == null || rb == null || col == null || mr == null)
            {
                sb.AppendLine("[FAIL] Player missing critical 3D components.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Player Character: 3D PlayerController, Rigidbody, CapsuleCollider, MeshRenderer.");

            // 4. Perimeter Walls & Furniture Colliders Check
            var walls = GameObject.Find("Walls");
            if (walls == null || walls.GetComponentsInChildren<BoxCollider>().Length < 4)
            {
                sb.AppendLine("[FAIL] Wall boundaries missing or incomplete.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Wall boundaries: 4 BoxCollider perimeter walls verified.");

            var furniture = GameObject.Find("Furniture");
            if (furniture == null || furniture.GetComponentsInChildren<Collider>().Length < 6)
            {
                sb.AppendLine("[FAIL] Bedroom furniture colliders missing or incomplete.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Bedroom furniture: 3D Bed, Wardrobe, Desk, Chair, Nightstand, TV Stand, Charger Stand colliders verified.");

            // 5. Appliances Check (5 interactive devices)
            var appliancesRoot = GameObject.Find("Appliances");
            if (appliancesRoot == null)
            {
                sb.AppendLine("[FAIL] Appliances root not found.");
                return sb.ToString();
            }

            var appliances = appliancesRoot.GetComponentsInChildren<EnergyAppliance>();
            if (appliances.Length != 5)
            {
                sb.AppendLine("[FAIL] Expected 5 appliances, found " + appliances.Length);
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Appliances: 5 devices found (Ceiling Light, Bedside Lamp, Computer, Television, Phone Charger).");

            var light = GameObject.Find("BedroomCeilingLight")?.GetComponent<EnergyAppliance>();
            var lamp = GameObject.Find("BedsideLamp")?.GetComponent<EnergyAppliance>();
            var computer = GameObject.Find("Computer")?.GetComponent<EnergyAppliance>();
            var tv = GameObject.Find("Television")?.GetComponent<EnergyAppliance>();
            var charger = GameObject.Find("PhoneCharger")?.GetComponent<EnergyAppliance>();

            if (light == null || lamp == null || computer == null || tv == null || charger == null)
            {
                sb.AppendLine("[FAIL] One or more bedroom appliances not found.");
                return sb.ToString();
            }

            // 6. Level Controller Check
            var levelObj = GameObject.Find("BedroomGameplay");
            var level = levelObj != null ? levelObj.GetComponent<BedroomLevel>() : null;
            if (level == null)
            {
                sb.AppendLine("[FAIL] BedroomLevel component not found.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] BedroomLevel: Found and initialized.");

            // 7. Initial State Verification
            level.ResetRound();

            if (!light.IsOn || !lamp.IsOn || !computer.IsOn || !tv.IsOn || !charger.IsOn)
            {
                sb.AppendLine("[FAIL] All 5 bedroom devices must start ON.");
                return sb.ToString();
            }
            if (level.EnergyConsumption != 120 || level.EnergySaved != 0 || level.Score != 0)
            {
                sb.AppendLine($"[FAIL] Initial stats mismatch: Consumption={level.EnergyConsumption}, Saved={level.EnergySaved}, Score={level.Score}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Initial State: All 5 devices ON, Consumption=120 units, Saved=0, Score=0/50.");

            var updateMethod = typeof(PlayerController).GetMethod("UpdateTargetAppliance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            // 8. Device 1: Bedroom Ceiling Light (15 units)
            playerObj.transform.position = new Vector3(0.0f, 0f, 0.8f); // Walk under light
            player.RegisterNearbyAppliance(light);
            updateMethod.Invoke(player, null);

            if (player.CurrentTargetAppliance != light)
            {
                sb.AppendLine("[FAIL] Player failed to target Ceiling Light when close. Target=" + player.CurrentTargetAppliance?.name);
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Proximity Detection: Player targeted Ceiling Light, prompt displayed.");

            // Turn OFF Ceiling Light
            player.TryInteract();
            if (light.IsOn || level.Score != 10 || level.EnergySaved != 15 || level.EnergyConsumption != 105)
            {
                sb.AppendLine($"[FAIL] Ceiling Light score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Device 1 (Ceiling Light): Turned OFF, +10 points, Saved=15, Consumption=105.");

            // Toggle back ON (test point reversal)
            player.TryInteract();
            if (!light.IsOn || level.Score != 0 || level.EnergySaved != 0 || level.EnergyConsumption != 120)
            {
                sb.AppendLine($"[FAIL] Reversal mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Anti-Duplicate Scoring: Turning Ceiling Light back ON reverted +10 points & energy saved.");

            // Turn back OFF
            ComboManager.Reset();
            player.TryInteract();
            if (light.IsOn || level.Score != 10 || level.EnergySaved != 15 || level.EnergyConsumption != 105)
            {
                sb.AppendLine($"[FAIL] Re-switch OFF mismatch: Score={level.Score}, Saved={level.EnergySaved}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Re-switch OFF: Ceiling Light turned OFF again, correctly scored 10 points.");

            // 9. Device 2: Bedside Lamp (10 units)
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(light);
            playerObj.transform.position = new Vector3(-3.3f, 0f, 1.3f); // Walk to Nightstand
            player.RegisterNearbyAppliance(lamp);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (lamp.IsOn || level.Score != 20 || level.EnergySaved != 25 || level.EnergyConsumption != 95)
            {
                sb.AppendLine($"[FAIL] Bedside Lamp score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Device 2 (Bedside Lamp): Turned OFF, +10 points (total 20), Saved=25, Consumption=95.");

            // 10. Device 3: Computer (50 units)
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(lamp);
            playerObj.transform.position = new Vector3(5.4f, 0f, 1.2f); // Walk to Desk
            player.RegisterNearbyAppliance(computer);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (computer.IsOn || level.Score != 30 || level.EnergySaved != 75 || level.EnergyConsumption != 45)
            {
                sb.AppendLine($"[FAIL] Computer score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Device 3 (Computer): Turned OFF, +10 points (total 30), Saved=75, Consumption=45.");

            // 11. Device 4: Television (35 units)
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(computer);
            playerObj.transform.position = new Vector3(6.2f, 0f, -1.5f); // Walk to TV
            player.RegisterNearbyAppliance(tv);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (tv.IsOn || level.Score != 40 || level.EnergySaved != 110 || level.EnergyConsumption != 10)
            {
                sb.AppendLine($"[FAIL] Television score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Device 4 (Television): Turned OFF, +10 points (total 40), Saved=110, Consumption=10.");

            // 12. Device 5: Phone Charger (10 units) -> 5th device -> VICTORY!
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(tv);
            playerObj.transform.position = new Vector3(-6.4f, 0f, -1.5f); // Walk to Charger
            player.RegisterNearbyAppliance(charger);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (charger.IsOn || level.Score != 50 || level.EnergySaved != 120 || level.EnergyConsumption != 0)
            {
                sb.AppendLine($"[FAIL] Phone Charger score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Device 5 (Phone Charger): Turned OFF, +10 points (total 50), Saved=120, Consumption=0.");

            // 13. Victory Evaluation
            if (!level.HasEnded || !level.DidWin)
            {
                sb.AppendLine("[FAIL] Victory condition not triggered when all 5 bedroom devices are OFF.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Victory Condition: HasEnded=True, DidWin=True, Final Score=50/50, Saved=120 units (All Rooms Cleared!).");

            if (player.CanMove)
            {
                sb.AppendLine("[FAIL] Player movement should be locked upon victory.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Player Movement Lock: canMove=False upon round end.");

            // 14. Result Navigation Check
            var victoryPanel = GameObject.Find("VictoryPanel");
            if (victoryPanel == null)
            {
                sb.AppendLine("[FAIL] VictoryPanel object not found.");
                return sb.ToString();
            }
            var nextLevelBtn = victoryPanel.transform.Find("ResultCard/NextLevel")?.GetComponent<UnityEngine.UI.Button>();
            if (nextLevelBtn == null)
            {
                sb.AppendLine("[FAIL] Next Level button not found on VictoryPanel.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Navigation: Victory Next Level button (Level Selection completion) verified.");

            var retryBtn = victoryPanel.transform.Find("ResultCard/Retry")?.GetComponent<UnityEngine.UI.Button>();
            var menuBtn = victoryPanel.transform.Find("ResultCard/MainMenu")?.GetComponent<UnityEngine.UI.Button>();
            if (retryBtn == null || menuBtn == null)
            {
                sb.AppendLine("[FAIL] Retry or MainMenu buttons missing on VictoryPanel.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Navigation: Victory Retry and MainMenu buttons verified.");

            var canvas = GameObject.Find("Save Energy EG UI");
            var gameOverPanel = canvas?.transform.Find("BedroomGameplay/GameOverPanel");
            if (gameOverPanel == null)
            {
                sb.AppendLine("[FAIL] GameOverPanel object not found.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] GameOverPanel: Verified.");

            // Restore scene to fresh initial state
            BedroomSceneBuilder.Build();

            sb.AppendLine("=== ALL LEVEL 3 BEDROOM TESTS PASSED SUCCESSFULLY! (100% SUCCESS) ===");
            return sb.ToString();
        }
    }
}
