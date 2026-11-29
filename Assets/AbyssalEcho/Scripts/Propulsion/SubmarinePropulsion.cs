using AbyssalEcho;
using UnityEngine;

namespace AbyssalEcho.Propulsion
{
    public class SubmarinePropulsion : MonoBehaviour, IApplianceEffectSource
    {
        [SerializeField] private EngineGearSpec gears = new EngineGearSpec();
        [SerializeField] private float submarineMassKg = 100000f;
        [SerializeField] private float waterDragCoefficient = 25000f;

        private int commandedGear;
        private bool powered = true;
        private float speed;

        public int CurrentGear
        {
            get { return commandedGear; }
        }

        public int EffectiveGear
        {
            get { return powered ? EngineGearSpec.ClampGear(commandedGear) : 0; }
        }

        public float CurrentSpeed
        {
            get { return speed; }
        }

        public float SubmarineMassKg
        {
            get { return submarineMassKg; }
        }

        public float WaterDragCoefficient
        {
            get { return waterDragCoefficient; }
        }

        public float CurrentThrust
        {
            get
            {
                int gear = EffectiveGear;
                float magnitude = gears.ThrustNewtons(gear);
                if (gear < 0)
                    return -magnitude;
                return magnitude;
            }
        }

        public float TargetSpeed
        {
            get
            {
                if (waterDragCoefficient <= 0f)
                    return 0f;
                return CurrentThrust / waterDragCoefficient;
            }
        }

        public float TerminalSpeed(int gear)
        {
            if (waterDragCoefficient <= 0f)
                return 0f;
            return gears.ThrustNewtons(gear) / waterDragCoefficient;
        }

        public float PowerWatts(int gear)
        {
            return gears.PowerWatts(gear);
        }

        public void SetCommand(int gear, bool isPowered)
        {
            commandedGear = EngineGearSpec.ClampGear(gear);
            powered = isPowered;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || submarineMassKg <= 0f)
                return;
            float acceleration = (CurrentThrust - waterDragCoefficient * speed) / submarineMassKg;
            speed += acceleration * deltaTime;
            if (Mathf.Abs(speed) < 0.0001f)
                speed = 0f;
        }

        public void ResetMotion()
        {
            speed = 0f;
        }

        public string EffectAt(int level)
        {
            if (level == 0)
                return "NO THRUST";
            float thrustKn = gears.ThrustNewtons(level) / 1000f;
            float terminal = TerminalSpeed(level);
            string direction = level < 0 ? "ASTERN" : "AHEAD";
            return direction + " " + thrustKn.ToString("0.0") + " kN  " + terminal.ToString("0.0") + " m/s";
        }
    }
}
