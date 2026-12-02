using System;

namespace SaveEnergyEG
{
    public enum MissionBonus { None, NoMistakes, OptionalOff, NeverEssentialOff, FinishUnder }

    public sealed class MissionSpec
    {
        public readonly string Id, Title, Brief, Lesson;
        public readonly int Room, Variant, Seconds, OffMask, OnMask, OptionalMask;
        public readonly MissionBonus BonusA, BonusB;
        public readonly int BonusADevice, BonusBDevice, BonusAOther, BonusBOther, BonusASeconds, BonusBSeconds;

        public MissionSpec(string id, string title, string brief, string lesson, int room, int variant, int seconds,
            int offMask, int onMask, int optionalMask, MissionBonus bonusA, MissionBonus bonusB,
            int bonusADevice = -1, int bonusBDevice = -1, int bonusAOther = -1, int bonusBOther = -1,
            int bonusASeconds = 0, int bonusBSeconds = 0)
        {
            Id = id; Title = title; Brief = brief; Lesson = lesson; Room = room; Variant = variant;
            Seconds = seconds; OffMask = offMask; OnMask = onMask; OptionalMask = optionalMask;
            BonusA = bonusA; BonusB = bonusB; BonusADevice = bonusADevice; BonusBDevice = bonusBDevice;
            BonusAOther = bonusAOther; BonusBOther = bonusBOther; BonusASeconds = bonusASeconds; BonusBSeconds = bonusBSeconds;
        }
    }

    public static class Phase9MissionCatalog
    {
        // Device order: Living TV, Light, Phone Charger, AC; Kitchen Microwave, Oven, Light, Kettle, Fridge;
        // Bedroom Main Light, Bedside, Computer, TV, Charger, Aquarium Pump, Fan, AC.
        public static readonly string[][] DeviceNames =
        {
            new[] { "Television", "Ceiling Light", "Phone Charger", "Air Conditioner" },
            new[] { "Microwave", "Oven", "Kitchen Light", "Electric Kettle", "Refrigerator" },
            new[] { "Bedroom Main Light", "Bedside Lamp", "Computer", "Television", "Phone Charger", "Aquarium Pump", "Electric Fan", "Air Conditioner" }
        };
        public static readonly int[][] Units =
        {
            new[] { 20, 10, 8, 55 }, new[] { 25, 45, 10, 20, 40 }, new[] { 15, 10, 50, 35, 10, 8, 18, 60 }
        };
        public static readonly string[] RoomNames = { "Living Room", "Kitchen", "Bedroom" };

        private static readonly MissionSpec[,] Specs =
        {
            {
                new MissionSpec("L1_Campaign", "Switch off idle devices", "Turn off TV, light, phone charger and AC", "Unplug the idle phone charger and turn off devices nobody is using.", 0, 0, 30, 1|2|4|8, 0, 0, MissionBonus.NoMistakes, MissionBonus.FinishUnder, bonusBSeconds:120),
                new MissionSpec("L1_Empty", "Empty room", "Switch all four devices OFF", "An empty room needs no lights, cooling, television or charging phone.", 0, 1, 30, 1|2|4|8, 0, 0, MissionBonus.NoMistakes, MissionBonus.FinishUnder, bonusBSeconds:120),
                new MissionSpec("L1_Evening", "Before bed", "Turn off all four devices before leaving", "Switch off the TV, light and AC, then unplug the phone charger.", 0, 2, 30, 1|2|4|8, 0, 0, MissionBonus.NoMistakes, MissionBonus.FinishUnder, bonusBSeconds:110)
            },
            {
                new MissionSpec("L2_Campaign", "Save power, protect food", "Four idle devices OFF · Fridge ON · 45s limit", "Cooling food is essential; find the controls for the idle appliances.", 1, 0, 45, 1|2|4|8, 16, 0, MissionBonus.NeverEssentialOff, MissionBonus.FinishUnder, bonusBSeconds:110),
                new MissionSpec("L2_Cooking", "After cooking", "Oven, kettle, microwave OFF · Fridge and light ON · 45s limit", "Keep the work light on while cleaning.", 1, 1, 45, 1|2|8, 4|16, 0, MissionBonus.NoMistakes, MissionBonus.FinishUnder, bonusBSeconds:95),
                new MissionSpec("L2_Closed", "Kitchen closed", "Four idle devices OFF · Fridge ON · 45s limit", "A safe kitchen still needs refrigeration.", 1, 2, 45, 1|2|4|8, 16, 0, MissionBonus.NeverEssentialOff, MissionBonus.FinishUnder, bonusBSeconds:100)
            },
            {
                new MissionSpec("L3_Campaign", "Safe bedtime", "Six idle devices OFF · Fan and aquarium pump ON · 60s limit", "Use the TV remote and switch off the AC; keep the fan ventilating the room and the aquarium pump running for the fish.", 2, 0, 60, 1|2|4|8|16|128, 32|64, 0, MissionBonus.NoMistakes, MissionBonus.FinishUnder, bonusBSeconds:140),
                new MissionSpec("L3_Screens", "Reading time", "Main light, screens and AC OFF · Bedside lamp, fan and pump ON", "Keep the bedside lamp for reading, the fan for airflow and the aquarium pump for the fish.", 2, 1, 60, 1|4|8|16|128, 2|32|64, 0, MissionBonus.NoMistakes, MissionBonus.FinishUnder, bonusBSeconds:130),
                new MissionSpec("L3_Quiet", "Quiet bedroom", "Six idle devices OFF · Fan and aquarium pump ON · 60s limit", "Leave the fan circulating air and the aquarium pump running; turn off the unused lights, screens, charger and AC.", 2, 2, 60, 1|2|4|8|16|128, 32|64, 0, MissionBonus.NoMistakes, MissionBonus.FinishUnder, bonusBSeconds:120)
            }
        };

