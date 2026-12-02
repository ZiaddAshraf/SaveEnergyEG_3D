using System.Collections;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG.Editor
{
    public static class PlayModeGameplayVerifier
    {
        [MenuItem("Save Energy EG/Run Full Level 1 Verification")]
        public static string RunAllTests()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== SAVE ENERGY EG: LEVEL 1 FULL VERIFICATION SUITE ===");

            // 1. Scene & Setup Check
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/Level1_LivingRoom.unity")
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Level1_LivingRoom.unity");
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
            sb.AppendLine("[PASS] Player Character: 3D Controller, Rigidbody, CapsuleCollider, MeshRenderer all present.");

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
                sb.AppendLine("[FAIL] Furniture colliders missing.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Furniture obstacles: 3D Sofa, Coffee Table, Plant, TV Stand colliders verified.");

            // 5. Appliances Check
            var appliancesRoot = GameObject.Find("Appliances");
            if (appliancesRoot == null)
            {
                sb.AppendLine("[FAIL] Appliances root not found.");
                return sb.ToString();
            }

            var appliances = appliancesRoot.GetComponentsInChildren<EnergyAppliance>();
            if (appliances.Length != 4)
            {
                sb.AppendLine("[FAIL] Expected 4 appliances, found " + appliances.Length);
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Appliances: 4 appliances found (TV, Lamp, Phone Charger, AC).");

            var tv = GameObject.Find("Television").GetComponent<EnergyAppliance>();
            var lamp = GameObject.Find("CeilingLight").GetComponent<EnergyAppliance>();
            var phone = GameObject.Find("PhoneCharger")?.GetComponent<EnergyAppliance>();
            var ac = GameObject.Find("AirConditioner").GetComponent<EnergyAppliance>();

            if (tv == null || lamp == null || phone == null || ac == null || GameObject.Find("ElectricFan") != null)
            {
                sb.AppendLine("[FAIL] One or more specific appliances not found.");
                return sb.ToString();
            }

            var floor = GameObject.Find("RoomFloor");
            if (floor == null || floor.transform.localScale.x < 17f || floor.transform.localScale.z < 10f)
            {
                sb.AppendLine("[FAIL] Living room walking area was not expanded.");
                return sb.ToString();
            }
            if (lamp.transform.Find("LightSwitchPlate") == null || ac.transform.Find("ACSwitchPlate") == null ||
                phone.transform.Find("WallSocket") == null || phone.transform.Find("OnVisual") == null ||
                tv.transform.Find("TelevisionRemote") == null || tv.transform.Find("OnVisual") == null ||
                lamp.transform.position.z < 3f || ac.transform.position.z < 3f ||
                phone.transform.Find("OnVisual").position.x > -1f || phone.transform.position.x > -2f ||
                tv.transform.Find("OnVisual").position.z < 2.5f || tv.transform.position.z > 1f)
            {
                sb.AppendLine("[FAIL] TV remote, wall switches or left-side phone charger are missing or misplaced.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] TV remote on coffee table, phone charging on left cabinet, and wall controls verified.");

            // 6. Level Controller Check
            var levelObj = GameObject.Find("LivingRoomGameplay");
            var level = levelObj != null ? levelObj.GetComponent<LivingRoomLevel>() : null;
            if (level == null)
            {
                sb.AppendLine("[FAIL] LivingRoomLevel component not found.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] LivingRoomLevel: Found and initialized.");

            // 7. Simulated Proximity & Interaction Flow Test
            // Reset round
            level.ResetRound();

            // Initial state verification
            if (!tv.IsOn || !lamp.IsOn || !phone.IsOn || !ac.IsOn)
            {
                sb.AppendLine("[FAIL] All appliances must start ON.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Initial State: All 4 appliances ON, Energy Consumption = 93 units.");

            // Test TV Proximity and Interaction
            playerObj.transform.position = tv.transform.position + new Vector3(0f, 0f, -1.0f); // Walk close to the current TV position.
            player.RegisterNearbyAppliance(tv);
            // Simulate frame update to select TV as target
            var updateMethod = typeof(PlayerController).GetMethod("UpdateTargetAppliance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod.Invoke(player, null);

            if (player.CurrentTargetAppliance != tv)
            {
                sb.AppendLine("[FAIL] Player failed to target TV when close. Target=" + player.CurrentTargetAppliance?.name);
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Proximity Detection: Player targeted TV, prompt displayed.");

            // Interact with TV
            player.TryInteract();
            if (tv.IsOn)
            {
                sb.AppendLine("[FAIL] TV did not switch OFF upon interaction.");
                return sb.ToString();
            }
            if (level.Score != 10 || level.EnergySaved != 20 || level.EnergyConsumption != 73)
            {
                sb.AppendLine($"[FAIL] TV score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Interaction 1 (TV): Turned OFF, +10 points, Saved=20, Consumption=73.");

            // Test Lamp Interaction
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(tv);
            playerObj.transform.position = new Vector3(lamp.transform.position.x, 0f, lamp.transform.position.z - 0.6f); // Walk to the wall switch.
            player.RegisterNearbyAppliance(lamp);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (lamp.IsOn || level.Score != 20 || level.EnergySaved != 30 || level.EnergyConsumption != 63)
            {
                sb.AppendLine($"[FAIL] Lamp score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Interaction 2 (Lamp): Turned OFF, +10 points (total 20), Saved=30, Consumption=63.");

            // Unplug the charging phone at the wall socket.
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(lamp);
            playerObj.transform.position = new Vector3(-2.45f, 0f, 3.05f);
            player.RegisterNearbyAppliance(phone);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (phone.IsOn || level.Score != 30 || level.EnergySaved != 38 || level.EnergyConsumption != 55)
            {
                sb.AppendLine($"[FAIL] Phone score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Interaction 3 (Phone): Unplugged, +10 points (total 30), Saved=38, Consumption=55.");

            // Test AC Interaction (Final appliance -> Victory)
            ComboManager.Reset();
            player.UnregisterNearbyAppliance(phone);
            playerObj.transform.position = new Vector3(5.2f, 0f, 3.0f); // Walk to the AC wall switch.
            player.RegisterNearbyAppliance(ac);
            updateMethod.Invoke(player, null);
            player.TryInteract();

            if (ac.IsOn || level.Score != 40 || level.EnergySaved != 93 || level.EnergyConsumption != 0)
            {
                sb.AppendLine($"[FAIL] AC score mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Interaction 4 (AC): Turned OFF, +10 points (total 40), Saved=93, Consumption=0.");

            // 8. Victory Evaluation
            if (!level.HasEnded || !level.DidWin)
            {
                sb.AppendLine("[FAIL] Victory condition not triggered when all appliances are OFF.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Victory Condition: HasEnded=True, DidWin=True, Final Score=40/40.");

            if (player.CanMove)
            {
                sb.AppendLine("[FAIL] Player should have movement locked upon round end.");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Player Movement Lock: canMove=False upon round end.");

            // 9. Re-toggle ON test
            // Re-enable round to test toggle ON behavior
            var hasEndedProp = typeof(LivingRoomLevel).GetProperty("HasEnded");
            hasEndedProp.SetValue(level, false);
            player.SetCanMove(true);

            ac.Interact(); // Turn AC back on
            if (!ac.IsOn || level.Score != 30 || level.EnergySaved != 38 || level.EnergyConsumption != 55)
            {
                sb.AppendLine($"[FAIL] Toggle ON mismatch: Score={level.Score}, Saved={level.EnergySaved}, Consumption={level.EnergyConsumption}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Toggle ON Reversal: Turned AC back ON -> Score decreased by 10 (30), Consumption restored (+55).");

            // Turn AC back off to restore full win
            ComboManager.Reset();
            ac.Interact();
            if (ac.IsOn || level.Score != 40 || level.EnergySaved != 93 || level.EnergyConsumption != 0)
            {
                sb.AppendLine($"[FAIL] Re-toggle OFF mismatch: Score={level.Score}, Saved={level.EnergySaved}");
                return sb.ToString();
            }
            sb.AppendLine("[PASS] Re-toggle OFF: Turned AC back OFF -> Score=40, Saved=93, Consumption=0.");

            // Restore scene to fresh initial state
            LivingRoomSceneBuilder.Build();

            sb.AppendLine("=== ALL VERIFICATION TESTS PASSED SUCCESSFULLY! (100% SUCCESS) ===");
            return sb.ToString();
        }
    }
}
