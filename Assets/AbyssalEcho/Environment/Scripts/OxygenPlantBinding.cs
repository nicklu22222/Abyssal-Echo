
using AbyssalEcho.Power;
using UnityEngine;
using AbyssalEcho;

namespace AbyssalEcho.Environment
{
    public class OxygenPlantBinding : MonoBehaviour, IApplianceEffectSource
    {
        public const string GeneratorRoom = "LifeSupport";
        public const string GeneratorAppliance = "OxygenGenerator";
        private const string VentAppliance = "Vent";

        public const float MaxProductionPerSecond = 12f;
        public const float StorageCapacityMoles = 100f;
        public const float VentFlowPerSecond = 2f;

        private static readonly string[] VentRooms =
        {
            "LifeSupport", "Reactor", "Bridge",
            "Storage", "Airlock", "Engine"
        };

        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private FloodingEnvironmentController environment;
        [SerializeField, Min(0f)] private float storedMoles;
        private int lastRunNumber = -1;

        public float StoredMoles => storedMoles;
        public float StorageCapacity => StorageCapacityMoles;

        public float DrawStored(float moles)
        {
            if (moles <= 0f)
                return 0f;
            float drawn = Mathf.Min(moles, storedMoles);
            storedMoles -= drawn;
            return drawn;
        }

        public void Configure(PowerSystem newPowerSystem,
                              FloodingEnvironmentController newEnvironment)
        {
            powerSystem = newPowerSystem;
            environment = newEnvironment;
        }

        public string EffectAt(int level)
        {
            if (level <= 0)
                return "OFF";
            float rate = Mathf.Min(level, 2) * (MaxProductionPerSecond * 0.5f);
            return "O2 +" + rate.ToString("0") + " mol/s";
        }

        private void Update()
        {
            if (powerSystem == null || environment == null)
                return;
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            CompartmentFloodController generatorRoom =
                environment.GetCompartment(GeneratorRoom);
            if (generatorRoom == null || !generatorRoom.IsSimulationEnabled)
                return;

            int run = environment.CurrentRun;
            if (run != lastRunNumber)
            {
                lastRunNumber = run;
                storedMoles = 0f;
            }

            ProduceOxygen(generatorRoom, deltaTime);
            DistributeOxygen(deltaTime);
        }

        private void ProduceOxygen(CompartmentFloodController generatorRoom, float deltaTime)
        {
            float level01 = powerSystem.GetApplianceLevel01(
                GeneratorRoom, GeneratorAppliance);
            if (level01 <= 0f)
                return;

            storedMoles += level01 * MaxProductionPerSecond * deltaTime;
            if (storedMoles <= StorageCapacityMoles)
                return;

            float overflow = storedMoles - StorageCapacityMoles;
            generatorRoom.AddOxygenMoles(overflow);
            storedMoles = StorageCapacityMoles;
        }

        private void DistributeOxygen(float deltaTime)
        {
            if (storedMoles <= 0.00001f)
                return;

            int active = 0;
            foreach (string room in VentRooms)
                if (powerSystem.GetApplianceLevel01(room, VentAppliance) > 0f)
                    active++;
            if (active == 0)
                return;

            float perVent = Mathf.Min(
                VentFlowPerSecond * deltaTime, storedMoles / active);
            if (perVent <= 0.0000001f)
                return;

            foreach (string room in VentRooms)
            {
                if (powerSystem.GetApplianceLevel01(room, VentAppliance) <= 0f)
                    continue;
                CompartmentFloodController target = environment.GetCompartment(room);
                if (target == null)
                    continue;
                float accepted = target.AddOxygenMoles(perVent);
                storedMoles = Mathf.Max(0f, storedMoles - accepted);
            }
        }
    }
}
