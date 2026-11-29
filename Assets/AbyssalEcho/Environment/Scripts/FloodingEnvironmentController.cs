using System;
using UnityEngine;

namespace AbyssalEcho.Environment
{
    [DisallowMultipleComponent]
    public class FloodingEnvironmentController : MonoBehaviour
    {
        [SerializeField] private PlayerMotor player;
        [SerializeField] private FloodedUnderwaterPostProcess underwaterEffect;
        [SerializeField] private CompartmentFloodController[] compartments = Array.Empty<CompartmentFloodController>();
        [SerializeField] private GameObject run2C2Seals;
        [SerializeField] private GameObject run3Ladder3Blocker;
        [SerializeField] private GameObject ladder2HatchSeal;
        [SerializeField] private GameObject ladder3HatchSeal;
        [SerializeField] private Ladder ladder2;
        [SerializeField] private Ladder ladder3;
        [SerializeField, Range(1, 3)] private int initialRun = 1;

        [SerializeField, Min(0f)] private float submarineDepth = 0f;
        [SerializeField, Min(0.01f)] private float leakFlowReferenceDepth = 100f;

        [SerializeField, Min(0f)] private float ballastFullDepth = 300f;
        [SerializeField, Min(0f)] private float maxDepth = 500f;
        [SerializeField, Min(0.01f)] private float depthStiffness = 1f;
        [SerializeField, Min(0f)] private float depthDamping = 0.8f;

        private float maxTotalWater;
        private float ballastCapacity;
        private float depthVelocity;

        [SerializeField] private LeakPoint[] leaks = Array.Empty<LeakPoint>();

        [SerializeField, Min(0f)] private float verticalFlowPerMeter = 6f;
        [SerializeField, Min(0f)] private float horizontalFlowPerMeter = 4f;
        // Even a few centimetres of head still moves water between compartments.
        private const float MinTransferFlowPerSecond = 0.5f;
        // Water heights measured from the diver's feet.
        private const float SlowWaterDepth = 0.6f;
        private const float SubmergeWaterDepth = 1.4f;
        [SerializeField, Min(0f)] private float oxygenFlowPerConcentration = 3f;
        // Even a small concentration difference clears at half a mole per second
        // through any open door or hatch, so stale pockets are not stuck forever.
        private const float MinOxygenFlowPerSecond = 0.5f;

        [SerializeField, Min(0f)] private float tankCapacity = 50f;
        [SerializeField, Min(0f)] private float tankRefillPerSecond = 2f;
        [SerializeField, Min(0f)] private float breathableConcentration = 2f;
        [SerializeField, Min(0f)] private float tankDrainIdle = 0.5f;
        [SerializeField, Min(0f)] private float tankDrainWalk = 1f;
        [SerializeField, Min(0f)] private float tankDrainSprint = 1.5f;
        private float tankMoles;
        private bool playerTankEnabled;
        // Oxygen taken out of the current compartment this frame, mol per second.
        private float roomOxygenDrain;

        [Serializable]
        public class VerticalWaterLink
        {
            public CompartmentFloodController upper;
            public CompartmentFloodController lower;
            public SlidingPanel hatch;
        }

        [Serializable]
        public class HorizontalWaterLink
        {
            public CompartmentFloodController compartmentA;
            public CompartmentFloodController compartmentB;
            public SlidingPanel door;
        }

        [SerializeField] private VerticalWaterLink[] verticalLinks = new VerticalWaterLink[0];
        [SerializeField] private HorizontalWaterLink[] horizontalLinks = new HorizontalWaterLink[0];

        private float currentSubmersion;
        private CompartmentFloodController currentCompartment;

        public event Action<int> OpenLeakCountChanged;

