using UnityEngine;

namespace AbyssalEcho.Environment
{
    // The same leak state drives inflow, the broken mesh and this visible jet.
    [DisallowMultipleComponent, RequireComponent(typeof(LeakPoint))]
    public sealed class LeakSpray : MonoBehaviour
    {
        public const string ResourcePath = "Effects/WaterLeakSpray";
        private LeakPoint leak;
        private ParticleSystem spray;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            foreach (var point in FindObjectsByType<LeakPoint>(FindObjectsSortMode.None))
                if (point.GetComponent<LeakSpray>() == null)
                    point.gameObject.AddComponent<LeakSpray>();
        }

        private static void SetLayerRecursive(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root) SetLayerRecursive(child, layer);
        }

        private void Awake()
        {
            leak = GetComponent<LeakPoint>();
            var prefab = Resources.Load<ParticleSystem>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError("Missing leak particle prefab: Resources/" + ResourcePath);
                enabled = false;
                return;
            }
            // The imported pipe can be scaled by 50. Keep the particle host at world scale 1.
            spray = Instantiate(prefab);
            // Same treatment as the junction-box sparks: the Particles layer is
            // excluded from the vision-cone occlusion depth camera, so droplets
            // never write depth that hides the operator or the room behind them.
            int particleLayer = LayerMask.NameToLayer("Particles");
            if (particleLayer >= 0) SetLayerRecursive(spray.transform, particleLayer);
            spray.name = "WaterLeakSpray_" + leak.LeakId;
            spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void LateUpdate()
        {
            if (spray == null) return;
            // Match the junction-box fault sparks: the jet leaves the rear-wall
            // pipe toward the room (world -Z), tipped slightly downward.
            Vector3 inward = (Vector3.back + Vector3.down * .15f).normalized;
            spray.transform.SetPositionAndRotation(leak.VisualPosition + inward * .08f,
                Quaternion.LookRotation(inward));
            bool active = leak.IsOpen;
            var controller = RoleC.RoleCAudio.Current;
            if (controller != null) active &= controller.Travelling;
            if (active && !spray.isPlaying) spray.Play();
            else if (!active && spray.isEmitting)
                spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void OnDisable()
        {
            if (spray != null) spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        private void OnDestroy()
        {
            if (spray != null) Destroy(spray.gameObject);
        }
    }
}
