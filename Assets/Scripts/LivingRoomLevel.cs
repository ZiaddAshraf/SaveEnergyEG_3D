using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SaveEnergyEG
{
    // Owns Level 1 (Living Room) round state, 45s timer, energy stats, and win/loss panels.
    public class LivingRoomLevel : MonoBehaviour, IEnergyLevel
    {
        [Header("Level Settings")]
        [SerializeField, Min(1)] private float timeLimit = 30f;
        [SerializeField] private EnergyAppliance[] appliances;
        [SerializeField] private PlayerController player;

        [Header("HUD Elements")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text savedText;
        [SerializeField] private TMP_Text consumptionText;
        [SerializeField] private TMP_Text countText;

        [Header("Result Modals")]
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text victorySummary;
        [SerializeField] private TMP_Text gameOverSummary;
        [SerializeField] private GameObject victoryFirstButton;
        [SerializeField] private GameObject gameOverFirstButton;

        private const int PointsPerAppliance = 10;
        private float deadline;
        private float finishedTime;
        private int totalEnergy;
        private int displayedSeconds = -1;

        public int Score { get; private set; }
        public void AddScore(int amount) { Score = Mathf.Max(0, Score + amount); RefreshHud(); }
        public int SwitchedOffCount { get; private set; }
        public int EnergySaved { get; private set; }
        public int EnergyConsumption => Mathf.Max(0, totalEnergy - EnergySaved);
        public bool HasEnded { get; private set; }
        public bool DidWin { get; private set; }
        public float RemainingSeconds
        {
            get
            {
                if (HasEnded) return finishedTime;
                if (deadline <= 0f) deadline = Time.time + timeLimit;
                return Mathf.Max(0, deadline - Time.time);
            }
        }

        private void Awake()
        {
            // Phase9MissionRuntime owns the playable room and its appliances.
            enabled = false;
        }

        public void ResetRound()
        {
            Time.timeScale = 1f;
            ComboManager.Reset();
            if (EnergySurgeManager.Current != null) EnergySurgeManager.Current.ResetSurgeState();
            deadline = Time.time + timeLimit;
            HasEnded = false;
            DidWin = false;
            Score = 0;
            SwitchedOffCount = 0;
            EnergySaved = 0;
            displayedSeconds = -1;

            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);

            if (player == null)
            {
                player = FindAnyObjectByType<PlayerController>();
            }
            if (player != null) player.SetCanMove(true);

            totalEnergy = 0;
            if (appliances != null)
            {
                foreach (var appliance in appliances)
                {
                    if (appliance != null)
                    {
                        totalEnergy += appliance.EnergyUnits;
                        appliance.Initialize(this);
                    }
                }
            }

            RefreshHud();
            RefreshTimer();
        }

        private void Update()
        {
            if (Phase9MissionRuntime.Current != null) return;
            if (HasEnded) return;
            RefreshTimer();
            if (RemainingSeconds <= 0) Finish(false);
        }

        public void TrySwitchOff(EnergyAppliance appliance)
        {
            if (HasEnded || appliance == null || !appliance.IsOn) return;
            if (RemainingSeconds <= 0) { Finish(false); return; }
            if (appliances != null && System.Array.IndexOf(appliances, appliance) < 0) return;

            var combo = ComboManager.EvaluateTurnOff(appliance.transform.position);
            appliance.ShowSwitchedOff(combo.label, combo.color);
            Score += combo.totalPoints;
            SwitchedOffCount++;
            EnergySaved += appliance.EnergyUnits;
            RefreshHud();
            Debug.Log("[Save Energy EG] " + appliance.ApplianceName + " turned OFF. Combo=" + combo.comboLevel + ", Score=" + Score + ", saved=" + EnergySaved + ", consumption=" + EnergyConsumption);

            if (appliances != null && SwitchedOffCount >= appliances.Length)
            {
                Finish(true);
            }
        }

        public void TrySwitchOn(EnergyAppliance appliance)
        {
            if (HasEnded || appliance == null || appliance.IsOn) return;
            if (RemainingSeconds <= 0) { Finish(false); return; }
            if (appliances != null && System.Array.IndexOf(appliances, appliance) < 0) return;

            appliance.ShowSwitchedOn();
            Score = Mathf.Max(0, Score - PointsPerAppliance);
            SwitchedOffCount = Mathf.Max(0, SwitchedOffCount - 1);
            EnergySaved = Mathf.Max(0, EnergySaved - appliance.EnergyUnits);
            RefreshHud();
            Debug.Log("[Save Energy EG] " + appliance.ApplianceName + " turned back ON. Score=" + Score + ", saved=" + EnergySaved + ", consumption=" + EnergyConsumption);
        }

        private void RefreshHud()
        {
            int maxAppliances = appliances != null ? appliances.Length : 4;
            int maxScore = maxAppliances * PointsPerAppliance;

            if (scoreText != null) scoreText.text = Score + " / " + maxScore;
            if (savedText != null) savedText.text = EnergySaved + " units";
            if (consumptionText != null) consumptionText.text = EnergyConsumption + " units";
            if (countText != null) countText.text = SwitchedOffCount + " / " + maxAppliances;
        }

        private void RefreshTimer()
        {
            int seconds = Mathf.CeilToInt(RemainingSeconds);
            CountdownHud.Refresh(timerText, seconds, ref displayedSeconds);
        }

        public void Finish(bool won)
        {
            if (HasEnded) return;

            finishedTime = RemainingSeconds;
            HasEnded = true;
            DidWin = won;
            RefreshTimer();
            GameAudio.PlayResult(won);

            if (player != null)
            {
                player.SetCanMove(false);
            }

            // Hide all prompts
            if (appliances != null)
            {
                foreach (var app in appliances)
                {
                    if (app != null) app.SetPromptVisible(false);
                }
            }

            int maxAppliances = appliances != null ? appliances.Length : 4;
            int maxScore = maxAppliances * PointsPerAppliance;

            if (won)
            {
                int stars = GameProgress.RecordWin("Level1", Score, maxScore, finishedTime, timeLimit);
                string rank = GameProgress.GetEcoRank(stars);
                if (victorySummary != null)
                    victorySummary.text = rank + "\nFinal score: " + Score + " / " + maxScore + "  •  Time left: " + Mathf.CeilToInt(finishedTime) + "s\nTotal energy saved: " + EnergySaved + " simulated units";
                if (victoryPanel != null) victoryPanel.SetActive(true);
                if (EventSystem.current != null && victoryFirstButton != null)
                    EventSystem.current.SetSelectedGameObject(victoryFirstButton);
            }
            else
            {
                if (gameOverSummary != null)
                    gameOverSummary.text = "Final score: " + Score + " / " + maxScore + "\nYou switched off " + SwitchedOffCount + " of " + maxAppliances + " appliances.";
                if (gameOverPanel != null) gameOverPanel.SetActive(true);
                if (EventSystem.current != null && gameOverFirstButton != null)
                    EventSystem.current.SetSelectedGameObject(gameOverFirstButton);
            }

            Debug.Log("[Save Energy EG] Round Ended: " + (won ? "VICTORY" : "GAME OVER") + ". Score=" + Score + ", energy saved=" + EnergySaved + " simulated units.");
        }
    }
}
