using AbyssalEcho.RoleC;
using UnityEngine;

namespace AbyssalEcho.Power
{
    // A device hum plays while its appliance is powered and geared on; the reactor
    // reads its core instead. Spatial by default, 2D for console-style devices.
    public class DeviceSound : MonoBehaviour
    {
        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private string compartmentId = "";
        [SerializeField] private string applianceId = "";
        [SerializeField] private string cue = "";
        [SerializeField] private bool spatial = true;
        [SerializeField] private float volumeScale = 0.35f;

        private ReactorController reactor;
        private AudioSource source;

        public void Configure(PowerSystem newPowerSystem, string newCompartmentId,
                              string newApplianceId, string newCue,
                              bool newSpatial, float newVolumeScale)
        {
            powerSystem = newPowerSystem;
            compartmentId = newCompartmentId;
            applianceId = newApplianceId;
            cue = newCue;
            spatial = newSpatial;
            volumeScale = newVolumeScale;
        }

        private void Awake()
        {
            reactor = GetComponent<ReactorController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = spatial ? 1f : 0f;
            if (spatial)
            {
                source.minDistance = 2f;
                source.maxDistance = 25f;
            }
        }

        private bool Running
        {
            get
            {
                if (reactor != null)
                    return reactor.CurrentOutput > 0f;
                if (powerSystem == null)
                    return false;
                if (powerSystem.GetApplianceLevel01(compartmentId, applianceId) <= 0f)
                    return false;
                return powerSystem.IsAppliancePowered(compartmentId, applianceId);
            }
        }

        private void Update()
        {
            RoleCAudio audio = RoleCAudio.Current;
            AudioClip clip = audio != null ? audio.CueClip(cue) : null;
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
            bool audible = Running && audio.Unlocked;
            source.volume = audible ? audio.AmbienceVolume * volumeScale : 0f;
            if (source.isPlaying)
                return;
            if (audible)
                source.Play();
        }
    }
}
