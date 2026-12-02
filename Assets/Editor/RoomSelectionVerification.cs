using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SaveEnergyEG.Editor
{
    public static class RoomSelectionVerification
    {
        public static void VerifyAndBuild()
        {
            RoomSelectionAssetPrep.Prepare();
            Verify();
            CommandLineBuild.BuildWindows();
        }

        [MenuItem("Save Energy EG/Verify Room Selection States")]
        public static void Verify()
        {
            foreach (var size in new[] { new Vector2(1600, 900), new Vector2(1280, 720), new Vector2(1024, 768), new Vector2(800, 600), new Vector2(2560, 1080) })
            {
                float scale = Phase9MenuUI.SelectionScale(size.x, size.y);
                if (1600f * scale > size.x + .01f || 900f * scale > size.y + .01f)
                    throw new InvalidOperationException("Room selection exceeds " + size);
            }
            CheckState("empty", RoomSelectionViewState.Create(
                new[] { false, false, false }, new[] { 0, 0, 0 }, new[] { 0, 0, 0 }, new[] { false, false, false }),
                "Choose your\nnext room.", "0 / 3", 0);
            CheckState("partial", RoomSelectionViewState.Create(
                new[] { true, false, false }, new[] { 4, 0, 0 }, new[] { 410, 0, 0 }, new[] { true, false, false }),
                "Choose your\nnext room.", "1 / 3", 1);
            CheckState("complete", RoomSelectionViewState.Create(
                new[] { true, true, true }, new[] { 5, 5, 5 }, new[] { 486, 487, 647 }, new[] { true, true, true }),
                "All rooms\ncompleted!", "3 / 3", -1);
            CheckState("improve", RoomSelectionViewState.Create(
                new[] { true, true, true }, new[] { 5, 4, 3 }, new[] { 486, 400, 300 }, new[] { true, true, true }),
                "All rooms\ncompleted!", "3 / 3", 2);
            Debug.Log("ROOM_SELECTION_VERIFICATION: empty, partial, complete, improve passed");
        }

        private static void CheckState(string name, RoomSelectionViewState state, string title, string counter, int recommended)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/LevelSelection.unity");
            var canvas = GameObject.Find("Save Energy EG UI");
            if (canvas == null) throw new InvalidOperationException(name + ": Canvas missing");
            var content = canvas.transform.Find("Content");
            if (content == null) throw new InvalidOperationException(name + ": Content missing");
            var host = new GameObject("RoomSelectionVerificationHost");
            var ui = host.AddComponent<Phase9MenuUI>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            SetField(ui, "canvas", canvas);
            SetField(ui, "content", content);
            SetField(ui, "font", content.GetComponentInChildren<TMP_Text>(true)?.font);
            SetField(ui, "rounded", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/RoundedPanel.png"));
            SetField(ui, "starSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/RoomSelectionStar.png"));
            SetField(ui, "checkSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/RoomSelectionCheck.png"));
            typeof(Phase9MenuUI).GetMethod("BuildLevelSelection", flags)?.Invoke(ui, new object[] { state });

            AssertText(content.Find("Title"), title, name);
            AssertText(content.Find("ProgressValue"), counter, name);
            if (state.TotalStars == 15 && !ReadText(content.Find("Subtitle")).Contains("15 stars"))
                throw new InvalidOperationException(name + ": congratulatory message missing");
            var fill = content.Find("ProgressFill") as RectTransform;
            if ((state.CompletedCount == 0) != (fill == null))
                throw new InvalidOperationException(name + ": progress bar state wrong");
            if (fill != null && Mathf.Abs(fill.sizeDelta.x - 470f * state.CompletedCount / 3f) > 1f)
                throw new InvalidOperationException(name + ": progress bar width wrong");

            for (int room = 0; room < 3; room++)
            {
                var card = content.Find("LevelCards/Level" + (room + 1) + "Card");
                if (card == null) throw new InvalidOperationException(name + ": card missing");
                AssertText(card.Find("Number"), "0" + (room + 1) + "  /  " + state.Tag(room), name);
                AssertText(card.Find("PlayLevel" + (room + 1) + "/Label"), state.Cleared[room] ? "REPLAY  →" : "PLAY  →", name);
                if ((card.Find("CompletionBadge") != null) != state.Cleared[room])
                    throw new InvalidOperationException(name + ": checkmark state wrong");
                if (state.Cleared[room] && card.Find("CompletionBadge/Checkmark")?.GetComponent<Image>()?.sprite == null)
                    throw new InvalidOperationException(name + ": checkmark icon missing");
                var preview = card.Find("RoomArt/RoomSnapshot")?.GetComponent<Image>();
                if (preview == null || preview.sprite == null)
                    throw new InvalidOperationException(name + ": 3D preview missing");
                var button = card.Find("PlayLevel" + (room + 1))?.GetComponent<Button>();
                if (button == null || button.onClick.GetPersistentEventCount() == 0)
                    throw new InvalidOperationException(name + ": room navigation missing");
                for (int star = 0; star < 5; star++)
                {
                    var image = card.Find("RatingStar" + star)?.GetComponent<Image>();
                    if (image == null || image.sprite == null)
                        throw new InvalidOperationException(name + ": star icon missing");
                    bool earned = star < state.Stars[room];
                    if (earned != (image.color.r > .6f))
                        throw new InvalidOperationException(name + ": star rating wrong");
                }
                bool highlighted = card.GetComponent<Image>().color.r > .11f;
                if (highlighted != (room == recommended))
                    throw new InvalidOperationException(name + ": recommendation highlight wrong");
                var cardRect = card as RectTransform;
                var artRect = card.Find("RoomArt") as RectTransform;
                var titleRect = card.Find("Room") as RectTransform;
                if (cardRect == null || artRect == null || titleRect == null ||
                    artRect.anchoredPosition.x + artRect.sizeDelta.x / 2f >= titleRect.anchoredPosition.x - titleRect.sizeDelta.x / 2f)
                    throw new InvalidOperationException(name + ": preview overlaps room title");
            }
        }

        private static void SetField(object target, string field, object value)
        {
            typeof(Phase9MenuUI).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(target, value);
        }

        private static string ReadText(Transform target) => target?.GetComponent<TMP_Text>()?.text ?? "";
        private static void AssertText(Transform target, string expected, string state)
        {
            if (ReadText(target) != expected) throw new InvalidOperationException(state + ": expected " + expected + ", got " + ReadText(target));
        }
    }
}
