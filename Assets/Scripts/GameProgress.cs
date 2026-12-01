using UnityEngine;

namespace SaveEnergyEG
{
    /// <summary>
    /// Persists level clear status, star ratings (1-3), best score, and best remaining time.
    /// </summary>
    public static class GameProgress
    {
        public struct LevelRecord
        {
            public bool Cleared;
            public int Stars;
            public int BestScore;
            public int MaxScore;
            public int BestSecondsLeft;
        }

        public static int CalculateStars(int score, int maxScore, float remainingSeconds, float timeLimit)
        {
            if (maxScore <= 0) return 1;
            float ratio = Mathf.Clamp01(remainingSeconds / Mathf.Max(1f, timeLimit));
            bool perfectScore = score >= maxScore;

            if (perfectScore && ratio >= 0.35f) return 3;
            if (perfectScore && ratio >= 0.15f) return 2;
            return 1;
        }

        public static string GetEcoRank(int stars)
        {
            switch (stars)
            {
                case 3: return "Eco Champion (3/3 Stars)";
                case 2: return "Watt Saver (2/3 Stars)";
                default: return "Energy Helper (1/3 Stars)";
            }
        }

        public static int RecordWin(string levelKey, int score, int maxScore, float remainingSeconds, float timeLimit)
        {
            int stars = CalculateStars(score, maxScore, remainingSeconds, timeLimit);
            int secLeft = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));

            string prefix = "SaveEnergyEG_" + levelKey + "_";
            PlayerPrefs.SetInt(prefix + "Cleared", 1);
            PlayerPrefs.SetInt(prefix + "MaxScore", maxScore);

            int prevStars = PlayerPrefs.GetInt(prefix + "Stars", 0);
            if (stars > prevStars) PlayerPrefs.SetInt(prefix + "Stars", stars);

            int prevScore = PlayerPrefs.GetInt(prefix + "BestScore", 0);
            if (score > prevScore) PlayerPrefs.SetInt(prefix + "BestScore", score);

            int prevSec = PlayerPrefs.GetInt(prefix + "BestSec", 0);
            if (secLeft > prevSec) PlayerPrefs.SetInt(prefix + "BestSec", secLeft);

            PlayerPrefs.Save();
            return stars;
        }

        public static LevelRecord GetRecord(string levelKey, int defaultMaxScore)
        {
            string prefix = "SaveEnergyEG_" + levelKey + "_";
            return new LevelRecord
            {
                Cleared = PlayerPrefs.GetInt(prefix + "Cleared", 0) == 1,
                Stars = PlayerPrefs.GetInt(prefix + "Stars", 0),
                BestScore = PlayerPrefs.GetInt(prefix + "BestScore", 0),
                MaxScore = PlayerPrefs.GetInt(prefix + "MaxScore", defaultMaxScore),
                BestSecondsLeft = PlayerPrefs.GetInt(prefix + "BestSec", 0)
            };
        }

        public static int GetTotalStars()
        {
            return GetRecord("Level1", 40).Stars +
                   GetRecord("Level2", 40).Stars +
                   GetRecord("Level3", 50).Stars;
        }
    }
}
