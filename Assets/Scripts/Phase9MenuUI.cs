using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG
{
    [DefaultExecutionOrder(1200)]
    public sealed class Phase9MenuUI : MonoBehaviour
    {
        private Transform content;
        private GameObject canvas;
        private TMP_FontAsset font;
        private Sprite rounded;
        private int currentPreviewRoom;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        private static void Attach()
        {
            string name = SceneManager.GetActiveScene().name;
            if (name != "MainMenu" && name != "LevelSelection") return;
            if (FindAnyObjectByType<Phase9MenuUI>() != null) return;
            new GameObject("Phase9MenuUI").AddComponent<Phase9MenuUI>();
        }

        private void Start()
        {
            canvas = GameObject.Find("Save Energy EG UI");
            if (canvas == null) return;
            content = canvas.transform.Find("Content");
            if (content == null) return;
            foreach (var text in canvas.GetComponentsInChildren<TextMeshProUGUI>(true)) if (text.font != null) { font = text.font; break; }
            foreach (var image in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true)) if (image.sprite != null && image.sprite.name.Contains("Rounded")) { rounded = image.sprite; break; }
            if (SceneManager.GetActiveScene().name == "MainMenu") BuildMainMenu();
            else BuildLevelSelection();
            Debug.Log("[Phase9] Updated " + SceneManager.GetActiveScene().name + " interface");
        }

        private void BuildMainMenu()
        {
            var cinematic = canvas.GetComponentInChildren<CinematicMainMenu>(true);
            if (cinematic != null)
            {
                return;
            }

            Color ink = ColorOf("10262B"), cream = ColorOf("F4F1E8"), sage = ColorOf("96D1AE"), muted = ColorOf("BED0CA");
            Hide(canvas.transform.Find("Background/LeftAccent"));
            Hide(canvas.transform.Find("Background/AmbientGlowLeft"));
            Hide(content.Find("KickerPill"));
            Hide(content.Find("TitleAccent"));
            Hide(content.Find("HeroRule"));
            Hide(content.Find("ProgressRow"));
            Hide(content.Find("Footer"));
            Hide(content.Find("FooterRight"));
            Hide(content.Find("Edition"));
            Hide(content.Find("RoomFeature/KeyHints"));
            Hide(content.Find("RoomFeature/HeroMessage"));

            Tint(canvas.transform.Find("Background"), ink);
            Tint(content.Find("BrandBadge"), sage);
            Tint(content.Find("BrandBadge/BrandMark"), ink);
            Tint(content.Find("RoomFeature"), ColorOf("193A3E"));
            Tint(content.Find("RoomFeature/TopStripe"), sage);
            Tint(content.Find("RoomFeature/HeroTag"), sage);
            Tint(content.Find("AudioToggle/Label"), sage);
            Tint(content.Find("HeaderLine"), ColorOf("34565A"));

            var title = content.Find("Title") as RectTransform;
            if (title != null)
            {
                title.anchoredPosition = new Vector2(-370, 174);
                title.sizeDelta = new Vector2(690, 172);
                var label = title.GetComponent<TMP_Text>();
                label.text = "SAVE ENERGY\nAT HOME";
                label.fontSize = 70;
                label.color = cream;
                label.alignment = TextAlignmentOptions.MidlineLeft;
            }
            var subtitle = content.Find("Subtitle") as RectTransform;
            if (subtitle != null)
            {
                subtitle.anchoredPosition = new Vector2(-370, 32);
                subtitle.sizeDelta = new Vector2(690, 72);
                var label = subtitle.GetComponent<TMP_Text>();
                label.text = "Make safe energy choices in three rooms.\nStart the campaign or choose any room.";
                label.fontSize = 23;
                label.color = muted;
            }
            int cleared = 0;
            for (int i = 0; i < 3; i++) if (Phase9Progress.IsCleared(i, 0)) cleared++;
            var summary = content.Find("CampaignSummary") as RectTransform;
            if (summary != null)
            {
                summary.anchoredPosition = new Vector2(-370, -65);
                summary.sizeDelta = new Vector2(690, 36);
                var label = summary.GetComponent<TMP_Text>();
                label.text = Phase9Progress.TrophyClaimed ? "TROPHY COLLECTED  ·  CAMPAIGN COMPLETE"
                    : "YOUR PROGRESS  ·  " + cleared + " OF 3 ROOMS COMPLETE";
                label.fontSize = 18;
                label.color = sage;
            }

            var play = content.Find("StartGame") as RectTransform;
            if (play != null)
            {
                play.anchoredPosition = new Vector2(-370, -174);
                play.sizeDelta = new Vector2(690, 72);
                Tint(play, sage);
                var label = play.Find("Label")?.GetComponent<TMP_Text>();
                if (label != null)
                {
                    label.text = "START GAME  →";
                    label.fontSize = 23;
                    label.color = ink;
                }
                var button = play.GetComponent<UnityEngine.UI.Button>();
                button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                button.onClick.AddListener(GameAudio.PlayUiClick);
                button.onClick.AddListener(() => LoadRoom(0, 0));
            }

            var help = content.Find("HowToPlay") as RectTransform;
            if (help != null)
            {
                help.anchoredPosition = new Vector2(-540, -267);
                help.sizeDelta = new Vector2(350, 62);
                Tint(help, ColorOf("24464B"));
                SetText(help.Find("Label"), "HOW TO PLAY");
            }
            var choose = Button(content, "ChooseRoom", "CHOOSE A ROOM", new Vector2(-185, -267), new Vector2(330, 62),
                () => SceneManager.LoadScene("LevelSelection"));
            Tint(choose.transform, ColorOf("24464B"));
            var settings = Button(content, "Settings", "SETTINGS", new Vector2(-630, -341), new Vector2(160, 48),
                () => Phase9SettingsUI.Open(canvas));
            Tint(settings.transform, ColorOf("1A363B"));
            var exit = content.Find("Exit") as RectTransform;
            if (exit != null)
            {
                exit.anchoredPosition = new Vector2(-450, -341);
                exit.sizeDelta = new Vector2(160, 48);
                Tint(exit, ColorOf("1A363B"));
                SetText(exit.Find("Label"), "QUIT");
            }

            var preview = content.Find("RoomFeature");
            if (preview != null)
            {
                Label(preview, "PreviewHint", "PICK A ROOM ABOVE", new Vector2(0, -205), new Vector2(590, 30), 16, muted, true);
                var previewPlay = Button(preview, "PlayPreviewRoom", "PLAY THIS ROOM  →", new Vector2(0, -253), new Vector2(440, 58),
                    () => LoadRoom(currentPreviewRoom, 0));
                Tint(previewPlay.transform, sage);
                Tint(previewPlay.transform.Find("Label"), ink);
                for (int room = 0; room < 3; room++)
                {
                    int selected = room;
                    var tab = preview.Find("RoomTab" + room)?.GetComponent<UnityEngine.UI.Button>();
                    if (tab == null) continue;
                    tab.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                    tab.onClick.AddListener(GameAudio.PlayUiClick);
                    tab.onClick.AddListener(() =>
                    {
                        currentPreviewRoom = selected;
                        var animator = FindAnyObjectByType<MenuAnimator>();
                        if (animator != null) animator.SetPreviewRoom(selected, true);
                    });
                }
            }
            UpdateHelp();
        }

        private void UpdateHelp()
        {
            var dialog = canvas.transform.Find("HowToPlayPanel/Dialog");
            if (dialog == null) return;
            SetText(dialog.Find("Title"), "How to play, step by step.");
            string[] headings = { "Start or choose", "Read the room briefing", "Move and interact", "Complete the safe goal" };
            string[] bodies =
            {
                "Start Game begins in the living room. Choose a Room lists all rooms. Play This Room starts the preview.",
                "Check TURN OFF, KEEP ON, and special rules. Press Start when ready.",
                "Move with WASD or arrows. Walk near a device and press E when its card appears.",
                "Reach the safe goal to finish. Challenges use F; keep the fridge ON."
            };
            for (int i = 0; i < 4; i++)
            {
                SetText(dialog.Find("Step" + i + "/Heading"), headings[i]);
                var body = dialog.Find("Step" + i + "/Body");
                SetText(body, bodies[i]);
                if (body != null && body.TryGetComponent<TMP_Text>(out var bodyText)) bodyText.fontSize = 20;
                if (body is RectTransform bodyRect) bodyRect.sizeDelta = new Vector2(bodyRect.sizeDelta.x, 68);
            }
            SetText(dialog.Find("CloseHelp/Label"), "BACK TO MENU");
            Tint(dialog.Find("TopStripe"), ColorOf("96D1AE"));
            Tint(dialog.Find("CloseHelp"), ColorOf("96D1AE"));
            Tint(dialog.Find("CloseHelp/Label"), ColorOf("10262B"));
            for (int i = 0; i < 4; i++)
            {
                Tint(dialog.Find("Step" + i + "/NumBadge"), ColorOf("96D1AE"));
                Tint(dialog.Find("Step" + i + "/NumBadge/Num"), ColorOf("10262B"));
            }
        }

        private void BuildLevelSelection()
        {
            Color ink = ColorOf("0A1D22"), surface = ColorOf("14343A"), surfaceAlt = ColorOf("1B434B");
            Color cream = ColorOf("F6F3E9"), sage = ColorOf("8ED4AE"), lime = ColorOf("B9E472");
            Color muted = ColorOf("B8CBC5"), amber = ColorOf("F6C779"), coral = ColorOf("FF8A7A");

            Hide(canvas.transform.Find("Background/LeftAccent"));
            Hide(canvas.transform.Find("Background/AmbientGlowLeft"));
            Hide(content.Find("Edition"));
            Hide(content.Find("Footer"));
            Hide(content.Find("FooterRight"));

            Tint(canvas.transform.Find("Background"), ink);
            Tint(canvas.transform.Find("Background/AmbientGlow"), new Color(0.08f, 0.24f, 0.27f, 0.35f));
            Tint(content.Find("BrandBadge"), sage);
            Tint(content.Find("BrandBadge/BrandMark"), ink);
            Tint(content.Find("Brand"), cream);
            Tint(content.Find("HeaderLine"), ColorOf("295860"));

            var audioToggle = content.Find("AudioToggle")?.GetComponent<UnityEngine.UI.Button>();
            if (audioToggle != null) StyleButton(audioToggle, surfaceAlt, ColorOf("23545E"), ColorOf("15343A"), sage);
            else Tint(content.Find("AudioToggle/Label"), sage);

            Tint(content.Find("Title"), cream);
            SetText(content.Find("Subtitle"), "Pick a room to play now. Switch off wasted devices and keep essentials running.");
            Tint(content.Find("Subtitle"), muted);

            int cleared = 0;
            for (int i = 0; i < 3; i++) if (Phase9Progress.IsCleared(i, 0)) cleared++;
            SetText(content.Find("Kicker"), cleared + " OF 3 ROOMS COMPLETE  ·  CHOOSE ANY ROOM");
            Tint(content.Find("Kicker"), sage);

            Color[] difficultyColors = { sage, amber, coral };
            for (int room = 0; room < 3; room++)
            {
                var card = content.Find("LevelCards/Level" + (room + 1) + "Card");
                if (card == null) continue;
                bool roomCleared = Phase9Progress.IsCleared(room, 0);
                Tint(card, surface);

                if (card.Find("TopAccent") == null)
                {
                    var cardRect = card as RectTransform;
                    float cardHeight = cardRect != null ? cardRect.sizeDelta.y : 420f;
                    Panel(card, "TopAccent", new Vector2(360, 4), new Vector2(0, cardHeight * 0.5f - 2f), roomCleared ? lime : sage);
                }

                Tint(card.Find("Number"), sage);
                Tint(card.Find("Difficulty"), difficultyColors[room]);

                var art = card.Find("RoomArt") as RectTransform;
                if (art != null) { art.anchoredPosition = new Vector2(0, 56); art.sizeDelta = new Vector2(405, 156); }

                var roomTitle = card.Find("Room") as RectTransform;
                if (roomTitle != null) { roomTitle.anchoredPosition = new Vector2(0, -56); Tint(roomTitle, cream); }

                var badge = card.Find("ProgressBadge") as RectTransform;
                if (badge != null)
                {
                    badge.anchoredPosition = new Vector2(0, -94);
                    var badgeText = badge.GetComponent<TMP_Text>();
                    if (badgeText != null)
                    {
                        if (Phase9Progress.HasModernScore(room, 0))
                        {
                            badgeText.text = Phase9Progress.BestStars(room, 0) + "/5 STARS  ·  BEST " + Phase9Progress.BestScore(room, 0);
                            badgeText.color = lime;
                        }
                        else if (roomCleared)
                        {
                            badgeText.text = "CLEARED  ·  PREVIOUS BEST " + Phase9Progress.BestStars(room, 0) + "/5 STARS";
                            badgeText.color = lime;
                        }
                        else
                        {
                            badgeText.text = "READY TO PLAY";
                            badgeText.color = muted;
                        }
                    }
                }

                var play = card.Find("PlayLevel" + (room + 1)) as RectTransform;
                if (play != null)
                {
                    play.anchoredPosition = new Vector2(0, -152);
                    play.sizeDelta = new Vector2(385, 48);
                    SetText(play.Find("Label"), "PLAY ROOM  →");
                    var playBtn = play.GetComponent<UnityEngine.UI.Button>();
                    if (playBtn != null) StyleButton(playBtn, lime, ColorOf("CAEE8B"), ColorOf("9FD055"), ink);
                }
            }

            var back = content.Find("BackToMainMenu")?.GetComponent<UnityEngine.UI.Button>();
            if (back != null) StyleButton(back, surfaceAlt, ColorOf("23545E"), ColorOf("15343A"), cream);

            var settings = Button(content, "Settings", "SETTINGS", new Vector2(580, -337), new Vector2(160, 48), () => Phase9SettingsUI.Open(canvas));
            StyleButton(settings, surfaceAlt, ColorOf("23545E"), ColorOf("15343A"), cream);
        }

        private static void StyleButton(UnityEngine.UI.Button button, Color normal, Color hover, Color pressed, Color labelColor)
        {
            if (button == null) return;
            if (button.targetGraphic != null) button.targetGraphic.color = Color.white;
            var colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = hover;
            colors.selectedColor = hover;
            colors.pressedColor = pressed;
            colors.disabledColor = new Color(normal.r, normal.g, normal.b, 0.45f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            Tint(button.transform.Find("Label"), labelColor);
        }

        private static void LoadRoom(int room, int variant)
        {
            Phase9Progress.Select(room, variant);
            SceneManager.LoadScene(room == 0 ? "Level1_LivingRoom" : room == 1 ? "Level2_Kitchen" : "Level3_Bedroom");
        }

        private static void SetText(Transform target, string value)
        {
            if (target != null && target.TryGetComponent<TMP_Text>(out var text)) text.text = value;
        }

        private static void Hide(Transform target)
        {
            if (target != null) target.gameObject.SetActive(false);
        }

        private static void Tint(Transform target, Color color)
        {
            if (target == null) return;
            if (target.TryGetComponent<UnityEngine.UI.Image>(out var image)) image.color = color;
            if (target.TryGetComponent<TMP_Text>(out var text)) text.color = color;
        }

        private RectTransform Panel(Transform parent, string name, Vector2 size, Vector2 position, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = color;
            if (rounded != null) { image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced; }
            return rect;
        }

        private TMP_Text Label(Transform parent, string name, string value, Vector2 position, Vector2 size, int sizePx, Color color, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>(); text.font = font; text.text = value; text.fontSize = sizePx;
            text.color = color; text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false; return text;
        }

        private UnityEngine.UI.Button Button(Transform parent, string name, string value, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var rect = Panel(parent, name, size, position, ColorOf("1C464E"));
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
            button.onClick.AddListener(GameAudio.PlayUiClick);
            button.onClick.AddListener(action);
            Label(rect, "Label", value, Vector2.zero, size - new Vector2(10, 0), 18, ColorOf("F6F3E9"), true);
            return button;
        }

        private static Color ColorOf(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }
    }
}
