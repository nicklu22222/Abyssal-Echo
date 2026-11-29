using UnityEngine;

namespace AbyssalEcho.Power
{
    // Same hold-to-repair flow as LeakRepair: hold to push the box's durability back to full,
    // and interrupting the repair keeps whatever it gained instead of rolling it back.
    public class JunctionBoxRepair : MonoBehaviour, IInteractable
    {
        [SerializeField] private JunctionBox box;
        [SerializeField, Min(0.1f)] private float repairPerSecond = 20f;
        [SerializeField] private float drainWatts = 0.5f;

        private PlayerMotor motor;
        private PlayerBattery battery;
        private bool repairing;

        public float Durability01 => box != null ? box.Durability01 : 0f;
        public bool IsRepairing => repairing;
        public string PromptText => "Repair junction box";

        public void SetBox(JunctionBox target)
        {
            box = target;
        }

        public bool CanInteract(PlayerInteractor player)
        {
            var charge = player != null ? player.GetComponent<PlayerBattery>() : null;
            return box != null && box.Durability01 < 1f && (charge == null || charge.HasCharge);
        }
        public string GetUnavailableReason(PlayerInteractor player) => box == null || box.Durability01 >= 1f
            ? "Junction sound — no repair needed."
            : "Battery empty — recharge at a capacitor before welding.";

        public void Interact(PlayerInteractor player)
        {
            if (box == null || repairing)
                return;

            motor = player.Motor;
            battery = motor != null ? motor.GetComponent<PlayerBattery>() : null;

            if (battery != null && !battery.HasCharge)
            {
                motor = null;
                battery = null;
                return;
            }

            if (motor != null)
                motor.HoldControl();
            repairing = true;
        }

        private void Update()
        {
            if (!repairing)
                return;

            if (box.Durability01 >= 1f || (battery != null && !battery.HasCharge))
            {
                EndRepair();
                return;
            }

            if (InteractionCancel.Triggered)
            {
                EndRepair();
                return;
            }

            if (battery != null)
                battery.Drain(drainWatts * Time.deltaTime);

            box.AddDurability(repairPerSecond * Time.deltaTime);
            if (box.Durability01 >= 1f)
                EndRepair();
        }

        public void CancelRepair() => EndRepair();

        private void OnDisable() => EndRepair();

        private void EndRepair()
        {
            repairing = false;
            if (motor != null)
            {
                motor.ReleaseControl();
                motor = null;
            }
            battery = null;
        }
    }
}
