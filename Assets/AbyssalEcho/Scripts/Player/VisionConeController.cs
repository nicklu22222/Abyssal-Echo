using UnityEngine;

namespace AbyssalEcho
{
    [DefaultExecutionOrder(50)]
    public class VisionConeController : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;

        private const string PlayerPosId = "_PlayerPos";
        private const string PlayerDirId = "_PlayerDir";

        private Transform _source;

        private void Awake()
        {
            _source = motor != null ? motor.transform : transform;
        }

        private void LateUpdate()
        {
            Vector3 apex = motor != null ? motor.Centroid : _source.position;
            Vector3 axis = _source.forward;

            Shader.SetGlobalVector(PlayerPosId, new Vector4(apex.x, apex.y, apex.z, 1.0f));
            Shader.SetGlobalVector(PlayerDirId, new Vector4(axis.x, axis.y, axis.z, 0.0f));
        }

        private void OnDisable()
        {
            Shader.SetGlobalVector(PlayerDirId, Vector4.zero);
        }
    }
}
