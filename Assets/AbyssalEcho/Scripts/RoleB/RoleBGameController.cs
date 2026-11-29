using System;
using AbyssalEcho;
using AbyssalEcho.Environment;
using AbyssalEcho.Power;
using AbyssalEcho.RoleC;
using AbyssalEcho.Transit;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AbyssalEcho.RoleB
{
    [Serializable]
    public class TransitHazards
    {
        public string[] LeakIds = Array.Empty<string>();
    }

    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public class RoleBGameController : MonoBehaviour
    {
        [SerializeField] private RoleCGameBridge bridge;
        [SerializeField] private FloodingEnvironmentController environment;
        [SerializeField] private PlayerMotor player;
        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private Transform engineSource;
        [SerializeField] private Transform sonarSource;
        [SerializeField] private Transform[] transitSpawns = new Transform[3];
        [SerializeField] private RoleBSettings settings = new RoleBSettings();
        [SerializeField] private TransitHazards[] hazards = {
            new TransitHazards { LeakIds = new[] { "LEAK_01" } },
            new TransitHazards { LeakIds = new[] { "LEAK_01", "LEAK_04" } },
            new TransitHazards { LeakIds = new[] { "LEAK_01", "LEAK_02", "LEAK_04" } },
            new TransitHazards { LeakIds = new string[0] }
        };
        private RoleBSimulation simulation;
        private PlayerBattery playerBattery;
        private PlayerFuelRods playerRods;
        private PlayerRepairKits playerKits;
        private JunctionBox[] junctionBoxes;
        private SlidingPanel[] slidingPanels;
        private CapacitorController[] capacitors;
        private FlashlightToggle flashlight;
        private const string AirlockCompartmentId = "Airlock";
        private CompartmentFloodController[] compartments;
        private LeakPoint[] leaks;
        private LeakRepair[] repairs;
        private JunctionBoxRepair[] junctionRepairs;
        private bool uiBlocked, subscribed, ownsPause;
        private float previousTimeScale;
        public event Action<int> TransitStarted;
        public event Action<int> SaveLoaded;
        public event Action<VoyageSnapshot> SnapshotPublishing;
        public RoleBSimulation Simulation => simulation;
        public VoyageSnapshot ReadSnapshot() => simulation.ReadSnapshot();
        public bool CanRepair => simulation != null && simulation.IsRunning && !uiBlocked;
        public TransitDirector Transit { get; set; }
        public bool IsInTransitTargetZone => Transit == null || Transit.InTargetZone;

        public void Configure(RoleCGameBridge newBridge, FloodingEnvironmentController newEnvironment,
            PlayerMotor newPlayer, Transform[] newSpawns, PowerSystem newPowerSystem,
            Transform newEngineSource, Transform newSonarSource)
        {
            bridge = newBridge; environment = newEnvironment; player = newPlayer;
            transitSpawns = newSpawns; powerSystem = newPowerSystem;
            engineSource = newEngineSource; sonarSource = newSonarSource;
            if (bridge != null) bridge.SaveQuery = HasSave;
        }
        public void ConfigureHazards(TransitHazards[] newHazards)
        { hazards = newHazards; }
        private void Awake()
        {
            if (bridge == null) bridge = FindFirstObjectByType<RoleCGameBridge>();
            if (bridge != null) bridge.SaveQuery = HasSave;
            if (environment == null) environment = FindFirstObjectByType<FloodingEnvironmentController>();
            if (player == null) player = FindFirstObjectByType<PlayerMotor>();
            // Transit is an unserialized property; resolve it at runtime.
            if (Transit == null) Transit = FindFirstObjectByType<TransitDirector>();
            try
            {
                ValidateBindings();
                simulation = new RoleBSimulation(settings);
                playerBattery = player.GetComponent<PlayerBattery>();
                playerRods = player.GetComponent<PlayerFuelRods>();
                playerKits = player.GetComponent<PlayerRepairKits>();
                compartments = environment.GetComponentsInChildren<CompartmentFloodController>(true);
                leaks = FindObjectsByType<LeakPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                repairs = FindObjectsByType<LeakRepair>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                junctionRepairs = FindObjectsByType<JunctionBoxRepair>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                junctionBoxes = FindObjectsByType<JunctionBox>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                slidingPanels = FindObjectsByType<SlidingPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                capacitors = FindObjectsByType<CapacitorController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                flashlight = player.GetComponentInChildren<FlashlightToggle>(true);
                foreach (TransitHazards transit in hazards)
                    foreach (string id in transit.LeakIds)
                        if (Array.Find(leaks, leak => leak.LeakId == id) == null)
                            throw new InvalidOperationException("Missing leak: " + id);
            }
            catch (Exception exception)
            {
                Debug.LogError("Role B setup failed: " + exception.Message, this);
                enabled = false;
            }
        }
        private void ValidateBindings()
        {
            if (bridge == null || environment == null || player == null)
                throw new InvalidOperationException("Assign bridge, environment and player.");
            if (transitSpawns == null || transitSpawns.Length != 3 || Array.Exists(transitSpawns, item => item == null))
                throw new InvalidOperationException("Assign three transit spawn points.");
            if (hazards == null || hazards.Length < 3 || Array.Exists(hazards, item => item == null || item.LeakIds == null))
                throw new InvalidOperationException("Assign at least three transit hazard sets.");
        }
        private void OnEnable()
        {
            if (simulation == null || bridge == null) return;
            bridge.NewGameRequested += StartNewVoyage;
            bridge.LoadRequested += LoadSavedVoyage;
            bridge.DepartureRequested += DepartStation;
            bridge.MenuRequested += ReturnToMenu;
            bridge.PauseRequested += SetPaused;
            bridge.InputBlockChanged += SetInputBlocked;
            bridge.PurchaseRequested += OnPurchaseRequested;
            subscribed = true; ApplyControls(); Publish();
        }
        private void OnDisable()
        {
            if (subscribed && bridge != null)
            {
                bridge.NewGameRequested -= StartNewVoyage;
                bridge.LoadRequested -= LoadSavedVoyage;
                bridge.DepartureRequested -= DepartStation;
                bridge.MenuRequested -= ReturnToMenu;
                bridge.PauseRequested -= SetPaused;
                bridge.InputBlockChanged -= SetInputBlocked;
                bridge.PurchaseRequested -= OnPurchaseRequested;
            }
            subscribed = false;
            CancelRepairs(); RestoreTimeScale();
            if (compartments != null)
                foreach (var room in compartments) if (room != null) room.SetSimulationEnabled(false);
        }
        private void LateUpdate()
        {
            if (simulation == null) return;
            ReadEnvironment();
            // Overload no longer damages the hull; its consequences are junction
            // box wear and the spark fault effect. Depth pressure and leaks still
            // hurt the hull inside Tick.
            simulation.Tick(Time.deltaTime, 0f);
            if (simulation.IsRunning && environment.TankMoles <= 0f)
                simulation.FailOxygenDepleted();
            bool repairing = false; float durability01 = 0f;
            foreach (var repair in repairs)
                if (repair != null && repair.IsRepairing) { repairing = true; durability01 = Math.Max(durability01, repair.Durability01); }
            if (junctionRepairs != null)
                foreach (var repair in junctionRepairs)
                    if (repair != null && repair.IsRepairing) { repairing = true; durability01 = Math.Max(durability01, repair.Durability01); }
            simulation.SetRepair(repairing && !uiBlocked, durability01);
            if (RepairKitPressed())
                UseRepairKit();
            ApplyControls(); Publish();
        }
        // The kit is an emergency patch carried on the boat, so the key works anywhere in transit.
        private static bool RepairKitPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            return keyboard != null && keyboard.rKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.R);
#else
            return false;
#endif
        }
        // The kit is an emergency patch carried on the boat: usable under way or alongside,
        // but never from the pause or result screens.
        private void UseRepairKit()
        {
            if (playerKits == null || simulation == null || bridge == null)
                return;
            VoyageSnapshot state = simulation.ReadSnapshot();
            if (state.Mode != VoyageMode.Transit && state.Mode != VoyageMode.Docked)
                return;
            if (state.Paused || state.Hull01 >= 1f)
                return;
            if (!playerKits.TryConsumeKit())
                return;
            simulation.ApplyHullPatch(bridge.ReadShopBalance().HullPatchAmount);
        }
        private void ReadEnvironment()
        {
            int count = 0; float water = 0f;
            foreach (var leak in leaks) if (leak != null && leak.IsOpen) count++;
            foreach (var room in compartments) if (room != null) water += room.WaterLevel;
            float flood = compartments.Length == 0 ? 0f : water / (compartments.Length * 2.5f);
            simulation.SetEnvironment(count, flood, environment.SubmarineDepth);
        }
        private void ApplyControls()
        {
            if (simulation == null) return;
            var state = simulation.ReadSnapshot();
            if (state.Paused && !ownsPause)
            { previousTimeScale = Time.timeScale; Time.timeScale = 0f; ownsPause = true; }
            else if (!state.Paused) RestoreTimeScale();
            bool docked = state.Mode == VoyageMode.Docked;
            environment.SetPlayerTankEnabled(simulation.IsRunning || docked);
            if (docked)
            {
                CompartmentFloodController airlock = environment.GetCompartment(AirlockCompartmentId);
                if (airlock != null)
                    airlock.ResetOxygen();
            }
            foreach (var room in compartments)
                if (room != null)
                {
                    room.SetSimulationEnabled(simulation.IsRunning);
                    // Room pumps are driven by RoomPumpBinding, which either
                    // discharges overboard or feeds a configured ballast tank.
                    bool handledByRoomPump =
                        RoomPumpBinding.IsRoomPumpSource(room.CompartmentId);
                    float pump = (!handledByRoomPump && powerSystem != null)
                        ? powerSystem.GetApplianceLevel01(room.CompartmentId, "Pump")
                        : 0f;
                    room.SetPumpPower(pump);
                }
        }
        private void RestoreTimeScale()
        {
            if (!ownsPause) return;
            Time.timeScale = previousTimeScale; ownsPause = false;
        }
        private void CancelRepairs()
        {
            simulation?.CancelRepair();
            if (repairs != null)
                foreach (var repair in repairs)
                    if (repair != null) repair.CancelRepair();
            if (junctionRepairs != null)
                foreach (var repair in junctionRepairs)
                    if (repair != null) repair.CancelRepair();
        }
        // Salvage collected in transit. Scrap goes to the voyage account; rods and
        // kits top up the player's stores, stopping silently once they are full.
        public void CollectLoot(int scrap, int rods, int kits)
        {
            if (simulation == null) return;
            simulation.AddScrap(scrap);
            if (playerRods != null)
            {
                for (int i = 0; i < rods; i++)
                {
                    if (!playerRods.AddRod()) break;
                }
            }
            if (playerKits != null)
            {
                for (int i = 0; i < kits; i++)
                {
                    if (!playerKits.AddKit()) break;
                }
            }
            Publish();
        }
        private void Publish()
        {
            if (bridge == null || simulation == null) return;
            VoyageSnapshot snapshot = simulation.ReadSnapshot();
            if (environment != null)
            {
                snapshot.CurrentRoom = environment.CurrentCompartmentId;
                snapshot.CurrentCompartment = environment.CurrentCompartmentId;
                snapshot.RoomOxygenMoles = environment.CurrentCompartmentOxygen;
                if (environment.TankCapacity > 0f)
                    snapshot.Oxygen01 = Mathf.Clamp01(environment.TankMoles / environment.TankCapacity);
            }
            if (playerBattery != null)
                snapshot.Battery01 = playerBattery.Charge01;
            if (playerRods != null)
                snapshot.FuelRods = playerRods.Count;
            if (playerKits != null)
                snapshot.RepairKits = playerKits.Count;
            PowerDistributionPanel panel = powerSystem != null ? powerSystem.Panel : null;
            if (panel != null)
            {
                snapshot.SonarActive = panel.GetApplianceLevel("Bridge", "NavigationTerminal") > 0
                    && powerSystem.IsAppliancePowered("Bridge", "NavigationTerminal");
                snapshot.EngineRunning = panel.GetApplianceLevel("Engine", "Engine") != 0
                    && powerSystem.IsAppliancePowered("Engine", "Engine");
            }
            if (powerSystem != null)
                snapshot.Overloaded =
                    powerSystem.UnabsorbableSurplus > powerSystem.OverloadThresholdWatts;
            if (Transit != null)
            {
                snapshot.CreatureAttacking = Transit.CreatureAttacking;
                snapshot.IceImpacts = Transit.ImpactCount;
            }
            snapshot.RepairPos = ActiveRepairPos(player != null ? player.transform.position : Vector3.zero);
            if (engineSource != null) snapshot.EnginePos = engineSource.position;
            if (sonarSource != null) snapshot.SonarPos = sonarSource.position;
            if (SnapshotPublishing != null) SnapshotPublishing(snapshot);
            bridge.PublishSnapshot(snapshot);
        }
        private Vector3 ActiveRepairPos(Vector3 from)
        {
            if (repairs != null)
                foreach (LeakRepair repair in repairs)
                    if (repair != null && repair.IsRepairing)
                        return repair.transform.position;
            if (junctionRepairs != null)
                foreach (JunctionBoxRepair repair in junctionRepairs)
                    if (repair != null && repair.IsRepairing)
                        return repair.transform.position;
            return from;
        }
        // A new game is the only path that wipes the boat: full flood reset, factory
        // settings, a fresh reactor and the first leg's starting breach.
        public void StartNewVoyage(VoyageGameMode gameMode)
        {
            if (simulation == null) return;
            if (!simulation.StartVoyage(gameMode)) return;
            VoyageSave.Delete();
            CancelRepairs();
            ResetRunWorld();
            ApplyControls(); Publish(); TransitStarted?.Invoke(1);
        }
        // Loading rewinds the boat to the station save; it does not re-run the leg's
        // opening reset, so water, wear, breakers and routing all come back as saved.
        public void LoadSavedVoyage()
        {
            VoyageSaveData data = VoyageSave.Read();
            if (data == null) return;
            VoyageSnapshot saved = VoyageSave.ToSnapshot(data);
            if (!simulation.LoadFromSave(saved)) return;
            CancelRepairs();
            VoyageSave.Restore(data, environment, compartments, leaks,
                powerSystem != null ? powerSystem.Panel : null,
                powerSystem != null ? powerSystem.Reactor : null,
                junctionBoxes, playerBattery, playerRods, playerKits,
                slidingPanels, capacitors, flashlight, player.transform);
            environment.SetRunLayout(saved.Run);
            // The tank is always topped up on load so a drained save cannot soft-lock.
            environment.SetTankMoles(environment.TankCapacity);
            ApplyControls(); Publish(); SaveLoaded?.Invoke(saved.Run);
        }
        public bool HasSave() { return VoyageSave.Exists(); }
        public void DepartStation()
        {
            if (simulation.ReadSnapshot().Mode != VoyageMode.Docked) return;
            // Written while still tied up, so it keeps everything bought at this station.
            SaveVoyage();
            if (!simulation.DepartStation()) return;
            BeginTransitWorld();
        }
        public void StartReviewRun(int run)
        {
            CancelRepairs();
            simulation.StartReviewRun(run);
            ResetRunWorld();
            // Review shortcuts start from a clean version of the requested leg,
            // not from Story's scripted opening flood.
            environment.BeginRun(run, fillOxygenTank: true);
            BeginTransitWorld();
        }
        public void ReviewDock()
        {
            if (!simulation.ReadSnapshot().ReviewMode || !simulation.IsRunning) return;
            CancelRepairs();
            foreach (var leak in leaks) if (leak != null) leak.SetOpen(false);
            ReadEnvironment();
            ArriveAtStation(simulation.ReadSnapshot().Run);
        }
        private void BeginTransitWorld()
        {
            CancelRepairs();
            int run = simulation.ReadSnapshot().Run;
            // Only the run's hull layout and its starting breaches are prescribed;
            // water, breakers, wear and the player's place carry over from the station.
            environment.SetRunLayout(run);
            VoyageSnapshot state = simulation.ReadSnapshot();
            bool finalStoryLeg = state.GameMode == VoyageGameMode.Story && run >= RoleBSimulation.StoryRunCount;
            if (!finalStoryLeg && state.GameMode == VoyageGameMode.Story)
            {
                TransitHazards starting = hazards[(run - 1) % hazards.Length];
                foreach (string id in starting.LeakIds) environment.OpenLeak(id);
            }
            ReadEnvironment();
            ApplyControls(); Publish(); TransitStarted?.Invoke(run);
        }
        private void ResetRunWorld()
        {
            environment.BeginRun(1, fillOxygenTank: true);
            environment.SetSubmarineDepth(0f);
            if (powerSystem != null && powerSystem.Panel != null)
                powerSystem.Panel.ResetToDefaults();
            if (powerSystem != null && powerSystem.Reactor != null)
                powerSystem.Reactor.ResetCore();
            if (junctionBoxes != null)
                foreach (JunctionBox box in junctionBoxes)
                    if (box != null)
                        box.SetDurability01(1f);
            if (playerBattery != null)
                playerBattery.SetCharge(playerBattery.MaxCharge);
            if (playerRods != null)
                playerRods.ResetToStarting();
            if (playerKits != null)
                playerKits.ResetToStarting();
            foreach (LeakPoint leak in leaks)
                leak.SetOpen(false);
            // The generated scene is a clean boat. Only Story injects its opening
            // bridge flood and breach; Endless starts with dry compartments.
            if (simulation.ReadSnapshot().GameMode == VoyageGameMode.Story)
            {
                environment.SetCompartmentWaterLevel("Bridge", 2.6f);
                environment.OpenLeak("Tube_F5");
                if (powerSystem != null && powerSystem.Panel != null)
                    powerSystem.Panel.SetStoryStartLevels();
                // The opening flood killed Life Support's junction box, so its
                // pump cannot draw power until the player repairs the box.
                if (junctionBoxes != null)
                    foreach (JunctionBox box in junctionBoxes)
                        if (box != null && box.RoomId == "LifeSupport")
                            box.SetDurability01(0f);
            }
            if (slidingPanels != null)
                foreach (SlidingPanel panel in slidingPanels)
                    panel.ResetState();
            if (capacitors != null)
                foreach (CapacitorController capacitor in capacitors)
                    capacitor.SetCharge(0f);
            if (flashlight != null)
                flashlight.SetOn(false);
            Transform spawn = transitSpawns[0];
            Teleport(spawn.position, spawn.rotation);
            ReadEnvironment();
        }
        // One slot, overwritten at every station event: docking, and again just
        // before the next leg leaves.
        private void SaveVoyage()
        {
            VoyageSnapshot state = simulation.ReadSnapshot();
            if (state.Mode != VoyageMode.Docked && state.Mode != VoyageMode.Completed) return;
            VoyageSaveData data = VoyageSave.Capture(state, environment, compartments, leaks,
                powerSystem != null ? powerSystem.Panel : null,
                powerSystem != null ? powerSystem.Reactor : null,
                junctionBoxes, playerBattery, playerRods, playerKits,
                slidingPanels, capacitors, flashlight, player.transform);
            VoyageSave.Write(data);
        }
        // Docking writes the single save slot, so a failure can be undone by loading it.
        public bool ArriveAtStation(int expectedRun)
        {
            ReadEnvironment();
            if (!simulation.ArriveAtStation(expectedRun)) { Publish(); return false; }
            CancelRepairs();
            SaveVoyage();
            ApplyControls(); Publish(); return true;
        }
        private void Teleport(Vector3 position, Quaternion rotation)
        {
            CharacterController character = player.GetComponent<CharacterController>();
            bool enabledBefore = character != null && character.enabled;
            if (character != null) character.enabled = false;
            player.transform.SetPositionAndRotation(position, rotation);
            if (character != null) character.enabled = enabledBefore;
            Physics.SyncTransforms();
        }
        public void ReturnToMenu()
        {
            CancelRepairs();
            RestoreTimeScale();
            SceneManager.LoadScene("StartScene", LoadSceneMode.Single);
        }
        public void SetPaused(bool paused)
        { simulation.SetPaused(paused); if (paused) CancelRepairs(); ApplyControls(); Publish(); }
        private void SetInputBlocked(bool blocked)
        { uiBlocked = blocked; if (blocked) CancelRepairs(); ApplyControls(); Publish(); }
        private void OnPurchaseRequested(PurchaseRequest request)
        {
            ShopBalance balance = bridge.ReadShopBalance();
            if (request.Item == SupplyItem.FuelRod &&
                (playerRods == null || playerRods.Count >= balance.FuelRodMax))
            {
                request.Accepted = false;
                request.Message = "Fuel rod storage full.";
                Publish();
                return;
            }
            if (request.Item == SupplyItem.RepairKit &&
                (playerKits == null || playerKits.Count >= balance.RepairKitMax))
            {
                request.Accepted = false;
                request.Message = "Repair kit storage full.";
                Publish();
                return;
            }
            request.Accepted = simulation.TryBuy(request.Item, balance, out request.Message);
            if (!request.Accepted)
            {
                Publish();
                return;
            }
            if (request.Item == SupplyItem.FuelRod && playerRods != null)
                playerRods.AddRod();
            if (request.Item == SupplyItem.RepairKit && playerKits != null)
                playerKits.AddKit();
            Publish();
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void DebugFail() { simulation.Fail("Development test failure."); CancelRepairs(); ApplyControls(); Publish(); }
        public void DebugSealAll() { foreach (var leak in leaks) environment.SealLeak(leak.LeakId); ReadEnvironment(); Publish(); }
#endif
    }
}