        public static MissionSpec Get(int room, int variant) => Specs[room, variant];
        public static int FindDevice(int room, string applianceName) => Array.IndexOf(DeviceNames[room], applianceName);
    }

    // No Unity references: rules can be exercised before any scene changes.
    public sealed class Phase9MissionRules
    {
        public readonly MissionSpec Spec;
        private readonly bool[] on;
        private readonly int[] units;
        private int earnedMask, combo, comboAward, mistakes, penalty;
        private bool essentialEverOff;
        public float Remaining { get; private set; }
        public float Elapsed { get; private set; }
        public bool IsTimed => Spec.Seconds > 0;
        public bool Ended { get; private set; }
        public bool Won { get; private set; }
        public string FailureReason { get; private set; }
        public int Combo => combo;
        public int Mistakes => mistakes;
        public int ComboPoints => comboAward;
        public bool EssentialAtRisk => (Spec.Room == 1 && !on[4]) || (Spec.Room == 2 && (!on[5] || !on[6]));
        public int InitialLoad { get; private set; }
        public int TargetMaxLoad { get { int value = InitialLoad; for (int i = 0; i < units.Length; i++) if ((Spec.OffMask & (1 << i)) != 0) value -= units[i]; return value; } }
        public int CurrentLoad { get { int value = 0; for (int i = 0; i < on.Length; i++) if (on[i]) value += units[i]; return value; } }
        public int ActiveBasePoints { get { int count = 0; for (int i = 0; i < on.Length; i++) if ((Spec.OffMask & (1 << i)) != 0 && !on[i]) count++; return count * 50; } }
        public int ParSeconds => Spec.Seconds > 0 ? Spec.Seconds : 120;
        public int TimeBonus => !Won ? 0 : Math.Max(0, (int)Math.Round(200.0 * Math.Max(0.0, 1.0 - Elapsed / (ParSeconds * 2.0))));
        public int Score => Math.Max(0, ActiveBasePoints + comboAward + (Won ? (BonusAComplete ? 30 : 0) + TimeBonus : 0) - penalty - mistakes * 10);
        public int CompletedCount { get { int count = 0; for (int i = 0; i < on.Length; i++) if ((Spec.OffMask & (1 << i)) != 0 && !on[i]) count++; return count; } }
        public int TargetCount { get { int count = 0; for (int i = 0; i < on.Length; i++) if ((Spec.OffMask & (1 << i)) != 0) count++; return count; } }
        public bool CanFinish
        {
            get
            {
                if (Ended || (IsTimed && Remaining <= 0)) return false;
                for (int i = 0; i < on.Length; i++)
                {
                    int bit = 1 << i;
                    if ((Spec.OffMask & bit) != 0 && on[i]) return false;
                    if ((Spec.OnMask & bit) != 0 && !on[i]) return false;
                }
                return true;
            }
        }
        public string UnmetDescription
        {
            get
            {
                for (int i = 0; i < on.Length; i++)
                {
                    int bit = 1 << i;
                    string name = Phase9MissionCatalog.DeviceNames[Spec.Room][i];
                    if ((Spec.OffMask & bit) != 0 && on[i]) return "Turn " + name + " OFF.";
                    if ((Spec.OnMask & bit) != 0 && !on[i]) return "Keep " + name + " ON.";
                }
                return "Complete the safe final state.";
            }
        }
        public bool BonusAComplete => EvaluateBonus(Spec.BonusA, Spec.BonusADevice, Spec.BonusAOther, Spec.BonusASeconds);
        public bool BonusBComplete => EvaluateBonus(Spec.BonusB, Spec.BonusBDevice, Spec.BonusBOther, Spec.BonusBSeconds);

