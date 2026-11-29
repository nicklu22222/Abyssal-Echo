using UnityEngine;

namespace AbyssalEcho.Power
{
    public class PowerSystem : MonoBehaviour
    {
        [SerializeField] private ReactorController reactor;
        [SerializeField] private CapacitorController[] capacitors;
        [SerializeField] private PowerDistributionPanel panel;
        [SerializeField] private PowerSystemUI ui;
        [SerializeField, Min(0f)] private float overloadThresholdWatts = 100f;
        // Compartments that house the reactor and capacitor bank, used to gate them on the bus.
        private const string ReactorRoomId = "Engine";
        private const string CapacitorRoomId = "Storage";

        // Intermittent supply: while the grid cannot meet demand, power is delivered
        // for a fraction of every cycle equal to supply/demand, and the on-window
        // lands at a fresh random point in each cycle, so the boat browns out in
        // bursts (e.g. supply 200 of demand 250: on ~1.6 s of every 2 s) instead of
        // cutting out flat. The period is tunable.
        [SerializeField, Min(0.1f)] private float powerCyclePeriod = 2f;

        private float cycleTimer;
        private float cycleOnStart;
        private bool dutyActive;
        private bool cycleOn = true;
        private System.Random rng = new System.Random();

        public ReactorController Reactor => reactor;
        public PowerDistributionPanel Panel => panel;
        public PowerSystemUI UI => ui;
        public float OverloadThresholdWatts => overloadThresholdWatts;

        public float BaseAvailablePower
        {
            get
            {
                return reactor != null && panel != null && panel.IsRoomPowered(ReactorRoomId)
                    ? reactor.CurrentOutput
                    : 0f;
            }
        }

        public float DemandPower => panel != null ? panel.TotalDemand : 0f;

        public float GridBalance => BaseAvailablePower - DemandPower;

        public float TotalCapacitorFlow
        {
            get
            {
                if (!CapacitorsOnGrid)
                    return 0f;
                float sum = 0f;
                if (capacitors != null)
                    foreach (CapacitorController cap in capacitors)
                        if (cap != null)
                            sum += cap.NetFlow;
                return sum;
            }
        }

        // The bank hangs off the storage bus, so it only feeds or absorbs the
        // grid while the storage breaker is closed and its junction box still
        // works. IsRoomPowered already folds in the box's durability.
        public bool CapacitorsOnGrid
        {
            get { return panel != null && panel.IsRoomPowered(CapacitorRoomId); }
        }

        public float AvailablePower => BaseAvailablePower + TotalCapacitorFlow;

        public float Deficit => Mathf.Max(0f, DemandPower - AvailablePower);

        // The actual surplus watts the capacitors cannot absorb, before any
        // threshold. Overload checks compare this against OverloadThresholdWatts.
        public float UnabsorbableSurplus
        {
            get
            {
                float rawSurplus = Mathf.Max(0f, BaseAvailablePower - DemandPower);
                if (rawSurplus <= 0f) return 0f;
                if (capacitors == null || capacitors.Length == 0) return rawSurplus;
                if (!CapacitorsOnGrid) return rawSurplus;
                float absorbable = 0f;
                foreach (CapacitorController cap in capacitors)
                {
                    if (cap == null || cap.Charge01 >= 1f) continue;
                    float remaining = cap.Capacity - cap.Charge;
                    absorbable += Mathf.Min(cap.MaxChargeRate, remaining);
                }
                return Mathf.Max(0f, rawSurplus - absorbable);
            }
        }

        public bool IsRoomPowered(string compartmentId)
        {
            return panel != null && panel.IsRoomPowered(compartmentId);
        }

        public bool GridEnergized
        {
            get
            {
                float demand = DemandPower;
                if (demand <= 0f)
                    return true;
                if (AvailablePower + 0.5f >= demand)
                    return true;
                return cycleOn;
            }
        }

        public bool IsAppliancePowered(string compartmentId, string applianceId)
        {
            if (panel == null || !GridEnergized)
                return false;
            if (!panel.IsRoomPowered(compartmentId))
                return false;
            return panel.GetApplianceLevel(compartmentId, applianceId) != 0;
        }

