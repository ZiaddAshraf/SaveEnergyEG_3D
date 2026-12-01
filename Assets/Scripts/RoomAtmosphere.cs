using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SaveEnergyEG
{
    /// <summary>
    /// Manages 3D dynamic room lighting, floor appliance halos, 3D target highlight ring,
    /// 3D eco sparkle bursts, walking dust puffs, camera micro-shake, and the HUD eco meter bar.
    /// </summary>
    public class RoomAtmosphere : MonoBehaviour
    {
        public static RoomAtmosphere Current { get; private set; }

        private class ApplianceHalo
        {
            public EnergyAppliance Appliance;
            public SpriteRenderer Renderer;
            public Color BaseColor;
            public float BaseScale;
            public float CurrentAlpha;
        }

        private readonly List<ApplianceHalo> halos = new List<ApplianceHalo>();
        private Light sceneDirectionalLight;
        private float baseDirectionalIntensity = 1.2f;
        private Color baseAmbientColor = new Color(0.28f, 0.34f, 0.38f, 1f);
        private SpriteRenderer targetRing;
        private PlayerController player;
        private IEnergyLevel activeLevel;
        private Camera mainCam;
        private Vector3 camBasePos;
        private float shakeTimer;
        private float shakeMagnitude;
        private Image consumptionBarFill;
        private int initialMaxConsumption = 100;

        private static Sprite glowSprite;
        private static Sprite ringSprite;
        private static Sprite sparkleSprite;
        private static Sprite shadowSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryAttachToActiveLevel();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryAttachToActiveLevel();
        }

        public static void TryAttachToActiveLevel()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "Level1_LivingRoom" &&
                scene.name != "Level2_Kitchen" &&
                scene.name != "Level3_Bedroom")
            {
                return;
            }

            if (FindAnyObjectByType<RoomAtmosphere>() != null) return;

            var host = new GameObject("RoomAtmosphere");
            host.AddComponent<RoomAtmosphere>();
        }

        public static Sprite GetShadowSprite()
        {
            EnsureSprites();
            return shadowSprite;
        }

        private void Awake()
        {
            if (Current != null && Current != this)
            {
                Destroy(gameObject);
                return;
            }
            Current = this;
            EnsureSprites();
        }

        private void Start()
        {
            SetupReferences();
            SetupSceneLighting();
            SetupTargetRing();
            SetupApplianceHalos();
            SetupConsumptionMeterBar();
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (mainCam != null) mainCam.transform.position = camBasePos;
        }

        private void SetupReferences()
        {
            mainCam = Camera.main;
            if (mainCam != null) camBasePos = mainCam.transform.position;
            player = FindAnyObjectByType<PlayerController>();

            var mbs = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            foreach (var mb in mbs)
            {
                if (mb is IEnergyLevel el)
                {
                    activeLevel = el;
                    break;
                }
            }

            var allApps = FindObjectsByType<EnergyAppliance>(FindObjectsInactive.Exclude);
            initialMaxConsumption = 0;
            foreach (var app in allApps)
            {
                if (app != null) initialMaxConsumption += app.EnergyUnits;
            }
            if (initialMaxConsumption <= 0) initialMaxConsumption = 100;
        }

        private void SetupSceneLighting()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (l.type == LightType.Directional)
                {
                    sceneDirectionalLight = l;
                    baseDirectionalIntensity = Mathf.Max(0.8f, l.intensity);
                    break;
                }
            }
            baseAmbientColor = RenderSettings.ambientLight;
        }

        private void SetupTargetRing()
        {
            var go = new GameObject("TargetHighlightRing");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            targetRing = go.AddComponent<SpriteRenderer>();
            targetRing.sprite = ringSprite;
            targetRing.color = new Color(0.725f, 0.894f, 0.447f, 0.95f); // #B9E472
            go.SetActive(false);
        }

        private void SetupApplianceHalos()
        {
            halos.Clear();
            var apps = FindObjectsByType<EnergyAppliance>(FindObjectsInactive.Exclude);
            foreach (var app in apps)
            {
                if (app == null) continue;
                var haloObj = new GameObject("LightHalo");
                haloObj.transform.SetParent(app.transform, false);
                haloObj.transform.position = new Vector3(app.transform.position.x, 0.03f, app.transform.position.z);
                haloObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                var sr = haloObj.AddComponent<SpriteRenderer>();
                sr.sprite = glowSprite;

                string n = app.ApplianceName.ToLowerInvariant();
                Color col = new Color(1f, 0.90f, 0.45f, 0.45f);
                float scale = 2.4f;

                if (n.Contains("light") || n.Contains("lamp"))
                {
                    col = new Color(1f, 0.92f, 0.50f, 0.52f);
                    scale = 3.4f;
                }
                else if (n.Contains("tv") || n.Contains("television") || n.Contains("computer"))
                {
                    col = new Color(0.45f, 0.85f, 1f, 0.42f);
                    scale = 2.6f;
                }
                else if (n.Contains("oven"))
                {
                    col = new Color(1f, 0.58f, 0.25f, 0.48f);
                    scale = 2.5f;
                }
                else if (n.Contains("air") || n.Contains("fan") || n.Contains("kettle"))
                {
                    col = new Color(0.55f, 0.95f, 0.88f, 0.34f);
                    scale = 2.3f;
                }
                else if (n.Contains("fridge") || n.Contains("refrigerator"))
                {
                    col = new Color(0.45f, 0.95f, 0.65f, 0.28f);
                    scale = 2.3f;
                }
                else if (n.Contains("charger") || n.Contains("microwave"))
                {
                    col = new Color(0.50f, 0.95f, 0.55f, 0.36f);
                    scale = 2.0f;
                }

                haloObj.transform.localScale = new Vector3(scale, scale, 1f);
                sr.color = app.IsOn ? col : new Color(col.r, col.g, col.b, 0f);

                halos.Add(new ApplianceHalo
                {
                    Appliance = app,
                    Renderer = sr,
                    BaseColor = col,
                    BaseScale = scale,
                    CurrentAlpha = app.IsOn ? col.a : 0f
                });
            }
        }

        private void SetupConsumptionMeterBar()
        {
            var canvas = GameObject.Find("Save Energy EG UI");
            if (canvas == null) return;

            Transform hud = null;
            foreach (var name in new[] { "LivingRoomGameplay/TopHUD", "KitchenGameplay/TopHUD", "BedroomGameplay/TopHUD" })
            {
                hud = canvas.transform.Find(name);
                if (hud != null) break;
            }
            if (hud == null) return;

            var card = hud.Find("ConsumptionCard");
            if (card == null || card.Find("EcoMeterBg") != null) return;

            var bgGo = new GameObject("EcoMeterBg", typeof(RectTransform), typeof(Image));
            var bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.SetParent(card, false);
            bgRect.anchorMin = new Vector2(0.1f, 0f);
            bgRect.anchorMax = new Vector2(0.9f, 0f);
            bgRect.pivot = new Vector2(0.5f, 0f);
            bgRect.anchoredPosition = new Vector2(0f, 4f);
            bgRect.sizeDelta = new Vector2(0f, 4f);
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.color = new Color(0.04f, 0.11f, 0.14f, 0.9f);
            bgImg.raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.SetParent(bgRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            consumptionBarFill = fillGo.GetComponent<Image>();
            consumptionBarFill.type = Image.Type.Filled;
            consumptionBarFill.fillMethod = Image.FillMethod.Horizontal;
            consumptionBarFill.fillOrigin = 0;
            consumptionBarFill.color = new Color(0.96f, 0.78f, 0.47f, 1f);
            consumptionBarFill.raycastTarget = false;
        }

        private void Update()
        {
            UpdateHalosAndAmbient();
            UpdateTargetRing();
            UpdateCameraShake();
            UpdateConsumptionMeter();
        }

        private void UpdateHalosAndAmbient()
        {
            int activeEnergy = 0;
            int lightUnitsActive = 0;
            int lightUnitsTotal = 0;

            float pulse = Phase9SettingsUI.ReducedMotion ? 1f : 1f + 0.05f * Mathf.Sin(Time.time * 3.5f);

            for (int i = 0; i < halos.Count; i++)
            {
                var h = halos[i];
                if (h.Appliance == null || h.Renderer == null) continue;

                bool on = h.Appliance.IsOn;
                if (on) activeEnergy += h.Appliance.EnergyUnits;

                string n = h.Appliance.ApplianceName.ToLowerInvariant();
                if (n.Contains("light") || n.Contains("lamp"))
                {
                    lightUnitsTotal += h.Appliance.EnergyUnits;
                    if (on) lightUnitsActive += h.Appliance.EnergyUnits;
                }

                float targetAlpha = on ? h.BaseColor.a : 0f;
                h.CurrentAlpha = Mathf.MoveTowards(h.CurrentAlpha, targetAlpha, Time.unscaledDeltaTime * 3.5f);
                h.Renderer.color = new Color(h.BaseColor.r, h.BaseColor.g, h.BaseColor.b, h.CurrentAlpha);
                float s = h.BaseScale * (on ? pulse : 0.85f);
                h.Renderer.transform.localScale = new Vector3(s, s, 1f);
            }

            float offRatio = lightUnitsTotal > 0
                ? 1f - ((float)lightUnitsActive / lightUnitsTotal)
                : 1f - Mathf.Clamp01((float)activeEnergy / Mathf.Max(1, initialMaxConsumption));
            float energyRatio = 1f - Mathf.Clamp01((float)activeEnergy / Mathf.Max(1, initialMaxConsumption));
            float dimFactor = Mathf.Clamp01(1f - (offRatio * 0.36f + energyRatio * 0.16f));

            if (sceneDirectionalLight != null)
            {
                float targetIntensity = baseDirectionalIntensity * Mathf.Lerp(0.52f, 1.0f, dimFactor);
                sceneDirectionalLight.intensity = Mathf.MoveTowards(sceneDirectionalLight.intensity, targetIntensity, Time.deltaTime * 2.5f);
            }

            Color cozyDark = new Color(0.14f, 0.21f, 0.27f, 1f);
            Color targetAmb = Color.Lerp(cozyDark, baseAmbientColor, dimFactor);
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, targetAmb, Time.deltaTime * 2.5f);
        }

        private void UpdateTargetRing()
        {
            if (targetRing == null) return;

            var target = player != null ? player.CurrentTargetAppliance : null;
            var mission = Phase9MissionRuntime.Current;
            bool show = target != null && player != null && player.CanMove &&
                (mission != null ? !mission.HasEnded : activeLevel == null || !activeLevel.HasEnded);

            if (targetRing.gameObject.activeSelf != show)
                targetRing.gameObject.SetActive(show);

            if (show)
            {
                targetRing.transform.position = new Vector3(target.transform.position.x, 0.045f, target.transform.position.z);
                targetRing.transform.Rotate(0f, 0f, -45f * Time.deltaTime, Space.Self);
                float s = 1.55f + 0.08f * Mathf.Sin(Time.time * 6f);
                targetRing.transform.localScale = new Vector3(s, s, 1f);
            }
        }

        private void UpdateCameraShake()
        {
            if (mainCam == null) return;

            Vector3 targetCamPos = camBasePos;
            if (player != null && !Phase9SettingsUI.ReducedMotion)
            {
                Vector3 p = player.transform.position;
                float followX = Mathf.Clamp(p.x * 0.16f, -1.2f, 1.2f);
                float followZ = Mathf.Clamp(p.z * 0.14f, -0.8f, 0.8f);
                targetCamPos += new Vector3(followX, 0f, followZ);
            }

            Vector3 smoothedPos = Vector3.Lerp(mainCam.transform.position, targetCamPos, Time.unscaledDeltaTime * 6f);

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                float damper = Mathf.Clamp01(shakeTimer / 0.16f);
                Vector2 offset = Random.insideUnitCircle * (shakeMagnitude * damper);
                mainCam.transform.position = smoothedPos + mainCam.transform.right * offset.x + mainCam.transform.up * offset.y;
            }
            else
            {
                mainCam.transform.position = smoothedPos;
            }
        }

        private void UpdateConsumptionMeter()
        {
            if (consumptionBarFill == null) return;

            int activeEnergy = 0;
            for (int i = 0; i < halos.Count; i++)
            {
                var app = halos[i].Appliance;
                if (app != null && app.IsOn) activeEnergy += app.EnergyUnits;
            }

            float ratio = Mathf.Clamp01((float)activeEnergy / Mathf.Max(1, initialMaxConsumption));
            consumptionBarFill.fillAmount = Mathf.MoveTowards(consumptionBarFill.fillAmount, ratio, Time.unscaledDeltaTime * 3.0f);
            Color lime = new Color(0.725f, 0.894f, 0.447f, 1f);
            Color amber = new Color(0.96f, 0.65f, 0.35f, 1f);
            consumptionBarFill.color = Color.Lerp(lime, amber, ratio);
        }

        public void TriggerApplianceFeedback(Vector3 worldPos, bool ecoSave, bool shake)
        {
            if (Phase9SettingsUI.ReducedMotion) return;
            if (!Application.isPlaying) return;
            SpawnBurst(worldPos, ecoSave);
            if (shake) ShakeCamera(0.18f, 0.09f);
        }

        public void ShakeCamera(float duration, float magnitude)
        {
            shakeTimer = duration;
            shakeMagnitude = magnitude;
        }

        public void SpawnBurst(Vector3 worldPos, bool ecoSave)
        {
            if (!Application.isPlaying) return;
            EnsureSprites();
            int count = ecoSave ? 10 : 8;
            for (int i = 0; i < count; i++)
            {
                float angle = (i * (360f / count) + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Random.Range(0.7f, 1.4f), Mathf.Sin(angle)) * Random.Range(1.0f, 2.1f);

                Color col = ecoSave
                    ? (i % 2 == 0 ? new Color(0.725f, 0.894f, 0.447f, 1f) : new Color(0.22f, 0.94f, 0.49f, 1f))
                    : (i % 2 == 0 ? new Color(1f, 0.42f, 0.35f, 1f) : new Color(1f, 0.72f, 0.28f, 1f));

                StartCoroutine(AnimateParticle(worldPos, dir, col, ecoSave ? 0.55f : 0.45f, Random.Range(0.30f, 0.48f)));
            }
        }

        public void SpawnStepDust(Vector3 feetPos)
        {
            if (!Application.isPlaying) return;
            EnsureSprites();
            Vector3 dir = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.25f, 0.5f), Random.Range(-0.25f, 0.25f));
            StartCoroutine(AnimateDust(new Vector3(feetPos.x, 0.10f, feetPos.z), dir));
        }

        public void SpawnDashDust(Vector3 feetPos, Vector2 travelDir)
        {
            if (!Application.isPlaying) return;
            EnsureSprites();
            Vector2 n = travelDir.normalized;
            Vector3 kick = new Vector3(-n.x * Random.Range(0.6f, 1.2f) + Random.Range(-0.2f, 0.2f), Random.Range(0.3f, 0.65f), -n.y * Random.Range(0.6f, 1.2f) + Random.Range(-0.2f, 0.2f));
            StartCoroutine(AnimateDust(new Vector3(feetPos.x, 0.10f, feetPos.z), kick, true));
        }

        private IEnumerator AnimateParticle(Vector3 startPos, Vector3 velocity, Color color, float duration, float startScale)
        {
            var go = new GameObject("EcoSparkle");
            go.transform.position = startPos;
            go.transform.localScale = new Vector3(startScale, startScale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sparkleSprite;
            sr.color = color;

            float elapsed = 0f;
            float spin = Random.Range(-220f, 220f);
            float roll = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / duration;
                go.transform.position = startPos + velocity * (t * (1f - 0.35f * t));
                roll += spin * Time.unscaledDeltaTime;
                if (mainCam != null)
                    go.transform.rotation = mainCam.transform.rotation * Quaternion.Euler(0f, 0f, roll);
                float s = Mathf.Lerp(startScale, 0.05f, t);
                go.transform.localScale = new Vector3(s, s, 1f);
                sr.color = new Color(color.r, color.g, color.b, 1f - t * t);
                yield return null;
            }
            Destroy(go);
        }

        private IEnumerator AnimateDust(Vector3 startPos, Vector3 velocity, bool isDash = false)
        {
            var go = new GameObject(isDash ? "DashDust" : "StepDust");
            go.transform.position = startPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = glowSprite;
            sr.color = isDash ? new Color(1f, 0.95f, 0.85f, 0.45f) : new Color(0.95f, 0.92f, 0.85f, 0.28f);

            float elapsed = 0f;
            float duration = isDash ? 0.38f : 0.28f;
            float initialScale = isDash ? 0.30f : 0.18f;
            float finalScale = isDash ? 0.68f : 0.35f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                go.transform.position = startPos + velocity * (t * (1f - 0.4f * t));
                if (mainCam != null) go.transform.rotation = mainCam.transform.rotation;
                float s = Mathf.Lerp(initialScale, finalScale, t);
                go.transform.localScale = new Vector3(s, s * 0.75f, 1f);
                float a = (1f - t) * (isDash ? 0.45f : 0.28f);
                sr.color = new Color(1f, 0.95f, 0.85f, a);
                yield return null;
            }
            Destroy(go);
        }

        private static void EnsureSprites()
        {
            if (glowSprite == null) glowSprite = CreateRadialGlowSprite();
            if (ringSprite == null) ringSprite = CreateDashedRingSprite();
            if (sparkleSprite == null) sparkleSprite = CreateSparkleSprite();
            if (shadowSprite == null) shadowSprite = CreateShadowSprite();
        }

        private static Sprite CreateRadialGlowSprite()
        {
            int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - 31.5f) / 30f;
                    float dy = (y - 31.5f) / 30f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite CreateDashedRingSprite()
        {
            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 63.5f;
                    float dy = y - 63.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    bool dash = Mathf.Sin(angle * 8f) > -0.15f;
                    float a = 0f;
                    if (dash && dist >= 49f && dist <= 58f)
                        a = Mathf.Clamp01((1f - Mathf.Abs(dist - 53.5f) / 4.8f) * 1.4f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateSparkleSprite()
        {
            int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - 15.5f) / 14f;
                    float dy = Mathf.Abs(y - 15.5f) / 14f;
                    float d = Mathf.Pow(dx, 0.55f) + Mathf.Pow(dy, 0.55f);
                    float a = d <= 1f ? Mathf.Clamp01((1f - d) * 2.2f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }

        private static Sprite CreateShadowSprite()
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 28f;
                    float dy = (y - 31.5f) / 28f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(0.05f, 0.08f, 0.10f, a * a * 0.45f));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
