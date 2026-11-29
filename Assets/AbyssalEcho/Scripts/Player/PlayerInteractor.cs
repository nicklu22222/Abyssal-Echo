
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace AbyssalEcho
{
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float interactionRadius = 2.0f;
        [SerializeField] private LayerMask layerMask = ~0;
        [SerializeField] private LayerMask blockerMask = ~0;
        [SerializeField, Min(2f)] private float previewRadius = 5f;

        private PlayerMotor _motor;
        private Camera _camera;
        private Text _promptText;
        private RectTransform _promptRect;
        private float emptyClickHintUntil;

        public PlayerMotor Motor
        {
            get { return _motor; }
        }

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            layerMask = LayerMask.GetMask("Interactable");
            blockerMask = LayerMask.GetMask("Hull");
            EnsureInteractionHints();
            BuildPromptUI();
        }

        // Every interactable can be highlighted by the quest director. Builders can
        // assign an explicit full object name; anything missed gets the same fallback.
        private static void EnsureInteractionHints()
        {
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour == null)
                    continue;
                IInteractable interactable = behaviour as IInteractable;
                if (interactable == null)
                    continue;
                InteractableHint hint = behaviour.GetComponent<InteractableHint>();
                bool created = hint == null;
                if (created)
                {
                    hint = behaviour.gameObject.AddComponent<InteractableHint>();
                    hint.enabled = false;
                }
                if (hint.Hosts == null || hint.Hosts.Length == 0)
                    hint.Hosts = behaviour.GetComponentsInChildren<Renderer>(true);
                if (string.IsNullOrEmpty(hint.TargetId))
                    hint.TargetId = behaviour.gameObject.name;
            }
        }

        private void BuildPromptUI()
        {
            var root = new GameObject("Interaction Prompt", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            var obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(root.transform, false);
            _promptRect = (RectTransform)obj.transform;
            _promptRect.anchorMin = _promptRect.anchorMax = Vector2.zero;
            _promptRect.pivot = new Vector2(0.5f, 0.5f);
            _promptRect.anchoredPosition = Vector2.zero;
            _promptRect.sizeDelta = new Vector2(440, 60);
            var bg = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(obj.transform, false);
            var bgRt = (RectTransform)bg.transform;
            bgRt.anchorMin = bgRt.anchorMax = bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;
            var bgImg = bg.GetComponent<Image>();
            bgImg.color = new Color(0f, 0f, 0f, .55f);
            bgImg.raycastTarget = false;
            bg.transform.SetAsFirstSibling();
            _promptText = obj.GetComponent<Text>();
            _promptText.font = Resources.Load<Font>("Inter-Regular");
            _promptText.fontSize = 16;
            _promptText.color = new Color(1f, .9f, .6f, 1f);
            _promptText.alignment = TextAnchor.MiddleCenter;
            _promptText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _promptText.raycastTarget = false;
            _promptText.text = "";
            _promptText.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || (_motor != null && _motor.IsControlLocked) ||
                (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                HidePrompt();
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                HidePrompt();
                return;
            }

            if (_camera == null)
                _camera = Camera.main;
            if (_camera == null)
            {
                HidePrompt();
                return;
            }

            Ray ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
            Vector3 centroid = _motor != null ? _motor.Centroid : transform.position;
            IInteractable hover = InspectTarget(ray, centroid, transform.forward, out string feedback);
            if (hover != null && mouse.leftButton.wasPressedThisFrame)
            {
                emptyClickHintUntil = 0f;
                hover.Interact(this);
            }
            else if (hover == null && string.IsNullOrEmpty(feedback) && mouse.leftButton.wasPressedThisFrame)
                emptyClickHintUntil = Time.unscaledTime + 1.8f;
            if (string.IsNullOrEmpty(feedback) && Time.unscaledTime < emptyClickHintUntil)
                feedback = "No usable target here. Aim at a visible device and move closer.";

            if (!string.IsNullOrEmpty(feedback))
            {
                Vector2 mousePos = mouse.position.ReadValue();
                float width = Mathf.Min(440f, Mathf.Max(64f, Screen.width - 16f));
                _promptRect.sizeDelta = new Vector2(width, 60f);
                float px = Mathf.Clamp(mousePos.x, width * .5f + 8f, Screen.width - width * .5f - 8f);
                float py = Mathf.Clamp(mousePos.y - 48f, 38f, Screen.height - 38f);
                _promptRect.anchoredPosition = new Vector2(px, py);
                _promptText.text = feedback;
                _promptText.gameObject.SetActive(true);
            }
            else
            {
                HidePrompt();
            }

        }

        private void HidePrompt()
        {
            if (_promptText != null)
                _promptText.gameObject.SetActive(false);
        }

        // Query-only entry for scene checks. A returned target is actionable; a
        // non-empty message can also explain a visible but unavailable target.
        public IInteractable InspectTarget(Ray ray, Vector3 centroid, Vector3 facing, out string feedback)
        {
            feedback = string.Empty;
            bool hitSomething = Physics.Raycast(ray, out RaycastHit hit,
                _camera != null ? _camera.farClipPlane : 100f, layerMask, QueryTriggerInteraction.Collide);
            if (!hitSomething)
                return null;

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable == null) return null;
            Behaviour behaviour = interactable as Behaviour;
            if (behaviour != null && !behaviour.isActiveAndEnabled) return null;
            float pointDistance = (hit.point - centroid).magnitude;
            if (pointDistance > Mathf.Max(interactionRadius, previewRadius))
                return null;

            Vector3 targetPoint = hit.point;
            Vector3 toTarget = targetPoint - centroid;
            float targetDistance = toTarget.magnitude;
            // Match the visible half-angle; never identify a target behind the diver.
            if (targetDistance > .0001f && facing.sqrMagnitude > .000001f &&
                Vector3.Dot(toTarget / targetDistance, facing.normalized) < Mathf.Cos(70f * Mathf.Deg2Rad))
                return null;
            if (targetDistance > 0.0001f)
            {
                Vector3 direction = toTarget / targetDistance;
                bool blocked = Physics.Raycast(centroid, direction,
                    // Stop just short of the picked surface. Extending the ray through
                    // a wall-mounted pipe also hits its backing wall and rejects it.
                    Mathf.Max(0f, targetDistance - 0.03f),
                    blockerMask, QueryTriggerInteraction.Ignore);
                if (blocked)
                    return null;
            }

            // Occlusion was checked before producing identifying text. Distant
            // targets cannot be used and invisible targets never gain a label.
            if (pointDistance > interactionRadius)
            {
                feedback = interactable.PromptText + "\nMove closer (within " + interactionRadius.ToString("0.#") + " m).";
                return null;
            }
            if (!interactable.CanInteract(this))
            {
                feedback = interactable.GetUnavailableReason(this);
                return null;
            }
            feedback = "[LMB] " + interactable.PromptText;
            return interactable;
        }
    }
}
