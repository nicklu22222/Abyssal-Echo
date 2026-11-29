using UnityEngine;

namespace AbyssalEcho
{
    public class PlayerBattery : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float maxCharge = 200f;
        [SerializeField, Min(0f)] private float initialCharge = 200f;

        private float charge;
        private float drainAccumulator;

        public float MaxCharge => maxCharge;
        public float Charge => charge;
        public float Charge01 => maxCharge > 0f ? Mathf.Clamp01(charge / maxCharge) : 0f;
        public bool HasCharge => charge > 0.01f;

        private void Awake()
        {
            charge = Mathf.Clamp(initialCharge, 0f, maxCharge);
        }

        public void Drain(float ws)
        {
            drainAccumulator += ws;
        }

        public void SetCharge(float value)
        {
            charge = Mathf.Clamp(value, 0f, maxCharge);
            drainAccumulator = 0f;
        }

        // The only way the suit battery is topped up: drawn from a capacitor station.
        public float Recharge(float ws)
        {
            float space = maxCharge - charge;
            float added = Mathf.Min(ws, space);
            charge += added;
            return added;
        }

        private void LateUpdate()
        {
            if (drainAccumulator <= 0f)
                return;
            charge -= drainAccumulator;
            drainAccumulator = 0f;
            if (charge < 0f) charge = 0f;
        }
    }
}
