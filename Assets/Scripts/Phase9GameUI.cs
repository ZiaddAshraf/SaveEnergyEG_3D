using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG
{
    public sealed class Phase9GameUI : MonoBehaviour
    {
        private static readonly Color Shell = ColorOf("0A1D22"), Surface = ColorOf("14343A"), Cream = ColorOf("F6F3E9");
        private static readonly Color Muted = ColorOf("B8CBC5"), Lime = ColorOf("B9E472"), Amber = ColorOf("F6C779"), Danger = ColorOf("FF7B6B");
        private Phase9MissionRuntime mission;
        private TMP_Text title, brief, progress, score, feedback, resultTitle;
        private TMP_Text energyValue, energySaved, learningTip;
        private RectTransform energyFill;
        private UnityEngine.UI.Image energyFillImage;
        private TMP_Text resultEyebrow, resultStarCount;
        private readonly UnityEngine.UI.Image[] resultStars = new UnityEngine.UI.Image[3];
        private static Sprite starSprite;
        private UnityEngine.UI.Button finish, resultPrimary, resultSecondary;
        private GameObject resultPanel;
        private RectTransform targetChip;
        private UnityEngine.UI.Image targetKeyBackground;
        private TMP_Text targetKey, targetAction, targetDevice;
        private PlayerController player;
        private string lastFeedback;
        private Sprite rounded;
        private TMP_FontAsset font;

        public static Phase9GameUI Create(Phase9MissionRuntime mission)
        {
            var canvas = GameObject.Find("Save Energy EG UI");
            if (canvas == null) { Debug.LogError("[Phase9] Canvas missing"); return null; }
            var go = new GameObject("Phase9GameUI", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var view = go.AddComponent<Phase9GameUI>();
            view.mission = mission;
            view.player = FindAnyObjectByType<PlayerController>();
            view.FindAssets(canvas);
            view.HideOldHud(canvas.transform);
            view.Build();
            return view;
        }

        private void FindAssets(GameObject canvas)
        {
            foreach (var tmp in canvas.GetComponentsInChildren<TextMeshProUGUI>(true)) if (tmp.font != null) { font = tmp.font; break; }
            foreach (var img in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                if (img.sprite != null && img.sprite.name.Contains("Rounded")) { rounded = img.sprite; break; }
        }

        private void HideOldHud(Transform canvas)
        {
            string rootName = mission.Room == 0 ? "LivingRoomGameplay" : mission.Room == 1 ? "KitchenGameplay" : "BedroomGameplay";
            var old = canvas.Find(rootName);
            if (old == null) return;
            foreach (var name in new[] { "TopHUD", "VictoryPanel", "GameOverPanel", "WarningBanner" })
            {
                var child = old.Find(name);
                if (child != null) child.gameObject.SetActive(false);
            }
        }

        private void Build()
        {
            var top = Panel(transform, "MissionBar", new Vector2(.5f, 1), new Vector2(0, -10), new Vector2(1510, 116), Surface);
            title = Label(top, "MissionTitle", Phase9MissionCatalog.RoomNames[mission.Room] + " / " + mission.Run.Spec.Title, new Vector2(26, 31), new Vector2(790, 34), 28, Lime, true);
            brief = Label(top, "Brief", mission.Run.Spec.Brief, new Vector2(26, 0), new Vector2(790, 30), 21, Cream);
            progress = Label(top, "Progress", "", new Vector2(26, -32), new Vector2(790, 28), 20, Muted);
            score = Label(top, "Score", "", new Vector2(1010, 12), new Vector2(250, 55), 26, Cream, true);
            Button(top, "Levels", "Levels", new Vector2(665, 10), new Vector2(110, 46), Surface, Cream,
                () => Load("LevelSelection"));

            var energy = Panel(transform, "EnergyMeter", new Vector2(0, 1), new Vector2(18, -145), new Vector2(390, 88), Surface);
            Label(energy, "Heading", "MODELLED ENERGY LOAD", new Vector2(16, 25), new Vector2(250, 24), 16, Muted, true);
            energyValue = Label(energy, "Load", "", new Vector2(16, 1), new Vector2(280, 26), 21, Cream, true);
            energySaved = Label(energy, "Saved", "", new Vector2(275, 1), new Vector2(100, 26), 17, Lime, true);
            Panel(energy, "Track", new Vector2(0, .5f), new Vector2(16, -30), new Vector2(358, 8), ColorOf("31565B"));
            energyFill = Panel(energy, "SavedFill", new Vector2(0, .5f), new Vector2(16, -30), new Vector2(0, 8), Lime);
            energyFillImage = energyFill.GetComponent<UnityEngine.UI.Image>();

            var learning = Panel(transform, "LearningCard", new Vector2(0, 0), new Vector2(18, 18), new Vector2(650, 92), Surface);
            Label(learning, "Heading", "WHY THIS MATTERS", new Vector2(16, 25), new Vector2(600, 23), 16, Lime, true);
            learningTip = Label(learning, "Tip", "", new Vector2(16, -6), new Vector2(615, 48), 17, Cream);

            bool showFinishButton = mission.Run.Spec.Variant != 0 && mission.Room != 2;
            var action = Panel(transform, "ActionBar", new Vector2(1, 0), new Vector2(-18, 70), new Vector2(620, 56), Shell);
            feedback = Label(action, "Feedback", "Read the mission", new Vector2(14, 0), new Vector2(showFinishButton ? 370 : 585, 48), 19, Cream);
            finish = Button(action, "FinishMission", "Finish [F / Y]", new Vector2(190, 0), new Vector2(220, 48), Lime, Shell,
                mission.FinishMission);
            finish.gameObject.SetActive(showFinishButton);

            BuildTargetChip();

            var scrim = Panel(transform, "ResultScrim", new Vector2(.5f, .5f), Vector2.zero, new Vector2(1600, 900), new Color(0.01f, .04f, .05f, .9f));
            scrim.anchorMin = Vector2.zero; scrim.anchorMax = Vector2.one; scrim.offsetMin = scrim.offsetMax = Vector2.zero;
            resultPanel = scrim.gameObject;
            Panel(scrim, "ResultShadow", new Vector2(.5f, .5f), new Vector2(0, -12), new Vector2(652, 422), new Color(0f, .04f, .05f, .65f));
            var card = Panel(scrim, "ResultCard", new Vector2(.5f, .5f), Vector2.zero, new Vector2(640, 410), Surface);
            Panel(card, "TopAccent", new Vector2(.5f, .5f), new Vector2(0, 202), new Vector2(540, 4), Lime);
            resultEyebrow = CenteredLabel(card, "ResultEyebrow", "ROOM COMPLETE", new Vector2(0, 151), new Vector2(520, 28), 17, Lime, true);
            resultTitle = CenteredLabel(card, "ResultTitle", "", new Vector2(0, 103), new Vector2(570, 54), 38, Cream, true);
            for (int i = 0; i < resultStars.Length; i++)
            {
                var star = Panel(card, "Star" + (i + 1), new Vector2(.5f, .5f), new Vector2((i - 1) * 105, 13), new Vector2(82, 82), Lime);
                var image = star.GetComponent<UnityEngine.UI.Image>();
                image.sprite = GetStarSprite();
                image.type = UnityEngine.UI.Image.Type.Simple;
                image.preserveAspect = true;
                image.raycastTarget = false;
                resultStars[i] = image;
            }
            resultStarCount = CenteredLabel(card, "StarCount", "", new Vector2(0, -57), new Vector2(500, 28), 18, Muted, true);
            resultPrimary = Button(card, "Primary", "Retry", new Vector2(-138, -141), new Vector2(240, 58), Lime, Shell,
                () =>
                {
                    if (!mission.Run.Won) { RetryMission(); return; }
                    int next = mission.Room == 2 ? 2 : mission.Room + 1;
                    Phase9Progress.Select(next, 0);
                    Load(mission.Room == 2 ? "LevelSelection" : SceneFor(next));
                });
            resultSecondary = Button(card, "MainMenu", "MAIN MENU", new Vector2(138, -141), new Vector2(240, 58), ColorOf("245058"), Cream,
                () => Load("MainMenu"));
            resultPanel.SetActive(false);
        }

        private void BuildTargetChip()
        {
            targetChip = Panel(transform, "InteractionCard", new Vector2(.5f, .5f), Vector2.zero, new Vector2(240, 54), Lime);
            Panel(targetChip, "Face", new Vector2(.5f, .5f), Vector2.zero, new Vector2(234, 48), Shell);
            var keyRect = Panel(targetChip, "Key", new Vector2(0, .5f), new Vector2(8, 0), new Vector2(38, 38), Lime);
            targetKeyBackground = keyRect.GetComponent<UnityEngine.UI.Image>();
            targetKey = Label(keyRect, "KeyText", "E", Vector2.zero, new Vector2(38, 38), 21, Shell, true);
            targetKey.rectTransform.anchorMin = targetKey.rectTransform.anchorMax = targetKey.rectTransform.pivot = new Vector2(.5f, .5f);
            targetKey.rectTransform.anchoredPosition = Vector2.zero;
            targetKey.alignment = TextAlignmentOptions.Center;
            targetAction = Label(targetChip, "Action", "SWITCH OFF", new Vector2(56, 8), new Vector2(170, 22), 16, Cream, true);
            targetDevice = Label(targetChip, "Device", "", new Vector2(56, -12), new Vector2(170, 18), 14, Muted);
            targetChip.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            var run = mission.Run;
            if (run == null) return;
            progress.text = "OBJECTIVE  " + run.CompletedCount + " / " + run.TargetCount + " devices · " + (run.Won ? "Mission complete" : run.CanFinish ? (mission.Room == 2 ? "Enter the south door" : run.Spec.Variant == 0 ? "Mission complete" : "Press F or Y to finish") : run.UnmetDescription);
            score.text = "SCORE  " + run.Score;
            int saved = run.InitialLoad - run.CurrentLoad;
            int percent = run.InitialLoad > 0 ? Mathf.RoundToInt(100f * saved / run.InitialLoad) : 0;
            energyValue.text = run.EssentialAtRisk ? "FRIDGE OFF · UNSAFE" : "LOAD  " + run.CurrentLoad + " / " + run.InitialLoad;
            energyValue.color = run.EssentialAtRisk ? Danger : Cream;
            energySaved.text = run.EssentialAtRisk ? "FIX IT" : percent + "% SAVED";
            energySaved.color = run.EssentialAtRisk ? Danger : Lime;
            energyFill.sizeDelta = new Vector2(358f * Mathf.Clamp01(saved / (float)Mathf.Max(1, run.InitialLoad)), 8);
            energyFillImage.color = run.EssentialAtRisk ? Danger : Lime;
            learningTip.text = mission.LearningTip ?? "";
            finish.interactable = run.CanFinish;
            finish.transition = UnityEngine.UI.Selectable.Transition.None;
            finish.targetGraphic.color = run.CanFinish ? Lime : ColorOf("31565B");
            var finishLabel = finish.GetComponentInChildren<TMP_Text>();
            if (finishLabel != null) finishLabel.color = run.CanFinish ? Shell : Muted;
            if (lastFeedback != mission.LastFeedback) { lastFeedback = mission.LastFeedback; feedback.text = lastFeedback; }
        }

        private void LateUpdate()
        {
            if (targetChip == null) return;
            var target = player != null ? player.CurrentTargetAppliance : null;
            bool visible = target != null && player.CanMove && !mission.HasEnded;
            if (targetChip.gameObject.activeSelf != visible) targetChip.gameObject.SetActive(visible);
            if (!visible) return;

            var camera = Camera.main;
            if (camera == null) { targetChip.gameObject.SetActive(false); return; }
            Vector3 screen = camera.WorldToScreenPoint(target.transform.position + Vector3.up * 1.45f);
            if (screen.z <= 0f) { targetChip.gameObject.SetActive(false); return; }
            var root = (RectTransform)transform;
            var canvas = GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, uiCamera, out var point))
            {
                point.y += 40f;
                point.x = Mathf.Clamp(point.x, -root.rect.width * .5f + 130f, root.rect.width * .5f - 130f);
                point.y = Mathf.Clamp(point.y, -root.rect.height * .5f + 75f, root.rect.height * .5f - 190f);
                targetChip.anchoredPosition = point;
            }
            targetKey.text = player.LastInputWasGamepad ? "A" : "E";
            targetAction.text = target.IsOn ? "SWITCH OFF" : "SWITCH ON";
            targetDevice.text = target.ApplianceName;
            targetKeyBackground.color = target.IsOn ? Lime : Amber;
        }

        public void ShowResult()
        {
            var run = mission.Run;
            resultPanel.SetActive(true);
            var canvas = GameObject.Find("Save Energy EG UI");
            if (canvas != null)
                foreach (var selectable in canvas.GetComponentsInChildren<UnityEngine.UI.Selectable>(true))
                    if (!selectable.transform.IsChildOf(resultPanel.transform)) selectable.interactable = false;
            bool finalWin = mission.Room == 2 && run.Won;
            resultEyebrow.text = run.Won ? "ROOM COMPLETE" : "TRY AGAIN";
            resultEyebrow.color = run.Won ? Lime : Danger;
            resultTitle.text = run.Won ? (finalWin ? "All rooms complete" : "Mission complete") : "Mission incomplete";
            resultTitle.color = Cream;
            for (int i = 0; i < resultStars.Length; i++)
                resultStars[i].color = i < run.Stars ? Lime : ColorOf("31565B");
            resultStarCount.text = run.Stars + " OF 3 STARS";
            var primaryLabel = resultPrimary.GetComponentInChildren<TMP_Text>();
            if (primaryLabel != null) primaryLabel.text = run.Won ? (finalWin ? "ALL ROOMS" : "NEXT ROOM") : "RETRY";
            resultPrimary.targetGraphic.color = run.Won ? Lime : Amber;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(resultPrimary.gameObject);
        }

        private void RetryMission()
        {
            Phase9Progress.Select(mission.Room, mission.Run.Spec.Variant);
            Load(SceneFor(mission.Room));
        }

        private TMP_Text CenteredLabel(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, Color color, bool bold = false)
        {
            var label = Label(parent, name, value, position, size, fontSize, color, bold);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        private static Sprite GetStarSprite()
        {
            if (starSprite != null) return starSprite;
            const int size = 128;
            const int samples = 4;
            var vertices = new Vector2[10];
            for (int i = 0; i < vertices.Length; i++)
            {
                float angle = (90f + i * 36f) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? 0.48f : 0.20f;
                vertices[i] = new Vector2(0.5f + Mathf.Cos(angle) * radius, 0.5f + Mathf.Sin(angle) * radius);
            }

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < samples; sy++)
                        for (int sx = 0; sx < samples; sx++)
                        {
                            var point = new Vector2((x + (sx + .5f) / samples) / size, (y + (sy + .5f) / samples) / size);
                            bool contains = false;
                            for (int i = 0, j = vertices.Length - 1; i < vertices.Length; j = i++)
                            {
                                if ((vertices[i].y > point.y) != (vertices[j].y > point.y) &&
                                    point.x < (vertices[j].x - vertices[i].x) * (point.y - vertices[i].y) /
                                    (vertices[j].y - vertices[i].y) + vertices[i].x)
                                    contains = !contains;
                            }
                            if (contains) inside++;
                        }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(inside * 255 / (samples * samples)));
                }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Result Star";
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            starSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
            return starSprite;
        }

        private static void Load(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }
        private static string SceneFor(int room) => room == 0 ? "Level1_LivingRoom" : room == 1 ? "Level2_Kitchen" : "Level3_Bedroom";

        private RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = anchor; rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = color;
            if (rounded != null) { image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced; }
            return rect;
        }

        private TMP_Text Label(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, Color color, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, .5f); rect.pivot = new Vector2(0, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var tmp = go.GetComponent<TextMeshProUGUI>(); tmp.font = font; tmp.text = value; tmp.fontSize = fontSize;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal; tmp.color = color; tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false; return tmp;
        }

        private UnityEngine.UI.Button Button(Transform parent, string name, string value, Vector2 position, Vector2 size, Color background, Color foreground, UnityEngine.Events.UnityAction click)
        {
            var rect = Panel(parent, name, new Vector2(.5f, .5f), position, size, background);
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
            button.onClick.AddListener(GameAudio.PlayUiClick);
            button.onClick.AddListener(click);
            var label = Label(rect, "Label", value, Vector2.zero, new Vector2(size.x - 20, size.y), 19, foreground, true);
            var labelRect = label.rectTransform;
            labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(.5f, .5f);
            labelRect.anchoredPosition = Vector2.zero;
            label.alignment = TextAlignmentOptions.Center; return button;
        }

        private static Color ColorOf(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }
    }
}
