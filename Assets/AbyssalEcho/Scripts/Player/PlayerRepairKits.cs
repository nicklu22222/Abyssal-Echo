
using UnityEngine;

namespace AbyssalEcho
{
    public class PlayerRepairKits : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxKits = 5;

        private int kits;

        public int Count => kits;
        public int Capacity => Mathf.Max(1, maxKits);
        public bool IsFull => kits >= Mathf.Max(1, maxKits);

        public bool AddKit()
        {
            if (kits >= Mathf.Max(1, maxKits))
                return false;
            kits++;
            return true;
        }

        public bool TryConsumeKit()
        {
            if (kits <= 0)
                return false;
            kits--;
            return true;
        }

        public void ResetToStarting()
        {
            kits = 0;
        }

        public void SetCount(int value)
        {
            kits = Mathf.Clamp(value, 0, Mathf.Max(1, maxKits));
        }
    }
}
