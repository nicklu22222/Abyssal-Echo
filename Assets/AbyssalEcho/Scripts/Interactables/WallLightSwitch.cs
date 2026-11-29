
using AbyssalEcho.Power;
using UnityEngine;

namespace AbyssalEcho
{
    public class WallLightSwitch : MonoBehaviour, IInteractable
    {
        private const string ApplianceId = "WallLight";

        [SerializeField] private Light bulb;
        [SerializeField] private bool on = true;
        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private string compartmentId = "";

        private float onIntensity = 2f;

        public void Configure(Light newBulb)
        {
            bulb = newBulb;
            if (bulb == null)
                return;
            onIntensity = bulb.intensity;
            ApplyState();
        }

        public void BindPower(PowerSystem newPowerSystem, string newCompartmentId)
        {
            powerSystem = newPowerSystem;
            compartmentId = newCompartmentId;
        }

        public bool CanInteract(PlayerInteractor player)
        {
            return true;
        }

        public string PromptText
        {
            get
            {
                string state = on ? " (On) — Turn Off" : " (Off) — Turn On";
                return "Light" + state + " | " + LoadWatts.ToString("0.#") + " W";
            }
        }

        // Draw at the switch's current position, still shown while the room is
        // unpowered so the player can plan the breaker budget.
        private float LoadWatts
        {
            get
            {
                if (powerSystem == null || powerSystem.Panel == null)
                    return 0f;
                return powerSystem.Panel.GetApplianceLoadAt(
                    compartmentId, ApplianceId, on ? 1 : 0);
            }
        }

        public void Interact(PlayerInteractor player)
        {
            on = !on;
            if (powerSystem != null && powerSystem.Panel != null)
                powerSystem.Panel.SetApplianceLevel(
                    compartmentId, ApplianceId, on ? 1 : 0);
            ApplyState();
        }

        private void Update()
        {
            ApplyState();
        }

        private void ApplyState()
        {
            if (bulb == null)
                return;
            bool lit = on;
            if (powerSystem != null)
                lit = on && powerSystem.IsAppliancePowered(compartmentId, ApplianceId);
            bulb.intensity = lit ? onIntensity : 0f;
        }
    }
}
