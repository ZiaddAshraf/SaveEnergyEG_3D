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
        private TMP_Text title, brief, progress, score, timer, resultTitle;
        private TMP_Text resultEyebrow, resultStarCount;
        private readonly UnityEngine.UI.Image[] resultStars = new UnityEngine.UI.Image[5];
        private static Sprite starSprite;
        private UnityEngine.UI.Button resultPrimary, resultSecondary;
        private GameObject resultPanel;
        private RectTransform targetChip;
        private UnityEngine.UI.Image targetKeyBackground;
        private TMP_Text targetKey, targetAction, targetDevice;
        private PlayerController player;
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
            var tasks = Panel(transform, "TasksCard", new Vector2(0, 1), new Vector2(18, -18), new Vector2(850, 104), Surface);
            title = Label(tasks, "TasksHeading", "TASKS  ·  " + Phase9MissionCatalog.RoomNames[mission.Room].ToUpperInvariant(), new Vector2(18, 32), new Vector2(810, 24), 17, Lime, true);
            brief = Label(tasks, "RequiredTasks", mission.Run.Spec.Brief, new Vector2(18, 1), new Vector2(810, 30), 20, Cream);
            progress = Label(tasks, "CurrentTask", "", new Vector2(18, -31), new Vector2(810, 27), 17, Muted);
            var timeCard = Panel(transform, "TimeCard", new Vector2(1, 1), new Vector2(-238, -18), new Vector2(205, 104), Surface);
            Label(timeCard, "Heading", "TIME", new Vector2(16, 24), new Vector2(170, 22), 16, Muted, true);
            timer = Label(timeCard, "Timer", "00:00", new Vector2(16, -10), new Vector2(170, 42), 30, Cream, true);
            var scoreCard = Panel(transform, "ScoreCard", new Vector2(1, 1), new Vector2(-18, -18), new Vector2(205, 104), Surface);
            Label(scoreCard, "Heading", "SCORE", new Vector2(16, 24), new Vector2(170, 22), 16, Muted, true);
            score = Label(scoreCard, "Score", "0", new Vector2(16, -10), new Vector2(170, 42), 30, Cream, true);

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
                var star = Panel(card, "Star" + (i + 1), new Vector2(.5f, .5f), new Vector2((i - 2) * 86, 13), new Vector2(68, 68), Lime);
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
                    if (mission.Room == 2)
                    {
                        if (mission.Run.Spec.Variant == 0 && Phase9Progress.AllCampaignCleared) ShowTrophyCeremony();
                        else Load("LevelSelection");
                        return;
                    }
                    Load(SceneFor(next));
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
            progress.text = run.CompletedCount + " / " + run.TargetCount + "  ·  " +
                (run.Won ? "Mission complete" : run.CanFinish ? "Press F to finish" : run.UnmetDescription);
            progress.color = run.EssentialAtRisk ? Danger : Muted;
            score.text = run.Score.ToString();
            RefreshTimer();
        }

        private void RefreshTimer()
        {
            if (timer == null || mission.Run == null) return;
            int seconds = Mathf.FloorToInt(mission.Run.IsTimed ? mission.Run.Remaining : mission.Run.Elapsed);
            string value = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            if (timer.text != value) timer.text = value;
        }

        private void LateUpdate()
        {
            RefreshTimer();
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
            bool wallPlug = target.transform.Find("WallSocket") != null;
            bool remote = target.transform.Find("TelevisionRemote") != null;
            targetAction.text = wallPlug ? (target.IsOn ? "UNPLUG" : "PLUG IN") :
                remote ? (target.IsOn ? "REMOTE OFF" : "REMOTE ON") :
                (target.IsOn ? "SWITCH OFF" : "SWITCH ON");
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
            bool finalWin = mission.Room == 2 && run.Won && run.Spec.Variant == 0 && Phase9Progress.AllCampaignCleared;
            resultEyebrow.text = run.Won ? "ROOM COMPLETE" : "TRY AGAIN";
            resultEyebrow.color = run.Won ? Lime : Danger;
            resultTitle.text = run.Won ? (finalWin ? "All rooms complete" : "Mission complete") : "Mission incomplete";
            resultTitle.color = Cream;
            for (int i = 0; i < resultStars.Length; i++)
                resultStars[i].color = i < run.Stars ? Lime : ColorOf("31565B");
            resultStarCount.text = run.Stars + " OF 5 STARS" + (run.Won ? "  ·  TIME BONUS +" + run.TimeBonus : "");
            var primaryLabel = resultPrimary.GetComponentInChildren<TMP_Text>();
            if (primaryLabel != null) primaryLabel.text = run.Won ? (finalWin ? "COLLECT TROPHY" : mission.Room == 2 ? "ALL ROOMS" : "NEXT ROOM") : "RETRY";
            resultPrimary.targetGraphic.color = run.Won ? Lime : Amber;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(resultPrimary.gameObject);
        }

        private void ShowTrophyCeremony()
        {
            resultPanel.SetActive(false);
            var stage = Panel(transform, "TrophyCeremony", new Vector2(.5f, .5f), Vector2.zero,
                new Vector2(1600, 900), Shell);
            stage.anchorMin = Vector2.zero; stage.anchorMax = Vector2.one;
            stage.offsetMin = stage.offsetMax = Vector2.zero;
            CenteredLabel(stage, "CeremonyHeading", "CAMPAIGN COMPLETE", new Vector2(0, 265),
                new Vector2(640, 46), 28, Lime, true);
            CenteredLabel(stage, "CeremonyTitle", "Your energy saving trophy", new Vector2(0, 205),
                new Vector2(760, 54), 40, Cream, true);

            var gold = ColorOf("F6C779");
            Panel(stage, "PodiumGlow", new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(310, 310), Surface);
            Panel(stage, "Cup", new Vector2(.5f, .5f), new Vector2(0, 40), new Vector2(155, 105), gold);
            Panel(stage, "LeftHandle", new Vector2(.5f, .5f), new Vector2(-91, 58), new Vector2(44, 62), gold);
            Panel(stage, "RightHandle", new Vector2(.5f, .5f), new Vector2(91, 58), new Vector2(44, 62), gold);
            Panel(stage, "Stem", new Vector2(.5f, .5f), new Vector2(0, -45), new Vector2(32, 80), gold);
            Panel(stage, "Base", new Vector2(.5f, .5f), new Vector2(0, -94), new Vector2(148, 28), gold);

            var award = CenteredLabel(stage, "Award", "", new Vector2(0, -170),
                new Vector2(720, 38), 24, Cream, true);
            bool claimed = false;
            var claim = Button(stage, "ClaimTrophy", "CLAIM TROPHY", new Vector2(0, -252),
                new Vector2(280, 60), Lime, Shell, () =>
                {
                    if (claimed) { Load("MainMenu"); return; }
                    claimed = true;
                    Phase9Progress.ClaimTrophy();
                    award.text = "TROPHY COLLECTED  ·  " + mission.Run.Stars + "/5 STARS";
                    GameAudio.PlayResult(true);
                    stage.Find("ClaimTrophy").GetComponentInChildren<TMP_Text>().text = "MAIN MENU";
                });
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(claim.gameObject);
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
