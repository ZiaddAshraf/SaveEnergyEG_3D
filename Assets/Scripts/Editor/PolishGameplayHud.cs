using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SaveEnergyEG.Editor
{
    // Re-skins serialized HUD objects in place; gameplay references and button events survive.
    public static class PolishGameplayHud
    {
        private static readonly string[] SceneNames = { "Level1_LivingRoom", "Level2_Kitchen", "Level3_Bedroom" };
        private static readonly Color Ink = ColorOf("10272C");
        private static readonly Color Deep = ColorOf("0A1D22");
        private static readonly Color Surface = ColorOf("14343A");
        private static readonly Color Cream = ColorOf("F6F3E9");
        private static readonly Color Lime = ColorOf("B9E472");
        private static readonly Color Muted = ColorOf("A9BDB7");

        [MenuItem("Save Energy EG/Polish Gameplay HUDs")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before polishing HUDs.");
            EditorSceneManager.SaveOpenScenes();
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string sceneName in SceneNames)
                {
                    var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + sceneName + ".unity");
                    ApplyToCurrentScene(scene, sceneName);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log("SAVE_ENERGY_HUD_POLISHED: " + sceneName);
                }
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        public static void ApplyToCurrentScene(UnityEngine.SceneManagement.Scene scene, string sceneName)
        {
            var canvas = GameObject.Find("Save Energy EG UI");
            if (canvas == null) throw new InvalidOperationException(sceneName + ": UI canvas is missing.");
            var gameplay = canvas.transform.Find(sceneName == "Level1_LivingRoom" ? "LivingRoomGameplay" : sceneName == "Level2_Kitchen" ? "KitchenGameplay" : "BedroomGameplay");
            var hud = gameplay != null ? gameplay.Find("TopHUD") : null;
            if (hud == null) throw new InvalidOperationException(sceneName + ": TopHUD is missing.");

            var backdrop = hud.GetComponent<Image>();
            if (backdrop == null) backdrop = hud.gameObject.AddComponent<Image>();
            backdrop.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/RoundedPanel.png");
            backdrop.type = Image.Type.Sliced;
            backdrop.color = Deep;
            backdrop.raycastTarget = false;

            if (sceneName != "Level1_LivingRoom")
            {
                Place(hud, "MissionCard", -195, 360);
                Place(hud, "ScoreCard", 72, 138);
                Place(hud, "TimeCard", 224, 138);
                Place(hud, "SavedCard", 376, 138);
                Place(hud, "ConsumptionCard", 528, 138);
                Place(hud, "BackToLevels", 696, 102);
                var mission = hud.Find("MissionCard/MissionText") as RectTransform;
                if (mission != null) mission.sizeDelta = new Vector2(345, mission.sizeDelta.y);
            }
            else
            {
                Place(hud, "ControlsHint", -185, 290);
                Place(hud, "ScoreCard", 48, 138);
                Place(hud, "TimeCard", 204, 138);
                Place(hud, "SavedCard", 360, 138);
                Place(hud, "ConsumptionCard", 516, 138);
                Place(hud, "BackToLevels", 692, 104);
            }

            foreach (Transform child in hud)
            {
                var image = child.GetComponent<Image>();
                if (image != null)
                {
                    if (child.name == "BackToLevels" || child.name == "TimeCard") image.color = Lime;
                    else image.color = Surface;
                }

                foreach (var label in child.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (child.name == "BackToLevels" || child.name == "TimeCard") label.color = Ink;
                    else if (label.name == "Brand" || label.name == "Heading") label.color = Lime;
                    else if (label.name == "MoveHint") label.color = Muted;
                    else label.color = Cream;
                    if (label.name == "Value")
                        label.fontSize = child.name == "ConsumptionCard" ? 17 : child.name == "SavedCard" ? 19 : 21;
                }
            }
        }

        private static void Place(Transform parent, string childName, float x, float width)
        {
            var rect = parent.Find(childName) as RectTransform;
            if (rect == null) throw new InvalidOperationException("Missing HUD element: " + childName);
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
        }

        private static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }
    }
}
