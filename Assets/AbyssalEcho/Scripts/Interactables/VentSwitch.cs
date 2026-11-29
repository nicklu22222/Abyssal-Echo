
using AbyssalEcho.Power;
using UnityEngine;

namespace AbyssalEcho
{
    public class VentSwitch : MonoBehaviour, IInteractable
    {
        private const string ApplianceId = "Vent";

        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private string compartmentId = "";
        [SerializeField] private string displayName = "Vent";
        [SerializeField] private bool on = true;

        public string PromptText
        {
            get
            {
                string state = on ? " (On) — Turn Off" : " (Off) — Turn On";
                return displayName + state + " | " + LoadWatts.ToString("0.#") + " W";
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

        public void Configure(PowerSystem newPowerSystem, string newCompartmentId,
                              string newDisplayName)
        {
            powerSystem = newPowerSystem;
            compartmentId = newCompartmentId;
            displayName = newDisplayName;
            on = powerSystem == null || powerSystem.Panel == null
                || powerSystem.Panel.GetApplianceLevel(compartmentId, ApplianceId) > 0;
        }

        public bool CanInteract(PlayerInteractor player)
        {
            return player != null && player.Motor != null
                && !player.Motor.IsControlLocked;
        }

        public void Interact(PlayerInteractor player)
        {
            if (!CanInteract(player))
                return;
            on = !on;
            if (powerSystem != null && powerSystem.Panel != null)
                powerSystem.Panel.SetApplianceLevel(
                    compartmentId, ApplianceId, on ? 1 : 0);
        }
    }
}