        public int CurrentRun { get; private set; }
        public string CurrentCompartmentId { get; private set; } = string.Empty;
        public float CurrentWaterLevel
        {
            get
            {
                CompartmentFloodController current = FindCompartment(CurrentCompartmentId);
                return current != null ? current.WaterLevel : 0f;
            }
        }
        public float CurrentCompartmentOxygen01 => currentCompartment != null ? currentCompartment.Oxygen01 : 1f;
        // Raw concentration in mol per cubic metre, as the flood model stores it.
        public float CurrentCompartmentOxygen => currentCompartment != null ? currentCompartment.OxygenConcentration : 0f;
        public float CurrentSubmersion => currentSubmersion;
        // Single source of truth for "the head is under water".
        public bool IsSubmerged => currentSubmersion >= 0.5f;
        // Above water, inside a compartment whose air is currently breathable.
        public bool CanRefillTankHere => !IsSubmerged && currentCompartment != null
            && currentCompartment.OxygenConcentration >= breathableConcentration;
        public float TankMoles => tankMoles;
        public float TankCapacity => tankCapacity;

        public void SetTankMoles(float moles)
        {
            tankMoles = Mathf.Clamp(moles, 0f, tankCapacity);
        }
        public int TotalOpenLeakCount
        {
            get
            {
                int count = 0;
                if (compartments != null)
                    foreach (CompartmentFloodController compartment in compartments)
                        if (compartment != null)
                            count += compartment.OpenLeakCount;
                return count;
            }
        }

        public void Configure(
            PlayerMotor newPlayer,
            FloodedUnderwaterPostProcess newUnderwaterEffect,
            CompartmentFloodController[] newCompartments,
            GameObject newRun2C2Seals,
            GameObject newRun3Ladder3Blocker,
            GameObject newLadder2HatchSeal,
            GameObject newLadder3HatchSeal,
            Ladder newLadder2,
            Ladder newLadder3)
        {
            player = newPlayer;
            underwaterEffect = newUnderwaterEffect;
            compartments = newCompartments ?? Array.Empty<CompartmentFloodController>();
            run2C2Seals = newRun2C2Seals;
            run3Ladder3Blocker = newRun3Ladder3Blocker;
            ladder2HatchSeal = newLadder2HatchSeal;
            ladder3HatchSeal = newLadder3HatchSeal;
            ladder2 = newLadder2;
            ladder3 = newLadder3;
            maxTotalWater = ComputeMaxTotalWater();
            ballastCapacity = ComputeBallastCapacity();
            ApplyRunLayout(initialRun, resetFloodState: true);
        }

        public void BeginRun(int runNumber, bool fillOxygenTank = true)
        {
            ApplyRunLayout(Mathf.Clamp(runNumber, 1, 3),
                resetFloodState: true, fillOxygenTank: fillOxygenTank);
        }

        // Applies the run's hull layout without touching water, leaks or oxygen,
        // so a loaded save keeps the boat exactly as the station left it.
        public void SetRunLayout(int runNumber)
        {
            ApplyRunLayout(Mathf.Clamp(runNumber, 1, 3),
                resetFloodState: false, fillOxygenTank: false);
        }

        public void SetPlayerTankEnabled(bool enabled)
        {
            playerTankEnabled = enabled;
        }

        public void AddTankOxygenMoles(float moles)
        {
            if (moles <= 0f)
                return;
            tankMoles = Mathf.Clamp(tankMoles + moles, 0f, tankCapacity);
        }

        public void ConfigureWaterLinks(VerticalWaterLink[] newVerticalLinks,
                                        HorizontalWaterLink[] newHorizontalLinks)
        {
            verticalLinks = newVerticalLinks ?? new VerticalWaterLink[0];
            horizontalLinks = newHorizontalLinks ?? new HorizontalWaterLink[0];
        }

        public void SetLeaks(LeakPoint[] newLeaks)
        {
            leaks = newLeaks ?? Array.Empty<LeakPoint>();
        }

        public float SubmarineDepth => submarineDepth;
        public float SubmarineDepthVelocity => depthVelocity;

