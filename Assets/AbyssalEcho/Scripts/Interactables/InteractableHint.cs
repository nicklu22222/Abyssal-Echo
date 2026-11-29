using UnityEngine;

namespace AbyssalEcho
{
    // Drives the yellow task hint wash on a set of renderers. The pulse itself
    // lives in the VisionCone shader, so the shared device material is never
    // touched; this component only writes _HintLevel through a property block,
    // the same per-renderer override used by RoleCAlarmDriver.
    //
    // Disabling the component clears the hint. That is the hook a task system
    // uses later to switch individual interaction points on and off.
    public class InteractableHint : MonoBehaviour
    {
        public Renderer[] Hosts = new Renderer[0];
        public string HintProperty = "_HintLevel";
        // Full scene object name used by the quest graph (for example
        // Tube_F5, Hatch_Ladder_B5, ElectricPanel_L7, Pump_Lower_B8).
        public string TargetId = "";

        private MaterialPropertyBlock block;

        private void OnEnable()
        {
            Apply(1f);
        }

        private void OnDisable()
        {
            Apply(0f);
        }

        private void Apply(float level)
        {
            if (block == null)
                block = new MaterialPropertyBlock();
            foreach (Renderer host in Hosts)
            {
                if (host == null)
                    continue;
                // One block per material slot: other shader authors keep the
                // properties they have already written to the same renderer.
                Material[] materials = host.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || !materials[i].HasProperty(HintProperty))
                        continue;
                    host.GetPropertyBlock(block, i);
                    block.SetFloat(HintProperty, level);
                    host.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
