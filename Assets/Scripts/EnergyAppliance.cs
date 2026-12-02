using System.Collections;
using TMPro;
using UnityEngine;

namespace SaveEnergyEG
{
    // 3D World-space interactable electrical appliance.
    [RequireComponent(typeof(Collider))]
    public class EnergyAppliance : MonoBehaviour
    {
        [Header("Appliance Data")]
        [SerializeField] private string applianceName = "Appliance";
        [SerializeField, Min(1)] private int energyUnits = 20;
        [SerializeField] private bool startsOn = true;

        [Header("3D Visual Elements")]
        [SerializeField] private GameObject onVisual;
        [SerializeField] private GameObject offVisual;
        [SerializeField] private Transform rotatingPart;
        [SerializeField] private Vector3 rotationAxis = Vector3.forward;
        [SerializeField] private float rotationSpeed = 360f;
        [SerializeField] private Light[] applianceLights;

        [Header("Interaction & Prompt")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private GameObject feedbackRoot;
        [SerializeField] private TMP_Text feedbackText;

        private IEnergyLevel level;
        private Coroutine feedbackRoutine;
        private Coroutine bounceRoutine;
        private Vector3 feedbackInitialPos;
        private Vector3 onBaseScale = Vector3.one;
        private Vector3 offBaseScale = Vector3.one;
        private bool baseScalesCaptured;
        private bool useGamepadPrompt;

        public bool IsOn { get; private set; }
        public int EnergyUnits => energyUnits;
        public string ApplianceName => applianceName;

        public void Initialize(IEnergyLevel owner)
        {
            level = owner;
            IsOn = startsOn;

            if (!baseScalesCaptured)
            {
                if (onVisual != null) onBaseScale = onVisual.transform.localScale;
                if (offVisual != null) offBaseScale = offVisual.transform.localScale;
                baseScalesCaptured = true;
            }

            if (applianceLights == null || applianceLights.Length == 0)
            {
                applianceLights = GetComponentsInChildren<Light>(true);
            }

            ApplyVisualState();

            if (promptRoot != null) promptRoot.SetActive(false);
            if (feedbackRoot != null)
            {
                feedbackInitialPos = feedbackRoot.transform.localPosition;
                feedbackRoot.SetActive(false);
            }

            UpdatePromptLabel();
        }

        public void Initialize(LivingRoomLevel owner) => Initialize((IEnergyLevel)owner);

        private void ApplyVisualState()
        {
            if (onVisual != null) onVisual.SetActive(IsOn);
            if (offVisual != null) offVisual.SetActive(!IsOn);
            if (applianceLights != null)
            {
                foreach (var l in applianceLights)
                {
                    if (l != null) l.enabled = IsOn;
                }
            }
        }

        private void Update()
        {
            if (IsOn && level != null && !level.HasEnded && rotatingPart != null)
            {
                rotatingPart.Rotate(rotationAxis, rotationSpeed * Time.deltaTime, Space.Self);
            }
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Quaternion billboard = cam.transform.rotation;
            if (promptRoot != null && promptRoot.activeSelf)
                promptRoot.transform.rotation = billboard;
            if (feedbackRoot != null && feedbackRoot.activeSelf)
                feedbackRoot.transform.rotation = billboard;
        }

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.RegisterNearbyAppliance(this);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.UnregisterNearbyAppliance(this);
            }
        }

        private void EnsureLevelReference()
        {
            if (level == null)
            {
                var mbs = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
                foreach (var mb in mbs)
                {
                    if (mb is IEnergyLevel el)
                    {
                        level = el;
                        break;
                    }
                }
            }
        }

        public void SetPromptVisible(bool visible)
        {
            if (promptRoot != null)
            {
                if (Phase9MissionRuntime.Current != null)
                {
                    promptRoot.SetActive(false);
                    return;
                }
                EnsureLevelReference();
                promptRoot.SetActive(visible && level != null && !level.HasEnded);
                if (visible) UpdatePromptLabel();
            }
        }

        private void UpdatePromptLabel()
        {
            if (promptText != null)
            {
                string button = useGamepadPrompt ? "[A]" : "[E]";
                promptText.text = button + (IsOn ? " Turn Off" : " Turn On");
            }
        }

        public void SetPromptDevice(bool gamepad)
        {
            if (useGamepadPrompt == gamepad) return;
            useGamepadPrompt = gamepad;
            UpdatePromptLabel();
        }

        public void Interact()
        {
            EnsureLevelReference();
            if (level == null || level.HasEnded) return;

            if (IsOn)
            {
                level.TrySwitchOff(this);
            }
            else
            {
                level.TrySwitchOn(this);
            }
        }

        public void SwitchOff() => Interact();