        public void SetSubmarineDepth(float depth)
        {
            submarineDepth = Mathf.Max(depth, 0f);
            depthVelocity = 0f;
            float factor = leakFlowReferenceDepth > 0.01f
                ? submarineDepth / leakFlowReferenceDepth
                : 1f;
            if (compartments == null)
                return;
            foreach (CompartmentFloodController compartment in compartments)
                if (compartment != null)
                    compartment.SetLeakDepthFactor(factor);
        }

        private float EvaluateDepth(float totalWater)
        {
            if (totalWater <= 0f)
                return 0f;
            if (totalWater <= ballastCapacity)
            {
                float t = ballastCapacity > 0.01f ? totalWater / ballastCapacity : 0f;
                return Mathf.Lerp(0f, ballastFullDepth, t);
            }
            float range = Mathf.Max(maxTotalWater - ballastCapacity, 0.01f);
            float u = Mathf.Clamp01((totalWater - ballastCapacity) / range);
            return Mathf.Lerp(ballastFullDepth, maxDepth, u);
        }

        private float ComputeBallastCapacity()
        {
            float total = 0f;
            if (compartments == null)
                return total;
            foreach (CompartmentFloodController compartment in compartments)
            {
                if (compartment == null)
                    continue;
                string id = compartment.CompartmentId;
                if (id == "Ballast1" || id == "Ballast2")
                    total += compartment.FloorArea * compartment.CompartmentHeight;
            }
            return Mathf.Max(total, 0.01f);
        }

        private void UpdateDepth(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            float totalWater = 0f;
            if (compartments != null)
                foreach (CompartmentFloodController compartment in compartments)
                    if (compartment != null)
                        totalWater += compartment.WaterVolume;

            // Areas are refreshed from the water planes, which shrink to the room
            // interior. Recompute the capacities here so the depth mapping can
            // never be built from stale values baked into the scene.
            maxTotalWater = ComputeMaxTotalWater();
            ballastCapacity = ComputeBallastCapacity();
            float targetDepth = EvaluateDepth(totalWater);

            float acceleration = (targetDepth - submarineDepth) * depthStiffness
                - depthVelocity * depthDamping;
            depthVelocity += acceleration * deltaTime;
            submarineDepth = Mathf.Max(submarineDepth + depthVelocity * deltaTime, 0f);

            float factor = leakFlowReferenceDepth > 0.01f
                ? submarineDepth / leakFlowReferenceDepth
                : 1f;
            if (compartments == null)
                return;
            foreach (CompartmentFloodController compartment in compartments)
                if (compartment != null)
                    compartment.SetLeakDepthFactor(factor);
        }

        private float ComputeMaxTotalWater()
        {
            float total = 0f;
            if (compartments == null)
                return total;
            foreach (CompartmentFloodController compartment in compartments)
                if (compartment != null)
                    total += compartment.FloorArea * compartment.CompartmentHeight;
            return Mathf.Max(total, 0.01f);
        }

        public void SetPumpPower(float power)
        {
            if (compartments == null)
                return;
            foreach (CompartmentFloodController compartment in compartments)
                if (compartment != null)
                    compartment.SetPumpPower(power);
        }

        public bool OpenLeak(string leakId) => SetLeakState(leakId, true);

        public bool SealLeak(string leakId) => SetLeakState(leakId, false);

        public bool IsLeakOpen(string leakId)
        {
            LeakPoint leak = FindLeak(leakId);
            return leak != null && leak.IsOpen;
        }

        public bool SetLeakState(string leakId, bool open)
        {
            LeakPoint leak = FindLeak(leakId);
            if (leak == null)
                return false;

            leak.SetOpen(open);
            return true;
        }

        public bool IsWaterOpeningOpen(string openingId)
        {
            if (string.IsNullOrEmpty(openingId))
                return false;
            foreach (VerticalWaterLink link in verticalLinks)
                if (link.hatch != null && link.hatch.gameObject.name == openingId)
                    return link.hatch.IsOpen;
            foreach (HorizontalWaterLink link in horizontalLinks)
                if (link.door != null && link.door.gameObject.name == openingId)
                    return link.door.IsOpen;
            return false;
        }

