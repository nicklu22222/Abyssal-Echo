using UnityEngine;

namespace AbyssalEcho
{
    public class WorldAxes : MonoBehaviour
    {
        public Vector3 Bow
        {
            get { return transform.forward; }
        }
        public Vector3 Starboard
        {
            get { return transform.right; }
        }
        public Vector3 DeckUp
        {
            get { return transform.up; }
        }

        public Vector3 WorldToVessel(Vector3 worldDelta)
        {
            return new Vector3(
                Vector3.Dot(worldDelta, Starboard),
                Vector3.Dot(worldDelta, DeckUp),
                Vector3.Dot(worldDelta, Bow));
        }

        public Vector3 VesselToWorld(Vector3 vesselDelta)
        {
            return Starboard * vesselDelta.x
                 + DeckUp * vesselDelta.y
                 + Bow * vesselDelta.z;
        }
    }
}
