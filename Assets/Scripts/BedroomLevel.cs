using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SaveEnergyEG
{
    public class BedroomLevel : MonoBehaviour, IEnergyLevel
    {
        [Header("Level Settings")]
        [SerializeField] private float timeLimit = 35f;
        [SerializeField] private int pointsPerAppliance = 50;
        [SerializeField] private EnergyAppliance[] appliances;

        [Header("HUD References")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text savedText;
        [SerializeField] private TMP_Text consumptionText;
        [SerializeField] private TMP_Text missionProgressText;

        [Header("Result Panels")]
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private TMP_Text victorySummary;
        [SerializeField] private GameObject victoryFirstButton;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text gameOverSummary;
        [SerializeField] private GameObject gameOverFirstButton;

        [Header("Player")]
        [SerializeField] private PlayerController player;

        private readonly HashSet<EnergyAppliance> scoredAppliances = new HashSet<EnergyAppliance>();
        private float deadline;
        private float finishedTime;
        private int totalEnergy;
        private int displayedSeconds = -1;

        public int Score { get; private set; }
        public void AddScore(int amount) { Score = Mathf.Max(0, Score + amount); RefreshHud(); }
        public int EnergySaved { get; private set; }
        public int EnergyConsumption => Mathf.Max(0, totalEnergy - EnergySaved);
        public bool HasEnded { get; private set; }
        public bool DidWin { get; private set; }
        public int TargetCount => appliances != null ? appliances.Length : 5;
        public int ScoredCount => scoredAppliances.Count;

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
            Application.runInBackground = true;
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
            if (RemainingSeconds <= 0)
            {
                Finish(false);
            }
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
            scoredAppliances.Clear();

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
                foreach (var app in appliances)
                {
                    if (app != null)
                    {
                        totalEnergy += app.EnergyUnits;
                        app.Initialize(this);
                    }
                }
            }

            RefreshHud();
            RefreshTimer();
        }

        public void TrySwitchOff(EnergyAppliance appliance)
        {
            if (HasEnded || appliance == null || !appliance.IsOn) return;
            if (RemainingSeconds <= 0) { Finish(false); return; }

            if (appliances != null && System.Array.IndexOf(appliances, appliance) >= 0)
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
                Debug.Log($"[Save Energy EG] Bedroom: {appliance.ApplianceName} turned OFF. Combo={combo.comboLevel}, Score={Score}, Saved={EnergySaved}, Consumption={EnergyConsumption}");

                CheckVictoryCondition();
            }
        }

        public void TrySwitchOn(EnergyAppliance appliance)
        {
            if (HasEnded || appliance == null || appliance.IsOn) return;
            if (RemainingSeconds <= 0) { Finish(false); return; }

            if (appliances != null && System.Array.IndexOf(appliances, appliance) >= 0)
            {
                if (scoredAppliances.Contains(appliance))
                {
                    scoredAppliances.Remove(appliance);
                    Score = Mathf.Max(0, Score - pointsPerAppliance);
                    EnergySaved = Mathf.Max(0, EnergySaved - appliance.EnergyUnits);
                }

                appliance.ShowSwitchedOn($"TURNED ON / -{appliance.EnergyUnits} units", new Color32(210, 80, 40, 255));
                RefreshHud();
                Debug.Log($"[Save Energy EG] Bedroom: {appliance.ApplianceName} turned back ON. Score={Score}, Saved={EnergySaved}");
            }
        }

        private void CheckVictoryCondition()
        {
            if (scoredAppliances.Count >= TargetCount)
            {
                Finish(true);
            }
        }

        private void RefreshHud()
        {
            int maxScore = TargetCount * pointsPerAppliance;

            if (scoreText != null) scoreText.text = $"{Score} / {maxScore}";
            if (savedText != null) savedText.text = $"{EnergySaved} units";
            if (consumptionText != null) consumptionText.text = $"{EnergyConsumption} units";

            if (missionProgressText != null)
            {
                missionProgressText.text = $"Devices Switched Off: {scoredAppliances.Count} / {TargetCount}";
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

            if (appliances != null)
            {
                foreach (var app in appliances)
                {
                    if (app != null) app.SetPromptVisible(false);
                }
            }

            int maxScore = TargetCount * pointsPerAppliance;

            if (won)
            {
                int stars = GameProgress.RecordWin("Level3", Score, maxScore, finishedTime, timeLimit);
                string rank = GameProgress.GetEcoRank(stars);

                var headingText = victoryPanel != null ? victoryPanel.transform.Find("ResultCard/Heading")?.GetComponent<TMP_Text>() : null;
                if (headingText != null)
                {
                    headingText.text = "🎉 YOU WON! / لقد كسبت! 🎉";
                }

                var tagText = victoryPanel != null ? victoryPanel.transform.Find("ResultCard/Tag")?.GetComponent<TMP_Text>() : null;
                if (tagText != null)
                {
                    tagText.text = "★ ALL ROOMS CLEARED! ★ أتممت جميع الغرف";
                }

                if (victorySummary != null)
                {
                    victorySummary.text = $"🏆 مبروك! لقد فزت بجميع مراحل توفير الطاقة! 🏆\n" +
                                          $"★ YOU WON! ALL ROOMS ARE ENERGY EFFICIENT! ★\n\n" +
                                          $"{rank}  •  {stars}/3 STARS\n" +
                                          $"Final Score: {Score} / {maxScore}  •  Time Left: {Mathf.CeilToInt(finishedTime)}s\n" +
                                          $"Total Energy Saved: {EnergySaved} Units\n\n" +
                                          "✓ Living Room Cleared   ✓ Kitchen Cleared   ✓ Bedroom Cleared\n" +
                                          "You have completed every room in Save Energy EG!";
                }
                if (victoryPanel != null) victoryPanel.SetActive(true);
                if (EventSystem.current != null && victoryFirstButton != null)
                    EventSystem.current.SetSelectedGameObject(victoryFirstButton);
            }
            else
            {
                if (gameOverSummary != null)
                {
                    gameOverSummary.text = $"Time's Up!\n" +
                                           $"You turned off {scoredAppliances.Count} of {TargetCount} devices.\n" +
                                           $"Final Score: {Score} / {maxScore}\n" +
                                           "Always power down electronics and chargers when not in use!";
                }
                if (gameOverPanel != null) gameOverPanel.SetActive(true);
                if (EventSystem.current != null && gameOverFirstButton != null)
                    EventSystem.current.SetSelectedGameObject(gameOverFirstButton);
            }

            Debug.Log($"[Save Energy EG] Bedroom round finished: {(won ? "VICTORY" : "GAME OVER")}. Final Score={Score}, Energy Saved={EnergySaved}");
        }
    }
}
