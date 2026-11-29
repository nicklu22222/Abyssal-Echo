using UnityEngine;

namespace AbyssalEcho.Power
{
    public class CapacitorController : MonoBehaviour, IInteractable
    {
        [SerializeField, Min(0.01f)] private float maxChargeRate = 50f;
        [SerializeField, Min(0.01f)] private float maxDischargeRate = 50f;
        [SerializeField, Min(0.01f)] private float capacity = 1000f;

        private float charge;
        private float plannedFlow;
        private float actualFlow;

        public float Capacity => capacity;
        public float Charge => charge;
        public float Charge01 => capacity > 0f ? Mathf.Clamp01(charge / capacity) : 0f;
        public float MaxChargeRate => maxChargeRate;
        public float MaxDischargeRate => maxDischargeRate;
        public float NetFlow => actualFlow;

        public void SetCharge(float value)
        {
            charge = Mathf.Clamp(value, 0f, capacity);
            plannedFlow = 0f;
            actualFlow = 0f;
        }

        public PowerSystemUI UI;

        public void SetPlannedFlow(float watts)
        {
            plannedFlow = watts;
        }

        public float DrawCharge(float ws)
        {
            float drawn = Mathf.Min(ws, charge);
            charge -= drawn;
            charge = Mathf.Clamp(charge, 0f, capacity);
            return drawn;
        }

        public float Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                actualFlow = 0f;
                return 0f;
            }

            float requested = plannedFlow;

            if (requested > 0f)
            {
                float maxPossible = charge / deltaTime;
                float granted = Mathf.Min(requested, maxPossible, maxDischargeRate);
                charge -= granted * deltaTime;
                actualFlow = granted;
            }
            else if (requested < 0f)
            {
                float deficit = capacity - charge;
                float maxPossible = deficit / deltaTime;
                float absRequested = -requested;
                float granted = Mathf.Min(absRequested, maxPossible, maxChargeRate);
                charge += granted * deltaTime;
                actualFlow = -granted;
            }
            else
            {
                actualFlow = 0f;
            }

            charge = Mathf.Clamp(charge, 0f, capacity);

            return actualFlow;
        }

        public string PromptText => "Capacitor";

        public bool CanInteract(PlayerInteractor player)
        {
            return player != null && player.Motor != null && !player.Motor.IsControlLocked;
        }

        public void Interact(PlayerInteractor player)
        {
            if (!CanInteract(player))
                return;
            if (UI != null)
                UI.OpenCapacitor(this);
        }
    }
}
