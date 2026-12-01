using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class KitchenScreenshotHelper
    {
        public static string MoveTo(string applianceName)
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null) return "Player not found";

            var appObj = GameObject.Find(applianceName);
            if (appObj == null) return $"Appliance {applianceName} not found";

            var app = appObj.GetComponent<EnergyAppliance>();
            if (app == null) return $"EnergyAppliance on {applianceName} not found";

            var rb = player.GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = Vector3.zero;

            Vector3 appPos = appObj.transform.position;
            Vector3 targetPos = new Vector3(appPos.x, 0f, appPos.z);
            if (applianceName == "Microwave" || applianceName == "ElectricKettle")
            {
                targetPos += new Vector3(0f, 0f, 1.0f);
            }
            else if (applianceName == "KitchenLight")
            {
                targetPos += new Vector3(0f, 0f, -0.2f);
            }
            else
            {
                targetPos += new Vector3(0f, 0f, -1.1f);
            }

            player.transform.position = targetPos;
            player.RegisterNearbyAppliance(app);

            var updateMethod = typeof(PlayerController).GetMethod("UpdateTargetAppliance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            updateMethod?.Invoke(player, null);

            return $"Player moved to {applianceName}. Target: {player.CurrentTargetAppliance?.name}, Prompt: {app.transform.Find("Prompt")?.gameObject.activeSelf}";
        }

        public static string Interact()
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null) return "Player not found";
            player.TryInteract();
            return $"Interacted. Current target: {player.CurrentTargetAppliance?.name}";
        }
    }
}
