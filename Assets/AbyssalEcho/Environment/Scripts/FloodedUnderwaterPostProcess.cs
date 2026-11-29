using UnityEngine;

namespace AbyssalEcho
{
    [RequireComponent(typeof(Camera))]
    public class FloodedUnderwaterPostProcess : MonoBehaviour
    {
        [SerializeField] private Material effectMaterial;

        [Range(0f, 1f)]
        [SerializeField] private float floodLevel = 0f;

        [SerializeField] private bool demoSubmerged = false;

        [Range(0f, 1f)]
        [SerializeField] private float demoFloodLevel = 1f;

        public void SetFloodLevel(float value)
        {
            floodLevel = Mathf.Clamp01(value);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (effectMaterial == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            float activeFloodLevel = demoSubmerged
                ? demoFloodLevel
                : floodLevel;

            effectMaterial.SetFloat("_FloodLevel", activeFloodLevel);
            Graphics.Blit(source, destination, effectMaterial);
        }
    }
}
