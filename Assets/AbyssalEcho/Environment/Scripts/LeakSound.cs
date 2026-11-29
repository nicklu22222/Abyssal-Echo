using AbyssalEcho.RoleC;
using UnityEngine;

namespace AbyssalEcho.Environment
{
    // Each open leak makes its own sound where it sits.
    [RequireComponent(typeof(LeakPoint))]
    public class LeakSound : MonoBehaviour
    {
        private const float VolumeScale = 0.42f;

        private LeakPoint leak;
        private AudioSource source;

        private void Awake()
        {
            leak = GetComponent<LeakPoint>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1f;
            source.minDistance = 2f;
            source.maxDistance = 25f;
        }

        private void Update()
        {
            RoleCAudio audio = RoleCAudio.Current;
            bool audible = leak.IsOpen && audio != null && audio.Unlocked && audio.Travelling;
            if (!audible)
            {
                if (source.isPlaying)
                    source.Stop();
                return;
            }
            AudioClip clip = audio.CueClip("leak");
            if (clip == null)
            {
                source.Stop();
                return;
            }
            if (source.clip != clip)
            {
                source.Stop();
                source.clip = clip;
            }
            source.volume = audio.EffectsVolume * VolumeScale;
            if (!source.isPlaying)
                source.Play();
        }
    }
}
