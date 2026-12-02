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
    /// Adds UI/UX Pro Max motion, button hover/press spring feedback,
    /// live campaign progress badges, audio toggle sync, and an animated
    /// multi-room diorama showcase to MainMenu and LevelSelection.
    /// </summary>
    public class MenuAnimator : MonoBehaviour
    {
        private class SparkleMote
        {
            public RectTransform Rect;
            public Image Image;
            public float Speed;
            public float Phase;
            public float BaseX;
            public float MinY;
            public float MaxY;
            public Color BaseColor;
        }

        private readonly List<SparkleMote> motes = new List<SparkleMote>();
        private readonly List<Image> pulsingHalos = new List<Image>();

        private Transform content;
        private Transform heroCard;
        private RectTransform playerArt;
        private Vector2 playerBasePos;
        private TMP_Text audioLabel;
        private TMP_Text heroTag;
        private TMP_Text heroCaption;
        private TMP_Text heroMessage;
        private Image floorBg;

        private readonly GameObject[] dioramas = new GameObject[3];
        private readonly Image[] tabImages = new Image[3];
        private readonly TMP_Text[] tabLabels = new TMP_Text[3];

        private int currentRoom;
        private static Sprite softGlowSprite;

        private static readonly string[] RoomTags =
        {
            "01  /  LIVING ROOM  •  EASY",
            "02  /  KITCHEN  •  MEDIUM",
            "03  /  BEDROOM  •  HARD"
        };

        private static readonly string[] RoomCaptions =
        {
            "Turn off the TV, light and AC. Unplug the phone charger.",
            "Turn off waste — keep the fridge ON!",
            "Shut down screens; bedside lamp goes last."
        };

        private static readonly string[] RoomMessages =
        {
            "SMART CHOICES  •  35 SECONDS  •  100 SIMULATED UNITS",
            "4 TARGETS + FRIDGE  •  50 SECONDS  •  140 UNITS",
            "BEDTIME PLAN  •  17 SECONDS  •  120 SIMULATED UNITS"
        };

        private static readonly string[] FloorHexes = { "#DEC4A1", "#D8D6BE", "#D6C4AA" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachIfNeeded();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            AttachIfNeeded();
        }

        private static void AttachIfNeeded()
        {
            string name = SceneManager.GetActiveScene().name;
            if (name != "MainMenu" && name != "LevelSelection") return;
            if (FindAnyObjectByType<MenuAnimator>() != null) return;

            var host = new GameObject("MenuAnimator");
            host.AddComponent<MenuAnimator>();
        }

        private void Start()
        {
            var ui = GameObject.Find("Save Energy EG UI");
            if (ui == null) return;

            content = ui.transform.Find("Content");
            if (!Phase9SettingsUI.ReducedMotion) AttachButtonSpringToAll(ui);

            if (content != null)
                audioLabel = content.Find("AudioToggle/Label")?.GetComponent<TMP_Text>();

            GameAudio.OnMuteChanged += RefreshAudioLabel;
            RefreshAudioLabel(GameAudio.IsMuted);

            if (SceneManager.GetActiveScene().name == "MainMenu" && content != null)
            {
                if (FindAnyObjectByType<CinematicMainMenu>() != null) return;
                SetupMainMenu();
                if (!Phase9SettingsUI.ReducedMotion) StartCoroutine(EntranceSequence());
            }
            else if (SceneManager.GetActiveScene().name == "LevelSelection" && content != null)
            {
                if (!Phase9SettingsUI.ReducedMotion) StartCoroutine(FadeInGroup(content));
            }
        }

        private void OnDestroy()
        {
            GameAudio.OnMuteChanged -= RefreshAudioLabel;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame)
            {
                GameAudio.ToggleMute();
            }

            if (SceneManager.GetActiveScene().name != "MainMenu") return;

            if (Phase9SettingsUI.ReducedMotion) return;
            AnimateShowcase();

        }

        private void SetupMainMenu()
        {
            audioLabel = content.Find("AudioToggle/Label")?.GetComponent<TMP_Text>();
            RefreshAudioLabel(GameAudio.IsMuted);

            UpdateCampaignChips();

            heroCard = content.Find("RoomFeature");
            if (heroCard == null) return;

            heroTag = heroCard.Find("HeroTag")?.GetComponent<TMP_Text>();
            heroCaption = heroCard.Find("HeroCaption")?.GetComponent<TMP_Text>();
            heroMessage = heroCard.Find("HeroMessage")?.GetComponent<TMP_Text>();

            var floor = heroCard.Find("RoomFloor");
            if (floor != null)
            {
                floorBg = floor.GetComponent<Image>();
                for (int i = 0; i < 3; i++)
                {
                    var d = floor.Find("Diorama" + i);
                    dioramas[i] = d != null ? d.gameObject : null;
                }

                var soft = GetSoftGlowSprite();
                // Collect all glow halos inside the diorama floor and upgrade to smooth radial falloff
                foreach (var img in floor.GetComponentsInChildren<Image>(true))
                {
                    if (img.name.StartsWith("Glow"))
                    {
                        img.sprite = soft;
                        pulsingHalos.Add(img);
                    }
                }

                SpawnSparkleMotes(floor);
            }

            for (int i = 0; i < 3; i++)
            {
                var tab = heroCard.Find("RoomTab" + i);
                if (tab != null)
                {
                    tabImages[i] = tab.GetComponent<Image>();
                    tabLabels[i] = tab.Find("Label")?.GetComponent<TMP_Text>();
                }
            }

            SetPreviewRoom(0, manual: false);
        }

        private void UpdateCampaignChips()
        {
            var row = content.Find("ProgressRow");
            if (row == null) return;

            int totalStars = Phase9Progress.BestStars(0, 0) + Phase9Progress.BestStars(1, 0) + Phase9Progress.BestStars(2, 0);
            var summary = content.Find("CampaignSummary")?.GetComponent<TMP_Text>();
            if (summary != null)
            {
                summary.text = totalStars > 0
                    ? $"CAMPAIGN PROGRESS  •  {totalStars} / 15 STARS  •  {Phase9Progress.TotalXp} ECO XP"
                    : "3 INTERACTIVE ROOMS  •  14 APPLIANCES  •  READY TO PLAY";
            }

            UpdateChip(row, "Chip0", "Level1", 40, "01 LIVING ROOM");
            UpdateChip(row, "Chip1", "Level2", 40, "02 KITCHEN");
            UpdateChip(row, "Chip2", "Level3", 50, "03 BEDROOM");
        }

        private static void UpdateChip(Transform row, string chipName, string key, int maxScore, string title)
        {
            var chip = row.Find(chipName);
            if (chip == null) return;

            int room = key == "Level1" ? 0 : key == "Level2" ? 1 : 2;
            bool cleared = Phase9Progress.IsCleared(room, 0);
            int stars = Phase9Progress.BestStars(room, 0);
            int best = Phase9Progress.BestScore(room, 0);
            var status = chip.Find("Status")?.GetComponent<TMP_Text>();
            var bg = chip.GetComponent<Image>();
            if (status == null) return;

            if (cleared)
            {
                ColorUtility.TryParseHtmlString("#B9E472", out var lime);
                status.text = Phase9Progress.HasModernScore(room, 0) ? $"{stars}/5 STARS • BEST {best}" : $"{stars}/5 STARS • PREVIOUS BEST";
                status.color = lime;
                if (bg != null)
                {
                    ColorUtility.TryParseHtmlString("#174046", out var clearedBg);
                    bg.color = clearedBg;
                }
            }
            else
            {
                ColorUtility.TryParseHtmlString("#A9BDB7", out var muted);
                status.text = "PREVIEW ROOM";
                status.color = muted;
            }
        }

        public void SetPreviewRoom(int index, bool manual)
        {
            if (index < 0 || index > 2) return;
            currentRoom = index;

            for (int i = 0; i < 3; i++)
            {
                if (dioramas[i] != null) dioramas[i].SetActive(i == index);

                if (tabImages[i] != null && tabLabels[i] != null)
                {
                    ColorUtility.TryParseHtmlString(i == index ? "#96D1AE" : "#10292E", out var bg);
                    ColorUtility.TryParseHtmlString(i == index ? "#10262B" : "#BED0CA", out var fg);
                    tabImages[i].color = bg;
                    tabLabels[i].color = fg;
                }
            }

            if (heroTag != null) heroTag.text = RoomTags[index];
            if (heroCaption != null) heroCaption.text = RoomCaptions[index];
            if (heroMessage != null) heroMessage.text = RoomMessages[index];
            if (floorBg != null && ColorUtility.TryParseHtmlString(FloorHexes[index], out var floorCol))
                floorBg.color = floorCol;

            if (dioramas[index] != null)
            {
                playerArt = dioramas[index].transform.Find("Player") as RectTransform;
                if (playerArt != null) playerBasePos = playerArt.anchoredPosition;
            }
        }

        private void SpawnSparkleMotes(Transform floor)
        {
            motes.Clear();
            Sprite soft = GetSoftGlowSprite();

            ColorUtility.TryParseHtmlString("#B9E472", out var lime);
            ColorUtility.TryParseHtmlString("#F6C779", out var gold);

            for (int i = 0; i < 8; i++)
            {
                var go = new GameObject("SparkleMote" + i, typeof(RectTransform), typeof(Image));
                var rect = go.GetComponent<RectTransform>();
                rect.SetParent(floor, false);
                float sz = Random.Range(8f, 15f);
                rect.sizeDelta = new Vector2(sz, sz);
                float bx = Random.Range(-250f, 250f);
                rect.anchoredPosition = new Vector2(bx, Random.Range(-140f, 120f));

                var img = go.GetComponent<Image>();
                img.sprite = soft;
                Color baseCol = i % 2 == 0 ? lime : gold;
                baseCol.a = 0.65f;
                img.color = baseCol;
                img.raycastTarget = false;

                motes.Add(new SparkleMote
                {
                    Rect = rect,
                    Image = img,
                    Speed = Random.Range(18f, 34f),
                    Phase = Random.Range(0f, 6.28f),
                    BaseX = bx,
                    MinY = -150f,
                    MaxY = 155f,
                    BaseColor = baseCol
                });
            }
        }

        private static Sprite GetSoftGlowSprite()
        {
            if (softGlowSprite != null) return softGlowSprite;
            const int size = 64;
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
            softGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return softGlowSprite;
        }

        private void AnimateShowcase()
        {
            float t = Time.unscaledTime;

            if (playerArt != null)
            {
                float bob = Mathf.Sin(t * 3.2f) * 4f;
                playerArt.anchoredPosition = playerBasePos + new Vector2(0f, bob);
            }

            for (int i = 0; i < pulsingHalos.Count; i++)
            {
                var h = pulsingHalos[i];
                if (h == null || !h.gameObject.activeInHierarchy) continue;
                float a = 0.24f + 0.14f * Mathf.Sin(t * 3.0f + i * 1.1f);
                var c = h.color;
                c.a = a;
                h.color = c;
                float sc = 1f + 0.06f * Mathf.Sin(t * 3.0f + i * 1.1f);
                h.rectTransform.localScale = new Vector3(sc, sc, 1f);
            }

            for (int i = 0; i < motes.Count; i++)
            {
                var m = motes[i];
                if (m.Rect == null) continue;
                var p = m.Rect.anchoredPosition;
                p.y += m.Speed * Time.unscaledDeltaTime;
                p.x = m.BaseX + Mathf.Sin(t * 2f + m.Phase) * 10f;
                if (p.y > m.MaxY) p.y = m.MinY;
                m.Rect.anchoredPosition = p;

                float norm = Mathf.InverseLerp(m.MinY, m.MaxY, p.y);
                float alpha = Mathf.Sin(norm * Mathf.PI) * 0.6f;
                var c = m.BaseColor;
                c.a = alpha;
                m.Image.color = c;
            }
        }

        private void RefreshAudioLabel(bool muted)
        {
            if (audioLabel != null)
                audioLabel.text = muted ? "SOUND: OFF (M)" : "SOUND: ON (M)";
        }

        private IEnumerator EntranceSequence()
        {
            yield return FadeInGroup(content);
        }

        private static IEnumerator FadeInGroup(Transform root)
        {
            if (root == null) yield break;
            var cg = root.GetComponent<CanvasGroup>();
            if (cg == null) yield break;

            cg.alpha = 0f;
            float elapsed = 0f;
            const float dur = 0.35f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                cg.alpha = Mathf.SmoothStep(0f, 1f, elapsed / dur);
                yield return null;
            }
            cg.alpha = 1f;
        }

        private static void AttachButtonSpringToAll(GameObject ui)
        {
            foreach (var btn in ui.GetComponentsInChildren<Button>(true))
            {
                if (btn.GetComponent<ButtonSpringJuice>() == null)
                    btn.gameObject.AddComponent<ButtonSpringJuice>();
            }
        }
    }

    /// <summary>
    /// Tactile hover and press spring scaling for UI buttons (200ms ease-out).
    /// </summary>
    public class ButtonSpringJuice : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        private Vector3 targetScale = Vector3.one;
        private bool hovered;
        private bool pressed;

        private void Update()
        {
            if (Phase9SettingsUI.ReducedMotion)
            {
                targetScale = Vector3.one;
                transform.localScale = Vector3.one;
                return;
            }
            if (!Mathf.Approximately(transform.localScale.x, targetScale.x))
            {
                transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 16f);
            }
        }

        private void OnDisable()
        {
            hovered = false;
            pressed = false;
            targetScale = Vector3.one;
            transform.localScale = Vector3.one;
        }

        private void RefreshScale()
        {
            if (Phase9SettingsUI.ReducedMotion) { targetScale = Vector3.one; return; }
            if (pressed) targetScale = new Vector3(0.96f, 0.96f, 1f);
            else if (hovered) targetScale = new Vector3(1.04f, 1.04f, 1f);
            else targetScale = Vector3.one;
        }

        public void OnPointerEnter(PointerEventData eventData) { hovered = true; RefreshScale(); }
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; RefreshScale(); }
        public void OnPointerDown(PointerEventData eventData) { pressed = true; RefreshScale(); }
        public void OnPointerUp(PointerEventData eventData) { pressed = false; RefreshScale(); }
        public void OnSelect(BaseEventData eventData) { hovered = true; RefreshScale(); }
        public void OnDeselect(BaseEventData eventData) { hovered = false; pressed = false; RefreshScale(); }
    }
}
