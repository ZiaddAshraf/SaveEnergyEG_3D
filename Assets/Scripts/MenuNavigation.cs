using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG
{
    // Shared by all five scenes. Only handles menus, never gameplay.
    public class MenuNavigation : MonoBehaviour
    {
        [SerializeField] private GameObject firstSelected;
        [SerializeField] private CanvasGroup menuContent;
        [SerializeField] private GameObject howToPlayPanel;
        [SerializeField] private GameObject closeHelpButton;
        [SerializeField] private GameObject helpButton;

        private void Start()
        {
            Select(firstSelected);
        }

        public void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            if (sceneName == "Level1_LivingRoom") Phase9Progress.Select(0, 0);
            else if (sceneName == "Level2_Kitchen") Phase9Progress.Select(1, 0);
            else if (sceneName == "Level3_Bedroom") Phase9Progress.Select(2, 0);
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("Scene is missing from Build Settings: " + sceneName);
                return;
            }
            SceneManager.LoadScene(sceneName);
        }

        public void OpenHowToPlay()
        {
            menuContent.interactable = false;
            menuContent.blocksRaycasts = false;
            howToPlayPanel.SetActive(true);
            Select(closeHelpButton);
        }

        public void CloseHowToPlay()
        {
            howToPlayPanel.SetActive(false);
            menuContent.interactable = true;
            menuContent.blocksRaycasts = true;
            Select(helpButton);
        }

        public void ToggleAudio()
        {
            GameAudio.ToggleMute();
        }

        public void SelectPreviewRoom(int index)
        {
            var anim = FindAnyObjectByType<MenuAnimator>();
            if (anim != null) anim.SetPreviewRoom(index, manual: true);
        }

        public void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void Select(GameObject target)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(target);
        }
    }
}
