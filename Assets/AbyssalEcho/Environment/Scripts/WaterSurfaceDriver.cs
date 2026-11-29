using UnityEngine;

namespace AbyssalEcho.Environment
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class WaterSurfaceDriver : MonoBehaviour
    {
        [SerializeField] private Renderer targetRenderer;
        [SerializeField, Range(0f, 0.5f)] private float amplitude = 0.12f;
        [SerializeField, Range(0.1f, 8f)] private float frequency = 2.1f;
        [SerializeField, Range(0f, 5f)] private float speed = 1.15f;
        [SerializeField, Range(-0.5f, 3.1f)] private float waterLevel = 0.2f;
        [SerializeField, Min(0f)] private float maxVisibleWaterLevel = 3.1f;
        [SerializeField, Min(0f)] private float lowFlatWaterLevel = 0.5f;
        [SerializeField, Min(0f)] private float ceilingHeight = 3.2f;
        [SerializeField] private bool showSideWalls = true;

        private MaterialPropertyBlock propertyBlock;
        private float phaseOffset;
        private float appliedSpeed;
        private bool hasAppliedSpeed;

        private GameObject sideObject;
        private MeshRenderer sideRenderer;
        private Material sideMaterial;
        private static Mesh sideMeshCache;

        public float Amplitude => amplitude;
        public float Frequency => frequency;
        public float Speed => speed;
        public float WaterLevel => waterLevel;

        public void Configure(Renderer renderer, float newAmplitude, float newFrequency, float newSpeed, float newWaterLevel)
        {
            targetRenderer = renderer;
            amplitude = newAmplitude;
            frequency = newFrequency;
            speed = newSpeed;
            waterLevel = newWaterLevel;
            ApplyParameters();
        }

        public void SetParameters(float newAmplitude, float newFrequency, float newSpeed, float newWaterLevel)
        {
            amplitude = newAmplitude;
            frequency = newFrequency;
            speed = newSpeed;
            waterLevel = newWaterLevel;
            ApplyParameters();
        }

        public void SetWaterLevel(float newWaterLevel)
        {
            waterLevel = newWaterLevel;
            ApplyParameters();
        }

        private void OnEnable()
        {
            ApplyParameters();
        }

        private void OnValidate()
        {
            ApplyParameters();
        }

        private void ApplyParameters()
        {
            amplitude = Mathf.Clamp(amplitude, 0f, 0.5f);
            frequency = Mathf.Clamp(frequency, 0.1f, 8f);
            speed = Mathf.Clamp(speed, 0f, 5f);
            waterLevel = Mathf.Clamp(waterLevel, -0.5f, maxVisibleWaterLevel);
            if (Application.isPlaying && hasAppliedSpeed && !Mathf.Approximately(appliedSpeed, speed))
            {
                phaseOffset += Time.timeSinceLevelLoad * (appliedSpeed - speed);
            }
            appliedSpeed = speed;
            hasAppliedSpeed = true;

            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }

            if (targetRenderer == null)
            {
                return;
            }

            if (propertyBlock == null)
                propertyBlock = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat("_Amplitude", EffectiveAmplitude());
            propertyBlock.SetFloat("_Frequency", frequency);
            propertyBlock.SetFloat("_Speed", speed);
            propertyBlock.SetFloat("_WaterLevel", waterLevel);
            propertyBlock.SetFloat("_PhaseOffset", phaseOffset);
            targetRenderer.SetPropertyBlock(propertyBlock);

            MeshFilter filter = targetRenderer.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                Bounds bounds = filter.sharedMesh.bounds;
                Vector3 localLevelOffset = targetRenderer.transform.InverseTransformVector(Vector3.up * waterLevel);
                Vector3 localWaveExtent = targetRenderer.transform.InverseTransformVector(
                    Vector3.up * (amplitude + 0.01f));
                bounds.center += localLevelOffset;
                bounds.Expand(new Vector3(
                    Mathf.Abs(localWaveExtent.x) * 2f,
                    Mathf.Abs(localWaveExtent.y) * 2f,
                    Mathf.Abs(localWaveExtent.z) * 2f));
                targetRenderer.localBounds = bounds;
            }

            EnsureSideWalls();
        }

        // Flat skirt from the floor to the surface, sharing the surface palette.
        // Play-mode only: the generated scene stays untouched and the extra
        // renderer never ends up in a build.
        private void EnsureSideWalls()
        {
            if (!Application.isPlaying || !showSideWalls || targetRenderer == null)
                return;
            if (sideRenderer == null)
                CreateSideWalls();
            if (sideRenderer == null)
                return;

            Vector3 floorPosition = targetRenderer.transform.position;
            sideMaterial.SetFloat("_WaterLevel", floorPosition.y + waterLevel);
            sideMaterial.SetFloat("_FloorY", floorPosition.y);
            // The skirt reads the same wave field for its stripes and its top edge.
            sideMaterial.SetFloat("_Amplitude", EffectiveAmplitude());
            sideMaterial.SetFloat("_Frequency", frequency);
            sideMaterial.SetFloat("_Speed", speed);
            sideMaterial.SetFloat("_PhaseOffset", phaseOffset);
        }

        private void CreateSideWalls()
        {
            Shader sideShader = Shader.Find("AbyssalEcho/WaterSideVisionCone");
            if (sideShader == null)
            {
                Debug.LogWarning("Water side shader missing: AbyssalEcho/WaterSideVisionCone");
                return;
            }

            Material source = targetRenderer.sharedMaterial;
            sideMaterial = new Material(sideShader);
            sideMaterial.name = "M_WaterSide_Runtime";
            CopyColor(source, "_ShallowColor");
            CopyColor(source, "_DeepColor");
            CopyColor(source, "_CrestColor");
            CopyFloat(source, "_FresnelPower");
            CopyFloat(source, "_Gloss");

            sideObject = new GameObject("WaterSide_" + targetRenderer.gameObject.name);
            sideObject.layer = targetRenderer.gameObject.layer;
            Transform waterTransform = targetRenderer.transform;
            sideObject.transform.SetParent(waterTransform.parent, false);
            sideObject.transform.localPosition = waterTransform.localPosition;
            sideObject.transform.localRotation = waterTransform.localRotation;

            MeshFilter filter = sideObject.AddComponent<MeshFilter>();
            filter.sharedMesh = GetSideMesh();
            sideRenderer = sideObject.AddComponent<MeshRenderer>();
            sideRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sideRenderer.receiveShadows = false;
            sideRenderer.sharedMaterial = sideMaterial;

            // The skirt must sit exactly under the plane rim: any extra inset
            // leaves the water plane overhanging the body with no wall under it.
            Bounds planeBounds = GetPlaneMeshBounds();
            float width = Mathf.Max(planeBounds.size.x, 0.1f);
            float depth = Mathf.Max(planeBounds.size.z, 0.1f);
            sideObject.transform.localScale = new Vector3(width, ceilingHeight, depth);
        }

        private Bounds GetPlaneMeshBounds()
        {
            MeshFilter filter = targetRenderer.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null)
                return targetRenderer.bounds;
            Bounds local = mesh.bounds;
            Vector3 scale = targetRenderer.transform.lossyScale;
            local.size = new Vector3(
                local.size.x * Mathf.Abs(scale.x),
                local.size.y * Mathf.Abs(scale.y),
                local.size.z * Mathf.Abs(scale.z));
            return local;
        }

        private void CopyColor(Material source, string property)
        {
            if (source == null || !source.HasProperty(property))
                return;
            sideMaterial.SetColor(property, source.GetColor(property));
        }

        private void CopyFloat(Material source, string property)
        {
            if (source == null || !source.HasProperty(property))
                return;
            sideMaterial.SetFloat(property, source.GetFloat(property));
        }

        private static Mesh GetSideMesh()
        {
            if (sideMeshCache != null)
                return sideMeshCache;

            Vector3[] corners = new Vector3[]
            {
                new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, -0.5f)
            };
            Vector3[] wallNormals = new Vector3[]
            {
                new Vector3(0f, 0f, 1f),
                new Vector3(1f, 0f, 0f),
                new Vector3(0f, 0f, -1f),
                new Vector3(-1f, 0f, 0f)
            };

            Vector3[] vertices = new Vector3[corners.Length * 4];
            Vector3[] normals = new Vector3[corners.Length * 4];
            int[] triangles = new int[corners.Length * 6];
            for (int wall = 0; wall < corners.Length; wall++)
            {
                int next = (wall + 1) % corners.Length;
                int v = wall * 4;
                int t = wall * 6;
                vertices[v] = corners[wall];
                vertices[v + 1] = corners[next];
                vertices[v + 2] = corners[next] + Vector3.up;
                vertices[v + 3] = corners[wall] + Vector3.up;
                for (int i = 0; i < 4; i++)
                    normals[v + i] = wallNormals[wall];
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            sideMeshCache = new Mesh();
            sideMeshCache.name = "WaterSideUnit";
            sideMeshCache.hideFlags = HideFlags.DontSave;
            sideMeshCache.vertices = vertices;
            sideMeshCache.normals = normals;
            sideMeshCache.triangles = triangles;
            sideMeshCache.RecalculateBounds();
            return sideMeshCache;
        }

        private void OnDisable()
        {
            if (sideObject != null)
                Destroy(sideObject);
            sideObject = null;
            sideRenderer = null;
            if (sideMaterial != null)
                Destroy(sideMaterial);
            sideMaterial = null;
        }

        private float EffectiveAmplitude()
        {
            bool inWaveBand = waterLevel >= lowFlatWaterLevel &&
                              waterLevel <= ceilingHeight - lowFlatWaterLevel;
            return inWaveBand ? amplitude : 0f;
        }
    }
}
