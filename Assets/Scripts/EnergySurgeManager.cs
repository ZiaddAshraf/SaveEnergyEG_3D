using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG
{
    /// <summary>
    /// Spawns a high-tension mid-round Voltage Surge emergency on a random active appliance in 3D.
    /// The player must rush to defuse (switch off) the surging device within 8 seconds for a +20 bonus,
    /// or suffer an electrical overload penalty (-15 points).
    /// </summary>
    public class EnergySurgeManager : MonoBehaviour
    {
        public static EnergySurgeManager Current { get; private set; }

        private const float DefusalWindow = 8.0f;
        private IEnergyLevel activeLevel;
        private EnergyAppliance surgingAppliance;
        private GameObject surgeBadgeObj;
        private TMP_Text countdownText;
        private float surgeDeadline;
        private bool hasTriggeredSurgeThisRound;
        private bool isSurgeActive;
        private float roundStartTime;
        private float triggerDelay;

        public bool IsSurgeActive => isSurgeActive;
        public EnergyAppliance SurgingAppliance => surgingAppliance;

        public static void TryAttach()
        {
            // Retired: random surge countdowns interrupt the untimed missions.
        }

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Destroy(gameObject);
                return;
            }
            Current = this;
        }

        private void Start()
        {
            ResetSurgeState();
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public void ResetSurgeState()
        {
            EndSurgeVisuals();
            hasTriggeredSurgeThisRound = false;
            isSurgeActive = false;
            surgingAppliance = null;
            roundStartTime = Time.time;
            triggerDelay = Random.Range(7.0f, 13.0f);

            var mbs = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            foreach (var mb in mbs)
            {
                if (mb is IEnergyLevel el)
                {
                    activeLevel = el;
                    break;
                }
            }
        }

        private void Update()
        {
            if (activeLevel == null || activeLevel.HasEnded)
            {
                if (isSurgeActive) EndSurgeVisuals();
                return;
            }

            if (!hasTriggeredSurgeThisRound && !isSurgeActive)
            {
                if (Time.time - roundStartTime >= triggerDelay && activeLevel.RemainingSeconds > 12.0f)
                {
                    TryTriggerSurge();
                }
            }

            if (isSurgeActive)
            {
                UpdateActiveSurge();
            }
        }

        private void TryTriggerSurge()
        {
            var apps = FindObjectsByType<EnergyAppliance>(FindObjectsInactive.Exclude);
            var candidates = new List<EnergyAppliance>();

            foreach (var app in apps)
            {
                if (app != null && app.IsOn && !app.ApplianceName.ToLower().Contains("refrigerator"))
                {
                    candidates.Add(app);
                }
            }

            if (candidates.Count == 0) return;

            hasTriggeredSurgeThisRound = true;
            surgingAppliance = candidates[Random.Range(0, candidates.Count)];
            isSurgeActive = true;
            surgeDeadline = Time.time + DefusalWindow;

            CreateSurgeVisuals(surgingAppliance);
            GameAudio.PlaySurgeAlarm();

            if (RoomAtmosphere.Current != null)
            {
                RoomAtmosphere.Current.ShakeCamera(0.2f, 0.12f);
                RoomAtmosphere.Current.SpawnBurst(surgingAppliance.transform.position + Vector3.up * 0.8f, false);
            }

            Debug.LogWarning($"[Save Energy EG] VOLTAGE SURGE detected on {surgingAppliance.ApplianceName}! 8 seconds to defuse!");
        }

        private void CreateSurgeVisuals(EnergyAppliance target)
        {
            if (surgeBadgeObj != null) Destroy(surgeBadgeObj);

            surgeBadgeObj = new GameObject("SurgeWarningBadge");
            surgeBadgeObj.transform.SetParent(target.transform, false);
            surgeBadgeObj.transform.localPosition = new Vector3(0f, 1.95f, 0f);

            var beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "SurgeBeacon";
            var col = beacon.GetComponent<Collider>();
            if (col != null) Destroy(col);
            beacon.transform.SetParent(surgeBadgeObj.transform, false);
            beacon.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            Color warnCol = new Color(1f, 0.28f, 0.18f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", warnCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", warnCol);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", warnCol * 2.2f);
            }
            beacon.GetComponent<Renderer>().sharedMaterial = mat;

            var textGo = new GameObject("Countdown");
            textGo.transform.SetParent(surgeBadgeObj.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);

            countdownText = textGo.AddComponent<TextMeshPro>();
            countdownText.fontSize = 4.2f;
            countdownText.fontStyle = FontStyles.Bold;
            countdownText.alignment = TextAlignmentOptions.Center;
            countdownText.color = new Color32(254, 240, 138, 255);
            countdownText.text = "[!] SURGE! 8s";
            countdownText.rectTransform.sizeDelta = new Vector2(3.6f, 0.8f);
        }

        private void UpdateActiveSurge()
        {
            if (surgingAppliance == null || !surgingAppliance.IsOn)
            {
                OnSurgeDefused();
                return;
            }

            float remaining = surgeDeadline - Time.time;
            if (remaining <= 0f)
            {
                OnSurgeOverload();
                return;
            }

            if (surgeBadgeObj != null)
            {
                if (Camera.main != null)
                    surgeBadgeObj.transform.rotation = Camera.main.transform.rotation;

                float pulse = 1f + 0.18f * Mathf.Sin(Time.time * 16f);
                surgeBadgeObj.transform.localScale = new Vector3(pulse, pulse, pulse);

                if (countdownText != null)
                {
                    countdownText.text = $"[!] SURGE: {remaining:0.0}s";
                }

                if (Random.value < 0.25f && RoomAtmosphere.Current != null)
                {
                    RoomAtmosphere.Current.SpawnStepDust(surgingAppliance.transform.position + new Vector3(Random.Range(-0.4f, 0.4f), 0.7f, Random.Range(-0.4f, 0.4f)));
                }
            }
        }

        private void OnSurgeDefused()
        {
            isSurgeActive = false;
            EndSurgeVisuals();

            GameAudio.PlaySurgeDefused();
            if (RoomAtmosphere.Current != null)
            {
                RoomAtmosphere.Current.ShakeCamera(0.15f, 0.1f);
                RoomAtmosphere.Current.SpawnBurst((surgingAppliance != null ? surgingAppliance.transform.position : transform.position) + Vector3.up * 0.8f, true);
            }

            if (activeLevel is LivingRoomLevel lr) lr.AddScore(20);
            else if (activeLevel is KitchenLevel kl) kl.AddScore(20);
            else if (activeLevel is BedroomLevel bl) bl.AddScore(20);

            Debug.Log("[Save Energy EG] SURGE DEFUSED! +20 Bonus Points awarded!");
        }

        private void OnSurgeOverload()
        {
            isSurgeActive = false;
            EndSurgeVisuals();

            GameAudio.PlayPenalty();
            if (RoomAtmosphere.Current != null)
            {
                RoomAtmosphere.Current.ShakeCamera(0.45f, 0.28f);
                RoomAtmosphere.Current.SpawnBurst((surgingAppliance != null ? surgingAppliance.transform.position : transform.position) + Vector3.up * 0.8f, false);
            }

            if (activeLevel is LivingRoomLevel lr) lr.AddScore(-15);
            else if (activeLevel is KitchenLevel kl) kl.AddScore(-15);
            else if (activeLevel is BedroomLevel bl) bl.AddScore(-15);

            Debug.LogWarning("[Save Energy EG] ELECTRICAL OVERLOAD! -15 Points penalty!");
        }

        private void EndSurgeVisuals()
        {
            if (surgeBadgeObj != null)
            {
                Destroy(surgeBadgeObj);
                surgeBadgeObj = null;
            }
        }
    }
}
