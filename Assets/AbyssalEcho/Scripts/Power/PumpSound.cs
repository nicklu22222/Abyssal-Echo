using AbyssalEcho.Environment;
using AbyssalEcho.RoleC;
using UnityEngine;

namespace AbyssalEcho.Power
{
    // Each pump sounds at its own spot while it is powered, geared, and has water to move.
    [RequireComponent(typeof(ApplianceController))]
    public class PumpSound : MonoBehaviour
    {
        private const float VolumeScale = 0.35f;

        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private FloodingEnvironmentController environment;

        private ApplianceController appliance;
        private AudioSource source;

        public void Configure(PowerSystem newPowerSystem, FloodingEnvironmentController newEnvironment)
        {
            powerSystem = newPowerSystem;
            environment = newEnvironment;
        }

        private void Awake()
        {
            appliance = GetComponent<ApplianceController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1f;
            source.minDistance = 2f;
            source.maxDistance = 25f;
        }

        private bool PumpRunning
        {
            get
            {
                if (appliance.Level == 0)
                    return false;
                if (powerSystem == null || environment == null)
                    return false;
                if (!powerSystem.IsAppliancePowered(appliance.CompartmentId, appliance.ApplianceId))
                    return false;
                return environment.GetCompartmentWaterLevel01(appliance.CompartmentId) > 0.01f;
            }
        }

        private void Update()
        {
            RoleCAudio audio = RoleCAudio.Current;
            AudioClip clip = audio != null ? audio.CueClip("pump") : null;
            if (clip == null)
            {
                if (source.isPlaying)
                    source.Stop();
                return;
            }
            if (source.clip != clip)
            {
                if (source.isPlaying)
                    source.Stop();
                source.clip = clip;
            }
            // The loop keeps playing while muted, so a momentary power brown-out
            // does not cut it and restart it; only the volume tracks the state.
            bool audible = PumpRunning && audio.Unlocked && audio.Travelling;
            source.volume = audible ? audio.AmbienceVolume * VolumeScale : 0f;
            if (source.isPlaying)
                return;
            if (audible)
                source.Play();
        }
    }
}
