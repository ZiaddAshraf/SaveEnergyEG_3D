using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG
{
    /// <summary>
    /// Populates saved Star Ratings and Best Scores onto LevelSelection cards at runtime.
    /// </summary>
    public static class LevelSelectBadges
    {
        private static bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!initialized)
            {
                initialized = true;
                SceneManager.sceneLoaded += OnSceneLoaded;
            }
            ApplyToCurrentScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyToCurrentScene();
        }

        public static void ApplyToCurrentScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "LevelSelection") return;

            var ui = GameObject.Find("Save Energy EG UI");
            if (ui == null) return;

            var content = ui.transform.Find("Content");
            if (content == null) return;

            int totalStars = 0;
            for (int room = 0; room < 3; room++) totalStars += Phase9Progress.BestStars(room, 0);
            var kicker = content.Find("Kicker")?.GetComponent<TMP_Text>();
            if (kicker != null && totalStars > 0)
            {
                kicker.text = $"YOUR HOME. YOUR CHALLENGE.   •   TOTAL STARS: {totalStars} / 15";
            }

            ApplyCard(content, "Level1Card", 0);
            ApplyCard(content, "Level2Card", 1);
            ApplyCard(content, "Level3Card", 2);
        }

        private static void ApplyCard(Transform content, string cardName, int room)
        {
            var card = content.Find("LevelCards/" + cardName);
            if (card == null) return;

            var roomRect = card.Find("Room") as RectTransform;
            TMP_FontAsset font = null;
            if (roomRect != null)
            {
                roomRect.anchoredPosition = new Vector2(roomRect.anchoredPosition.x, -79f);
                var roomTmp = roomRect.GetComponent<TMP_Text>();
                if (roomTmp != null) font = roomTmp.font;
            }

            var badgeTf = card.Find("ProgressBadge");
            TMP_Text badgeText;
            if (badgeTf == null)
            {
                var go = new GameObject("ProgressBadge", typeof(RectTransform));
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(card, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(0, -110f);
                rect.sizeDelta = new Vector2(390f, 24f);
                badgeText = go.AddComponent<TextMeshProUGUI>();
                if (font != null) badgeText.font = font;
                badgeText.fontSize = 15f;
                badgeText.fontStyle = FontStyles.Bold;
                badgeText.alignment = TextAlignmentOptions.Center;
                badgeText.raycastTarget = false;
            }
            else
            {
                badgeText = badgeTf.GetComponent<TMP_Text>();
            }

            if (Phase9Progress.IsCleared(room, 0))
            {
                ColorUtility.TryParseHtmlString("#B9E472", out var lime);
                badgeText.color = lime;
                badgeText.text = $"CLEARED  •  {Phase9Progress.BestStars(room, 0)}/5 STARS";
                if (Phase9Progress.HasModernScore(room, 0))
                    badgeText.text += $"  •  BEST {Phase9Progress.BestScore(room, 0)}";
            }
            else
            {
                ColorUtility.TryParseHtmlString("#A9BDB7", out var muted);
                badgeText.color = muted;
                badgeText.text = "NOT CLEARED YET";
            }
        }
    }
}