        public void SetCompartmentWaterLevel(string compartmentId, float level)
        {
            CompartmentFloodController compartment = FindCompartment(compartmentId);
            if (compartment != null)
                compartment.SetWaterLevel(level);
        }

        public float GetCompartmentWaterLevel(string compartmentId)
        {
            CompartmentFloodController compartment = FindCompartment(compartmentId);
            return compartment != null ? compartment.WaterLevel : 0f;
        }

        // Water depth as a 0..1 fraction of the compartment height.
        public float GetCompartmentWaterLevel01(string compartmentId)
        {
            CompartmentFloodController compartment = FindCompartment(compartmentId);
            if (compartment == null || compartment.CompartmentHeight <= 0f)
                return 0f;
            return Mathf.Clamp01(compartment.WaterLevel / compartment.CompartmentHeight);
        }

        private void Awake()
        {
            ResolveReferences();
            maxTotalWater = ComputeMaxTotalWater();
            ballastCapacity = ComputeBallastCapacity();
            foreach (LeakPoint leak in leaks)
                if (leak != null)
                    leak.StateChanged += OnLeakStateChanged;
            ApplyRunLayout(initialRun, resetFloodState: true);
            SetSubmarineDepth(submarineDepth);
        }

        private void OnLeakStateChanged(LeakPoint leak, bool open)
        {
            OpenLeakCountChanged?.Invoke(TotalOpenLeakCount);
        }

        private void Update()
        {
            if (compartments == null)
                return;

            currentCompartment = FindCurrentCompartment();
            UpdatePlayerState(currentCompartment, Time.deltaTime);

            foreach (CompartmentFloodController compartment in compartments)
            {
                if (compartment == null)
                    continue;
                float roomDrain = compartment == currentCompartment ? roomOxygenDrain : 0f;
                compartment.Simulate(Time.deltaTime, roomDrain, 0f);
            }

            TransferWater(Time.deltaTime);
            TransferOxygen(Time.deltaTime);
            UpdateDepth(Time.deltaTime);
        }

        private void TransferWater(float deltaTime)
        {
            foreach (VerticalWaterLink link in verticalLinks)
                TransferVertical(link, deltaTime);
            foreach (HorizontalWaterLink link in horizontalLinks)
                TransferHorizontal(link, deltaTime);
        }

        private void TransferVertical(VerticalWaterLink link, float deltaTime)
        {
            if (link.upper == null || link.lower == null)
                return;
            if (link.hatch != null && !link.hatch.IsOpen)
                return;

            if (link.lower.IsFull)
            {
                float spill = link.lower.NetInflow * deltaTime;
                if (spill > 0f)
                    link.upper.AddWaterVolume(Mathf.Min(spill, link.upper.FreeVolume));
                return;
            }

            float flow = verticalFlowPerMeter * link.upper.WaterLevel;
            if (flow <= 0f)
                return;
            flow = Mathf.Max(flow, MinTransferFlowPerSecond);
            float moved = Mathf.Min(flow * deltaTime,
                link.upper.WaterVolume, link.lower.FreeVolume);
            link.upper.RemoveWaterVolume(moved);
            link.lower.AddWaterVolume(moved);
        }

        private void TransferHorizontal(HorizontalWaterLink link, float deltaTime)
        {
            if (link.compartmentA == null || link.compartmentB == null)
                return;
            if (link.door != null && !link.door.IsOpen)
                return;

            float difference = link.compartmentA.WaterLevel - link.compartmentB.WaterLevel;
            CompartmentFloodController source = difference > 0f ? link.compartmentA : link.compartmentB;
            CompartmentFloodController target = difference > 0f ? link.compartmentB : link.compartmentA;

            float flow = horizontalFlowPerMeter * Mathf.Abs(difference);
            if (flow <= 0f)
                return;
            flow = Mathf.Max(flow, MinTransferFlowPerSecond);
            float moved = Mathf.Min(flow * deltaTime,
                source.WaterVolume, target.FreeVolume);
            source.RemoveWaterVolume(moved);
            target.AddWaterVolume(moved);
        }

