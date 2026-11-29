using UnityEngine;

namespace AbyssalEcho
{
    public class FlashlightToggle : MonoBehaviour
    {
        [SerializeField] private Light flashlight;
        [SerializeField] private float offIntensity = 0.0f;
        [SerializeField] private float onIntensity = 2.4f;
        [SerializeField] private float drainWatts = 0.5f;

        private bool _isOn;
        private PlayerMotor _motor;
        private PlayerBattery _battery;

        public bool IsOn => _isOn;

        public void SetOn(bool value)
        {
            _isOn = value;
            if (flashlight != null)
                flashlight.intensity = _isOn ? onIntensity : offIntensity;
        }

        private void Awake()
        {
            if (flashlight == null)
                flashlight = CreateFlashlight();
            flashlight.enabled = true;
            flashlight.intensity = offIntensity;
            _motor = GetComponent<PlayerMotor>();
            _battery = GetComponent<PlayerBattery>();
        }

        private Light CreateFlashlight()
        {
            GameObject lightGo = new GameObject("Flashlight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 120f;
            light.range = 30f;
            light.shadows = LightShadows.Hard;
            return light;
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || flashlight == null)
                return;

            if (_motor != null && _motor.IsControlLocked)
                return;

            if (_isOn && _battery != null && !_battery.HasCharge)
            {
                _isOn = false;
                flashlight.intensity = offIntensity;
            }

            if (kb.fKey.wasPressedThisFrame)
            {
                if (!_isOn)
                {
                    if (_battery != null && !_battery.HasCharge)
                        return;
                    _isOn = true;
                    flashlight.intensity = onIntensity;
                }
                else
                {
                    _isOn = false;
                    flashlight.intensity = offIntensity;
                }
            }

            if (_isOn && _battery != null)
                _battery.Drain(drainWatts * Time.deltaTime);
        }
    }
}
