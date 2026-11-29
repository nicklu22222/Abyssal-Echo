using System;
using UnityEngine;

namespace AbyssalEcho.Environment
{
    [DisallowMultipleComponent]
    public class LeakPoint : MonoBehaviour
    {
        [SerializeField] private string leakId;
        [SerializeField] private string compartmentId;
        [SerializeField] private Renderer[] leakVisuals = Array.Empty<Renderer>();
        [SerializeField] private bool openAtStart;
        [SerializeField] private float maxDurability = 100f;
        [SerializeField] private float durability = 100f;
        // Every breach punches this much out of a sound pipe; the run start uses the same figure.
        [SerializeField] private float breachDamage = 20f;
        // An unsealed pipe keeps tearing itself open until it is patched.
        [SerializeField] private float wearPerSecond = 5f;

        private bool repairing;

        public event Action<LeakPoint, bool> StateChanged;

        public string LeakId => leakId;
        public string CompartmentId => compartmentId;
        public Vector3 VisualPosition => leakVisuals != null && leakVisuals.Length > 0 && leakVisuals[0] != null
            ? leakVisuals[0].bounds.center : transform.position;
        public float MaxDurability => maxDurability;
        public float Durability => durability;
        public float Durability01 => maxDurability > 0f ? Mathf.Clamp01(durability / maxDurability) : 0f;
        // A pipe at full durability holds; anything below leaks.
        public bool IsOpen => durability < maxDurability;

        public void Configure(string newLeakId, string newCompartmentId, Renderer[] visuals)
        {
            leakId = newLeakId;
            compartmentId = newCompartmentId;
            leakVisuals = visuals ?? Array.Empty<Renderer>();
            RefreshVisuals();
        }

        public void ResetState() => SetDurability(openAtStart ? maxDurability - breachDamage : maxDurability);

        // Opening a leak costs the pipe its breach damage; sealing it makes the pipe whole again.
        public void SetOpen(bool open)
        {
            if (open)
                Damage(breachDamage);
            else
                SetDurability(maxDurability);
        }

        public void Damage(float amount)
        {
            if (amount <= 0f)
                return;
            SetDurability(durability - amount);
        }

        public void Repair(float amount)
        {
            if (amount <= 0f)
                return;
            SetDurability(durability + amount);
        }

        // While held, a pipe neither wears further nor reseals on its own.
        public void SetRepairing(bool value)
        {
            repairing = value;
        }

        public void SetDurability(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, maxDurability);
            if (clamped == durability)
                return;

            bool wasOpen = IsOpen;
            durability = clamped;
            RefreshVisuals();
            if (wasOpen != IsOpen)
                StateChanged?.Invoke(this, IsOpen);
        }

        private void Awake()
        {
            durability = openAtStart ? maxDurability - breachDamage : maxDurability;
            RefreshVisuals();
        }

        private void Update()
        {
            if (repairing || durability >= maxDurability)
                return;
            SetDurability(durability - wearPerSecond * Time.deltaTime);
        }

        private void RefreshVisuals()
        {
            if (leakVisuals == null || leakVisuals.Length == 0)
                leakVisuals = GetComponentsInChildren<Renderer>(true);

            foreach (Renderer leakVisual in leakVisuals)
            {
                if (leakVisual != null)
                    leakVisual.enabled = IsOpen;
            }
        }
    }
}
