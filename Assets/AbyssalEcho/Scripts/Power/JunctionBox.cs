using AbyssalEcho.Environment;
using AbyssalEcho.RoleC;
using UnityEngine;

namespace AbyssalEcho.Power
{
    // A room's junction box. Flood water over the box or an overloaded grid
    // wears it down; at zero durability the room cannot draw power until repaired.
    public class JunctionBox : MonoBehaviour
    {
        [SerializeField] private string roomId;
        [SerializeField] private float submergeMeters = 1f;
        [SerializeField] private float maxDurability = 100f;
        [SerializeField] private float durability = 100f;
        // Both drains apply per second and stack when flooded during an overload.
        [SerializeField] private float floodDrainPerSecond = 0.5f;
        [SerializeField] private float overloadDrainPerSecond = 0.25f;
        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private FloodingEnvironmentController environment;
        // Fault sparks, built as a child by HullBuilder; burst while the box is
        // overloaded or worn below half durability.
        [SerializeField] private ParticleSystem sparks;

        private const float SparkDurabilityThreshold = 0.5f;
        private const float SparkVolumeScale = 0.35f;
        private float nextSparkBurst;
        private AudioSource sparkSound;

        private void Awake()
        {
            // 3D source on the box itself, same conventions as DeviceSound.
            sparkSound = gameObject.AddComponent<AudioSource>();
            sparkSound.playOnAwake = false;
            sparkSound.loop = true;
            sparkSound.spatialBlend = 1f;
            sparkSound.minDistance = 2f;
            sparkSound.maxDistance = 25f;
        }

        public string RoomId => roomId;
        public float Durability01 => maxDurability > 0f ? Mathf.Clamp01(durability / maxDurability) : 0f;
        public bool IsBroken => durability <= 0f;

        public bool IsSubmerged
        {
            get
            {
                if (environment == null)
                    return false;
                return environment.GetCompartmentWaterLevel(roomId) >= submergeMeters;
            }
        }

        // Placement-time data, set when the box is created.
        public void Setup(string newRoomId, float newSubmergeMeters)
        {
            roomId = newRoomId;
            submergeMeters = newSubmergeMeters;
        }

        // System wiring, set once the power grid exists.
        public void Bind(PowerSystem newPowerSystem, FloodingEnvironmentController newEnvironment)
        {
            powerSystem = newPowerSystem;
            environment = newEnvironment;
        }

        public void SetSparks(ParticleSystem target)
        {
            sparks = target;
        }

        private void Update()
        {
            // A broken box no longer supplies its room, but its incoming circuit can
            // still be live while the breaker is closed, so it must keep arcing.
            bool hasSupply = powerSystem != null
                && powerSystem.AvailablePower > 0f
                && powerSystem.GridEnergized;
            bool circuitLive = hasSupply
                && powerSystem.Panel != null
                && powerSystem.Panel.GetRoomSwitch(roomId);
            bool powered = hasSupply && powerSystem.IsRoomPowered(roomId);
            bool overloaded = powered
                && powerSystem.UnabsorbableSurplus > powerSystem.OverloadThresholdWatts;
            UpdateSparks(circuitLive, overloaded);
            if (durability <= 0f)
                return;
            float drain = 0f;
            // Both faults are electrical: water or a surplus only wears a box
            // that is actually carrying current.
            if (powered && IsSubmerged)
                drain += floodDrainPerSecond;
            // Overload only stresses boxes that are actually carrying current;
            // a disconnected (unpowered or broken) room's box is spared.
            if (overloaded)
                drain += overloadDrainPerSecond;
            if (drain > 0f)
                durability = Mathf.Max(0f, durability - drain * Time.deltaTime);
        }

        // Workshop-style continuous effect: the system keeps playing while the
        // fault lasts, and a polled timer fires each burst (particle systems
        // expose no events, so polling is the pattern).
        // Either fault (overload or heavy wear) sparks only while the incoming
        // circuit is live. A closed breaker with no supply stays silent.
        private void UpdateSparks(bool powered, bool overloaded)
        {
            bool sparking = overloaded || (powered && Durability01 < SparkDurabilityThreshold);
            UpdateSparkSound(sparking);
            if (sparks == null)
                return;
            if (!sparking)
            {
                if (sparks.isPlaying)
                    sparks.Stop();
                return;
            }
            if (!sparks.isPlaying)
                sparks.Play();
            if (Time.time >= nextSparkBurst)
            {
                nextSparkBurst = Time.time + Random.Range(0.15f, 0.6f);
                sparks.Emit(Random.Range(3, 9));
            }
        }

        // The crackle loop shares the sparks' gate and lives on the box, so the
        // player hears the fault exactly where it happens.
        private void UpdateSparkSound(bool sparking)
        {
            if (sparkSound == null)
                return;
            RoleCAudio audio = RoleCAudio.Current;
            AudioClip clip = audio != null ? audio.CueClip("sparks") : null;
            bool audible = sparking && audio != null && audio.Unlocked && clip != null;
            if (clip != null && sparkSound.clip != clip)
            {
                if (sparkSound.isPlaying)
                    sparkSound.Stop();
                sparkSound.clip = clip;
            }
            if (audible)
            {
                sparkSound.volume = audio.EffectsVolume * SparkVolumeScale;
                if (!sparkSound.isPlaying)
                    sparkSound.Play();
            }
            else if (sparkSound.isPlaying)
            {
                sparkSound.Stop();
            }
        }

        public void AddDurability(float amount)
        {
            durability = Mathf.Clamp(durability + amount, 0f, maxDurability);
        }

        public void SetDurability01(float value)
        {
            durability = Mathf.Clamp01(value) * maxDurability;
        }
    }
}
