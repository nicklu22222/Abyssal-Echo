using System;
using AbyssalEcho.RoleC;

namespace AbyssalEcho.RoleB
{
    [Serializable]
    public class RoleBSettings
    {
        public int StartingScrap = 40;
        public int DockReward = 30;
        public float StartingHull = 1f;
        public float LeakHullDamagePerMeterPerSecond = 0.0001f;
        public float FloodDepthRange = 180f;
        public float PressureDepthThreshold = 300f;
        public float CrushDepth = 700f;
        public float PressureHullDamagePerMeterPerSecond = 0.00004f;
        public float PowerSurplusHullDamagePerSecond = 0.002f;

        public void Validate()
        {
            if (StartingScrap < 0 || DockReward < 0)
                throw new ArgumentException("Invalid voyage configuration.");
            RequireUnit(StartingHull);
            if (StartingHull == 0f)
                throw new ArgumentException("Starting resources must be positive.");
            RequireNonNegative(LeakHullDamagePerMeterPerSecond);
            RequireNonNegative(PressureDepthThreshold); RequireNonNegative(CrushDepth);
            RequireNonNegative(PressureHullDamagePerMeterPerSecond);
            RequireNonNegative(PowerSurplusHullDamagePerSecond);
            if (CrushDepth <= PressureDepthThreshold) throw new ArgumentException("Crush depth must exceed pressure threshold.");
        }
        private static void RequireUnit(float value)
        {
            if (!RoleBSimulation.IsFinite(value) || value < 0f || value > 1f)
                throw new ArgumentException("Resource must be within 0 to 1.");
        }
        private static void RequireNonNegative(float value)
        {
            if (!RoleBSimulation.IsFinite(value) || value < 0f)
                throw new ArgumentException("Rate must be finite and non-negative.");
        }
    }

    // Scene-independent authoritative resources. D owns water and leak state.
    public class RoleBSimulation
    {
        private readonly RoleBSettings settings;
        private VoyageSnapshot state = new VoyageSnapshot();
        public const int StoryRunCount = 4;
        private static readonly string[] Stations = { "Vent Alpha", "Relay 5", "Relay 9", "K-12 Listening Post", "Vent Terminus" };
        public float Pressure01 { get; private set; }
        public float RepairSpeedMultiplier => 1f;
        public bool IsRunning => state.Mode == VoyageMode.Transit && !state.Paused;
        public event Action<VoyageMode> ModeChanged;

