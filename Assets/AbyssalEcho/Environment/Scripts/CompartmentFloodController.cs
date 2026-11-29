using UnityEngine;

namespace AbyssalEcho.Environment
{
    [DisallowMultipleComponent]
    public class CompartmentFloodController : MonoBehaviour
    {
        [SerializeField] private string compartmentId;
        [SerializeField] private Transform roomRoot;
        [SerializeField] private BoxCollider playerBounds;
        [SerializeField] private WaterSurfaceDriver waterSurface;
        [SerializeField] private Renderer waterRenderer;
        [SerializeField] private LeakPoint[] leakPoints = new LeakPoint[0];

        [SerializeField, Min(0f)] private float waterVolume;
        [SerializeField, Min(0.01f)] private float floorArea = 30f;
        [SerializeField, Min(0f)] private float leakFlowPerSecond = 0.36f;
        private const float MinLeakFlowPerSecond = 0.5f;
        [SerializeField, Min(0f)] private float pumpDrainPerSecond = 0.75f;
        [SerializeField, Min(0f)] private float passiveDrainPerSecond;

        [SerializeField, Min(0f)] private float oxygenMoles;
        [SerializeField, Min(0f)] private float compartmentHeight = 3.2f;
        [SerializeField, Min(0f)] private float maxOxygenConcentration = 10f;

        private float pumpPower;
        private bool simulationEnabled = true;
        private float leakDepthFactor = 1f;
        private float lastNetInflow;

        public string CompartmentId => compartmentId;
        public float WaterVolume => waterVolume;
        public float FloorArea => floorArea;
        public float CompartmentHeight => compartmentHeight;
        public float WaterLevel => floorArea > 0f ? waterVolume / floorArea : 0f;
        public float OxygenMoles => oxygenMoles;
        public float GasVolume => Mathf.Max(floorArea * compartmentHeight - waterVolume, 0f);
        public float OxygenConcentration => GasVolume > 0.0001f ? oxygenMoles / GasVolume : 0f;
        public float OxygenCapacityMoles => maxOxygenConcentration * GasVolume;
        public float Oxygen01 => maxOxygenConcentration > 0f
            ? Mathf.Clamp01(OxygenConcentration / maxOxygenConcentration)
            : 0f;
        public bool IsFull => waterVolume >= floorArea * compartmentHeight - 0.001f;
        public float FreeVolume => Mathf.Max(floorArea * compartmentHeight - waterVolume, 0f);
        public float NetInflow => lastNetInflow;
        public int OpenLeakCount
        {
            get
            {
                int count = 0;
                if (leakPoints == null)
                    return count;
                foreach (LeakPoint leak in leakPoints)
                    if (leak != null && leak.IsOpen)
                        count++;
                return count;
            }
        }

        public void Configure(
            string newCompartmentId,
            Transform newRoomRoot,
            BoxCollider newPlayerBounds,
            WaterSurfaceDriver newWaterSurface,
            Renderer newWaterRenderer,
            LeakPoint[] newLeakPoints)
        {
            compartmentId = newCompartmentId;
            pumpDrainPerSecond = compartmentId == "Ballast1" || compartmentId == "Ballast2"
                ? RoomPumpBinding.BallastFullRatePerSecond
                : 0.75f;
            roomRoot = newRoomRoot;
            playerBounds = newPlayerBounds;
            waterSurface = newWaterSurface;
            waterRenderer = newWaterRenderer;
            leakPoints = newLeakPoints ?? new LeakPoint[0];
            RefreshFloorArea();
            ApplyWaterLevel();
            if (oxygenMoles <= 0f)
                oxygenMoles = OxygenCapacityMoles;
        }

        public void SetPumpPower(float power)
        {
            pumpPower = Mathf.Clamp(power, -1f, 1f);
        }

        public void SetLeakDepthFactor(float factor)
        {
            leakDepthFactor = Mathf.Max(factor, 0f);
        }

        public void SetSimulationEnabled(bool enabled)
        {
            simulationEnabled = enabled;
        }

        public bool IsSimulationEnabled => simulationEnabled;

        public void SetWaterVolume(float volume)
        {
            float maxVolume = floorArea * compartmentHeight;
            waterVolume = Mathf.Clamp(volume, 0f, maxVolume);
            ApplyWaterLevel();
        }

        public void SetWaterLevel(float level)
        {
            SetWaterVolume(level * floorArea);
        }

        public float AddWaterVolume(float volume)
        {
            float request = Mathf.Max(volume, 0f);
            float maxVolume = floorArea * compartmentHeight;
            float target = Mathf.Min(waterVolume + request, maxVolume);
            float accepted = target - waterVolume;
            waterVolume = target;
            ApplyWaterLevel();
            return accepted;
        }

