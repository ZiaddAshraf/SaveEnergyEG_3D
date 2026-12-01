using UnityEngine;

namespace SaveEnergyEG
{
    public static class DisplayBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void UseNativeFullScreen()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var display = Screen.currentResolution;
            Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
#endif
        }
    }
}
