using System;

namespace AbyssalEcho.Propulsion
{
    [Serializable]
    public class EngineGearSpec
    {
        public const int MaxGear = 3;

        public float[] powerWatts = { 40f, 100f, 180f };
        public float[] thrustNewtons = { 25000f, 62500f, 100000f };

        public static int ClampGear(int gear)
        {
            if (gear < -MaxGear)
                return -MaxGear;
            if (gear > MaxGear)
                return MaxGear;
            return gear;
        }

        public float PowerWatts(int gear)
        {
            int magnitude = Magnitude(gear);
            if (magnitude == 0 || powerWatts == null)
                return 0f;
            int index = magnitude - 1;
            if (index >= powerWatts.Length)
                index = powerWatts.Length - 1;
            return powerWatts[index];
        }

        public float ThrustNewtons(int gear)
        {
            int magnitude = Magnitude(gear);
            if (magnitude == 0 || thrustNewtons == null)
                return 0f;
            int index = magnitude - 1;
            if (index >= thrustNewtons.Length)
                index = thrustNewtons.Length - 1;
            return thrustNewtons[index];
        }

        private static int Magnitude(int gear)
        {
            int clamped = ClampGear(gear);
            return clamped < 0 ? -clamped : clamped;
        }
    }
}
