using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class RemoveObsoleteRoomElements
    {
        public static void Apply()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string name in new[] { "Level1_LivingRoom", "Level2_Kitchen", "Level3_Bedroom" })
                {
                    var scene = EditorSceneManager.OpenScene("Assets/Scenes/" + name + ".unity");
                    foreach (var hazard in UnityEngine.Object.FindObjectsByType<RoboVacHazard>(FindObjectsInactive.Include))
                        UnityEngine.Object.DestroyImmediate(hazard.gameObject);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }

                var menu = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
                foreach (var label in UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include))
                {
                    if (label.text.Contains("Avoid roaming robot vacuum hazards!"))
                        label.text = label.text.Replace("Avoid roaming robot vacuum hazards!", "Explore each room and switch off unnecessary devices.");
                    if (label.text.Contains("Chain Combos & Surges"))
                        label.text = label.text.Replace("Chain Combos & Surges", "Make Smart Choices");
                    if (label.text.Contains("Defuse Voltage Surges within 8s!"))
                        label.text = label.text.Replace("Turn off devices in rapid succession for Combo multipliers. Defuse Voltage Surges within 8s!", "Switch off idle devices, but keep essential ones such as the fridge running.");
                }
                EditorSceneManager.MarkSceneDirty(menu);
                EditorSceneManager.SaveScene(menu);
            }
            finally
            {
                if (setup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
            Debug.Log("Removed obsolete vacuum hazards and updated the menu help text.");
        }
    }
}
