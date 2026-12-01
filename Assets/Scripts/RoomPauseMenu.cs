using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SaveEnergyEG
{
    /// <summary>
    /// Adds Pause (ESC) overlay and Sound toggle (M) to all three gameplay scenes.
    /// Safely restores Time.timeScale on scene transitions.
    /// </summary>
    public class RoomPauseMenu : MonoBehaviour
    {
        private GameObject pauseOverlay;
        private Button resumeButton;
        private GameObject previousSelection;
        private IEnergyLevel activeLevel;
        private PlayerController player;
        private MenuNavigation nav;
        private bool isPaused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryAttach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Time.timeScale = 1f;
            TryAttach();
        }

        public static void TryAttach()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "Level1_LivingRoom" &&
                scene.name != "Level2_Kitchen" &&
                scene.name != "Level3_Bedroom")
            {
                return;
            }

            if (FindAnyObjectByType<RoomPauseMenu>() != null) return;

            var host = new GameObject("RoomPauseController");
            host.AddComponent<RoomPauseMenu>();
        }

        private void Start()
        {
            Time.timeScale = 1f;
            player = FindAnyObjectByType<PlayerController>();
            nav = FindAnyObjectByType<MenuNavigation>();

            var mbs = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            foreach (var mb in mbs)
            {
                if (mb is IEnergyLevel el)
                {
                    activeLevel = el;
                    break;
                }
            }

            BuildUi();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame)
            {
                GameAudio.ToggleMute();
            }

            var pad = Gamepad.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) ||
                (pad != null && pad.startButton.wasPressedThisFrame))
            {
                if (Phase9SettingsUI.CloseIfOpen()) return;
                if ((activeLevel != null && activeLevel.HasEnded) || (Phase9MissionRuntime.Current != null && Phase9MissionRuntime.Current.HasEnded)) return;
                SetPaused(!isPaused);
            }
        }

        public void SetPaused(bool pause)
        {
            if (pause == isPaused) return;
            if (pause && ((activeLevel != null && activeLevel.HasEnded) || (Phase9MissionRuntime.Current != null && Phase9MissionRuntime.Current.HasEnded))) return;
            isPaused = pause;
            Time.timeScale = pause ? 0f : 1f;

            if (player != null)
            {
                bool roundEnded = (activeLevel != null && activeLevel.HasEnded) || (Phase9MissionRuntime.Current != null && Phase9MissionRuntime.Current.HasEnded);
                player.SetCanMove(!pause && !roundEnded);
            }

            if (pauseOverlay == null) return;
            var events = EventSystem.current;
            if (pause && events != null) previousSelection = events.currentSelectedGameObject;
            var missionUi = pauseOverlay.transform.parent.Find("Phase9GameUI");
            if (missionUi != null) missionUi.gameObject.SetActive(!pause);
            pauseOverlay.SetActive(pause);
            if (events != null) events.SetSelectedGameObject(pause ? resumeButton.gameObject : previousSelection);
        }

        private void BuildUi()
        {
            var canvas = GameObject.Find("Save Energy EG UI");
            if (canvas == null) return;

            Transform parent = canvas.transform;
            TMP_FontAsset font = null;
            Sprite rounded = null;
            foreach (var txt in canvas.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (txt.font != null) { font = txt.font; break; }
            }
            foreach (var img in canvas.GetComponentsInChildren<Image>(true))
            {
                if (img.sprite != null && img.sprite.name.Contains("Rounded")) { rounded = img.sprite; break; }
            }

            // Full-screen pause overlay. Escape and M remain available from the keyboard.
            pauseOverlay = new GameObject("PauseOverlay", typeof(RectTransform), typeof(Image));
            var ovRect = pauseOverlay.GetComponent<RectTransform>();
            ovRect.SetParent(parent, false);
            ovRect.anchorMin = Vector2.zero;
            ovRect.anchorMax = Vector2.one;
            ovRect.sizeDelta = Vector2.zero;
            ovRect.SetAsLastSibling();
            var ovImg = pauseOverlay.GetComponent<Image>();
            ovImg.color = new Color(0.02f, 0.07f, 0.09f, 0.88f);
            ovImg.raycastTarget = true;

            var cardGo = new GameObject("PauseCard", typeof(RectTransform), typeof(Image));
            var cardRect = cardGo.GetComponent<RectTransform>();
            cardRect.SetParent(ovRect, false);
            cardRect.sizeDelta = new Vector2(460f, 430f);
            var cardImg = cardGo.GetComponent<Image>();
            if (rounded != null) { cardImg.sprite = rounded; cardImg.type = Image.Type.Sliced; }
            cardImg.color = Hex("14343A");

            CreateLabel(cardRect, "Eyebrow", "GAME PAUSED", 0f, 165f, 380f, 26f, 15f, Hex("B9E472"), font);
            CreateLabel(cardRect, "Title", "Take a Breather.", 0f, 124f, 380f, 44f, 34f, Hex("F6F3E9"), font);

            resumeButton = CreateButton(cardRect, "ResumeBtn", "RESUME", 0f, 46f, 320f, 52f, Hex("B9E472"), Hex("10272C"), 18, font, rounded);
            resumeButton.onClick.AddListener(() => SetPaused(false));

            var restartBtn = CreateButton(cardRect, "RestartBtn", "RESTART ROOM", 0f, -18f, 320f, 48f, Hex("1C464E"), Hex("F6F3E9"), 16, font, rounded);
            restartBtn.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });

            var settingsBtn = CreateButton(cardRect, "SettingsBtn", "SETTINGS", 0f, -78f, 320f, 48f, Hex("1C464E"), Hex("B9E472"), 16, font, rounded);
            settingsBtn.onClick.AddListener(() => Phase9SettingsUI.Open(canvas));

            var levelsBtn = CreateButton(cardRect, "LevelsBtn", "LEVEL SELECTION", -82f, -146f, 152f, 46f, Hex("0A1D22"), Hex("A9BDB7"), 14, font, rounded);
            levelsBtn.onClick.AddListener(() => LoadTarget("LevelSelection"));

            var menuBtn = CreateButton(cardRect, "MainMenuBtn", "MAIN MENU", 82f, -146f, 152f, 46f, Hex("0A1D22"), Hex("A9BDB7"), 14, font, rounded);
            menuBtn.onClick.AddListener(() => LoadTarget("MainMenu"));

            pauseOverlay.SetActive(false);
        }

        private void LoadTarget(string sceneName)
        {
            Time.timeScale = 1f;
            if (nav != null) nav.LoadScene(sceneName);
            else SceneManager.LoadScene(sceneName);
        }

        private static TMP_Text CreateLabel(Transform parent, string name, string text, float x, float y, float w, float h, float size, Color color, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, float x, float y, float w, float h, Color bg, Color fg, float fontSize, TMP_FontAsset font, Sprite rounded)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
            img.color = bg;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            CreateLabel(rect, "Label", label, 0f, 0f, w - 10f, h - 4f, fontSize, fg, font);
            return btn;
        }

        private static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var col);
            col.a = alpha;
            return col;
        }
    }
}
