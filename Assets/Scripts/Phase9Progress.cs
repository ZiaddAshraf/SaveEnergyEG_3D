using UnityEngine;

namespace SaveEnergyEG
{
    public static class Phase9Progress
    {
        private const string Prefix = "SaveEnergyEG_P9_";
        public static int SelectedVariant { get; private set; }
        public static int SelectedRoom { get; private set; } = -1;
        public static int LastRoom => Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "LastRoom", -1), -1, 2);
        public static int TotalXp => PlayerPrefs.GetInt(Prefix + "TotalXp", 0);

        public static void Select(int room, int variant)
        {
            SelectedRoom = Mathf.Clamp(room, 0, 2);
            SelectedVariant = Mathf.Clamp(variant, 0, 2);
            if (SelectedVariant != 0) return;
            PlayerPrefs.SetInt(Prefix + "LastRoom", Mathf.Clamp(room, 0, 2));
            PlayerPrefs.Save();
        }

        public static int SuggestedRoom
        {
            get
            {
                if (LastRoom >= 0 && !IsCleared(LastRoom, 0)) return LastRoom;
                for (int i = 0; i < 3; i++) if (!IsCleared(i, 0)) return i;
                return LastRoom >= 0 ? LastRoom : 0;
            }
        }

        public static bool HasProgress => LastRoom >= 0 || GameProgress.GetTotalStars() > 0;
        public static bool AllCampaignCleared => IsCleared(0, 0) && IsCleared(1, 0) && IsCleared(2, 0);
        public static bool TrophyClaimed => PlayerPrefs.GetInt(Prefix + "TrophyClaimed", 0) != 0;

        public static void ClaimTrophy()
        {
            if (!AllCampaignCleared) return;
            PlayerPrefs.SetInt(Prefix + "TrophyClaimed", 1);
            PlayerPrefs.Save();
        }

        public static bool IsCleared(int room, int variant)
        {
            if (PlayerPrefs.GetInt(Prefix + "Cleared_" + Phase9MissionCatalog.Get(room, variant).Id, 0) != 0) return true;
            return variant == 0 && GameProgress.GetRecord("Level" + (room + 1), room == 2 ? 50 : 40).Cleared;
        }

        public static int BestStars(int room, int variant)
        {
            string id = Phase9MissionCatalog.Get(room, variant).Id;
            int modern = PlayerPrefs.GetInt(Prefix + "Stars_" + id, 0);
            return modern > 0 ? modern : variant == 0 ? GameProgress.GetRecord("Level" + (room + 1), room == 2 ? 50 : 40).Stars : 0;
        }

        public static int BestScore(int room, int variant) => PlayerPrefs.GetInt(Prefix + "Score_" + Phase9MissionCatalog.Get(room, variant).Id, 0);
        public static int BestSecondsLeft(int room, int variant) => PlayerPrefs.GetInt(Prefix + "BestSec_" + Phase9MissionCatalog.Get(room, variant).Id, 0);
        public static bool HasModernScore(int room, int variant) => PlayerPrefs.HasKey(Prefix + "Score_" + Phase9MissionCatalog.Get(room, variant).Id);
        public static int AdditionalXp(int previousBest, int newGrant) => Mathf.Max(0, newGrant - previousBest);

        public static int RecordWin(Phase9MissionRules run)
        {
            string id = run.Spec.Id;
            int oldXp = PlayerPrefs.GetInt(Prefix + "XpBest_" + id, 0);
            int earnedXp = AdditionalXp(oldXp, run.XpGrant);
            PlayerPrefs.SetInt(Prefix + "XpBest_" + id, Mathf.Max(oldXp, run.XpGrant));
            PlayerPrefs.SetInt(Prefix + "TotalXp", TotalXp + earnedXp);
            PlayerPrefs.SetInt(Prefix + "Cleared_" + id, 1);
            PlayerPrefs.SetInt(Prefix + "Stars_" + id, Mathf.Max(PlayerPrefs.GetInt(Prefix + "Stars_" + id, 0), run.Stars));
            PlayerPrefs.SetInt(Prefix + "Score_" + id, Mathf.Max(BestScore(run.Spec.Room, run.Spec.Variant), run.Score));
            PlayerPrefs.SetInt(Prefix + "BestSec_" + id, Mathf.Max(BestSecondsLeft(run.Spec.Room, run.Spec.Variant), Mathf.CeilToInt(run.Remaining)));
            PlayerPrefs.Save();
            return earnedXp;
        }

        public static string Rank
        {
            get
            {
                int xp = TotalXp;
                return xp >= 360 ? "Champion" : xp >= 220 ? "Guardian" : xp >= 100 ? "Saver" : "Starter";
            }
        }
    }
}
