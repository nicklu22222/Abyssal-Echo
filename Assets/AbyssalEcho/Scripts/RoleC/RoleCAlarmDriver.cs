using UnityEngine;

namespace AbyssalEcho.RoleC
{
    public class RoleCAlarmDriver : MonoBehaviour
    {
        public RoleCUI UI;
        public Renderer[] Hosts = new Renderer[0];
        public string AlertProperty = "_AlertLevel";
        private MaterialPropertyBlock block;
        private void Awake() { block = new MaterialPropertyBlock(); }
        private void LateUpdate()
        {
            if (UI == null || UI.Snapshot == null) return;
            float alert = UI.Snapshot.Mode == VoyageMode.Menu ? 0f : 1f - Mathf.Clamp01(UI.Snapshot.Hull01);
            foreach (Renderer host in Hosts)
            {
                if (host == null) continue;
                // Material-index blocks preserve properties owned by other shader authors.
                Material[] materials = host.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || !materials[i].HasProperty(AlertProperty)) continue;
                    host.GetPropertyBlock(block, i); block.SetFloat(AlertProperty, alert);
                    host.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
