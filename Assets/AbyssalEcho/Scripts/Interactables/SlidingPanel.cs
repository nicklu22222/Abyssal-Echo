using System.Collections;
using AbyssalEcho.RoleC;
using UnityEngine;

namespace AbyssalEcho
{
    [RequireComponent(typeof(BoxCollider))]
    public class SlidingPanel : MonoBehaviour, IInteractable
    {
        [SerializeField] private Transform panel;
        [SerializeField] private Vector3 closedScale = Vector3.one;
        [SerializeField] private Vector3 closedLocalPosition = Vector3.zero;
        [SerializeField] private Vector3 openScale = Vector3.one;
        [SerializeField] private Vector3 openLocalPosition = Vector3.zero;
        [SerializeField] private bool open;
        [SerializeField, Min(0.01f)] private float moveDuration = 0.4f;

        private Coroutine moveRoutine;
        private BoxCollider trigger;

        public bool IsOpen => open;
        public bool IsMoving => moveRoutine != null;

        public string PromptText => open ? "Door (Open) — Close" : "Door (Closed) — Open";

        public void Configure(
            Transform newPanel,
            Vector3 newClosedScale,
            Vector3 newOpenScale,
            Vector3 newOpenLocalPosition,
            bool startOpen)
        {
            panel = newPanel;
            closedScale = newClosedScale;
            closedLocalPosition = Vector3.zero;
            openScale = newOpenScale;
            openLocalPosition = newOpenLocalPosition;
            open = startOpen;
            ApplyState();
        }

        public void SetOpenImmediate(bool value)
        {
            if (moveRoutine != null)
            {
                StopCoroutine(moveRoutine);
                moveRoutine = null;
            }
            open = value;
            ApplyState();
        }

        public void ResetState()
        {
            SetOpenImmediate(false);
        }

        public bool CanInteract(PlayerInteractor player)
        {
            return true;
        }

        public void Interact(PlayerInteractor player)
        {
            open = !open;
            if (moveRoutine != null)
                StopCoroutine(moveRoutine);
            moveRoutine = StartCoroutine(MovePanelRoutine(open));
            PlayDoorSound();
        }

        // Doors and hatches share one clip; stretch it to span the slide duration.
        private void PlayDoorSound()
        {
            RoleCAudio audio = RoleCAudio.Current;
            if (audio == null)
                return;
            AudioClip clip = audio.CueClip("door");
            float durationScale = 1f;
            if (clip != null && clip.length > 0.01f)
                durationScale = moveDuration / clip.length;
            audio.Play("door", durationScale);
        }

        private void Awake()
        {
            trigger = GetComponent<BoxCollider>();
            ApplyState();
        }

        private IEnumerator MovePanelRoutine(bool opening)
        {
            Vector3 startScale = panel.localScale;
            Vector3 startPosition = panel.localPosition;
            Vector3 targetScale = opening ? openScale : closedScale;
            Vector3 targetPosition = opening ? openLocalPosition : closedLocalPosition;

            float elapsed = 0f;
            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / moveDuration);
                panel.localScale = Vector3.Lerp(startScale, targetScale, t);
                panel.localPosition = Vector3.Lerp(startPosition, targetPosition, t);
                SyncTriggerSize();
                yield return null;
            }

            panel.localScale = targetScale;
            panel.localPosition = targetPosition;
            SyncTriggerSize();
            moveRoutine = null;
        }

        private void SyncTriggerSize()
        {
            if (trigger != null)
                trigger.size = panel.localScale;
        }

        private void ApplyState()
        {
            if (panel == null)
                return;

            panel.localScale = open ? openScale : closedScale;
            panel.localPosition = open ? openLocalPosition : closedLocalPosition;
            SyncTriggerSize();
        }
    }
}
