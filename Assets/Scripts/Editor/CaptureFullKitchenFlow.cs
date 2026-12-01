using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class CaptureFullKitchenFlow
    {
        public static string StepOverview()
        {
            var lvl = Object.FindAnyObjectByType<KitchenLevel>();
            if (lvl == null) return "KitchenLevel not found";
            lvl.ResetRound();
            var p = Object.FindAnyObjectByType<PlayerController>();
            if (p != null) p.transform.position = new Vector3(0f, 0f, -3.2f);
            return "Overview ready";
        }

        public static string StepMicrowavePrompt()
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            var mw = GameObject.Find("Microwave")?.GetComponent<EnergyAppliance>();
            if (p == null || mw == null) return "Missing player or microwave";

            var rb = p.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;

            p.transform.position = new Vector3(mw.transform.position.x, 0f, mw.transform.position.z + 1.0f);
            p.RegisterNearbyAppliance(mw);

            var updateMethod = typeof(PlayerController).GetMethod("UpdateTargetAppliance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod?.Invoke(p, null);

            return $"Microwave Prompt ready. Target: {p.CurrentTargetAppliance?.name}, Prompt: {mw.transform.Find("Prompt")?.gameObject.activeSelf}";
        }

        public static string StepTurnOffMicrowave()
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            if (p == null) return "Missing player";
            p.TryInteract();
            var lvl = Object.FindAnyObjectByType<KitchenLevel>();
            return $"Turned off Microwave. Score: {lvl?.Score}, Saved: {lvl?.EnergySaved}";
        }

        public static string StepFridgeWarning()
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            var fridge = GameObject.Find("Refrigerator")?.GetComponent<EnergyAppliance>();
            if (p == null || fridge == null) return "Missing player or fridge";

            var rb = p.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;

            p.transform.position = new Vector3(fridge.transform.position.x, 0f, fridge.transform.position.z - 1.1f);
            p.RegisterNearbyAppliance(fridge);

            var updateMethod = typeof(PlayerController).GetMethod("UpdateTargetAppliance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod?.Invoke(p, null);

            p.TryInteract();
            var lvl = Object.FindAnyObjectByType<KitchenLevel>();
            return $"Fridge switched off. Score: {lvl?.Score}, Warning banner: {GameObject.Find("WarningBanner")?.activeSelf}";
        }

        public static string StepRestoreFridgeAndWin()
        {
            var fridge = GameObject.Find("Refrigerator")?.GetComponent<EnergyAppliance>();
            if (fridge != null && !fridge.IsOn) fridge.Interact();

            var mw = GameObject.Find("Microwave")?.GetComponent<EnergyAppliance>();
            var oven = GameObject.Find("Oven")?.GetComponent<EnergyAppliance>();
            var light = GameObject.Find("KitchenLight")?.GetComponent<EnergyAppliance>();
            var kettle = GameObject.Find("ElectricKettle")?.GetComponent<EnergyAppliance>();

            if (mw != null && mw.IsOn) mw.Interact();
            if (oven != null && oven.IsOn) oven.Interact();
            if (light != null && light.IsOn) light.Interact();
            if (kettle != null && kettle.IsOn) kettle.Interact();

            var lvl = Object.FindAnyObjectByType<KitchenLevel>();
            return $"Victory ready. HasEnded: {lvl?.HasEnded}, DidWin: {lvl?.DidWin}, Score: {lvl?.Score}";
        }
    }
}
