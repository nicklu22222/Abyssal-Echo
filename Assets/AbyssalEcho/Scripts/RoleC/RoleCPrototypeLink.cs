using UnityEngine;

namespace AbyssalEcho.RoleC
{
    [DefaultExecutionOrder(-200)]
    public class RoleCPrototypeLink : MonoBehaviour
    {
        public RoleCUI UI;
        public PlayerMotor Motor;
        public PlayerInteractor Interactor;
        public bool EnsurePrototypeInteractionComponents = true;
        public bool PauseUsingTimeScale = false;
        private FlashlightToggle flashlight;
        private bool blocked, ownsPause;
        private bool motorWasEnabled, interactorWasEnabled, flashlightWasEnabled;
        private float savedTimeScale, stepTimer;
        private Vector3 lastPosition;
        private RoleCAudio feedback;
        private bool ready;

        // Footsteps are timed rather than distance-based so the cadence is fixed at
        // 2 per second while walking, and 1.5x faster while sprinting.
        private const float StepInterval = 0.5f;
        private const float SprintStepScale = 1.5f;

        private void Awake()
        {
            if (UI == null) UI = GetComponent<RoleCUI>();
            if (Motor == null) Motor = FindFirstObjectByType<PlayerMotor>();
            if (!EnsurePrototypeInteractionComponents || Motor == null) return;
            if (Interactor == null) Interactor = Motor.GetComponentInChildren<PlayerInteractor>();
            // Use the existing implementations and only fill missing components.
            if (Interactor == null) Interactor = Motor.gameObject.AddComponent<PlayerInteractor>();
        }

        private void Start()
        {
            if (UI == null) UI = GetComponent<RoleCUI>();
            if (Motor == null) Motor = FindFirstObjectByType<PlayerMotor>();
            if (Interactor == null) Interactor = FindFirstObjectByType<PlayerInteractor>();
            if (Motor != null) { flashlight = Motor.GetComponentInChildren<FlashlightToggle>(); lastPosition = Motor.transform.position; }
            feedback = GetComponent<RoleCAudio>();
            ready = true; AttachPresentation();
        }
        private void OnEnable() { if (ready) AttachPresentation(); }
        private void AttachPresentation()
        {
            if (Motor != null) lastPosition = Motor.transform.position;
        }
        private void Update()
        {
            if (UI == null) return;
            bool shouldBlock = UI.BlocksPlayerInput;
            if (shouldBlock != blocked)
            {
                if (shouldBlock)
                {
                    motorWasEnabled = Motor != null && Motor.enabled;
                    interactorWasEnabled = Interactor != null && Interactor.enabled;
                    flashlightWasEnabled = flashlight != null && flashlight.enabled;
                    if (Motor != null) Motor.enabled = false;
                    if (Interactor != null) Interactor.enabled = false;
                    if (flashlight != null) flashlight.enabled = false;
                }
                else RestorePlayer();
                blocked = shouldBlock;
            }
            bool shouldPause = PauseUsingTimeScale && UI.Snapshot != null && UI.Snapshot.Paused;
            if (shouldPause && !ownsPause) { savedTimeScale = Time.timeScale; Time.timeScale = 0f; ownsPause = true; }
            else if (!shouldPause && ownsPause) RestorePause();
            if (Motor != null)
            {
                Vector3 delta = Motor.transform.position - lastPosition; delta.y = 0;
                float travelled = delta.magnitude;
                // Ignore spawn/retry teleports and ladder travel; steps follow real deck movement.
                bool moving = !blocked && !Motor.IsControlLocked && travelled > 0.0001f && travelled < 1f;
                float interval = Motor.IsSprinting ? StepInterval / SprintStepScale : StepInterval;
                if (moving)
                {
                    stepTimer += Time.deltaTime;
                    if (stepTimer >= interval)
                    {
                        stepTimer = 0f;
                        if (feedback != null) feedback.Play("step");
                    }
                }
                else
                {
                    stepTimer = 0f;
                }
                lastPosition = Motor.transform.position;
            }
        }
        private void LateUpdate()
        {
        }
        private void RestorePlayer()
        {
            if (Motor != null) Motor.enabled = motorWasEnabled;
            if (Interactor != null) Interactor.enabled = interactorWasEnabled;
            if (flashlight != null) flashlight.enabled = flashlightWasEnabled;
        }
        private void RestorePause() { Time.timeScale = savedTimeScale; ownsPause = false; }
        private void OnDisable()
        {
            if (blocked) { RestorePlayer(); blocked = false; }
            if (ownsPause) RestorePause();
        }
    }
}
