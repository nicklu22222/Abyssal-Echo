//
//

using UnityEngine;
using UnityEngine.InputSystem;

namespace AbyssalEcho
{
    public class Ladder : MonoBehaviour
    {
        [SerializeField] private float climbSpeed = 1.5f;
        [SerializeField] private float attachDistance = 0.45f;
        [SerializeField] private float ladderBottomY = 0f;
        [SerializeField] private float ladderTopY = 3.3f;
        [SerializeField] private SlidingPanel hatchPanel;
        // Off by default: a closed hatch does not block the ladder yet.
        [SerializeField] private bool hatchBlocksClimb;

        private PlayerMotor _climber;
        private CharacterController _controller;
        private bool _goingUp;
        private int _phase;

        public bool IsBusy
        {
            get { return _climber != null; }
        }

        public bool CanUse
        {
            get { return !hatchBlocksClimb || hatchPanel == null || hatchPanel.IsOpen; }
        }

        public void SetHatch(SlidingPanel panel)
        {
            hatchPanel = panel;
        }

        public void StartClimb(bool goingUp, PlayerMotor climber)
        {
            if (IsBusy || !CanUse || climber == null)
                return;

            _climber = climber;
            _controller = climber.GetComponent<CharacterController>();
            _goingUp = goingUp;
            _phase = 0;

            _controller.enabled = false;

            _climber.transform.rotation =
                Quaternion.LookRotation(-transform.right, Vector3.up);

            if (goingUp)
            {
                SetAttached(ladderBottomY);
            }
            else
            {
                float feetY = ladderTopY - CentroidHeight();
                SetAttached(feetY);
            }

            _climber.BeginClimb();
        }

        private void Update()
        {
            if (_climber == null)
                return;

            if (InteractionCancel.Triggered)
            {
                Finish();
                return;
            }

            if (_goingUp)
                UpdateUp();
            else
                UpdateDown();
        }

        private void UpdateUp()
        {
            if (_phase == 0)
            {
                float currentY = _climber.transform.position.y;
                float nextY = Mathf.Min(
                    currentY + climbSpeed * Time.deltaTime, ladderTopY);
                SetAttached(nextY);

                if (nextY >= ladderTopY - 0.001f)
                {
                    _phase = 1;
                    _controller.enabled = true;
                }
                return;
            }

            if (HasMoveInput())
                Finish();
        }

        private void UpdateDown()
        {
            float currentY = _climber.transform.position.y;
            float nextY = Mathf.Max(
                currentY - climbSpeed * Time.deltaTime, ladderBottomY);
            SetAttached(nextY);

            if (nextY <= ladderBottomY + 0.001f)
            {
                _controller.enabled = true;
                Finish();
            }
        }

        private float CentroidHeight()
        {
            return _controller.center.y;
        }

        private bool HasMoveInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
                return false;

            return kb.wKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame ||
                   kb.sKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
        }

        private void SetAttached(float feetY)
        {
            Vector3 rootPos = transform.position;
            Vector3 position = new Vector3(rootPos.x, feetY, rootPos.z);
            position += transform.right * attachDistance;
            _climber.transform.position = position;
        }

        private void Finish()
        {
            if (_controller != null)
                _controller.enabled = true;
            PlayerMotor climber = _climber;
            _climber = null;
            _controller = null;
            climber.EndClimb();
        }
    }
}
