using AbyssalEcho.Environment;
using UnityEngine;
using System.Collections.Generic;

namespace AbyssalEcho.RoleC
{
    // Independent AudioSources, with scalar mixing for Web compatibility.
    public class RoleCAudio : MonoBehaviour
    {
        public float Master { get; private set; }
        public float Effects { get; private set; }
        public float Ambience { get; private set; }
        // World-bound sound components (LeakSound, PumpSound) read these.
        public static RoleCAudio Current { get; private set; }
        public bool Unlocked => unlocked;
        public bool Travelling { get; private set; }
        public float EffectsVolume => Master * Effects;
        public float AmbienceVolume => Master * Ambience;
        public AudioClip CueClip(string name) { return Clip(name); }
        // The creature roar repeats with a random gap so it reads as a live animal.
        private const float RoarGapMin = 1.5f, RoarGapMax = 4f;
        private AudioSource oneShot, hum, repair, underwater, pitched;
        private bool unlocked, muffled;
        private float alarmAt, roarAt;
        private VoyageSnapshot previous;
        private FloodingEnvironmentController environment;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        private AudioSource Source(string label, bool loop, bool spatial)
        {
            var child = new GameObject(label); child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>(); source.playOnAwake = false;
            source.loop = loop; source.spatialBlend = spatial ? 1f : 0f;
            if (spatial) { source.minDistance = 2f; source.maxDistance = 25f; }
            return source;
        }
        private void Awake()
        { Current = this; EnsureInitialised(); }
        private void OnDestroy()
        { if (Current == this) Current = null; }
        public void EnsureInitialised()
        {
            if (oneShot != null) return;
            // The generated scene has no AudioListener; it belongs on the player model.
            if (FindFirstObjectByType<AudioListener>() == null)
            {
                PlayerMotor motor = FindFirstObjectByType<PlayerMotor>();
                if (motor != null) motor.gameObject.AddComponent<AudioListener>();
                else
                {
                    Camera cam = Camera.main;
                    if (cam != null) cam.gameObject.AddComponent<AudioListener>();
                    else gameObject.AddComponent<AudioListener>();
                }
            }
            oneShot = Source("UI and feedback", false, false);
            hum = Source("Machinery ambience", true, true);
            repair = Source("Welding", true, true);
            // The overload crackle moved to per-junction-box sources (JunctionBox);
            // the "sparks" clip stays in Resources for them to load.
            underwater = Source("Submerged ambience", true, false);
            pitched = Source("Scaled cues", false, false);
            Master = Mathf.Clamp01(PlayerPrefs.GetFloat("RoleC.Master", .8f));
            Effects = Mathf.Clamp01(PlayerPrefs.GetFloat("RoleC.Effects", .20f));
            Ambience = Mathf.Clamp01(PlayerPrefs.GetFloat("RoleC.Ambience", .45f));
            ApplyVolumes();
        }
        public void UnlockFromUserGesture() { unlocked = true; Play("click"); }
        public void SetMaster(float value) { Master = Mathf.Clamp01(value); ApplyVolumes(); }
        public void SetEffects(float value) { Effects = Mathf.Clamp01(value); ApplyVolumes(); }
        public void SetAmbience(float value) { Ambience = Mathf.Clamp01(value); ApplyVolumes(); }
        public void SaveVolumes()
        {
            PlayerPrefs.SetFloat("RoleC.Master", Master); PlayerPrefs.SetFloat("RoleC.Effects", Effects);
            PlayerPrefs.SetFloat("RoleC.Ambience", Ambience); PlayerPrefs.Save();
        }
        private void ApplyVolumes()
        {
            if (oneShot == null) return;
            oneShot.volume = Master * Effects;
            hum.volume = Master * Ambience * .5f; repair.volume = Master * Effects * .4f;
            underwater.volume = Master * Ambience * .6f;
            pitched.volume = Master * Effects;
        }
        private AudioClip Clip(string name)
        {
            string key = name + (muffled ? "_muffled" : "");
            AudioClip result = Load(key);
            // Recorded cues ship without a filtered variant; fall back to the dry clip.
            if (result == null && muffled)
                result = Load(name);
            return result;
        }
        private AudioClip Load(string key)
        {
            AudioClip result;
            if (!clips.TryGetValue(key, out result))
            { result = Resources.Load<AudioClip>("RoleCAudio/" + key); clips[key] = result; }
            return result;
        }
        // durationScale stretches the cue over time (playback pitch = 1/durationScale);
        // volumeScale multiplies the cue volume. Both default to 1 (no change).
        public void Play(string cue, float durationScale = 1f, float volumeScale = 1f)
        {
            if (!unlocked || oneShot == null) return;
            AudioClip clip = Clip(cue); if (clip == null) return;
            if (Mathf.Approximately(durationScale, 1f))
            {
                oneShot.PlayOneShot(clip, volumeScale);
                return;
            }
            // Pitched cues use their own source so the shared one-shot keeps its pitch.
            pitched.pitch = 1f / Mathf.Max(.01f, durationScale);
            pitched.PlayOneShot(clip, volumeScale);
        }
        private void Loop(AudioSource source, string name, bool active)
        {
            AudioClip clip = Clip(name);
            if (!active || !unlocked || clip == null) { source.Stop(); return; }
            if (source.clip != clip) { source.Stop(); source.clip = clip; }
            if (!source.isPlaying) source.Play();
        }
        // Submersion is read live from the flood system rather than through the snapshot.
        private bool Submerged()
        {
            if (environment == null)
                environment = FindFirstObjectByType<FloodingEnvironmentController>();
            return environment != null && environment.IsSubmerged;
        }
        public void Present(VoyageSnapshot state)
        {
            if (state == null || oneShot == null) return;
            muffled = state.Oxygen01 < .25f && state.Mode == VoyageMode.Transit;
            bool travelling = state.Mode == VoyageMode.Transit && !state.Paused;
            Travelling = travelling;
            hum.transform.position = state.EnginePos;
            repair.transform.position = state.RepairPos;
            Loop(hum, "hum", travelling && state.EngineRunning);
            Loop(repair, "repair", travelling && state.IsRepairing);
            Loop(underwater, "underwater", Submerged());
            if (travelling && state.CreatureAttacking && Time.unscaledTime >= roarAt)
            {
                Play("creature_roar");
                roarAt = Time.unscaledTime + Random.Range(RoarGapMin, RoarGapMax);
            }
            if (previous != null)
            {
                if (state.Mode == VoyageMode.Transit && previous.Mode == VoyageMode.Transit)
                {
                    if (state.ActiveLeaks < previous.ActiveLeaks) Play("repair_done");
                    if (state.ActiveLeaks > previous.ActiveLeaks) Play("leak_break");
                    if (state.IceImpacts > previous.IceImpacts) Play("ice_impact");
                }
                if (state.Mode == VoyageMode.Docked && previous.Mode != VoyageMode.Docked) Play("dock");
                if (state.Mode == VoyageMode.Failed && previous.Mode != VoyageMode.Failed) Play("failure");
                if (state.Mode == VoyageMode.Completed && previous.Mode != VoyageMode.Completed) Play("success");
            }
            if (travelling && (state.Hull01 <= .3f || state.Oxygen01 <= .25f) && Time.unscaledTime >= alarmAt)
            { Play("alarm"); alarmAt = Time.unscaledTime + 3f; }
            previous = state.Copy();
        }
        private void OnDisable()
        {
            if (oneShot == null) return;
            oneShot.Stop(); hum.Stop(); repair.Stop();
            underwater.Stop(); pitched.Stop();
        }
    }
}
