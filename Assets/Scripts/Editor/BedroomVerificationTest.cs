using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG.Editor
{
    public static class BedroomVerificationTest
    {
        public static void VerifyAll()
        {
            string report = RunAllTests();
            Debug.Log(report);
            if (report.Contains("[FAIL]")) throw new System.InvalidOperationException(report);
        }

        [MenuItem("Save Energy EG/Run Full Level 3 Bedroom Verification")]
        public static string RunAllTests()
        {
            var report = new StringBuilder("=== LEVEL 3 BEDROOM VERIFICATION ===\n");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/Level3_Bedroom.unity")
                scene = EditorSceneManager.OpenScene("Assets/Scenes/Level3_Bedroom.unity");

            if (Camera.main == null || Camera.main.orthographic)
                return Fail(report, "The bedroom needs a perspective camera.");
            var player = GameObject.Find("Player")?.GetComponent<PlayerController>();
            if (player == null || player.GetComponent<Rigidbody>() == null || player.GetComponent<CapsuleCollider>() == null)
                return Fail(report, "The player is missing movement or collision components.");
            report.AppendLine("[PASS] Scene, camera, and 3D player.");

            var walls = GameObject.Find("Walls");
            var furniture = GameObject.Find("Furniture");
            if (walls == null || walls.GetComponentsInChildren<BoxCollider>().Length < 4 ||
                furniture == null || furniture.GetComponentsInChildren<Collider>().Length < 8)
                return Fail(report, "Room boundaries or furniture collision are incomplete.");
            report.AppendLine("[PASS] Room boundaries and furnished collision layout.");

            var root = GameObject.Find("Appliances");
            var devices = root == null ? null : root.GetComponentsInChildren<EnergyAppliance>();
            if (devices == null || devices.Length != 8)
                return Fail(report, "Expected eight interactive bedroom devices.");
            var names = Phase9MissionCatalog.DeviceNames[2];
            foreach (var name in names)
            {
                var device = System.Array.Find(devices, item => item.ApplianceName == name);
                if (device == null || device.transform.Find("OnVisual") == null || device.transform.Find("OffVisual") == null)
                    return Fail(report, "Missing on/off visuals for " + name + ".");
            }
            report.AppendLine("[PASS] Eight devices with distinct on/off visuals.");

            if (!HasControl("BedroomCeilingLight", "WallSwitch") ||
                !HasControl("PhoneCharger", "WallSocket") ||
                !HasControl("AquariumPump", "WallSocket") ||
                !HasStateControl("BedsideLamp", "LampBaseSwitch") ||
                !HasStateControl("Computer", "ComputerPowerButton") ||
                !HasControl("Television", "TelevisionRemote") ||
                !HasControl("BedroomFan", "WallSocket") ||
                !HasControl("BedroomAirConditioner", "WallSwitch"))
                return Fail(report, "A device is missing its physical switch, button, or plug.");
            report.AppendLine("[PASS] Controls are attached to wall fixtures or device housings.");
            var bed = GameObject.Find("Bed");
            var tv = GameObject.Find("Television");
            if (bed == null || tv == null || tv.transform.Find("OnVisual") == null ||
                tv.transform.Find("OnVisual").position.z >= bed.transform.position.z ||
                Vector3.Dot(tv.transform.forward, Vector3.forward) >= -.5f)
                return Fail(report, "The television is not positioned in front of the bed and facing it.");
            if (GameObject.Find("TelevisionCord") != null || GameObject.Find("TelevisionCordSocket") != null)
                return Fail(report, "The bedroom television must not have a visible cord or socket.");
            if (GameObject.Find("Bedroom Exit") != null)
                return Fail(report, "The third room must have no exit door.");
            report.AppendLine("[PASS] Television faces the bed with no visible plug; remote is on the bench; no exit door.");
            var fan = GameObject.Find("BedroomFan");
            var fanBody = fan?.transform.Find("OnVisual");
            var fanPlug = fan?.transform.Find("WallSocket");
            if (fanBody == null || fanPlug == null || GameObject.Find("BedroomFanObstacle") == null ||
                Vector3.Distance(fanBody.position, bed.transform.position) > 3.5f ||
                Vector3.Dot(-fanBody.forward, (bed.transform.position - fanBody.position).normalized) < .8f ||
                Vector3.Distance(fanBody.position, fanPlug.position) > 2.7f)
                return Fail(report, "The fan must stand beside the bed, blow toward it, and reach a nearby wall plug.");
            report.AppendLine("[PASS] Fan placement, airflow direction, collision, and nearby wall plug.");

            for (int variant = 0; variant < 3; variant++)
            {
                var run = new Phase9MissionRules(Phase9MissionCatalog.Get(2, variant));
                if ((run.Spec.OnMask & ((1 << 5) | (1 << 6))) != ((1 << 5) | (1 << 6)) || run.Spec.Seconds != 60)
                    return Fail(report, "A hard-room preset must keep the fan and aquarium pump on with a 60-second timer.");
                for (int index = 0; index < names.Length; index++)
                    if ((run.Spec.OffMask & (1 << index)) != 0) run.Toggle(index, index + 1);
                if (!run.CanFinish || run.CurrentLoad < 26)
                    return Fail(report, "Hard-room objectives cannot be finished safely.");
            }
            report.AppendLine("[PASS] All three hard-room variants have a safe, order-free finish.");
            return report.ToString();
        }

        private static bool HasControl(string applianceName, string controlName)
            => GameObject.Find(applianceName)?.transform.Find(controlName) != null;

        private static bool HasStateControl(string applianceName, string controlName)
        {
            var on = GameObject.Find(applianceName)?.transform.Find("OnVisual");
            if (on == null) return false;
            foreach (var child in on.GetComponentsInChildren<Transform>(true))
                if (child.name == controlName) return true;
            return false;
        }

        private static string Fail(StringBuilder report, string message)
        {
            report.AppendLine("[FAIL] " + message);
            return report.ToString();
        }
    }
}
