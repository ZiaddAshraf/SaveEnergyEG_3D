using TMPro;
using UnityEngine;

namespace SaveEnergyEG
{
    // Shared countdown presentation for all rooms.
    public static class CountdownHud
    {
        private static readonly Color NormalColor = new Color32(16, 47, 59, 255);
        private static readonly Color WarningColor = new Color32(177, 64, 42, 255);
        private static readonly Color WarningPulseColor = new Color32(238, 103, 65, 255);

        public static void Refresh(TMP_Text timerText, int seconds, ref int displayedSeconds)
        {
            if (seconds != displayedSeconds)
            {
                bool decreased = displayedSeconds > 0 && seconds < displayedSeconds;
                displayedSeconds = seconds;
                if (timerText != null) timerText.text = seconds + "s";
                if (decreased && seconds <= 10 && seconds > 0)
                {
                    GameAudio.PlayTick();
                }
            }

            if (timerText == null) return;

            if (seconds <= 10 && seconds > 0)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
                timerText.color = Color.Lerp(WarningColor, WarningPulseColor, pulse);
            }
            else
            {
                timerText.color = seconds == 0 ? WarningColor : NormalColor;
            }
        }
    }
}
