using UnityEngine;

namespace AbyssalEcho
{
    [DefaultExecutionOrder(60)]
    public class VisionConeDepthRenderer : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private LayerMask cullingMask = ~0;
        [SerializeField] private Shader occlusionDepthShader;
        [SerializeField] private int textureResolution = 2048;
        [SerializeField] private float maxDistance = 30.0f;
        [SerializeField] private float cameraFov = 174.0f;
        [SerializeField] private float nearClipPlane = 0.1f;
        [SerializeField] private bool useFloatFormat = true;

        private const float EmptyDistanceSentinel = 1000.0f;

        private RenderTexture _depthRT;
        private GameObject _camGO;
        private Camera _depthCam;
        private bool _initialised;

        private void Awake()
        {
            if (occlusionDepthShader == null)
                occlusionDepthShader = Shader.Find("Hidden/OcclusionDepthEncoder");
            if (occlusionDepthShader == null)
            {
                Debug.LogError("VisionConeDepthRenderer: cannot find " +
                               "Hidden/OcclusionDepthEncoder; occlusion disabled.");
                enabled = false;
                return;
            }

            RenderTextureFormat depthFormat = useFloatFormat
                ? RenderTextureFormat.RFloat
                : RenderTextureFormat.RHalf;
            _depthRT = new RenderTexture(textureResolution, textureResolution, 16,
                                         depthFormat)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            _depthRT.Create();

            _camGO = new GameObject("OcclusionDepthCam");
            _camGO.hideFlags = HideFlags.HideInHierarchy;
            _depthCam = _camGO.AddComponent<Camera>();
            _depthCam.enabled = false;
            _depthCam.orthographic = false;
            _depthCam.fieldOfView = cameraFov;
            _depthCam.aspect = 1.0f;
            _depthCam.nearClipPlane = nearClipPlane;
            _depthCam.farClipPlane = maxDistance;
            _depthCam.cullingMask = cullingMask;
            _depthCam.clearFlags = CameraClearFlags.Color;
            _depthCam.backgroundColor =
                new Color(EmptyDistanceSentinel, 0.0f, 0.0f, 1.0f);
            _depthCam.targetTexture = _depthRT;
            _depthCam.SetReplacementShader(occlusionDepthShader, null);

            Shader.SetGlobalTexture("_OcclusionMap", _depthRT);
            Shader.SetGlobalFloat("_OcclusionMaxDist", maxDistance);

            _initialised = true;
        }

        private void LateUpdate()
        {
            if (!_initialised)
                return;

            Vector3 apex = motor != null ? motor.Centroid : transform.position;
            _camGO.transform.position = apex;
            _camGO.transform.rotation = transform.rotation;

            _depthCam.Render();

            Matrix4x4 vp = _depthCam.projectionMatrix * _depthCam.worldToCameraMatrix;
            Shader.SetGlobalMatrix("_OcclusionVP", vp);
            Shader.SetGlobalVector("_OcclusionPos", apex);
        }

        private void OnDestroy()
        {
            if (_depthCam != null)
                _depthCam.SetReplacementShader(null, null);
            if (_camGO != null)
                DestroyImmediate(_camGO);
            if (_depthRT != null)
            {
                _depthRT.Release();
                DestroyImmediate(_depthRT);
            }
        }
    }
}