        private void TransferOxygen(float deltaTime)
        {
            foreach (VerticalWaterLink link in verticalLinks)
                TransferOxygenLink(link.upper, link.lower, link.hatch, deltaTime);
            foreach (HorizontalWaterLink link in horizontalLinks)
                TransferOxygenLink(link.compartmentA, link.compartmentB, link.door, deltaTime);
        }

        private void TransferOxygenLink(CompartmentFloodController a,
                                        CompartmentFloodController b,
                                        SlidingPanel opening, float deltaTime)
        {
            if (a == null || b == null)
                return;
            if (opening != null && !opening.IsOpen)
                return;
            if (a.IsFull || b.IsFull)
                return;

            float difference = a.OxygenConcentration - b.OxygenConcentration;
            if (difference == 0f)
                return;
            CompartmentFloodController source = difference > 0f ? a : b;
            CompartmentFloodController target = difference > 0f ? b : a;

            float flow = Mathf.Max(oxygenFlowPerConcentration * Mathf.Abs(difference),
                MinOxygenFlowPerSecond);
            if (flow <= 0f)
                return;
            float targetFree = Mathf.Max(
                target.OxygenCapacityMoles - target.OxygenMoles, 0f);
            float moved = Mathf.Min(flow * deltaTime, source.OxygenMoles, targetFree);
            source.RemoveOxygenMoles(moved);
            target.AddOxygenMoles(moved);
        }

        private void OnDisable()
        {
            if (player != null)
                player.EnvironmentalSpeedMultiplier = 1f;
            if (underwaterEffect != null)
                underwaterEffect.SetFloodLevel(0f);
        }

        private void ResolveReferences()
        {
            if (player == null)
                player = FindFirstObjectByType<PlayerMotor>();
            if (underwaterEffect == null && Camera.main != null)
                underwaterEffect = Camera.main.GetComponent<FloodedUnderwaterPostProcess>();
            if (compartments == null || compartments.Length == 0)
                compartments = GetComponentsInChildren<CompartmentFloodController>(true);
        }

        private CompartmentFloodController FindCurrentCompartment()
        {
            if (player == null || compartments == null)
                return null;

            Vector3 feet = player.transform.position;
            foreach (CompartmentFloodController compartment in compartments)
            {
                if (compartment != null && compartment.ContainsPlayerPosition(feet))
                    return compartment;
            }
            return null;
        }

        private void UpdatePlayerState(CompartmentFloodController current, float deltaTime)
        {
            roomOxygenDrain = 0f;
            if (player == null)
                return;
            if (!playerTankEnabled)
                return;

            CurrentCompartmentId = current != null ? current.CompartmentId : string.Empty;

            CharacterController character = player.GetComponent<CharacterController>();
            float feetY = player.transform.position.y;
            float waterY = current != null ? current.WaterSurfaceWorldY : float.NegativeInfinity;

            player.EnvironmentalSpeedMultiplier = waterY >= feetY + SlowWaterDepth ? 0.3f : 1f;
            currentSubmersion = waterY >= feetY + SubmergeWaterDepth ? 1f : 0f;
            if (underwaterEffect != null)
                underwaterEffect.SetFloodLevel(currentSubmersion);

            Vector3 velocity = character != null ? character.velocity : Vector3.zero;
            float planarSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            float drain = player.IsSprinting ? tankDrainSprint
                : planarSpeed >= 0.5f ? tankDrainWalk : tankDrainIdle;

            // A head above the water in breathable air lives off the room, so the
            // tank is only topped up (never drained) and a full tank stops drawing
            // on the room. Everything else falls back to the suit tank.
            bool breathingRoomAir = !IsSubmerged && current != null
                && current.OxygenConcentration > breathableConcentration;
            if (breathingRoomAir)
            {
                float refill = tankMoles < tankCapacity ? tankRefillPerSecond : 0f;
                tankMoles = Mathf.Clamp(tankMoles + refill * deltaTime, 0f, tankCapacity);
                roomOxygenDrain = drain + refill;
            }
            else
            {
                tankMoles = Mathf.Clamp(tankMoles - drain * deltaTime, 0f, tankCapacity);
            }
        }