        public float GetApplianceLevel01(string compartmentId, string applianceId)
        {
            if (!IsAppliancePowered(compartmentId, applianceId))
                return 0f;
            return panel != null ? panel.GetApplianceLevel01(compartmentId, applianceId) : 0f;
        }

        public void Configure(ReactorController newReactor,
                               CapacitorController[] newCapacitors,
                               PowerDistributionPanel newPanel,
                               PowerSystemUI newUi)
        {
            reactor = newReactor;
            capacitors = newCapacitors;
            panel = newPanel;
            ui = newUi;
            if (reactor != null)
                reactor.UI = ui;
            if (capacitors != null)
                foreach (CapacitorController cap in capacitors)
                    if (cap != null)
                        cap.UI = ui;
            if (panel != null)
                panel.UI = ui;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (reactor != null)
                reactor.Tick(dt);

            UpdateDutyCycle(dt);

            if (capacitors == null || capacitors.Length == 0)
                return;

            // Off the bus the bank neither charges nor discharges.
            if (!CapacitorsOnGrid)
            {
                foreach (CapacitorController cap in capacitors)
                    if (cap != null)
                        cap.SetPlannedFlow(0f);
                foreach (CapacitorController cap in capacitors)
                    if (cap != null)
                        cap.Tick(dt);
                return;
            }

            float balance = GridBalance;

            if (balance > 0f)
            {
                int active = 0;
                foreach (CapacitorController cap in capacitors)
                    if (cap != null && cap.Charge01 < 1f) active++;
                float share = active > 0 ? balance / active : 0f;
                foreach (CapacitorController cap in capacitors)
                {
                    if (cap == null) continue;
                    if (active == 0 || cap.Charge01 >= 1f)
                    {
                        cap.SetPlannedFlow(0f);
                        continue;
                    }
                    cap.SetPlannedFlow(-Mathf.Min(share, cap.MaxChargeRate));
                }
            }
            else if (balance < 0f)
            {
                int active = 0;
                foreach (CapacitorController cap in capacitors)
                    if (cap != null && cap.Charge > 0.01f) active++;
                float share = active > 0 ? -balance / active : 0f;
                foreach (CapacitorController cap in capacitors)
                {
                    if (cap == null) continue;
                    if (active == 0 || cap.Charge <= 0.01f)
                    {
                        cap.SetPlannedFlow(0f);
                        continue;
                    }
                    cap.SetPlannedFlow(Mathf.Min(share, cap.MaxDischargeRate));
                }
            }
            else
            {
                foreach (CapacitorController cap in capacitors)
                    if (cap != null) cap.SetPlannedFlow(0f);
            }

            foreach (CapacitorController cap in capacitors)
                if (cap != null) cap.Tick(dt);
        }

        // Rolls the intermittent supply window. When the grid meets demand it is
        // simply on; otherwise the on-duration is supply/demand of the period, and
        // the window is re-placed at a random offset every cycle.
        private void UpdateDutyCycle(float deltaTime)
        {
            float demand = DemandPower;
            float supplyRatio = 1f;
            if (demand > 0f)
                supplyRatio = Mathf.Clamp01(AvailablePower / demand);

            if (supplyRatio >= 1f)
            {
                dutyActive = false;
                cycleOn = true;
                return;
            }

            float onDuration = supplyRatio * powerCyclePeriod;
            if (onDuration <= 0.0001f)
            {
                cycleOn = false;
                return;
            }

            if (!dutyActive)
            {
                dutyActive = true;
                cycleTimer = 0f;
                cycleOnStart = NextOnStart(onDuration);
            }

            cycleTimer += deltaTime;
            if (cycleTimer >= powerCyclePeriod)
            {
                cycleTimer -= powerCyclePeriod;
                cycleOnStart = NextOnStart(onDuration);
            }

            cycleOn = cycleTimer >= cycleOnStart && cycleTimer < cycleOnStart + onDuration;
        }

        // Random offset for the on-window, leaving any slack room to slide within
        // the cycle.
        private float NextOnStart(float onDuration)
        {
            float slack = Mathf.Max(0f, powerCyclePeriod - onDuration);
            return (float)rng.NextDouble() * slack;
        }
    }
}
