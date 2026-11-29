
using UnityEngine;
using AbyssalEcho.Environment;

namespace AbyssalEcho
{
    // Click once to weld; cancelling preserves the durability already restored.
    public class LeakRepair : MonoBehaviour, IInteractable
    {
        [SerializeField] private LeakPoint leak;
        [SerializeField, Min(0.1f)] private float repairPerSecond = 20f;
        [SerializeField] private float drainWatts = 0.5f;

        private PlayerMotor motor;
        private PlayerBattery battery;
        private bool repairing;
        private Collider interactionZone;

        public float Durability01 => leak != null ? leak.Durability01 : 0f;
        public bool IsRepairing => repairing;
        public string PromptText => "Leaking pipe — click once to weld; RMB cancels";

        public void SetLeak(LeakPoint target)
        {
            leak = target;
        }

        private void Awake()
        {
            interactionZone = GetComponent<Collider>();
            if (leak == null)
                return;
            leak.StateChanged += OnLeakStateChanged;
            SetZoneActive(leak.IsOpen);
        }

        private void OnDestroy()
        {
            if (leak != null)
                leak.StateChanged -= OnLeakStateChanged;
        }

        private void OnLeakStateChanged(LeakPoint leakPoint, bool open)
        {
            SetZoneActive(open);
        }

        private void SetZoneActive(bool active)
        {
            if (interactionZone != null)
                interactionZone.enabled = active;
        }

        public bool CanInteract(PlayerInteractor player)
        {
            var charge = player != null ? player.GetComponent<PlayerBattery>() : null;
            return leak != null && leak.IsOpen && (charge == null || charge.HasCharge);
        }
        public string GetUnavailableReason(PlayerInteractor player) => leak == null || !leak.IsOpen
            ? "Pipe sealed — no repair needed."
            : "Battery empty — recharge at a capacitor before welding.";

        public void Interact(PlayerInteractor player)
        {
            if (leak == null || repairing)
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
            leak.SetRepairing(true);
        }

        private void Update()
        {
            if (!repairing)
                return;

            if (!leak.IsOpen || (battery != null && !battery.HasCharge))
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

            leak.Repair(repairPerSecond * Time.deltaTime);
            if (!leak.IsOpen)
                EndRepair();
        }

        public void CancelRepair() => EndRepair();

        private void OnDisable() => EndRepair();

        private void EndRepair()
        {
            repairing = false;
            if (leak != null)
                leak.SetRepairing(false);
            if (motor != null)
            {
                motor.ReleaseControl();
                motor = null;
            }
            battery = null;
        }
    }
}
