using AbyssalEcho;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PrecisionTestBuilder
{
    const string ScenePath = "Assets/AbyssalEcho/Scenes/PrecisionTest.unity";
    const string FloorMaterialPath = "Assets/AbyssalEcho/Materials/M_HullFloor.mat";
    const string OcclusionShaderPath =
        "Assets/AbyssalEcho/Shaders/OcclusionDepth.shader";
    const float GroundSize = 80f;

    [MenuItem("Abyssal Echo/Precision Test/Build (RFloat 32-bit)")]
    public static void BuildRFloat()
    {
        Build();
    }

    static void Build()
    {
        int playerLayer = EnsureLayer("PlayerBody");
        int hullLayer = EnsureLayer("Hull");
        if (playerLayer < 0 || hullLayer < 0)
        {
            Debug.LogError("Missing PlayerBody/Hull layers; run Build Sample Hull first");
            return;
        }

        Material floorMaterial = AssetDatabase.LoadAssetAtPath<Material>(FloorMaterialPath);
        Shader occlusionShader = AssetDatabase.LoadAssetAtPath<Shader>(OcclusionShaderPath);
        if (floorMaterial == null || occlusionShader == null)
        {
            Debug.LogError("Missing floor material or occlusion shader; run Build Sample Hull first");
            return;
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildGround(hullLayer, floorMaterial);
        PlayerMotor motor = BuildMinimalPlayer(playerLayer, occlusionShader);
        BuildCamera(motor);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.white;
        RenderSettings.skybox = null;

        EnsureFolder("Assets/AbyssalEcho/Scenes");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AssetDatabase.SaveAssets();

        Debug.Log("Precision test scene generated: " + ScenePath + " (occlusion map RFloat 32-bit)");
    }

    static void BuildGround(int hullLayer, Material floorMaterial)
    {
        Mesh cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        GameObject ground = new GameObject("Ground");
        ground.layer = hullLayer;
        ground.transform.position = new Vector3(0f, -0.05f, 0f);
        ground.transform.localScale = new Vector3(GroundSize, 0.1f, GroundSize);

        MeshFilter filter = ground.AddComponent<MeshFilter>();
        filter.sharedMesh = cubeMesh;
        MeshRenderer renderer = ground.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = floorMaterial;

        BoxCollider collider = ground.AddComponent<BoxCollider>();
        collider.size = Vector3.one;
    }

    static PlayerMotor BuildMinimalPlayer(int playerLayer, Shader occlusionShader)
    {
        GameObject player = new GameObject("Player");
        player.layer = playerLayer;
        player.transform.position = new Vector3(0f, 0.2f, 0f);

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.3f;
        controller.skinWidth = 0.05f;
        controller.center = new Vector3(0f, 0.9f, 0f);

        PlayerMotor motor = player.AddComponent<PlayerMotor>();

        VisionConeController cone = player.AddComponent<VisionConeController>();
        SetObjectField(cone, "motor", motor);

        VisionConeDepthRenderer depth = player.AddComponent<VisionConeDepthRenderer>();
        SetObjectField(depth, "motor", motor);
        SetObjectField(depth, "occlusionDepthShader", occlusionShader);
        SetLayerMaskField(depth, "cullingMask", ~(1 << playerLayer));

        return motor;
    }

    static void BuildCamera(PlayerMotor motor)
    {
        GameObject cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        cameraGo.transform.position = new Vector3(3f, 5f, -6f);

        Camera camera = cameraGo.AddComponent<Camera>();
        camera.fieldOfView = 60f;
        camera.nearClipPlane = 0.3f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;

        CameraFollow follow = cameraGo.AddComponent<CameraFollow>();
        follow.SetTarget(motor.transform);
    }

    static int EnsureLayer(string name)
    {
        const string tagManagerPath = "ProjectSettings/TagManager.asset";
        Object asset = AssetDatabase.LoadAllAssetsAtPath(tagManagerPath)[0];
        SerializedObject tagManager = new SerializedObject(asset);
        SerializedProperty layers = tagManager.FindProperty("layers");

        for (int i = 8; i <= 31; i++)
        {
            if (layers.GetArrayElementAtIndex(i).stringValue == name)
                return i;
        }
        for (int i = 8; i <= 31; i++)
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = name;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
        }
        return -1;
    }

    static void SetObjectField(Component component, string fieldName, Object value)
    {
        SerializedObject so = new SerializedObject(component);
        so.FindProperty(fieldName).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetLayerMaskField(Component component, string fieldName, int value)
    {
        SerializedObject so = new SerializedObject(component);
        so.FindProperty(fieldName).intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
            AssetDatabase.CreateFolder("Assets/AbyssalEcho", "Scenes");
    }
}