        public RoleBSimulation(RoleBSettings configuration)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));
            configuration.Validate();
            // Capture configuration so caller edits cannot invalidate an active run.
            settings = new RoleBSettings {
                StartingScrap = configuration.StartingScrap, DockReward = configuration.DockReward,
                StartingHull = configuration.StartingHull,
                LeakHullDamagePerMeterPerSecond = configuration.LeakHullDamagePerMeterPerSecond,
                PressureDepthThreshold = configuration.PressureDepthThreshold,
                CrushDepth = configuration.CrushDepth,
                PressureHullDamagePerMeterPerSecond = configuration.PressureHullDamagePerMeterPerSecond,
                PowerSurplusHullDamagePerSecond = configuration.PowerSurplusHullDamagePerSecond
            };
        }
        public VoyageSnapshot ReadSnapshot() => state.Copy();
        public bool StartVoyage(VoyageGameMode gameMode)
        {
            // A fresh voyage can start from the menu or straight after a failed run.
            if (state.Mode == VoyageMode.Transit || state.Mode == VoyageMode.Docked) return false;
            state = new VoyageSnapshot {
                Scrap = settings.StartingScrap, Hull01 = settings.StartingHull,
                GameMode = gameMode, Mode = VoyageMode.Transit
            };
            InitialiseTransit();
            ModeChanged?.Invoke(state.Mode);
            return true;
        }
        // Rewinds to a station save. The saved boat is always docked (or already
        // delivered), so no transit state is invented here.
        public bool LoadFromSave(VoyageSnapshot saved)
        {
            if (saved == null) return false;
            if (saved.Mode != VoyageMode.Docked && saved.Mode != VoyageMode.Completed) return false;
            int attempts = Math.Max(saved.FailedAttempts, state.FailedAttempts);
            saved.FailedAttempts = attempts;
            saved.Paused = false;
            RefreshStations(saved);
            if (saved.Mode == VoyageMode.Docked)
                saved.RadioMessage = "Relay signal received. Resupply before the next transit.";
            state = saved.Copy();
            CancelRepair();
            ModeChanged?.Invoke(state.Mode);
            return true;
        }
        public bool DepartStation()
        {
            if (state.Mode != VoyageMode.Docked) return false;
            if (state.GameMode == VoyageGameMode.Story && state.Run >= StoryRunCount) return false;
            state.Run++;
            state.Mode = VoyageMode.Transit; state.Paused = false;
            InitialiseTransit(); ModeChanged?.Invoke(state.Mode); return true;
        }
        // Explicit review shortcut, never used by normal voyage progression.
        public void StartReviewRun(int run)
        {
            if (run < 1 || run > 3) throw new ArgumentOutOfRangeException(nameof(run));
            ReturnToMenu();
            StartVoyage(VoyageGameMode.Story);
            state.Run = run;
            state.ReviewMode = true;
            InitialiseTransit();
        }
        private void InitialiseTransit()
        {
            state.ActiveLeaks = 0; state.Flood01 = 0f;
            state.FailureReason = ""; state.RadioMessage = "";
            CancelRepair(); RefreshRoute(); UpdatePressure();
        }
        public void SetEnvironment(int activeLeaks, float flood01, float depthMetres)
        {
            if (activeLeaks < 0 || !IsFinite(flood01) || !IsFinite(depthMetres))
                throw new ArgumentException("Invalid environment state.");
            if (state.Mode != VoyageMode.Transit) return;
            state.ActiveLeaks = activeLeaks; state.Flood01 = Clamp01(flood01);
            state.DepthMetres = Math.Max(0f, depthMetres);
            UpdatePressure(); RefreshRoute();
        }
        // The HUD shows the durability of whatever is under repair, not a bar of progress.
        public void SetRepair(bool repairing, float durability01)
        {
            if (!IsFinite(durability01)) throw new ArgumentException("Invalid repair durability.");
            state.IsRepairing = repairing && IsRunning;
            state.Repair01 = state.IsRepairing ? Clamp01(durability01) : 0f;
        }
        public void Tick(float seconds, float powerSurplus01)
        {
            if (!IsFinite(seconds) || seconds < 0f)
                throw new ArgumentException("Invalid simulation step.");
            if (!IsRunning || seconds == 0f) return;
            float depthExcess = Math.Max(0f, state.DepthMetres - settings.PressureDepthThreshold);
            float hullRate = depthExcess * settings.PressureHullDamagePerMeterPerSecond +
                state.ActiveLeaks * depthExcess * settings.LeakHullDamagePerMeterPerSecond +
                (powerSurplus01 > 0f ? settings.PowerSurplusHullDamagePerSecond : 0f);
            // Stop at the first depleted resource even for a long frame.
            float activeSeconds = seconds;
            if (hullRate > 0f) activeSeconds = Math.Min(activeSeconds, state.Hull01 / hullRate);
            state.ElapsedSeconds += activeSeconds;
            state.Hull01 = Clamp01(state.Hull01 - hullRate * activeSeconds);
            if (state.Hull01 <= 0.000001f)
            {
                state.Hull01 = 0f;
                Fail("Submarine integrity depleted.");
            }
        }
        public void FailOxygenDepleted()
        {
            if (IsRunning)
            {
                state.Oxygen01 = 0f;
                Fail("Oxygen depleted.");
            }
        }
        public void SetPaused(bool paused)
        {
            state.Paused = paused && state.Mode == VoyageMode.Transit;
            if (state.Paused) CancelRepair();
        }
        public void DamageHull(float amount)
        {
            if (!IsRunning || !IsFinite(amount) || amount <= 0f)
                return;
            state.Hull01 = Clamp01(state.Hull01 - amount);
            if (state.Hull01 <= 0f)
            {
                state.Hull01 = 0f;
                Fail("Hull destroyed by impact.");
            }
        }
        public void ApplyHullPatch(float amount)
        {
            if (!IsFinite(amount) || amount <= 0f)
                return;
            state.Hull01 = Clamp01(state.Hull01 + amount);
        }
        // Salvage picked up in transit. Same overflow-safe add as the dock reward.
        public void AddScrap(int amount)
        {
            if (amount <= 0)
                return;
            state.Scrap = (int)Math.Min(int.MaxValue, (long)state.Scrap + amount);
        }
        public void CancelRepair() { state.IsRepairing = false; state.Repair01 = 0f; }
        public bool HasStoryFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return false;
            string wrapped = "," + state.StoryFlags + ",";
            return wrapped.Contains("," + flag + ",");
        }
        public void SetStoryFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag) || HasStoryFlag(flag)) return;
            state.StoryFlags = state.StoryFlags.Length == 0 ? flag : state.StoryFlags + "," + flag;
        }
        public bool TryBuy(SupplyItem item, ShopBalance balance, out string message)
        {
            var wallet = new SupplyAccount { Docked = state.Mode == VoyageMode.Docked,
                Scrap = state.Scrap, Hull01 = state.Hull01 };
            if (!RoleCShop.TryPurchase(wallet, item, balance, out message)) return false;
            state.Scrap = wallet.Scrap; state.Hull01 = wallet.Hull01;
            return true;
        }
        public bool ArriveAtStation(int expectedRun)
        {
            if (!IsRunning || state.Run != expectedRun || state.ActiveLeaks != 0) return false;
            state.Scrap = (int)Math.Min(int.MaxValue, (long)state.Scrap + settings.DockReward);
            CancelRepair();
            state.CargoDelivered = state.GameMode == VoyageGameMode.Story && state.Run == StoryRunCount;
            state.Mode = state.CargoDelivered ? VoyageMode.Completed : VoyageMode.Docked;
            state.RadioMessage = "Relay signal received. Resupply before the next transit.";
            ModeChanged?.Invoke(state.Mode); return true;
        }
        public void Fail(string reason)
        {
            if (state.Mode != VoyageMode.Transit) return;
            state.FailedAttempts++; state.Mode = VoyageMode.Failed; state.Paused = false;
            state.FailureReason = reason ?? "Voyage failed.";
            CancelRepair(); ModeChanged?.Invoke(state.Mode);
        }
        public void ReturnToMenu()
        {
            state = new VoyageSnapshot(); Pressure01 = 0f;
            ModeChanged?.Invoke(state.Mode);
        }
        private void UpdatePressure()
        {
            Pressure01 = Clamp01((state.DepthMetres - settings.PressureDepthThreshold) / (settings.CrushDepth - settings.PressureDepthThreshold));
        }
        private void RefreshStations(VoyageSnapshot snapshot)
        {
            if (snapshot.GameMode == VoyageGameMode.Endless)
            {
                snapshot.FromStation = snapshot.Run == 1 ? "Vent Alpha" : "Waypoint " + (snapshot.Run - 1).ToString();
                snapshot.ToStation = "Waypoint " + snapshot.Run.ToString();
                return;
            }
            int run = Math.Max(1, Math.Min(StoryRunCount, snapshot.Run));
            snapshot.Run = run;
            snapshot.FromStation = Stations[run - 1];
            snapshot.ToStation = Stations[run];
        }
        private void RefreshRoute()
        {
            RefreshStations(state);
            state.RadioMessage = "Depth " + state.DepthMetres.ToString("0") + " m. Pressure " + Pressure01.ToString("P0") + ". Leaks: " + state.ActiveLeaks.ToString() + ".";
        }
        public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}
