using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SaveEnergyEG
{
    public sealed class Phase9SettingsUI : MonoBehaviour
    {
        public static bool CloseIfOpen()
        {
            var open = FindAnyObjectByType<Phase9SettingsUI>();
            if (open == null) return false;
            open.Close();
            return true;
        }

        private static bool? reducedMotion;
        public static bool ReducedMotion
        {
            get
            {
                if (!reducedMotion.HasValue) reducedMotion = PlayerPrefs.GetInt("SaveEnergyEG_P9_ReducedMotion", 0) != 0;
                return reducedMotion.Value;
            }
            private set { reducedMotion = value; PlayerPrefs.SetInt("SaveEnergyEG_P9_ReducedMotion", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        private TMP_Text music, effects, mute, motion;
        private UnityEngine.UI.Slider musicSlider, effectsSlider;
        private GameObject previousFocus;
        private bool openedFromRoom;
        private TMP_FontAsset font;
        private Sprite rounded;
        private readonly Dictionary<UnityEngine.UI.Selectable, bool> outsideControls = new Dictionary<UnityEngine.UI.Selectable, bool>();

        public static void Open(GameObject canvas)
        {
            if (canvas == null) return;
            var existing = canvas.GetComponentInChildren<Phase9SettingsUI>(true);
            if (existing != null) { existing.previousFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null; existing.openedFromRoom = FindAnyObjectByType<RoomPauseMenu>() != null; existing.gameObject.SetActive(true); existing.DisableOutside(canvas); existing.Refresh(); existing.FocusFirst(); return; }
            var go = new GameObject("Phase9Settings", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(canvas.transform, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var overlay = go.GetComponent<UnityEngine.UI.Image>(); overlay.color = new Color(.01f, .04f, .05f, .92f);
            var panel = go.AddComponent<Phase9SettingsUI>();
            panel.previousFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            panel.openedFromRoom = FindAnyObjectByType<RoomPauseMenu>() != null;
            foreach (var text in canvas.GetComponentsInChildren<TextMeshProUGUI>(true)) if (text.font != null) { panel.font = text.font; break; }
            foreach (var image in canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true)) if (image.sprite != null && image.sprite.name.Contains("Rounded")) { panel.rounded = image.sprite; break; }
            panel.Build(); panel.DisableOutside(canvas); panel.Refresh(); panel.FocusFirst();
        }

        private void Update()
        {
            if (openedFromRoom) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        private void Build()
        {
            var card = Panel(transform, "SettingsCard", new Vector2(700, 570), new Vector2(.5f, .5f), Vector2.zero, ColorOf("14343A"));
            Label(card, "Title", "Settings", new Vector2(0, 215), new Vector2(580, 52), 39, ColorOf("F6F3E9"), true);
            Label(card, "Subtitle", "Tune the sound for your room.", new Vector2(0, 170), new Vector2(580, 34), 22, ColorOf("B8CBC5"));
            music = Row(card, "Music", 105, () => GameAudio.SetMusicGain(GameAudio.MusicGain - .1f), () => GameAudio.SetMusicGain(GameAudio.MusicGain + .1f), out musicSlider);
            effects = Row(card, "Sound effects", 25, () => GameAudio.SetSfxGain(GameAudio.SfxGain - .1f), () => GameAudio.SetSfxGain(GameAudio.SfxGain + .1f), out effectsSlider);
            musicSlider.onValueChanged.AddListener(value => { GameAudio.SetMusicGain(value); music.text = Mathf.RoundToInt(value * 100) + "%"; });
            effectsSlider.onValueChanged.AddListener(value => { GameAudio.SetSfxGain(value); effects.text = Mathf.RoundToInt(value * 100) + "%"; });
            mute = Label(card, "MuteValue", "", new Vector2(90, -55), new Vector2(180, 38), 22, ColorOf("B9E472"), true);
            Button(card, "Mute", "Mute toggle", new Vector2(-160, -55), new Vector2(220, 44), () => { GameAudio.ToggleMute(); Refresh(); });
            motion = Label(card, "MotionValue", "", new Vector2(90, -115), new Vector2(180, 38), 22, ColorOf("B9E472"), true);
            Button(card, "Motion", "Reduced motion", new Vector2(-160, -115), new Vector2(220, 44), () => { ReducedMotion = !ReducedMotion; Refresh(); });
            Label(card, "DisplayNote", "Display size follows Unity Game view in Editor.", new Vector2(0, -170), new Vector2(580, 32), 20, ColorOf("B8CBC5"));
            Button(card, "Defaults", "Restore defaults", new Vector2(-125, -225), new Vector2(230, 48), () =>
            {
                GameAudio.SetMusicGain(.25f); GameAudio.SetSfxGain(.65f); GameAudio.SetMuted(false); ReducedMotion = false; Refresh();
            });
            Button(card, "Close", "Done", new Vector2(150, -225), new Vector2(230, 48), Close);
        }

        private TMP_Text Row(Transform parent, string name, float y, UnityEngine.Events.UnityAction decrease, UnityEngine.Events.UnityAction increase, out UnityEngine.UI.Slider slider)
        {
            Label(parent, name, name, new Vector2(-190, y), new Vector2(200, 36), 23, ColorOf("F6F3E9"));
            Button(parent, name + "Minus", "-", new Vector2(-45, y), new Vector2(44, 44), () => { decrease(); Refresh(); });
            slider = Slider(parent, name + "Slider", new Vector2(75, y));
            Button(parent, name + "Plus", "+", new Vector2(195, y), new Vector2(44, 44), () => { increase(); Refresh(); });
            var value = Label(parent, name + "Value", "", new Vector2(265, y), new Vector2(70, 38), 22, ColorOf("B9E472"), true);
            return value;
        }

        private UnityEngine.UI.Slider Slider(Transform parent, string name, Vector2 position)
        {
            var root = Panel(parent, name, new Vector2(170, 16), new Vector2(.5f, .5f), position, ColorOf("31565B"));
            var fill = Panel(root, "Fill", new Vector2(160, 14), new Vector2(.5f, .5f), Vector2.zero, ColorOf("B9E472"));
            fill.anchorMin = new Vector2(0, 0); fill.anchorMax = new Vector2(1, 1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var handle = Panel(root, "Handle", new Vector2(22, 22), new Vector2(.5f, .5f), Vector2.zero, ColorOf("F6F3E9"));
            var slider = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
            slider.minValue = 0f; slider.maxValue = 1f;
            return slider;
        }

        private void Refresh()
        {
            music.text = Mathf.RoundToInt(GameAudio.MusicGain * 100) + "%";
            effects.text = Mathf.RoundToInt(GameAudio.SfxGain * 100) + "%";
            musicSlider.SetValueWithoutNotify(GameAudio.MusicGain);
            effectsSlider.SetValueWithoutNotify(GameAudio.SfxGain);
            mute.text = GameAudio.IsMuted ? "OFF" : "ON";
            motion.text = ReducedMotion ? "ON" : "OFF";
        }

        private void Close()
        {
            foreach (var pair in outsideControls) if (pair.Key != null) pair.Key.interactable = pair.Value;
            outsideControls.Clear();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(previousFocus);
            gameObject.SetActive(false);
        }

        private void DisableOutside(GameObject canvas)
        {
            outsideControls.Clear();
            foreach (var selectable in canvas.GetComponentsInChildren<UnityEngine.UI.Selectable>(true))
            {
                if (selectable.transform.IsChildOf(transform)) continue;
                outsideControls[selectable] = selectable.interactable;
                selectable.interactable = false;
            }
        }

        private void FocusFirst()
        {
            var first = transform.Find("SettingsCard/MusicSlider");
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private RectTransform Panel(Transform parent, string name, Vector2 size, Vector2 anchor, Vector2 position, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor; rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = color;
            if (rounded != null) { image.sprite = rounded; image.type = UnityEngine.UI.Image.Type.Sliced; }
            return rect;
        }

        private TMP_Text Label(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, Color color, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>(); text.font = font; text.text = value; text.fontSize = fontSize;
            text.color = color; text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.alignment = TextAlignmentOptions.MidlineLeft; text.raycastTarget = false; return text;
        }

        private UnityEngine.UI.Button Button(Transform parent, string name, string value, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var rect = Panel(parent, name, size, new Vector2(.5f, .5f), position, ColorOf("1C464E"));
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
            button.onClick.AddListener(GameAudio.PlayUiClick);
            button.onClick.AddListener(action);
            var text = Label(rect, "Label", value, Vector2.zero, size - new Vector2(10, 0), 18, ColorOf("F6F3E9"), true);
            text.alignment = TextAlignmentOptions.Center;
            return button;
        }

        private static Color ColorOf(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }
    }
}