        private void ApplyRunLayout(int runNumber, bool resetFloodState, bool fillOxygenTank = true)
        {
            CurrentRun = Mathf.Clamp(runNumber, 1, 3);

            if (run2C2Seals != null)
                run2C2Seals.SetActive(CurrentRun == 2);
            if (run3Ladder3Blocker != null)
                run3Ladder3Blocker.SetActive(CurrentRun == 3);
            if (ladder2 != null)
                ladder2.enabled = CurrentRun != 2;
            if (ladder3 != null)
            {
                ladder3.enabled = CurrentRun != 3;
                GameObject ladderRoot = ladder3.transform.parent != null
                    ? ladder3.transform.parent.gameObject
                    : ladder3.gameObject;
                ladderRoot.SetActive(CurrentRun != 3);
            }
            if (ladder2HatchSeal != null)
                ladder2HatchSeal.SetActive(CurrentRun == 2);
            if (ladder3HatchSeal != null)
                ladder3HatchSeal.SetActive(CurrentRun == 3);

            if (resetFloodState && compartments != null)
            {
                foreach (CompartmentFloodController compartment in compartments)
                {
                    if (compartment == null)
                        continue;
                    compartment.SetPumpPower(0f);
                    foreach (LeakPoint leak in GetLeaks(compartment.CompartmentId))
                        leak.ResetState();
                    compartment.SetWaterLevel(0f);
                    compartment.ResetOxygen();
                }
                if (fillOxygenTank)
                    tankMoles = tankCapacity;
            }

            if (player != null)
                player.EnvironmentalSpeedMultiplier = 1f;
            if (underwaterEffect != null)
                underwaterEffect.SetFloodLevel(0f);
            OpenLeakCountChanged?.Invoke(TotalOpenLeakCount);
        }

        private LeakPoint FindLeak(string leakId)
        {
            if (compartments == null)
                return null;
            foreach (CompartmentFloodController compartment in compartments)
            {
                if (compartment == null)
                    continue;
                LeakPoint[] roomLeaks = GetLeaks(compartment.CompartmentId);
                foreach (LeakPoint leak in roomLeaks)
                    if (leak != null && string.Equals(leak.LeakId, leakId, StringComparison.OrdinalIgnoreCase))
                        return leak;
            }
            return null;
        }

        private LeakPoint[] GetLeaks(string compartmentId)
        {
            int count = 0;
            foreach (LeakPoint leak in leaks)
                if (leak != null && string.Equals(leak.CompartmentId, compartmentId, StringComparison.OrdinalIgnoreCase))
                    count++;

            LeakPoint[] result = new LeakPoint[count];
            int index = 0;
            foreach (LeakPoint leak in leaks)
                if (leak != null && string.Equals(leak.CompartmentId, compartmentId, StringComparison.OrdinalIgnoreCase))
                    result[index++] = leak;
            return result;
        }

        private CompartmentFloodController FindCompartment(string compartmentId)
        {
            if (compartments == null)
                return null;
            foreach (CompartmentFloodController compartment in compartments)
                if (compartment != null && string.Equals(compartment.CompartmentId, compartmentId, StringComparison.OrdinalIgnoreCase))
                    return compartment;
            return null;
        }

        public CompartmentFloodController GetCompartment(string compartmentId)
        {
            return FindCompartment(compartmentId);
        }
    }
}
