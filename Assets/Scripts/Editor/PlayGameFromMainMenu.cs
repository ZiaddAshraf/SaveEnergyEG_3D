using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SaveEnergyEG.Editor
{
    public static class PlayGameFromMainMenu
    {
        private const string MainMenuScene = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Save Energy EG/Play Game From Main Menu", false, 0)]
        private static void Play()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorSceneManager.OpenScene(MainMenuScene);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Save Energy EG/Play Game From Main Menu", true)]
        private static bool CanPlay()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode &&
                   AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScene) != null;
        }
    }
}
