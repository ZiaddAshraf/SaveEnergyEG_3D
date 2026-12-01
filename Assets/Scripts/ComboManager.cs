using System;
using UnityEngine;

namespace SaveEnergyEG
{
    /// <summary>
    /// Tracks rapid appliance turn-offs within a 4-second decay window.
    /// Rewards combos with ascending procedural chimes and scaling bonus score points.
    /// </summary>
    public static class ComboManager
    {
        private const float ComboWindow = 4.2f;
        private static float lastTurnOffTime = -999f;
        private static int currentCombo = 0;

        public static int CurrentCombo => (Time.time - lastTurnOffTime <= ComboWindow) ? currentCombo : 0;
        public static float ComboTimeRemaining => Mathf.Max(0f, ComboWindow - (Time.time - lastTurnOffTime));
        public static bool IsComboActive => CurrentCombo >= 2;

        public static event Action<int, int> OnComboScored; // (comboCount, bonusPoints)

        public static void Reset()
        {
            lastTurnOffTime = -999f;
            currentCombo = 0;
        }

        public static (int totalPoints, int bonusPoints, int comboLevel, string label, Color32 color) EvaluateTurnOff(Vector3 worldPos)
        {
            float now = Time.time;
            if (now - lastTurnOffTime <= ComboWindow)
            {
                currentCombo++;
            }
            else
            {
                currentCombo = 1;
            }

            lastTurnOffTime = now;
            int basePoints = 10;
            int bonus = 0;
            string label;
            Color32 color;

            if (currentCombo >= 2)
            {
                bonus = (currentCombo - 1) * 5;
                label = $"COMBO x{currentCombo}! +{basePoints + bonus}";
                color = new Color32(251, 191, 36, 255); // Vibrant Gold
                GameAudio.PlayCombo(currentCombo);
                if (RoomAtmosphere.Current != null)
                {
                    RoomAtmosphere.Current.ShakeCamera(0.12f, 0.08f);
                    RoomAtmosphere.Current.SpawnBurst(worldPos, true);
                }
            }
            else
            {
                label = "+10 NICE SAVE!";
                color = new Color32(74, 222, 128, 255); // Eco Emerald Lime
            }

            OnComboScored?.Invoke(currentCombo, bonus);
            return (basePoints + bonus, bonus, currentCombo, label, color);
        }
    }
}
