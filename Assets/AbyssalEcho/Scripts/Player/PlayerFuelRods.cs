
using UnityEngine;

namespace AbyssalEcho
{
    public class PlayerFuelRods : MonoBehaviour
    {
        [SerializeField, Min(0)] private int startingRods = 4;
        [SerializeField, Min(1)] private int maxRods = 10;

        private int rods;

        public int Count => rods;
        public int Capacity => Mathf.Max(1, maxRods);
        public bool IsFull => rods >= Mathf.Max(1, maxRods);

        private void Awake()
        {
            int cap = Mathf.Max(1, maxRods);
            rods = Mathf.Clamp(startingRods, 0, cap);
        }

        public bool AddRod()
        {
            if (rods >= Mathf.Max(1, maxRods))
                return false;
            rods++;
            return true;
        }

        public bool TryConsumeRod()
        {
            if (rods <= 0)
                return false;
            rods--;
            return true;
        }

        public void ResetToStarting()
        {
            rods = Mathf.Max(0, startingRods);
        }

        public void SetCount(int value)
        {
            rods = Mathf.Clamp(value, 0, Mathf.Max(1, maxRods));
        }
    }
}
