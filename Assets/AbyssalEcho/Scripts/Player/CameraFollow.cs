using UnityEngine;
using UnityEngine.InputSystem;

namespace AbyssalEcho
{
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private WorldAxes axes;
        [SerializeField] private Vector3 cameraDirection = new Vector3(1.0f, 0.9f, -1.0f);
        [SerializeField] private float distance = 10.0f;
        [SerializeField] private float minDistance = 3.0f;
        [SerializeField] private float maxDistance = 21.0f;
        [SerializeField] private float followSmoothing = 8.0f;
        [SerializeField] private float lookAtHeight = 1.2f;

        [SerializeField] private float zoomSpeed = 3.0f;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 dir = cameraDirection.normalized;
            if (axes != null)
                dir = axes.VesselToWorld(dir).normalized;

            ApplyScrollZoom();

            Vector3 pivot = target.position + Vector3.up * lookAtHeight;
            Vector3 desired = pivot + dir * distance;
            float blend = 1.0f - Mathf.Exp(-followSmoothing * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, blend);

            transform.LookAt(pivot);
        }

        private void ApplyScrollZoom()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;

            float scroll = mouse.scroll.ReadValue().y;
            if (scroll == 0f)
                return;

            distance = Mathf.Clamp(distance - scroll * zoomSpeed, minDistance, maxDistance);
        }
    }
}
