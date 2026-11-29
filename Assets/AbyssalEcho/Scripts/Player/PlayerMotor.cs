using UnityEngine;

namespace AbyssalEcho
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 3.0f;
        [SerializeField] private float sprintSpeed = 5.0f;
        [SerializeField] private float gravity = -20.0f;
        [SerializeField] private Camera facingCamera;
        [SerializeField] private float aimSampleRate = 60.0f;

        private CharacterController _controller;
        private float _verticalVelocity;
        private float _environmentalSpeedMultiplier = 1.0f;
        private int _controlLocks;

        private Vector3 _aimDirection = Vector3.forward;
        private float _nextAimSampleTime;

        public bool IsClimbing { get; private set; }

        public bool IsControlLocked
        {
            get { return IsClimbing || _controlLocks > 0; }
        }

        public bool IsSprinting { get; private set; }

        public float EnvironmentalSpeedMultiplier
        {
            get { return _environmentalSpeedMultiplier; }
            set { _environmentalSpeedMultiplier = value; }
        }

        public Vector3 Centroid
        {
            get { return transform.position + _controller.center; }
        }

        public void BeginClimb()
        {
            IsClimbing = true;
            _verticalVelocity = 0f;
        }

        public void EndClimb()
        {
            IsClimbing = false;
        }

        public void HoldControl()
        {
            _controlLocks++;
        }

        public void ReleaseControl()
        {
            _controlLocks = Mathf.Max(0, _controlLocks - 1);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (IsControlLocked)
                return;

            Vector2 input = ReadMoveInput();
            Vector3 move = new Vector3(input.x, 0.0f, input.y);
            if (move.sqrMagnitude > 1.0f)
                move.Normalize();

            Camera cam = facingCamera != null ? facingCamera : Camera.main;
            if (cam != null)
            {
                Vector3 camFwd = cam.transform.forward;
                camFwd.y = 0.0f;
                Vector3 camRight = cam.transform.right;
                camRight.y = 0.0f;
                if (camFwd.sqrMagnitude > 0.001f)
                {
                    camFwd.Normalize();
                    camRight.Normalize();
                    move = (camFwd * input.y + camRight * input.x).normalized;
                }
            }

            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            bool shiftHeld = keyboard != null &&
                (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            IsSprinting = move.sqrMagnitude > 0.01f && shiftHeld;
            float baseSpeed = IsSprinting ? sprintSpeed : moveSpeed;
            float currentSpeed = baseSpeed * _environmentalSpeedMultiplier;

            if (Time.unscaledTime >= _nextAimSampleTime)
            {
                _nextAimSampleTime = Time.unscaledTime + 1.0f / Mathf.Max(aimSampleRate, 1.0f);
                Vector3 faceDir = ReadMouseFacing();
                if (faceDir.sqrMagnitude > 0.001f)
                    _aimDirection = faceDir.normalized;
            }
            transform.rotation = Quaternion.LookRotation(_aimDirection, Vector3.up);

            if (_controller.isGrounded && _verticalVelocity < 0.0f)
                _verticalVelocity = -1.0f;
            else
                _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = move * currentSpeed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        private static Vector2 ReadMoveInput()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null)
                return Vector2.zero;

            float x = 0.0f, z = 0.0f;
            if (kb.dKey.isPressed) { x += 1.0f; }
            if (kb.aKey.isPressed) { x -= 1.0f; }
            if (kb.wKey.isPressed) { z += 1.0f; }
            if (kb.sKey.isPressed) { z -= 1.0f; }
            return new Vector2(x, z);
        }

        private Vector3 ReadMouseFacing()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            Camera cam = facingCamera != null ? facingCamera : Camera.main;
            if (mouse == null || cam == null)
                return Vector3.zero;

            Vector3 feet = transform.position;
            Plane aimPlane = new Plane(Vector3.up, feet);
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            float enter;
            if (!aimPlane.Raycast(ray, out enter))
                return Vector3.zero;

            Vector3 faceDir = ray.GetPoint(enter) - feet;
            faceDir.y = 0.0f;
            if (faceDir.sqrMagnitude < 0.01f)
                return Vector3.zero;
            return faceDir;
        }
    }
}
