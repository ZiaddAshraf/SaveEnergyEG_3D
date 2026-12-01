using UnityEditor;
using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class CaptureFullBedroomFlow
    {
        public static string StepOverview()
        {
            var lvl = Object.FindAnyObjectByType<BedroomLevel>();
            if (lvl == null) return "BedroomLevel not found";
            lvl.ResetRound();
            var p = Object.FindAnyObjectByType<PlayerController>();
            if (p != null) p.transform.position = new Vector3(0f, 0f, -3.2f);
            return "Overview ready";
        }

        public static string StepComputerPrompt()
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            var cp = GameObject.Find("Computer")?.GetComponent<EnergyAppliance>();
            if (p == null || cp == null) return "Missing player or computer";

            var rb = p.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;

            p.transform.position = new Vector3(cp.transform.position.x, 0f, cp.transform.position.z - 1.1f);
            p.RegisterNearbyAppliance(cp);

            var updateMethod = typeof(PlayerController).GetMethod("UpdateTargetAppliance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod?.Invoke(p, null);

            return $"Computer Prompt ready. Target: {p.CurrentTargetAppliance?.name}, Prompt: {cp.transform.Find("Prompt")?.gameObject.activeSelf}";
        }

        public static string StepTurnOffComputer()
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            if (p == null) return "Missing player";
            p.TryInteract();
            var lvl = Object.FindAnyObjectByType<BedroomLevel>();
            return $"Turned off Computer. Score: {lvl?.Score}, Saved: {lvl?.EnergySaved}";
        }

        public static string StepPhoneChargerPrompt()
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            var ph = GameObject.Find("PhoneCharger")?.GetComponent<EnergyAppliance>();
            if (p == null || ph == null) return "Missing player or phone charger";

            var rb = p.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;

            p.transform.position = new Vector3(ph.transform.position.x, 0f, ph.transform.position.z + 1.0f);
            p.RegisterNearbyAppliance(ph);

            var updateMethod = typeof(PlayerController).GetMethod("UpdateTargetAppliance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod?.Invoke(p, null);

            return $"Phone Charger Prompt ready. Target: {p.CurrentTargetAppliance?.name}, Prompt: {ph.transform.Find("Prompt")?.gameObject.activeSelf}";
        }

        public static string StepTriggerVictory()
        {
            var light = GameObject.Find("BedroomCeilingLight")?.GetComponent<EnergyAppliance>();
            var lamp = GameObject.Find("BedsideLamp")?.GetComponent<EnergyAppliance>();
            var computer = GameObject.Find("Computer")?.GetComponent<EnergyAppliance>();
            var tv = GameObject.Find("Television")?.GetComponent<EnergyAppliance>();
            var charger = GameObject.Find("PhoneCharger")?.GetComponent<EnergyAppliance>();

            if (light != null && light.IsOn) light.Interact();
            if (lamp != null && lamp.IsOn) lamp.Interact();
            if (computer != null && computer.IsOn) computer.Interact();
            if (tv != null && tv.IsOn) tv.Interact();
            if (charger != null && charger.IsOn) charger.Interact();

            var lvl = Object.FindAnyObjectByType<BedroomLevel>();
            return $"Victory ready. HasEnded: {lvl?.HasEnded}, DidWin: {lvl?.DidWin}, Score: {lvl?.Score}";
        }

        public static string StepTriggerGameOver()
        {
            var lvl = Object.FindAnyObjectByType<BedroomLevel>();
            lvl.ResetRound();
            lvl.Finish(false);
            return "GameOver modal displayed.";
        }

        public static string CheckLevelWiring()
        {
            var lvl = Object.FindAnyObjectByType<BedroomLevel>();
            if (lvl == null) return "BedroomLevel is null";
            var so = new SerializedObject(lvl);
            var vp = so.FindProperty("victoryPanel")?.objectReferenceValue;
            var gp = so.FindProperty("gameOverPanel")?.objectReferenceValue;
            var apps = so.FindProperty("appliances");
            return $"vp: {vp?.name}, gp: {gp?.name}, apps count: {apps?.arraySize}";
        }
    }
}
