using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SaveEnergyEG
{
    // Owns Level 2 (Kitchen) round state, 60s timer, educational energy balance,
    // refrigerator penalty rules, and victory/game-over evaluation.
    public class KitchenLevel : MonoBehaviour, IEnergyLevel
    {
        [Header("Level Settings")]
        [SerializeField, Min(1)] private float timeLimit = 35f;
        [SerializeField] private EnergyAppliance[] targetAppliances; // Microwave, Oven, Light, Kettle
        [SerializeField] private EnergyAppliance refrigerator;      // Must remain ON
        [SerializeField] private PlayerController player;

        [Header("HUD Elements")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text savedText;
        [SerializeField] private TMP_Text consumptionText;
        [SerializeField] private TMP_Text missionProgressText;
        [SerializeField] private GameObject warningBanner;
        [SerializeField] private TMP_Text warningBannerText;

        [Header("Result Modals")]
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text victorySummary;
        [SerializeField] private TMP_Text gameOverSummary;
        [SerializeField] private GameObject victoryFirstButton;
        [SerializeField] private GameObject gameOverFirstButton;

        private const int PointsPerAppliance = 50;
        private const int PenaltyPoints = 10;

        private float deadline;
        private float finishedTime;
        private int totalEnergy;
        private int displayedSeconds = -1;
        private bool refrigeratorPenaltyActive;
        private int penaltyDeducted;
        private readonly HashSet<EnergyAppliance> scoredAppliances = new HashSet<EnergyAppliance>();

        public int Score { get; private set; }
        public void AddScore(int amount) { Score = Mathf.Max(0, Score + amount); RefreshHud(); }
        public int SwitchedOffCount => scoredAppliances.Count;
        public int EnergySaved { get; private set; }
        public int EnergyConsumption => Mathf.Max(0, totalEnergy - EnergySaved);
        public bool HasEnded { get; private set; }
        public bool DidWin { get; private set; }
        public bool IsFridgeOn => refrigerator != null && refrigerator.IsOn;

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
            enabled = false;
        }

        private void Start()
        {
            if (enabled) ResetRound();
        }

        private void Update()
        {
            if (Phase9MissionRuntime.Current != null) return;
            if (HasEnded) return;
            RefreshTimer();
            if (RemainingSeconds <= 0) Finish(false);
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
            EnergySaved = 0;
            displayedSeconds = -1;
            refrigeratorPenaltyActive = false;
            penaltyDeducted = 0;
            scoredAppliances.Clear();

            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (warningBanner != null) warningBanner.SetActive(false);

            if (player == null)
            {
                player = FindAnyObjectByType<PlayerController>();
            }
            if (player != null) player.SetCanMove(true);

            totalEnergy = 0;

            if (targetAppliances != null)
            {
                foreach (var appliance in targetAppliances)
                {
                    if (appliance != null)
                    {
                        totalEnergy += appliance.EnergyUnits;
                        appliance.Initialize(this);
                    }
                }
            }

            if (refrigerator != null)
            {
                totalEnergy += refrigerator.EnergyUnits;
                refrigerator.Initialize(this);
            }

            RefreshHud();
            RefreshTimer();
        }

        public void TrySwitchOff(EnergyAppliance appliance)
        {
            if (HasEnded || appliance == null || !appliance.IsOn) return;
            if (RemainingSeconds <= 0) { Finish(false); return; }

            // Case A: Player turned OFF the Refrigerator (Essential appliance penalty!)
            if (appliance == refrigerator)
            {
                ComboManager.Reset();
                refrigeratorPenaltyActive = true;
                penaltyDeducted = Mathf.Min(Score, PenaltyPoints);
                Score -= penaltyDeducted;
                EnergySaved += appliance.EnergyUnits;

                appliance.ShowSwitchedOff("-10 PENALTY! FRIDGE MUST STAY ON!", new Color32(230, 45, 45, 255));
                if (warningBanner != null)
                {
                    warningBanner.SetActive(true);
                    if (warningBannerText != null)
                        warningBannerText.text = "FOOD SPOILAGE WARNING! Refrigerator must stay ON!";
                }

                RefreshHud();
                Debug.LogWarning("[Save Energy EG] Penalty! Refrigerator switched OFF. Food at risk. Score=" + Score);
                return;
            }

            // Case B: Player turned OFF an unnecessary target appliance
            if (targetAppliances != null && System.Array.IndexOf(targetAppliances, appliance) >= 0)
            {
                var combo = ComboManager.EvaluateTurnOff(appliance.transform.position);
                if (!scoredAppliances.Contains(appliance))
                {
                    scoredAppliances.Add(appliance);
                    Score += combo.totalPoints;
                    EnergySaved += appliance.EnergyUnits;
                }

                appliance.ShowSwitchedOff(combo.label, combo.color);
                RefreshHud();
                Debug.Log("[Save Energy EG] " + appliance.ApplianceName + " turned OFF. Combo=" + combo.comboLevel + ", Score=" + Score + ", saved=" + EnergySaved + ", consumption=" + EnergyConsumption);

                // Check Victory: all target appliances OFF and Refrigerator is ON!
                CheckVictoryCondition();
            }
        }

        public void TrySwitchOn(EnergyAppliance appliance)
        {
            if (HasEnded || appliance == null || appliance.IsOn) return;
            if (RemainingSeconds <= 0) { Finish(false); return; }

            // Case A: Player turned the Refrigerator back ON (Restore safe condition)
            if (appliance == refrigerator)
            {
                if (refrigeratorPenaltyActive)
                {
                    refrigeratorPenaltyActive = false;
                    Score += penaltyDeducted;
                    penaltyDeducted = 0;
                }

                EnergySaved = Mathf.Max(0, EnergySaved - appliance.EnergyUnits);
                appliance.ShowSwitchedOn("+10 RESTORED! FOOD SAFE", new Color32(20, 140, 80, 255));

                if (warningBanner != null)
                {
                    warningBanner.SetActive(false);
                }

                RefreshHud();
                Debug.Log("[Save Energy EG] Refrigerator restored! Food is safe. Score=" + Score);

                // Re-evaluate victory if all targets were already off
                CheckVictoryCondition();
                return;
            }

            // Case B: Player turned an unnecessary appliance back ON
            if (targetAppliances != null && System.Array.IndexOf(targetAppliances, appliance) >= 0)
            {
                if (scoredAppliances.Contains(appliance))
                {
                    scoredAppliances.Remove(appliance);
                    Score = Mathf.Max(0, Score - PointsPerAppliance);
                    EnergySaved = Mathf.Max(0, EnergySaved - appliance.EnergyUnits);
                }

                appliance.ShowSwitchedOn("TURNED ON / -" + appliance.EnergyUnits + " units", new Color32(210, 80, 40, 255));
                RefreshHud();
                Debug.Log("[Save Energy EG] " + appliance.ApplianceName + " turned back ON. Score=" + Score + ", saved=" + EnergySaved);
            }
        }

        private void CheckVictoryCondition()
        {
            int targetCount = targetAppliances != null ? targetAppliances.Length : 4;
            if (scoredAppliances.Count >= targetCount && IsFridgeOn)
            {
                Finish(true);
            }
        }

        private void RefreshHud()
        {
            int targetCount = targetAppliances != null ? targetAppliances.Length : 4;
            int maxScore = targetCount * PointsPerAppliance;

            if (scoreText != null) scoreText.text = Score + " / " + maxScore;
            if (savedText != null) savedText.text = EnergySaved + " units";
            if (consumptionText != null) consumptionText.text = EnergyConsumption + " units";

            if (missionProgressText != null)
            {
                string fridgeStatus = IsFridgeOn ? "<color=#B9E472>Fridge: ON (Safe)</color>" : "<color=#FF7B6B>Fridge: OFF (SPOILING!)</color>";
                missionProgressText.text = "Appliances Off: " + scoredAppliances.Count + " / " + targetCount + "  •  " + fridgeStatus;
            }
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

            // Hide prompts
            if (targetAppliances != null)
            {
                foreach (var app in targetAppliances)
                {
                    if (app != null) app.SetPromptVisible(false);
                }
            }
            if (refrigerator != null) refrigerator.SetPromptVisible(false);

            int targetCount = targetAppliances != null ? targetAppliances.Length : 4;
            int maxScore = targetCount * PointsPerAppliance;

            if (won)
            {
                int stars = GameProgress.RecordWin("Level2", Score, maxScore, finishedTime, timeLimit);
                string rank = GameProgress.GetEcoRank(stars);
                if (victorySummary != null)
                {
                    victorySummary.text = rank + "\nFinal score: " + Score + " / " + maxScore + "  •  Time left: " + Mathf.CeilToInt(finishedTime) + "s" +
                                          "\nTotal energy saved: " + EnergySaved + " simulated units" +
                                          "\nGreat job! You eliminated idle power while keeping the fridge cold!";
                }
                if (victoryPanel != null) victoryPanel.SetActive(true);
                if (EventSystem.current != null && victoryFirstButton != null)
                    EventSystem.current.SetSelectedGameObject(victoryFirstButton);
            }
            else
            {
                if (gameOverSummary != null)
                {
                    if (!IsFridgeOn)
                    {
                        gameOverSummary.text = "Food Spoilage!\nThe refrigerator was switched off, putting food at risk.\nAlways keep essential cooling appliances running!";
                    }
                    else
                    {
                        gameOverSummary.text = "Time's Up!\nYou switched off " + scoredAppliances.Count + " of " + targetCount + " unnecessary appliances.\nFinal score: " + Score + " / " + maxScore;
                    }
                }
                if (gameOverPanel != null) gameOverPanel.SetActive(true);
                if (EventSystem.current != null && gameOverFirstButton != null)
                    EventSystem.current.SetSelectedGameObject(gameOverFirstButton);
            }

            Debug.Log("[Save Energy EG] Kitchen Round Ended: " + (won ? "VICTORY" : "GAME OVER") + ". Final score=" + Score + ", energy saved=" + EnergySaved);
        }
    }
}
