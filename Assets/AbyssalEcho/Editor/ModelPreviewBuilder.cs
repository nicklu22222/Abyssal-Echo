using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ModelPreviewBuilder
{
    const string ModelsRoot = "Assets/AbyssalEcho/Models";
    const string ScenePath = "Assets/AbyssalEcho/Scenes/ModelPreview.unity";

    const int FloorRows = 7;

    const float CellSize = 1f;

    static readonly Dictionary<string, int> TargetCellTable =
        new Dictionary<string, int>
        {
            { "Vent", 1 },
            { "JunctionBox", 1 },
            { "Capacitor", 1 },
            { "NavigationTerminal", 2 },
            { "OxygenGenerator", 2 },
            { "ReactorCore", 3 },
            { "Engine", 4 }
        };

    [MenuItem("Abyssal Echo/Build Model Preview Scene")]
    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        ScenePreviewSetup();
        List<string> modelFolders = CollectModelFolders();
        if (modelFolders.Count == 0)
        {
            Debug.LogError($"No equipment folder containing FBX files found under {ModelsRoot}");
            return;
        }

        int col = 1;
        float maxHeight = 0f;
        foreach (string folder in modelFolders)
        {
            string name = Path.GetFileName(folder);
            GameObject model = InstantiateModel(folder, name);
            if (model == null)
            {
                continue;
            }

            Bounds rawBounds = CalculateBounds(model);
            int cells = LookupCells(name);
            float targetLength = cells * CellSize;
            float scale = targetLength / rawBounds.size.x;
            model.transform.localScale = Vector3.one * scale;

            Bounds bounds = CalculateBounds(model);
            float centerX = (col + cells * 0.5f) * CellSize;
            Debug.Log($"{name}: {rawBounds.size.x:0.00}m x{scale:0.00} -> " +
                      $"{bounds.size.x:0.00}(length) x {bounds.size.z:0.00}(width) x " +
                      $"{bounds.size.y:0.00}(height), columns {col}-{col + cells - 1}");

            model.transform.position += new Vector3(
                centerX - bounds.center.x,
                -bounds.min.y,
                -bounds.center.z);
            AddLabel(name, new Vector3(centerX, bounds.size.y + 0.3f, 0f));

            col += cells + 1;
            maxHeight = Mathf.Max(maxHeight, bounds.size.y);
        }

        int floorCols = col;
        BuildGridFloor(floorCols, FloorRows);
        FrameCamera(floorCols, maxHeight);
        AddReflectionProbe(floorCols, maxHeight);
        Directory.CreateDirectory("Assets/AbyssalEcho/Scenes");
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AssetDatabase.Refresh();
        Debug.Log($"Model preview scene generated: {ScenePath}, {modelFolders.Count} equipment models");
    }

    static void ScenePreviewSetup()
    {
        GameObject lightGo = new GameObject("Key Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        GameObject fillGo = new GameObject("Fill Light");
        Light fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.3f;
        fill.shadows = LightShadows.None;
        fillGo.transform.rotation = Quaternion.Euler(30f, 150f, 0f);

        GameObject cameraGo = new GameObject("Preview Camera");
        Camera camera = cameraGo.AddComponent<Camera>();
        cameraGo.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.08f, 0.12f, 0.14f);
        camera.fieldOfView = 45f;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.5f, 0.55f);
    }

    static List<string> CollectModelFolders()
    {
        List<string> folders = new List<string>();
        foreach (string folder in Directory.GetDirectories(ModelsRoot))
        {
            if (Directory.GetFiles(folder, "*.fbx").Length > 0)
            {
                folders.Add(folder);
            }
        }
        folders.Sort();
        return folders;
    }

    static GameObject InstantiateModel(string folder, string name)
    {
        string fbxPath = Directory.GetFiles(folder, "*.fbx")[0].Replace('\\', '/');
        ConfigureTextureImports(folder);
        Material material = BuildMaterial(folder, name);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.name = name;
        foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.sharedMaterial = material;
        }
        return model;
    }

    static void ConfigureTextureImports(string folder)
    {
        string normal = FindTexture(folder, "normal");
        if (normal != null)
        {
            TextureImporter importer = AssetImporter.GetAtPath(normal) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
        }
        string mask = FindTexture(folder, "metallicSmoothness");
        if (mask != null)
        {
            TextureImporter importer = AssetImporter.GetAtPath(mask) as TextureImporter;
            if (importer != null && importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                importer.SaveAndReimport();
            }
        }
    }

    static string FindTexture(string folder, string prefix)
    {
        foreach (string file in Directory.GetFiles(folder, prefix + ".*"))
        {
            if (!file.EndsWith(".meta"))
            {
                return file.Replace('\\', '/');
            }
        }
        return null;
    }

    static Material BuildMaterial(string folder, string name)
    {
        string assetPath = $"{folder}/M_{name}.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (existing != null)
        {
            return existing;
        }
        Material material = new Material(Shader.Find("Standard"));
        string baseColor = FindTexture(folder, "baseColor");
        if (baseColor != null)
        {
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture>(baseColor);
        }
        string normal = FindTexture(folder, "normal");
        if (normal != null)
        {
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture>(normal));
        }
        string mask = FindTexture(folder, "metallicSmoothness");
        if (mask != null)
        {
            material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture>(mask));
            material.SetFloat("_Metallic", 1f);
        }
        material.SetColor("_EmissionColor", Color.black);
        AssetDatabase.CreateAsset(material, assetPath);
        return material;
    }

    static void AddLabel(string text, Vector3 position)
    {
        GameObject label = new GameObject("Label_" + text);
        TextMesh textMesh = label.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.characterSize = 0.18f;
        textMesh.fontSize = 40;
        textMesh.anchor = TextAnchor.LowerCenter;
        textMesh.color = Color.white;
        textMesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.GetComponent<MeshRenderer>().sharedMaterial = textMesh.font.material;
        label.transform.position = position;
    }

    static void FrameCamera(float totalWidth, float maxHeight)
    {
        GameObject cameraGo = GameObject.Find("Preview Camera");
        if (cameraGo == null)
        {
            return;
        }
        Vector3 center = new Vector3(totalWidth * 0.5f, maxHeight * 0.5f, 0f);
        cameraGo.transform.position = center + new Vector3(0f, maxHeight + 2f, totalWidth * 0.55f + 5f);
        cameraGo.transform.LookAt(center);
    }

    static void BuildGridFloor(int cols, int rows)
    {
        List<Vector3> verts = new List<Vector3>(cols * rows * 4);
        List<int> trisDark = new List<int>();
        List<int> trisLight = new List<int>();

        float halfRows = rows * 0.5f;
        for (int c = 0; c < cols; c++)
        {
            for (int r = 0; r < rows; r++)
            {
                float z0 = -halfRows + r;
                float z1 = z0 + 1f;
                int baseV = verts.Count;
                verts.Add(new Vector3(c, 0f, z0));
                verts.Add(new Vector3(c + 1f, 0f, z0));
                verts.Add(new Vector3(c + 1f, 0f, z1));
                verts.Add(new Vector3(c, 0f, z1));

                List<int> tris = ((c + r) % 2 == 0) ? trisDark : trisLight;
                tris.Add(baseV);
                tris.Add(baseV + 1);
                tris.Add(baseV + 2);
                tris.Add(baseV);
                tris.Add(baseV + 2);
                tris.Add(baseV + 3);
            }
        }

        Mesh mesh = new Mesh { name = "GridFloor" };
        mesh.SetVertices(verts);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(trisDark, 0);
        mesh.SetTriangles(trisLight, 1);
        mesh.RecalculateNormals();

        Material matDark = new Material(Shader.Find("Unlit/Color"));
        matDark.name = "M_GridDark";
        matDark.color = new Color(0.10f, 0.12f, 0.13f);
        Material matLight = new Material(Shader.Find("Unlit/Color"));
        matLight.name = "M_GridLight";
        matLight.color = new Color(0.18f, 0.20f, 0.22f);

        GameObject go = new GameObject("GridFloor");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = new[] { matDark, matLight };
    }

    static void AddReflectionProbe(float totalWidth, float maxHeight)
    {
        GameObject probeGo = new GameObject("Reflection Probe");
        ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.boxProjection = false;
        probe.intensity = 1f;
        probe.center = new Vector3(totalWidth * 0.5f, maxHeight * 0.5f, 0f);
        probe.size = new Vector3(totalWidth + 20f, maxHeight + 20f, 40f);
        probe.RenderProbe();
    }

    static Bounds CalculateBounds(GameObject root)
    {
        Bounds combined = new Bounds();
        bool first = true;
        foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (first)
            {
                combined = renderer.bounds;
                first = false;
            }
            else
            {
                combined.Encapsulate(renderer.bounds);
            }
        }
        return combined;
    }

    static int LookupCells(string name)
    {
        int cells;
        if (TargetCellTable.TryGetValue(name, out cells))
            return cells;
        Debug.LogWarning($"{name} is not in the size table; assuming 1 cell");
        return 1;
    }
}
