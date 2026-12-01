using UnityEngine;
using F = SaveEnergyEG.Editor.Diorama3DFactory;

namespace SaveEnergyEG.Editor
{
    public static class ApplianceControlPlacement
    {
        private static readonly Color Plate = ColorOf("EEE9DE");
        private static readonly Color Dark = ColorOf("27383D");
        private static readonly Color On = ColorOf("B9E472");
        private static readonly Color Off = ColorOf("82979A");

        public static void RebuildLaterRooms()
        {
            KitchenSceneBuilder.Build();
            BedroomSceneBuilder.Build();
        }

        public static void RebuildAndBuild()
        {
            RebuildLaterRooms();
            CommandLineBuild.BuildWindows();
        }

        public static void WallSwitch(EnergyAppliance appliance, Vector3 position, float facingY)
        {
            MoveInteraction(appliance, position);
            var control = new GameObject("WallSwitch").transform;
            control.SetParent(appliance.transform, false);
            control.localRotation = Quaternion.Euler(0f, facingY, 0f);
            F.Box(control, "SwitchPlate", Vector3.zero, new Vector3(.32f, .44f, .08f), Material("SwitchPlate", Plate));
            F.Box(control, "SwitchInset", new Vector3(0f, 0f, -.05f), new Vector3(.18f, .28f, .02f), Material("SwitchInset", Dark));
            AddStatePart(appliance, "OnVisual", control.rotation, "RockerOn", new Vector3(0f, .045f, -.075f), new Vector3(.13f, .14f, .06f), On);
            AddStatePart(appliance, "OffVisual", control.rotation, "RockerOff", new Vector3(0f, -.045f, -.075f), new Vector3(.13f, .14f, .06f), Off);
        }

        public static void WallPlug(EnergyAppliance appliance, Vector3 position, float facingY)
        {
            MoveInteraction(appliance, position);
            var control = new GameObject("WallSocket").transform;
            control.SetParent(appliance.transform, false);
            control.localRotation = Quaternion.Euler(0f, facingY, 0f);
            F.Box(control, "SocketPlate", Vector3.zero, new Vector3(.34f, .38f, .08f), Material("SocketPlate", Plate));
            F.Box(control, "SocketOpening", new Vector3(0f, 0f, -.05f), new Vector3(.17f, .18f, .02f), Material("SocketOpening", Dark));
            AddStatePart(appliance, "OnVisual", control.rotation, "PlugInserted", new Vector3(0f, 0f, -.14f), new Vector3(.16f, .14f, .18f), Dark);
            AddStatePart(appliance, "OffVisual", control.rotation, "PlugPulled", new Vector3(.23f, -.17f, -.25f), new Vector3(.16f, .14f, .18f), Dark);
        }

        public static void DeviceButton(EnergyAppliance appliance, Vector3 localPosition)
        {
            var body = appliance.transform;
            F.Box(body, "PowerButtonBezel", localPosition, new Vector3(.15f, .15f, .035f), Material("ButtonBezel", Dark));
            AddDeviceStatePart(appliance, "OnVisual", "PowerButtonOn", localPosition + new Vector3(0f, 0f, -.024f), On);
            AddDeviceStatePart(appliance, "OffVisual", "PowerButtonOff", localPosition + new Vector3(0f, 0f, -.024f), Off);
        }

        private static void MoveInteraction(EnergyAppliance appliance, Vector3 position)
        {
            var root = appliance.transform;
            var original = root.position;
            var on = root.Find("OnVisual");
            var off = root.Find("OffVisual");
            var solid = root.GetComponent<BoxCollider>();
            Transform body = null;
            if (solid != null)
            {
                body = new GameObject("ApplianceBodyCollider").transform;
                body.SetParent(root, false);
                body.position = original;
                var moved = body.gameObject.AddComponent<BoxCollider>();
                moved.center = solid.center;
                moved.size = solid.size;
                Object.DestroyImmediate(solid);
            }
            root.position = position;
            if (body != null) body.position = original;
            if (on != null) on.position = original;
            if (off != null) off.position = original;
            var prompt = root.Find("Prompt");
            var feedback = root.Find("Feedback");
            if (prompt != null) prompt.localPosition = new Vector3(0f, .75f, 0f);
            if (feedback != null) feedback.localPosition = new Vector3(0f, 1.25f, 0f);
            var trigger = root.GetComponent<SphereCollider>();
            if (trigger != null)
            {
                trigger.center = Vector3.zero;
                trigger.radius = 1.4f;
            }
        }

        private static void AddStatePart(EnergyAppliance appliance, string stateName, Quaternion rotation,
            string name, Vector3 localPosition, Vector3 size, Color color)
        {
            var state = appliance.transform.Find(stateName);
            var marker = new GameObject(name + "Control").transform;
            marker.SetParent(state, false);
            marker.position = appliance.transform.position;
            marker.rotation = rotation;
            F.Box(marker, name, localPosition, size, Material(name, color));
        }

        private static void AddDeviceStatePart(EnergyAppliance appliance, string stateName, string name, Vector3 position, Color color)
        {
            var state = appliance.transform.Find(stateName);
            F.Box(state, name, position, new Vector3(.09f, .09f, .025f), Material(name, color));
        }

        private static Material Material(string name, Color color) => name == "SwitchPlate"
            ? F.GetMaterial(name, ColorOf("F8FAFC"), .05f, .55f)
            : F.GetMaterial(name, color, .1f, .35f);
        private static Color ColorOf(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }
    }
}
