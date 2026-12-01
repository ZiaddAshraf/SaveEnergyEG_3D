using System;

namespace SaveEnergyEG
{
    public enum MissionBonus { None, NoMistakes, OptionalOff, FirstOffBefore, NeverEssentialOff, TimeLeft }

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
        // Device order: Living TV, Light, Fan, AC; Kitchen Microwave, Oven, Light, Kettle, Fridge;
        // Bedroom Ceiling, Bedside, Computer, TV, Charger.
        public static readonly string[][] DeviceNames =
        {
            new[] { "Television", "Ceiling Light", "Electric Fan", "Air Conditioner" },
            new[] { "Microwave", "Oven", "Kitchen Light", "Electric Kettle", "Refrigerator" },
            new[] { "Bedroom Ceiling Light", "Bedside Lamp", "Computer", "Television", "Phone Charger" }
        };
        public static readonly int[][] Units =
        {
            new[] { 20, 10, 15, 55 }, new[] { 25, 45, 10, 20, 40 }, new[] { 15, 10, 50, 35, 10 }
        };
        public static readonly string[] RoomNames = { "Living Room", "Kitchen", "Bedroom" };

        private static readonly MissionSpec[,] Specs =
        {
            {
                new MissionSpec("L1_Campaign", "Cool the room wisely", "TV and AC OFF · Fan ON · Light optional", "A fan can provide comfort with less modeled load than the AC.", 0, 0, 0, 1|8, 4, 2, MissionBonus.OptionalOff, MissionBonus.NoMistakes, bonusADevice:1),
                new MissionSpec("L1_Empty", "Empty room", "Switch all four devices OFF", "An empty room needs neither cooling nor light.", 0, 1, 0, 1|2|4|8, 0, 0, MissionBonus.FirstOffBefore, MissionBonus.NoMistakes, bonusADevice:3, bonusAOther:0),
                new MissionSpec("L1_Evening", "Evening light", "TV and AC OFF · Fan and light ON", "Keep useful comfort and light while removing idle loads.", 0, 2, 0, 1|8, 2|4, 0, MissionBonus.NoMistakes, MissionBonus.FirstOffBefore, bonusBDevice:3, bonusBOther:0)
            },
            {
                new MissionSpec("L2_Campaign", "Save power, protect food", "Oven first · Four idle devices OFF · Fridge ON", "Cooling food is an essential load; remove the largest idle kitchen load first.", 1, 0, 0, 1|2|4|8, 16, 0, MissionBonus.NeverEssentialOff, MissionBonus.FirstOffBefore, bonusBDevice:1, bonusBOther:2),
                new MissionSpec("L2_Cooking", "After cooking", "Oven, kettle, microwave OFF · Fridge and light ON", "Context matters: keep the work light on while cleaning.", 1, 1, 0, 1|2|8, 4|16, 0, MissionBonus.FirstOffBefore, MissionBonus.NeverEssentialOff, bonusADevice:1, bonusAOther:3),
                new MissionSpec("L2_Closed", "Kitchen closed", "Four idle devices OFF · Fridge ON", "A safe kitchen still needs refrigeration.", 1, 2, 0, 1|2|4|8, 16, 0, MissionBonus.NeverEssentialOff, MissionBonus.FirstOffBefore, bonusBDevice:1, bonusBOther:3)
            },
            {
                new MissionSpec("L3_Campaign", "Lights out", "Computer and TV before lights · Bedside lamp last · Exit", "Finish the high-load screens before dimming the room; leave the bedside lamp until last.", 2, 0, 0, 1|2|4|8|16, 0, 0, MissionBonus.FirstOffBefore, MissionBonus.NoMistakes, bonusADevice:2, bonusAOther:3),
                new MissionSpec("L3_Screens", "Screens first", "Computer, TV, charger in order · Then lights · Bedside last", "Follow the shutdown sequence before leaving the bedroom.", 2, 1, 0, 1|2|4|8|16, 0, 0, MissionBonus.FirstOffBefore, MissionBonus.NoMistakes, bonusADevice:2, bonusAOther:3),
                new MissionSpec("L3_Quiet", "Quiet night", "All devices OFF · Bedside lamp last", "An idle charger still draws modeled load.", 2, 2, 0, 1|2|4|8|16, 0, 0, MissionBonus.NoMistakes, MissionBonus.FirstOffBefore, bonusBDevice:2, bonusBOther:3)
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
        private readonly int[] firstOffOrder;
        private readonly int[] units;
        private int orderCounter, earnedMask, repairMask, combo, comboAward, mistakes, penalty;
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
        public bool EssentialAtRisk => Spec.Room == 1 && !on[4];
        public int InitialLoad { get; private set; }
        public int TargetMaxLoad { get { int value = InitialLoad; for (int i = 0; i < units.Length; i++) if ((Spec.OffMask & (1 << i)) != 0) value -= units[i]; return value; } }
        public int CurrentLoad { get { int value = 0; for (int i = 0; i < on.Length; i++) if (on[i]) value += units[i]; return value; } }
        public int ActiveBasePoints { get { int count = 0; for (int i = 0; i < on.Length; i++) if ((Spec.OffMask & (1 << i)) != 0 && !on[i] && (repairMask & (1 << i)) == 0) count++; return count * 30; } }
        public int Score => Math.Max(0, ActiveBasePoints + comboAward + (Won ? (BonusAComplete ? 30 : 0) + (BonusBComplete ? 30 : 0) : 0) - penalty - mistakes * 10);
        public int CompletedCount { get { int count = 0; for (int i = 0; i < on.Length; i++) if ((Spec.OffMask & (1 << i)) != 0 && !on[i] && (repairMask & (1 << i)) == 0) count++; return count; } }
        public int TargetCount { get { int count = 0; for (int i = 0; i < on.Length; i++) if ((Spec.OffMask & (1 << i)) != 0) count++; return count; } }
        public bool CanFinish
        {
            get
            {
                if (Ended || (IsTimed && Remaining <= 0) || repairMask != 0) return false;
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
                if (Spec.Room == 2)
                {
                    for (int i = 0; i < on.Length; i++)
                        if ((repairMask & (1 << i)) != 0)
                            return "Restore " + Phase9MissionCatalog.DeviceNames[Spec.Room][i] + " and follow the mission order.";
                    if (Spec.Variant == 1)
                    {
                        foreach (int next in new[] { 2, 3, 4, 0, 1 })
                            if (on[next]) return "Turn " + Phase9MissionCatalog.DeviceNames[2][next] + " OFF next.";
                    }
                    if (Spec.Variant == 0 && (on[2] || on[3]))
                        return on[2] ? "Turn Computer OFF before either light." : "Turn Television OFF before either light.";
                    foreach (int i in new[] { 2, 3, 4, 0, 1 })
                        if ((Spec.OffMask & (1 << i)) != 0 && on[i])
                            return "Turn " + Phase9MissionCatalog.DeviceNames[Spec.Room][i] + " OFF.";
                }
                if (Spec.Room == 1 && Spec.Variant == 0 && on[1]) return "Turn Oven OFF first; keep the fridge ON.";
                for (int i = 0; i < on.Length; i++)
                {
                    int bit = 1 << i;
                    string name = Phase9MissionCatalog.DeviceNames[Spec.Room][i];
                    if ((repairMask & bit) != 0) return "Restore " + name + " and follow the mission order.";
                    if ((Spec.OffMask & bit) != 0 && on[i]) return "Turn " + name + " OFF.";
                    if ((Spec.OnMask & bit) != 0 && !on[i]) return "Keep " + name + " ON.";
                }
                return Spec.Room == 2 ? "Enter the south exit." : "Complete the safe final state.";
            }
        }
        public bool BonusAComplete => EvaluateBonus(Spec.BonusA, Spec.BonusADevice, Spec.BonusAOther, Spec.BonusASeconds);
        public bool BonusBComplete => EvaluateBonus(Spec.BonusB, Spec.BonusBDevice, Spec.BonusBOther, Spec.BonusBSeconds);

        public Phase9MissionRules(MissionSpec spec, int[] deviceUnits = null)
        {
            Spec = spec;
            units = deviceUnits ?? Phase9MissionCatalog.Units[spec.Room];
            on = new bool[units.Length];
            firstOffOrder = new int[units.Length];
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
            bool orderWrong = turningOff &&
                ((Spec.Room == 1 && Spec.Variant == 0 && desiredOff && device != 1 && on[1]) ||
                 (Spec.Room == 2 && ((device == 1 && !AllOtherBedroomDevicesOff()) ||
                  (Spec.Variant == 0 && device == 0 && (on[2] || on[3])) ||
                  (Spec.Variant == 1 && EarlierBedroomDeviceOn(device)))));

            if (turningOff && firstOffOrder[device] == 0) firstOffOrder[device] = ++orderCounter;
            if (Spec.Room == 1 && device == 4)
            {
                if (turningOff) { essentialEverOff = true; penalty = 10; }
            }

            bool wasRepair = !turningOff && (repairMask & bit) != 0;
            // An early switch must be restored and repeated in the right order.
            if (orderWrong) repairMask |= bit;
            if (wasRepair) repairMask &= ~bit;

            bool correctNew = turningOff && (desiredOff || optionalOff) && !orderWrong && (earnedMask & bit) == 0;
            bool wrong = (turningOff && (desiredOn || orderWrong)) || (!turningOff && desiredOff && !wasRepair);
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
            if (orderWrong) return "Wrong order: turn this device back ON, then follow the mission rule.";
            if (wrong) return desiredOn ? "Keep this device ON for the mission." : "This action reverses your progress.";
            if (correctNew) return (optionalOff ? "Bonus action" : "Good choice") + " · -" + units[device] + " load" + (combo >= 2 ? " · Combo x" + combo : "");
            return turningOff ? "Device OFF" : "Device ON";
        }

        private bool AllOtherBedroomDevicesOff()
        {
            for (int i = 0; i < on.Length; i++) if (i != 1 && on[i]) return false;
            return true;
        }

        private bool EarlierBedroomDeviceOn(int device)
        {
            int[] order = { 2, 3, 4, 0, 1 };
            int position = Array.IndexOf(order, device);
            for (int i = 0; i < position; i++) if (on[order[i]]) return true;
            return false;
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
                case MissionBonus.FirstOffBefore: return device >= 0 && other >= 0 && firstOffOrder[device] > 0 && (firstOffOrder[other] == 0 || firstOffOrder[device] < firstOffOrder[other]);
                case MissionBonus.NeverEssentialOff: return !essentialEverOff;
                case MissionBonus.TimeLeft: return Remaining >= seconds;
                default: return false;
            }
        }

        public int Stars => !Won ? 0 : 1 + (BonusAComplete && BonusBComplete ? 1 : 0) + (mistakes == 0 && (!IsTimed || Remaining >= Spec.Seconds * .2f) ? 1 : 0);
        public int XpGrant => !Won ? 0 : 20 + Stars * 10 + (BonusAComplete ? 5 : 0) + (BonusBComplete ? 5 : 0);
    }
}