        public void ShowSwitchedOff(string message = null, Color32? color = null, bool isMistake = false)
        {
            IsOn = false;
            ApplyVisualState();
            UpdatePromptLabel();

            bool isPenalty = isMistake || (message != null && message.Contains("PENALTY"));
            if (isPenalty) GameAudio.PlayPenalty();
            else GameAudio.PlaySwitchOff();

            if (RoomAtmosphere.Current != null)
                RoomAtmosphere.Current.TriggerApplianceFeedback(transform.position + Vector3.up * 0.6f, !isPenalty, isPenalty);

            TriggerBounce();

            string text = message ?? "+10  NICE SAVE!";
            Color32 col = color ?? new Color32(20, 140, 80, 255);
            ShowFloatingFeedback(text, col);
        }

        public void ShowSwitchedOn(string message = null, Color32? color = null, bool isMistake = false)
        {
            IsOn = true;
            ApplyVisualState();
            UpdatePromptLabel();

            bool isRestored = message != null && message.Contains("RESTORED");
            if (isMistake) GameAudio.PlayPenalty();
            else if (isRestored) GameAudio.PlaySwitchOff();
            else GameAudio.PlaySwitchOn();

            if (RoomAtmosphere.Current != null)
                RoomAtmosphere.Current.TriggerApplianceFeedback(transform.position + Vector3.up * 0.6f, isRestored && !isMistake, isMistake || !isRestored);

            TriggerBounce();

            string text = message ?? ("TURNED ON / -" + energyUnits + " units");
            Color32 col = color ?? new Color32(210, 80, 40, 255);
            ShowFloatingFeedback(text, col);
        }

        private void TriggerBounce()
        {
            if (Phase9SettingsUI.ReducedMotion) return;
            if (!Application.isPlaying || !isActiveAndEnabled || !gameObject.activeInHierarchy) return;
            Transform target = (IsOn ? onVisual : offVisual)?.transform;
            if (target == null) return;
            Vector3 baseScale = IsOn ? onBaseScale : offBaseScale;
            if (bounceRoutine != null) StopCoroutine(bounceRoutine);
            bounceRoutine = StartCoroutine(BounceRoutine(target, baseScale));
        }

        private IEnumerator BounceRoutine(Transform target, Vector3 baseScale)
        {
            float elapsed = 0f;
            const float duration = 0.18f;
            while (elapsed < duration && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = 1f + 0.14f * Mathf.Sin((elapsed / duration) * Mathf.PI);
                target.localScale = baseScale * s;
                yield return null;
            }
            if (target != null) target.localScale = baseScale;
            bounceRoutine = null;
        }

        private void ShowFloatingFeedback(string message, Color color)
        {
            if (feedbackRoot != null) feedbackRoot.SetActive(false);
        }

        private IEnumerator FeedbackAnimation(string message, Color color)
        {
            Vector3 startPos = feedbackInitialPos + new Vector3(0f, -0.35f, 0f);
            feedbackRoot.SetActive(true);
            feedbackRoot.transform.localPosition = startPos;
            feedbackRoot.transform.localScale = Vector3.one;

            Color crispColor = new Color(0.05f, 0.07f, 0.09f, 1f);

            if (feedbackText != null)
            {
                feedbackText.text = message;
                feedbackText.color = crispColor;
                feedbackText.outlineWidth = 0.25f;
                feedbackText.outlineColor = new Color32(255, 255, 255, 240);
            }

            var cg = feedbackRoot.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
            float elapsed = 0f;
            float duration = 1.15f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = elapsed / duration;

                float spring = 1f + 0.35f * Mathf.Sin(progress * Mathf.PI * 1.5f) * (1f - progress);
                feedbackRoot.transform.localScale = Phase9SettingsUI.ReducedMotion ? Vector3.one : new Vector3(spring, spring, 1f);

                if (cg != null)
                {
                    cg.alpha = 1f - (progress * progress);
                }
                else if (feedbackText != null)
                {
                    var c = crispColor;
                    c.a = 1f - progress;
                    feedbackText.color = c;
                }

                feedbackRoot.transform.localPosition = startPos +
                    (Phase9SettingsUI.ReducedMotion ? Vector3.zero : new Vector3(0, progress * 0.25f, 0));
                yield return null;
            }

            feedbackRoot.SetActive(false);
            feedbackRoot.transform.localPosition = feedbackInitialPos;
            feedbackRoot.transform.localScale = Vector3.one;
            feedbackRoutine = null;
        }

        private void OnDisable()
        {
            if (feedbackRoutine != null)
            {
                StopCoroutine(feedbackRoutine);
                feedbackRoutine = null;
            }
            if (bounceRoutine != null)
            {
                StopCoroutine(bounceRoutine);
                bounceRoutine = null;
            }
            if (baseScalesCaptured)
            {
                if (onVisual != null) onVisual.transform.localScale = onBaseScale;
                if (offVisual != null) offVisual.transform.localScale = offBaseScale;
            }
        }
    }
}
