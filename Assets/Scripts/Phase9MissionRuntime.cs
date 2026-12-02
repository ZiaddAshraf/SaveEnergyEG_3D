using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SaveEnergyEG
{
    [DefaultExecutionOrder(1000)]
    public sealed class Phase9MissionRuntime : MonoBehaviour, IEnergyLevel
    {
        public static Phase9MissionRuntime Current { get; private set; }
        public Phase9MissionRules Run { get; private set; }
        public bool HasEnded => Run != null && Run.Ended;
        public float RemainingSeconds => Run != null ? Run.Remaining : 0f;
        public int Room { get; private set; }
        public EnergyAppliance[] Devices { get; private set; }
        public string LastFeedback { get; private set; }
        public string LearningTip { get; private set; }
        public int EarnedXp { get; private set; }
        private Phase9GameUI view;
        private PlayerController player;
        private BedroomExit bedroomExit;
        private bool endShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Attach();

        private static void Attach()
        {
            string name = SceneManager.GetActiveScene().name;
            if (name != "Level1_LivingRoom" && name != "Level2_Kitchen" && name != "Level3_Bedroom") return;
            if (FindAnyObjectByType<Phase9MissionRuntime>() != null) return;
            new GameObject("Phase9MissionRuntime").AddComponent<Phase9MissionRuntime>();
        }

        private void Start()
        {
            string name = SceneManager.GetActiveScene().name;
            Room = name == "Level1_LivingRoom" ? 0 : name == "Level2_Kitchen" ? 1 : 2;
            int variant = Phase9Progress.SelectedRoom == Room ? Phase9Progress.SelectedVariant : 0;
            Phase9Progress.Select(Room, variant);
            Devices = new EnergyAppliance[Phase9MissionCatalog.DeviceNames[Room].Length];
            foreach (var appliance in FindObjectsByType<EnergyAppliance>(FindObjectsInactive.Exclude))
            {
                int index = Phase9MissionCatalog.FindDevice(Room, appliance.ApplianceName);
                if (index >= 0) Devices[index] = appliance;
            }
            var units = new int[Devices.Length];
            for (int i = 0; i < Devices.Length; i++)
            {
                if (Devices[i] == null)
                {
                    Debug.LogError("[Phase9] Missing device: " + Phase9MissionCatalog.DeviceNames[Room][i]);
                    enabled = false;
                    return;
                }
                units[i] = Devices[i].EnergyUnits;
            }
            Run = new Phase9MissionRules(Phase9MissionCatalog.Get(Room, variant), units);
            for (int i = 0; i < Devices.Length; i++) Devices[i].Initialize(this);
            player = FindAnyObjectByType<PlayerController>();
            if (Room == 2)
            {
                var exit = new GameObject("Bedroom Exit");
                exit.transform.position = new Vector3(2.8f, 0f, -4.82f);
                bedroomExit = exit.AddComponent<BedroomExit>();
            }
            Current = this;
            view = Phase9GameUI.Create(this);
            LastFeedback = Run.UnmetDescription;
            LearningTip = "Switch a device to see why that choice saves energy.";
            if (player != null) player.SetCanMove(true);
            if (view != null) view.Refresh();
            Debug.Log("[Phase9] Started " + Run.Spec.Id + " in " + name + ". Initial load=" + Run.InitialLoad);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void Update()
        {
            if (Run == null || endShown || Time.timeScale == 0f) return;
            Run.Tick(Time.deltaTime);
            if (Run.Ended) ShowEnd();
            else
            {
                bool finishPressed = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) ||
                    (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
                if (Run.CanFinish && (bedroomExit != null || finishPressed))
                    FinishMission();
            }
        }

        public void TrySwitchOff(EnergyAppliance appliance) => Toggle(appliance);
        public void TrySwitchOn(EnergyAppliance appliance) => Toggle(appliance);

        private void Toggle(EnergyAppliance appliance)
        {
            if (Run == null || Run.Ended || Time.timeScale == 0f || appliance == null) return;
            int index = System.Array.IndexOf(Devices, appliance);
            if (index < 0) return;
            int mistakesBefore = Run.Mistakes;
            LastFeedback = Run.Toggle(index, Run.Elapsed);
            bool isMistake = Run.Mistakes > mistakesBefore;
            LearningTip = TipFor(Room, index, Run.IsOn(index), Run.EssentialAtRisk, LastFeedback);
            if (!Run.IsOn(index) && !Run.EssentialAtRisk && LastFeedback.StartsWith("Good choice"))
                LastFeedback = ContextFor(Room, index) + " · " + LastFeedback;
            if (bedroomExit != null)
            {
                bedroomExit.SetOpen(Run.CanFinish);
                if (Run.CanFinish) LastFeedback = "Exit open! Go to the south wall.";
            }
            if (Run.IsOn(index))
                appliance.ShowSwitchedOn(index == 4 && Room == 1 ? "+10 RESTORED! FOOD SAFE" : "RESTORED",
                    isMistake ? new Color32(255, 123, 107, 255) : new Color32(185, 225, 160, 255), isMistake);
            else
                appliance.ShowSwitchedOff(index == 4 && Room == 1 ? "FRIDGE MUST STAY ON!" : LastFeedback,
                    isMistake ? new Color32(255, 123, 107, 255) : new Color32(185, 228, 114, 255), isMistake);
            Debug.Log("[Phase9] " + appliance.ApplianceName + "=" + (Run.IsOn(index) ? "ON" : "OFF") +
                " score=" + Run.Score + " load=" + Run.CurrentLoad + " feedback=" + LastFeedback);
            if (Run.Spec.Variant == 0 && Room != 2 && Run.CanFinish)
            {
                FinishMission();
                return;
            }
            if (view != null) view.Refresh();
        }

        private static string ContextFor(int room, int index)
        {
            if (room == 0) return index == 3 ? "AC 55 vs fan 15" : index == 0 ? "Unwatched TV" : "Optional light";
            if (room == 1) return index == 1 ? "Oven: largest idle load" : index == 0 ? "Idle microwave" : index == 3 ? "Kettle finished" : "Unused light";
            return index == 4 ? "Idle charger" : index == 2 ? "Computer shutdown" : index == 1 ? "Last bedside light" : "Nighttime device";
        }

        private static string TipFor(int room, int index, bool isOn, bool essentialAtRisk, string feedback)
        {
            if (essentialAtRisk)
                return room == 1
                    ? "Food still needs cooling. Turn the refrigerator back ON and save energy elsewhere."
                    : "The fish need oxygen. Plug the aquarium pump back in and switch off idle devices instead.";
            if (isOn)
                return "Device restored. Check the mission objective before leaving it ON.";
            if (room == 0)
            {
                if (index == 3) return "The AC uses 55 modeled load units; the fan uses 15. Keep the fan for comfort in this scenario.";
                if (index == 0) return "An unwatched television adds 20 modeled load units. Switch it OFF when nobody is using it.";
                if (index == 1) return "An empty room does not need its ceiling light. This switch saves 10 modeled units.";
                return "A fan provides comfort with a smaller modeled load than the AC. Follow the room objective.";
            }
            if (room == 1)
            {
                if (index == 1) return "The idle oven is the largest removable kitchen load here: 45 modeled units.";
                if (index == 0) return "The unused microwave adds 25 modeled load units.";
                if (index == 3) return "When boiling is finished, switching the kettle OFF removes 20 modeled units.";
                return "Keep the work light ON while cooking; switch it OFF when the kitchen is closed.";
            }
            if (index == 5) return "Keep the aquarium pump running so the fish have oxygen.";
            if (index == 2) return "The computer uses 50 modeled units. Use the tower power button when it is idle.";
            if (index == 3) return "The unused television adds 35 modeled units to this room.";
            if (index == 4) return "The idle charger is a smaller modeled load. Unplug it at the wall socket.";
            if (index == 1) return "Use the bedside lamp's own switch when it is no longer needed.";
            return "Use the wall switch for the main light; the bedside lamp is enough for reading.";
        }

        public void FinishMission()
        {
            if (bedroomExit != null && (player == null || !bedroomExit.Contains(player.transform.position))) return;
            if (Run == null || Time.timeScale == 0f || !Run.TryFinish()) return;
            EarnedXp = Phase9Progress.RecordWin(Run);
            ShowEnd();
        }

        private void ShowEnd()
        {
            if (endShown) return;
            endShown = true;
            if (player != null) player.SetCanMove(false);
            foreach (var device in Devices) if (device != null) device.SetPromptVisible(false);
            GameAudio.PlayResult(Run.Won);
            LastFeedback = Run.Won ? "Mission complete" : Run.FailureReason;
            if (view != null) { view.Refresh(); view.ShowResult(); }
            Debug.Log("[Phase9] " + Run.Spec.Id + " " + (Run.Won ? "VICTORY" : "GAME OVER") +
                " score=" + Run.Score + " stars=" + Run.Stars + " xp=" + EarnedXp);
        }
    }
}