        public float RemoveWaterVolume(float volume)
        {
            float request = Mathf.Max(volume, 0f);
            float target = Mathf.Max(waterVolume - request, 0f);
            float removed = waterVolume - target;
            waterVolume = target;
            ApplyWaterLevel();
            return removed;
        }

        public float AddOxygenMoles(float moles)
        {
            float request = Mathf.Max(moles, 0f);
            float target = Mathf.Min(oxygenMoles + request, OxygenCapacityMoles);
            float accepted = target - oxygenMoles;
            oxygenMoles = target;
            return accepted;
        }

        public float RemoveOxygenMoles(float moles)
        {
            float request = Mathf.Max(moles, 0f);
            float target = Mathf.Max(oxygenMoles - request, 0f);
            float removed = oxygenMoles - target;
            oxygenMoles = target;
            return removed;
        }

        public void SetOxygenMoles(float moles)
        {
            oxygenMoles = Mathf.Clamp(moles, 0f, OxygenCapacityMoles);
        }

        public void ResetOxygen()
        {
            oxygenMoles = OxygenCapacityMoles;
        }

        public bool ContainsPlayerPosition(Vector3 worldPosition)
        {
            if (playerBounds != null)
                return playerBounds.bounds.Contains(worldPosition);

            if (roomRoot == null)
                return false;

            Vector3 local = roomRoot.InverseTransformPoint(worldPosition);
            return Mathf.Abs(local.x) <= 2.85f && Mathf.Abs(local.z) <= 2.05f && local.y >= -0.25f && local.y <= 2.4f;
        }

        public float WaterSurfaceWorldY => roomRoot != null
            ? roomRoot.position.y + WaterLevel
            : float.NegativeInfinity;

        public void Simulate(float deltaTime, float roomOxygenDrainPerSecond, float extraInflow)
        {
            if (!simulationEnabled || deltaTime <= 0f)
                return;

            int openLeaks = OpenLeakCount;
            // Every open leak always seeps at least a little, whatever the depth factor.
            float perLeak = Mathf.Max(leakFlowPerSecond * leakDepthFactor, MinLeakFlowPerSecond);
            float flow = openLeaks * perLeak;
            float drainage = pumpPower * pumpDrainPerSecond;
            if (openLeaks == 0 && pumpPower >= 0f)
                drainage += passiveDrainPerSecond;
            lastNetInflow = flow + extraInflow - drainage;
            SetWaterVolume(waterVolume + lastNetInflow * deltaTime);

            oxygenMoles = Mathf.Min(oxygenMoles, OxygenCapacityMoles);

            // Air the player breathes, plus any suit-tank top-up, is taken out of
            // this compartment's gas while the head stays above the water.
            float drain = Mathf.Max(roomOxygenDrainPerSecond, 0f);
            oxygenMoles = Mathf.Clamp(oxygenMoles - drain * deltaTime,
                0f, OxygenCapacityMoles);
        }

        private void Awake()
        {
            RefreshFloorArea();
            ApplyWaterLevel();
            if (oxygenMoles <= 0f)
                oxygenMoles = OxygenCapacityMoles;
        }

        private void OnValidate()
        {
            waterVolume = Mathf.Max(0f, waterVolume);
            SetWaterVolume(waterVolume);
            oxygenMoles = Mathf.Max(oxygenMoles, 0f);
            ApplyWaterLevel();
        }

        private void RefreshFloorArea()
        {
            // The water plane matches the room interior, the trigger box does not
            // (it follows the slab, which is wider than the side rooms). Using the
            // slab would make each cubic metre raise the level less than it should.
            float area = 0f;
            if (waterRenderer != null)
            {
                MeshFilter filter = waterRenderer.GetComponent<MeshFilter>();
                Mesh mesh = filter != null ? filter.sharedMesh : null;
                if (mesh != null)
                {
                    Vector3 scale = waterRenderer.transform.lossyScale;
                    Bounds local = mesh.bounds;
                    area = Mathf.Abs(local.size.x * scale.x) * Mathf.Abs(local.size.z * scale.z);
                }
            }

            if (area < 0.01f && playerBounds != null)
            {
                Vector3 size = playerBounds.bounds.size;
                area = size.x * size.z;
            }

            if (area > 0.01f)
                floorArea = area;
        }

        private void ApplyWaterLevel()
        {
            if (waterSurface != null)
            {
                float floorWorldY = roomRoot != null ? roomRoot.position.y : transform.position.y;
                float offsetFromMesh = floorWorldY + WaterLevel - waterSurface.transform.position.y;
                waterSurface.SetWaterLevel(offsetFromMesh);
            }

            if (waterRenderer != null)
                waterRenderer.enabled = WaterLevel > 0.015f;
        }
    }
}
