using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SaveEnergyEG
{
    /// <summary>
    /// Premium cinematic main menu controller inspired by high-end video game presentation.
    /// Manages full-screen composition, vertical navigation, dynamic progress tracking,
    /// smooth selection indicator, atmospheric warm lighting, and audio integration.
    /// </summary>
    public class CinematicMainMenu : MonoBehaviour
    {
        [System.Serializable]
        public class MenuItem
        {
            public string Id;
            public Button Button;
            public RectTransform Rect;
            public TMP_Text Label;
            public TMP_Text SubLabel;
            public Image Backplate;
            public Action OnClick;
        }

        [Header("Menu Items")]
        [SerializeField] private List<MenuItem> items = new List<MenuItem>();
        [SerializeField] private RectTransform selectionIndicator;
        [SerializeField] private Image indicatorImage;

        [Header("Cinematic Environment & Atmosphere")]
        [SerializeField] private RectTransform lightBeam;
        [SerializeField] private RectTransform characterTransform;
        [SerializeField] private Image tvScreenImage;
        [SerializeField] private RectTransform dustMotesContainer;
        [SerializeField] private TMP_Text audioStatusText;
        [SerializeField] private TMP_Text versionText;

        [Header("How To Play Modal")]
        [SerializeField] private GameObject howToPlayPanel;
        [SerializeField] private Button closeHelpButton;

        private int currentIndex = 0;
        private float indicatorTargetY;
        private readonly List<Vector2> basePositions = new List<Vector2>();
        private readonly List<SparkleMote> motes = new List<SparkleMote>();

        private static readonly Color ColorSelected = new Color(1f, 0.99f, 0.97f, 1f);      // Warm Ivory
        private static readonly Color ColorUnselected = new Color(0.68f, 0.65f, 0.60f, 0.9f); // Muted Silver-Ivory
        private static readonly Color ColorGold = new Color(0.83f, 0.69f, 0.35f, 1f);        // Restrained Gold
        private static readonly Color ColorSubtle = new Color(0.52f, 0.49f, 0.44f, 0.8f);     // Subtle Charcoal-Bronze

        private class SparkleMote
        {
            public RectTransform Rect;
            public Image Image;
            public float Speed;
            public float Phase;
            public float BaseX;
            public float MinY;
            public float MaxY;
            public float Alpha;
        }

        private void Awake()
        {
            Time.timeScale = 1f;
        }

        private void Start()
        {
            if (versionText != null)
                versionText.text = "SAVE ENERGY EG  •  v" + Application.version;
            InitializeMenu();
            GameAudio.OnMuteChanged += RefreshAudioText;
            RefreshAudioText(GameAudio.IsMuted);

            if (!Phase9SettingsUI.ReducedMotion)
            {
                StartCoroutine(EntranceAnimation());
            }
        }

        private void OnDestroy()
        {
            GameAudio.OnMuteChanged -= RefreshAudioText;
        }

        public void RegisterItem(string id, Button btn, RectTransform rect, TMP_Text label, TMP_Text sub, Image bp, Action onClick)
        {
            items.Add(new MenuItem
            {
                Id = id,
                Button = btn,
                Rect = rect,
                Label = label,
                SubLabel = sub,
                Backplate = bp,
                OnClick = onClick
            });
        }

        public void SetReferences(RectTransform indicator, RectTransform beam, RectTransform character, Image tv, RectTransform motesRoot, TMP_Text audioTxt, TMP_Text verTxt, GameObject helpPanel, Button closeHelp)
        {
            selectionIndicator = indicator;
            if (indicator != null) indicatorImage = indicator.GetComponent<Image>();
            lightBeam = beam;
            characterTransform = character;
            tvScreenImage = tv;
            dustMotesContainer = motesRoot;
            audioStatusText = audioTxt;
            versionText = verTxt;
            howToPlayPanel = helpPanel;
            closeHelpButton = closeHelp;
        }

        public void InitializeMenu()
        {
            basePositions.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                int index = i;
                var item = items[i];
                if (item.Rect != null) basePositions.Add(item.Rect.anchoredPosition);
                else basePositions.Add(Vector2.zero);

                if (item.Button != null)
                {
                    // Keyboard movement is handled once in HandleNavigationInput.
                    // Unity's automatic move events must not advance this menu as well.
                    var navigation = item.Button.navigation;
                    navigation.mode = Navigation.Mode.None;
                    item.Button.navigation = navigation;
                    item.Button.onClick.RemoveAllListeners();
                    item.Button.onClick.AddListener(() =>
                    {
                        GameAudio.PlayUiClick();
                        item.OnClick?.Invoke();
                    });

                    // Add EventTrigger for hover/selection
                    var trigger = item.Button.gameObject.GetComponent<EventTrigger>();
                    if (trigger == null) trigger = item.Button.gameObject.AddComponent<EventTrigger>();
                    trigger.triggers.Clear();

                    var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                    enterEntry.callback.AddListener((_) => SetSelectedIndex(index, playSound: true));
                    trigger.triggers.Add(enterEntry);

                    var selectEntry = new EventTrigger.Entry { eventID = EventTriggerType.Select };
                    selectEntry.callback.AddListener((_) => SetSelectedIndex(index, playSound: true));
                    trigger.triggers.Add(selectEntry);
                }
            }

            if (EventSystem.current != null && EventSystem.current.TryGetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(out var inputModule))
                inputModule.deselectOnBackgroundClick = false;
            int defaultIndex = GetItemIndex("Play");
            if (defaultIndex < 0) defaultIndex = 0;
            SetSelectedIndex(defaultIndex, playSound: false);

            if (dustMotesContainer != null && !Phase9SettingsUI.ReducedMotion)
            {
                SpawnDustMotes();
            }
        }

        private int GetItemIndex(string id)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        public void SetSelectedIndex(int index, bool playSound = true)
        {
            if (index < 0 || index >= items.Count) return;
            if (index != currentIndex && playSound)
            {
                GameAudio.PlayUiClick();
            }

            currentIndex = index;
            if (items[currentIndex].Rect != null && selectionIndicator != null)
            {
                indicatorTargetY = items[currentIndex].Rect.anchoredPosition.y;
            }

            // Focus button in EventSystem
            if (EventSystem.current != null && items[currentIndex].Button != null)
            {
                if (EventSystem.current.currentSelectedGameObject != items[currentIndex].Button.gameObject)
                {
                    EventSystem.current.SetSelectedGameObject(items[currentIndex].Button.gameObject);
                }
            }

            UpdateItemVisuals(Phase9SettingsUI.ReducedMotion);
        }

        private void UpdateItemVisuals(bool instant)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                bool isSelected = (i == currentIndex);

                if (item.Label != null)
                {
                    item.Label.color = isSelected ? ColorSelected : ColorUnselected;
                    item.Label.fontSize = isSelected ? 26 : 24;
                }

                if (item.SubLabel != null)
                {
                    item.SubLabel.color = isSelected ? ColorGold : ColorSubtle;
                }

                if (item.Backplate != null)
                {
                    item.Backplate.color = isSelected ? new Color(1f, 1f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0f);
                }

                if (item.Rect != null && i < basePositions.Count)
                {
                    float targetX = basePositions[i].x + (isSelected ? 16f : 0f);
                    if (instant)
                    {
                        item.Rect.anchoredPosition = new Vector2(targetX, basePositions[i].y);
                    }
                }
            }

            if (selectionIndicator != null && instant)
            {
                var p = selectionIndicator.anchoredPosition;
                p.y = indicatorTargetY;
                selectionIndicator.anchoredPosition = p;
            }
        }

        private void Update()
        {
            HandleNavigationInput();

            if (!Phase9SettingsUI.ReducedMotion)
            {
                AnimateSelectionIndicator();
                AnimateEnvironmentalAtmosphere();
                AnimateDustMotes();
            }
        }

        private void HandleNavigationInput()
        {
            if (howToPlayPanel != null && howToPlayPanel.activeSelf)
            {
                var kbH = Keyboard.current;
                if (kbH != null && kbH.escapeKey.wasPressedThisFrame)
                {
                    CloseHowToPlay();
                }
                return;
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                if ((kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) && items.Count > 0)
                {
                    SetSelectedIndex((currentIndex + items.Count - 1) % items.Count);
                }
                else if ((kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) && items.Count > 0)
                {
                    SetSelectedIndex((currentIndex + 1) % items.Count);
                }
                else if (kb.eKey.wasPressedThisFrame)
                {
                    if (currentIndex >= 0 && currentIndex < items.Count)
                    {
                        GameAudio.PlayUiClick();
                        items[currentIndex].OnClick?.Invoke();
                    }
                }
                else if (kb.mKey.wasPressedThisFrame)
                {
                    GameAudio.ToggleMute();
                }
                else if (kb.escapeKey.wasPressedThisFrame)
                {
                    OpenSettings();
                }
            }
        }

        private void AnimateSelectionIndicator()
        {
            if (selectionIndicator != null)
            {
                var curPos = selectionIndicator.anchoredPosition;
                float newY = Mathf.Lerp(curPos.y, indicatorTargetY, Time.unscaledDeltaTime * 14f);
                selectionIndicator.anchoredPosition = new Vector2(curPos.x, newY);
            }

            // Smooth X position lerp for items
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Rect != null && i < basePositions.Count)
                {
                    bool isSelected = (i == currentIndex);
                    float targetX = basePositions[i].x + (isSelected ? 16f : 0f);
                    var p = items[i].Rect.anchoredPosition;
                    p.x = Mathf.Lerp(p.x, targetX, Time.unscaledDeltaTime * 12f);
                    items[i].Rect.anchoredPosition = p;
                }
            }
        }

        private void AnimateEnvironmentalAtmosphere()
        {
            float t = Time.unscaledTime;

            // Volumetric light beam gentle breathing
            if (lightBeam != null)
            {
                float beamScale = 1.0f + Mathf.Sin(t * 1.4f) * 0.035f;
                lightBeam.localScale = new Vector3(beamScale, beamScale, 1f);
            }

            // Character gentle idle breathing
            if (characterTransform != null)
            {
                float charY = Mathf.Sin(t * 2.2f) * 2.5f;
                characterTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 1.8f) * 1.2f);
            }

            // TV screen subtle glow flicker
            if (tvScreenImage != null)
            {
                float flicker = 0.94f + Mathf.PerlinNoise(t * 3.5f, 0f) * 0.12f;
                tvScreenImage.color = new Color(0.35f * flicker, 0.65f * flicker, 0.85f * flicker, 0.85f);
            }
        }

        private void SpawnDustMotes()
        {
            motes.Clear();
            var glowSprite = Resources.Load<Sprite>("Glow_Soft");
            if (glowSprite == null) glowSprite = AssetDatabaseLoadSprite("Assets/Sprites/Glow_Soft.png");

            for (int i = 0; i < 14; i++)
            {
                var moteObj = new GameObject("Mote" + i, typeof(RectTransform), typeof(Image));
                moteObj.transform.SetParent(dustMotesContainer, false);
                var rt = moteObj.GetComponent<RectTransform>();
                float size = UnityEngine.Random.Range(4f, 10f);
                rt.sizeDelta = new Vector2(size, size);

                var img = moteObj.GetComponent<Image>();
                img.raycastTarget = false;
                if (glowSprite != null) img.sprite = glowSprite;
                img.color = new Color(1f, 0.92f, 0.65f, 0f);

                float baseX = UnityEngine.Random.Range(-180f, 220f);
                float minY = -220f;
                float maxY = 220f;
                float curY = UnityEngine.Random.Range(minY, maxY);
                rt.anchoredPosition = new Vector2(baseX, curY);

                motes.Add(new SparkleMote
                {
                    Rect = rt,
                    Image = img,
                    Speed = UnityEngine.Random.Range(12f, 28f),
                    Phase = UnityEngine.Random.Range(0f, 6.28f),
                    BaseX = baseX,
                    MinY = minY,
                    MaxY = maxY,
                    Alpha = UnityEngine.Random.Range(0.25f, 0.65f)
                });
            }
        }

        private void AnimateDustMotes()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            for (int i = 0; i < motes.Count; i++)
            {
                var m = motes[i];
                if (m.Rect == null || m.Image == null) continue;

                var pos = m.Rect.anchoredPosition;
                pos.y += m.Speed * dt;
                pos.x = m.BaseX + Mathf.Sin(t * 1.2f + m.Phase) * 16f;

                if (pos.y > m.MaxY) pos.y = m.MinY;
                m.Rect.anchoredPosition = pos;

                // Alpha wave (fades near boundaries)
                float normY = Mathf.InverseLerp(m.MinY, m.MaxY, pos.y);
                float boundaryFade = Mathf.Sin(normY * Mathf.PI);
                float alpha = m.Alpha * boundaryFade * (0.7f + 0.3f * Mathf.Sin(t * 2f + m.Phase));
                m.Image.color = new Color(1f, 0.92f, 0.70f, alpha);
            }
        }

        private IEnumerator EntranceAnimation()
        {
            var cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            float elapsed = 0f;
            float duration = 0.5f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }
            cg.alpha = 1f;
        }

        private void RefreshAudioText(bool muted)
        {
            if (audioStatusText != null)
            {
                audioStatusText.text = muted ? "[M] AUDIO: MUTED" : "[M] AUDIO: ON";
                audioStatusText.color = muted ? new Color(0.85f, 0.45f, 0.4f, 0.85f) : new Color(0.83f, 0.69f, 0.35f, 0.9f);
            }
        }

        // Action Handlers
        public void ActionPlayCampaign()
        {
            Time.timeScale = 1f;
            Phase9Progress.Select(0, 0);
            SceneManager.LoadScene("Level1_LivingRoom");
        }

        public void ActionSelectRoom()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("LevelSelection");
        }

        public void ActionSettings()
        {
            OpenSettings();
        }

        public void ActionHowToPlay()
        {
            OpenHowToPlay();
        }

        public void ActionExit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void OpenSettings()
        {
            var canvas = GameObject.Find("Save Energy EG UI");
            if (canvas != null)
            {
                Phase9SettingsUI.Open(canvas);
            }
        }

        public void OpenHowToPlay()
        {
            if (howToPlayPanel != null)
            {
                howToPlayPanel.SetActive(true);
                if (closeHelpButton != null && EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(closeHelpButton.gameObject);
                }
            }
        }

        public void CloseHowToPlay()
        {
            if (howToPlayPanel != null)
            {
                howToPlayPanel.SetActive(false);
                if (currentIndex >= 0 && currentIndex < items.Count && items[currentIndex].Button != null)
                {
                    if (EventSystem.current != null)
                        EventSystem.current.SetSelectedGameObject(items[currentIndex].Button.gameObject);
                }
            }
        }

        private static Sprite AssetDatabaseLoadSprite(string path)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
#else
            return null;
#endif
        }
    }
}
