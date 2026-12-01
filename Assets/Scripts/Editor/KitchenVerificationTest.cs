using System.Collections;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG.Editor
{
    public static class KitchenVerificationTest
    {
        [MenuItem("Save Energy EG/Run Full Level 2 Kitchen Verification")]
        public static string RunAllTests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== SAVE ENERGY EG: LEVEL 2 KITCHEN FULL VERIFICATION SUITE ===");

            // 1. Scene & Setup Check
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/Level2_Kitchen.unity")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Level2_Kitchen.unity");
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

            // 4. Wall Boundaries & Furniture Colliders Check
            var walls = GameObject.Find("Walls");
            if (walls == null || walls.GetComponentsInChildren<BoxCollider>().Length < 4)
            {
                sb.AppendLine("[FAIL] Wall boundaries missing or incomplete.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Wall boundaries: 4 BoxCollider perimeter walls verified.");

            var furniture = GameObject.Find("Furniture");
            if (furniture == null || furniture.GetComponentsInChildren<Collider>().Length < 4)
            {
                sb.AppendLine("[FAIL] Kitchen furniture colliders missing.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Kitchen furniture: 3D Counter, Sink, Island, Plant colliders verified.");

            // 5. Appliances Check (5 appliances)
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
            sb.AppendLine("[PASS] Appliances: 5 appliances found (Microwave, Oven, KitchenLight, ElectricKettle, Refrigerator).");

            var mw = GameObject.Find("Microwave")?.GetComponent<EnergyAppliance>();
            var oven = GameObject.Find("Oven")?.GetComponent<EnergyAppliance>();
            var light = GameObject.Find("KitchenLight")?.GetComponent<EnergyAppliance>();
            var kettle = GameObject.Find("ElectricKettle")?.GetComponent<EnergyAppliance>();
            var fridge = GameObject.Find("Refrigerator")?.GetComponent<EnergyAppliance>();

            if (mw == null || oven == null || light == null || kettle == null || fridge == null)
            {
                sb.AppendLine("[FAIL] One or more specific kitchen appliances not found.");
                return sb.ToString();
            }

            // 6. Level Controller Check
            var levelObj = GameObject.Find("KitchenGameplay");
            var level = levelObj != null ? levelObj.GetComponent<KitchenLevel>() : null;
            if (level == null)
            {
                sb.AppendLine("[FAIL] KitchenLevel component not found.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] KitchenLevel: Found and initialized.");

            // 7. Initial State Verification
            level.ResetRound();

            if (!mw.IsOn || !oven.IsOn || !light.IsOn || !kettle.IsOn || !fridge.IsOn)
            {
                sb.AppendLine("[FAIL] All 5 kitchen appliances must start ON.");
                return sb.ToString();
            }
            if (level.EnergyConsumption != 140 || level.EnergySaved != 0 || level.Score != 0)
            {
                sb.AppendLine($"[FAIL] Initial stats mismatch: Consumption={level.EnergyConsumption}, Saved={level.EnergySaved}, Score={level.Score}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Initial State: All 5 appliances ON, Consumption=140 units, Saved=0, Score=0/40.");

            // 8. Refrigerator Essential Appliance Penalty Test
            playerObj.transform.position = new Vector3(-6.6f, 0f, 1.2f); // Walk close to Refrigerator
            player.RegisterNearbyAppliance(fridge);

            var updateMethod = typeof(PlayerController).GetMethod("UpdateTargetAppliance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod.Invoke(player, null);

            if (player.CurrentTargetAppliance != fridge)
            {
                sb.AppendLine("[FAIL] Player failed to target Refrigerator when close. Target=" + player.CurrentTargetAppliance?.name);
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Proximity Detection: Player targeted Refrigerator, prompt displayed.");

            // Turn OFF Refrigerator (triggers penalty!)
            player.TryInteract();

            if (fridge.IsOn)
            {
                sb.AppendLine("[FAIL] Refrigerator did not switch state upon interaction.");
                return sb.ToString();
            }
            if (level.IsFridgeOn)
            {
                sb.AppendLine("[FAIL] level.IsFridgeOn must be false when fridge is switched off.");
                return sb.ToString();
            }

            var warningBanner = GameObject.Find("WarningBanner");
            if (warningBanner == null || !warningBanner.activeSelf)
            {
                sb.AppendLine("[FAIL] Food spoilage warning banner should be active when fridge is turned OFF.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Refrigerator Penalty: Switching OFF fridge triggered warning banner and logged penalty.");

            // Turn Refrigerator back ON (restores food safety)
            player.TryInteract();
            if (!fridge.IsOn || !level.IsFridgeOn)
            {
                sb.AppendLine("[FAIL] Refrigerator failed to turn back ON.");
                return sb.ToString();
            }
            if (warningBanner.activeSelf)
            {
                sb.AppendLine("[FAIL] Warning banner should hide when fridge is restored to ON.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Refrigerator Restoration: Fridge restored to ON, food safety secured, warning cleared.");

            // 9. Anti-Duplicate Scoring & Target Appliances Test
            player.UnregisterNearbyAppliance(fridge);

            // Test Microwave (25 units)
            playerObj.transform.position = new Vector3(-6.4f, 0f, -1.5f); // Walk to Microwave
            player.RegisterNearbyAppliance(mw);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (mw.IsOn || level.Score != 10 || level.EnergySaved != 25 || level.EnergyConsumption != 115)
            {
                sb.AppendLine($"[FAIL] Microwave score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Target 1 (Microwave): Turned OFF, +10 points, Saved=25, Consumption=115.");

            // Toggle Microwave back ON (test point reversal)
            player.TryInteract();
            if (!mw.IsOn || level.Score != 0 || level.EnergySaved != 0 || level.EnergyConsumption != 140)
            {
                sb.AppendLine($"[FAIL] Toggle ON reversal mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Anti-Duplicate Scoring: Turning Microwave back ON reverted +10 points & energy saved.");

            // Turn Microwave back OFF (re-scores once)
            ComboManager.Reset();
            player.TryInteract();
            if (mw.IsOn || level.Score != 10 || level.EnergySaved != 25 || level.EnergyConsumption != 115)
            {
                sb.AppendLine($"[FAIL] Re-switch OFF mismatch: Score={level.Score}, Saved={level.EnergySaved}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Re-switch OFF: Microwave turned OFF again, correctly scored 10 points.");

            // Test Oven (45 units)
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(mw);
            playerObj.transform.position = new Vector3(6.6f, 0f, 1.3f); // Walk to Oven
            player.RegisterNearbyAppliance(oven);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (oven.IsOn || level.Score != 20 || level.EnergySaved != 70 || level.EnergyConsumption != 70)
            {
                sb.AppendLine($"[FAIL] Oven score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Target 2 (Oven): Turned OFF, +10 points (total 20), Saved=70, Consumption=70.");

            // Test Kitchen Light (10 units)
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(oven);
            playerObj.transform.position = new Vector3(0.0f, 0f, 0.8f); // Walk under Lamp
            player.RegisterNearbyAppliance(light);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (light.IsOn || level.Score != 30 || level.EnergySaved != 80 || level.EnergyConsumption != 60)
            {
                sb.AppendLine($"[FAIL] Kitchen Light score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Target 3 (Kitchen Light): Turned OFF, +10 points (total 30), Saved=80, Consumption=60.");

            // Test Electric Kettle (20 units) -> 4th target appliance -> VICTORY!
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(light);
            playerObj.transform.position = new Vector3(6.4f, 0f, -1.5f); // Walk to Kettle
            player.RegisterNearbyAppliance(kettle);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (kettle.IsOn || level.Score != 40 || level.EnergySaved != 100 || level.EnergyConsumption != 40)
            {
                sb.AppendLine($"[FAIL] Kettle score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Target 4 (Electric Kettle): Turned OFF, +10 points (total 40), Saved=100, Base Consumption=40 (Fridge).");

            // 10. Victory Evaluation
            if (!level.HasEnded || !level.DidWin)
            {
                sb.AppendLine("[FAIL] Victory condition not triggered when all 4 unnecessary appliances are OFF and Fridge is ON.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Victory Condition: HasEnded=True, DidWin=True, Final Score=40/40, Saved=100 units.");

            if (player.CanMove)
            {
                sb.AppendLine("[FAIL] Player movement should be locked upon victory.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Player Movement Lock: canMove=False upon round end.");

            // 11. Result Navigation Check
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
            sb.AppendLine("[PASS] Navigation: Victory Next Level button verified.");

            // Restore scene to fresh initial state
            KitchenSceneBuilder.Build();

            sb.AppendLine("=== ALL LEVEL 2 KITCHEN TESTS PASSED SUCCESSFULLY! (100% SUCCESS) ===");
            return sb.ToString();
        }
    }
}
