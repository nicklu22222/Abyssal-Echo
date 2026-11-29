using UnityEngine;

namespace AbyssalEcho
{
    public class PlayerAnimatorDriver : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Animator animator;

        private CharacterController _controller;
        private static readonly int IsMovingId = Animator.StringToHash("IsMoving");
        private static readonly int IsJoggingId = Animator.StringToHash("IsJogging");

        private void Awake()
        {
            _controller = motor != null
                ? motor.GetComponent<CharacterController>()
                : GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (animator == null || _controller == null)
                return;

            Vector3 velocity = _controller.velocity;
            float planarSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            // While control is locked the motor stops calling Move, so the
            // CharacterController keeps reporting the velocity it had when the
            // interaction started. Ignore it and play the idle pose instead.
            bool locked = motor != null && motor.IsControlLocked;
            bool moving = !locked && planarSpeed > 0.5f;
            bool jogging = moving && motor != null && motor.IsSprinting;
            animator.SetBool(IsMovingId, moving);
            animator.SetBool(IsJoggingId, jogging);
        }
    }
}