        public Phase9MissionRules(MissionSpec spec, int[] deviceUnits = null)
        {
            Spec = spec;
            units = deviceUnits ?? Phase9MissionCatalog.Units[spec.Room];
            on = new bool[units.Length];
            for (int i = 0; i < on.Length; i++) { on[i] = true; InitialLoad += units[i]; }
            Remaining = spec.Seconds;
        }

        public bool IsOn(int device) => on[device];

        public string Toggle(int device, float now)
        {
            if (Ended) return "Mission already ended";
            if (device < 0 || device >= on.Length) return "Unknown device";
            int bit = 1 << device;
            bool turningOff = on[device];
            on[device] = !turningOff;
            bool desiredOff = (Spec.OffMask & bit) != 0;
            bool desiredOn = (Spec.OnMask & bit) != 0;
            bool optionalOff = (Spec.OptionalMask & bit) != 0;
            if (Spec.Room == 1 && device == 4)
            {
                if (turningOff) { essentialEverOff = true; penalty = 10; }
            }

            bool correctNew = turningOff && (desiredOff || optionalOff) && (earnedMask & bit) == 0;
            bool wrong = (turningOff && desiredOn) || (!turningOff && desiredOff);
            if (wrong)
            {
                mistakes++;
                combo = 0;
            }
            else if (correctNew)
            {
                earnedMask |= bit;
                combo++;
                if (combo >= 2) comboAward = Math.Min(75, comboAward + (combo == 2 ? 15 : 25));
            }
            else if (!turningOff && optionalOff) combo = 0;

            if (Spec.Room == 1 && device == 4 && turningOff) return "Fridge OFF: food at risk. Switch it back ON to finish.";
            if (wrong) return desiredOn ? "Keep this device ON for the mission." : "This action reverses your progress.";
            if (correctNew) return (optionalOff ? "Bonus action" : "Good choice") + " · -" + units[device] + " load" + (combo >= 2 ? " · Combo x" + combo : "");
            return turningOff ? "Device OFF" : "Device ON";
        }

        public void Tick(float delta)
        {
            if (Ended || delta <= 0f) return;
            Elapsed += delta;
            if (IsTimed) Remaining = Math.Max(0f, Remaining - delta);
            if (IsTimed && Remaining <= 0f) { Ended = true; FailureReason = "Time ran out. " + UnmetDescription; }
        }

        public bool TryFinish()
        {
            if (!CanFinish) return false;
            Won = true; Ended = true;
            return true;
        }

        private bool EvaluateBonus(MissionBonus bonus, int device, int other, int seconds)
        {
            switch (bonus)
            {
                case MissionBonus.NoMistakes: return mistakes == 0;
                case MissionBonus.OptionalOff: return device >= 0 && !on[device];
                case MissionBonus.NeverEssentialOff: return !essentialEverOff;
                case MissionBonus.FinishUnder: return seconds > 0 && Elapsed <= Math.Min(seconds, IsTimed ? Spec.Seconds * .65f : seconds);
                default: return false;
            }
        }

        // Completion, safe decisions, a clean run, then two distinct speed targets.
        public int Stars => !Won ? 0 : 1 + (BonusAComplete ? 1 : 0) + (mistakes == 0 ? 1 : 0)
            + (Elapsed <= ParSeconds ? 1 : 0) + (Elapsed <= ParSeconds * .65f ? 1 : 0);
        public int XpGrant => !Won ? 0 : 20 + Stars * 10 + (BonusAComplete ? 5 : 0) + (BonusBComplete ? 5 : 0);
    }
}
