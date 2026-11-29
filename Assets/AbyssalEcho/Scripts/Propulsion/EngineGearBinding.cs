using AbyssalEcho.Power;
using UnityEngine;

namespace AbyssalEcho.Propulsion
{
    public class EngineGearBinding : MonoBehaviour
    {
        [SerializeField] private SubmarinePropulsion propulsion;
        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private string compartmentId = "Engine";
        [SerializeField] private string applianceId = "Engine";

        public void Configure(SubmarinePropulsion newPropulsion, PowerSystem newPowerSystem,
                              string newCompartment, string newAppliance)
        {
            propulsion = newPropulsion;
            powerSystem = newPowerSystem;
            compartmentId = newCompartment;
            applianceId = newAppliance;
        }

        private void Update()
        {
            if (propulsion == null)
                return;
            int gear = 0;
            bool isPowered = false;
            if (powerSystem != null && powerSystem.Panel != null)
            {
                gear = powerSystem.Panel.GetApplianceLevel(compartmentId, applianceId);
                isPowered = powerSystem.IsAppliancePowered(compartmentId, applianceId);
            }
            propulsion.SetCommand(gear, isPowered);
            propulsion.Tick(Time.deltaTime);
        }
    }
}
