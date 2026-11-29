using System.Collections.Generic;
using System.IO;
using AbyssalEcho;
using AbyssalEcho.Environment;
using AbyssalEcho.Events;
using AbyssalEcho.Power;
using AbyssalEcho.Propulsion;
using AbyssalEcho.RoleB;
using AbyssalEcho.RoleC;
using AbyssalEcho.Transit;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public static class HullBuilder
{
    const string ArchitectureRoot = "Assets/AbyssalEcho/Architecture";
    const string MaterialRoot = "Assets/AbyssalEcho/Materials";
    const string SparkMaterialPath = MaterialRoot + "/M_Spark.mat";
    const string BloomProfilePath = MaterialRoot + "/PP_Bloom.asset";
    const string WallMaterialPath = MaterialRoot + "/M_HullWall.mat";
    const string WallTextureRoot = "Assets/AbyssalEcho/Textures";
    const string WallTexturePath = WallTextureRoot + "/wall.png";
    const string FloorMaterialPath = MaterialRoot + "/M_HullFloor.mat";
    const string FloorTexturePath = WallTextureRoot + "/floor_celling.png";
    const string ScenePath = "Assets/GameScene.unity";

    const string LadderRoot = "Assets/AbyssalEcho/Models/Ladder";
    const string LadderPrefabPath = LadderRoot + "/Ladder.prefab";
    const string IronMaterialPath = MaterialRoot + "/M_LadderIron.mat";
    const string AluminiumMaterialPath = MaterialRoot + "/M_LadderAlu.mat";
    const string DoorMaterialPath = MaterialRoot + "/M_DoorSteel.mat";

    const string FloodRoot = "Assets/AbyssalEcho/Environment";
    const string WaterSurfaceMaterialPath = FloodRoot + "/Materials/M_WaterSurface.mat";
    const string WaterGridMeshPath = FloodRoot + "/Meshes/WaterSurfaceGrid.asset";
    const string FloodedUnderwaterMaterialPath = FloodRoot + "/Materials/M_FloodedUnderwater.mat";
    const string WaterSurfaceShaderName = "AbyssalEcho/WaterSurfaceVisionCone";
    const string DeviceShaderName = "AbyssalEcho/VisionCone";

    const string CharacterRoot = "Assets/AbyssalEcho/Characters/Diver";
    const string DiverFbxPath = CharacterRoot + "/Diver.fbx";
    const string DiverMaterialPath = CharacterRoot + "/M_Diver.mat";
    const string DiverAnimatorPath = CharacterRoot + "/DiverAnimator.controller";
    const string DiverIdleClipPath = CharacterRoot + "/Idle.anim";

    const string DeviceRoot = "Assets/AbyssalEcho/Models";
    const string NavigationTerminalFbxPath = DeviceRoot + "/NavigationTerminal/NavigationTerminal.fbx";
    const string NavigationTerminalMatPath = DeviceRoot + "/NavigationTerminal/M_NavigationTerminal.mat";
    const string PumpFbxPath = DeviceRoot + "/Pump/Pump.fbx";
    const string PumpMatPath = DeviceRoot + "/Pump/M_Pump.mat";
    const string BallastPumpFbxPath = DeviceRoot + "/BallastPump/BallastPump.fbx";
    const string BallastPumpMatPath = DeviceRoot + "/BallastPump/M_BallastPump.mat";
    const string OxygenGeneratorFbxPath = DeviceRoot + "/OxygenGenerator/OxygenGenerator.fbx";
    const string OxygenGeneratorMatPath = DeviceRoot + "/OxygenGenerator/M_OxygenGenerator.mat";
    const string ReactorCoreFbxPath = DeviceRoot + "/ReactorCore/ReactorCore.fbx";
    const string ReactorCoreMatPath = DeviceRoot + "/ReactorCore/M_ReactorCore.mat";
    const string EngineFbxPath = DeviceRoot + "/Engine/Engine.fbx";
    const string EngineMatPath = DeviceRoot + "/Engine/M_Engine.mat";
    const string MedFbxPath = DeviceRoot + "/Med/Med.fbx";
    const string MedMatPath = DeviceRoot + "/Med/M_Med.mat";
    const string CabinetFbxPath = DeviceRoot + "/Cabinet/Cabinet.fbx";
    const string CabinetMatPath = DeviceRoot + "/Cabinet/M_Cabinet.mat";
    const string DockerFbxPath = DeviceRoot + "/Docker/Docker.fbx";
    const string DockerMatPath = DeviceRoot + "/Docker/M_Docker.mat";
    const string RoleCUiPrefabPath = "Assets/AbyssalEcho/Prefabs/RoleC_UI.prefab";
    const string JunctionBoxFbxPath = DeviceRoot + "/JunctionBox/JunctionBox.fbx";
    const string JunctionBoxMatPath = DeviceRoot + "/JunctionBox/M_JunctionBox.mat";
    const string WallLightFbxPath = DeviceRoot + "/WallLight/WallLight.fbx";
    const string WallLightMatPath = DeviceRoot + "/WallLight/M_WallLight.mat";
    const string CapacitorFbxPath = DeviceRoot + "/Capacitor/Capacitor.fbx";
    const string CapacitorMatPath = DeviceRoot + "/Capacitor/M_Capacitor.mat";
    const string ElectricPanelFbxPath = DeviceRoot + "/ElectricPanel/ElectricPanel.fbx";
    const string ElectricPanelMatPath = DeviceRoot + "/ElectricPanel/M_ElectricPanel.mat";
    const string TubeFbxPath = DeviceRoot + "/Tube/Tube.fbx";
    const string TubeMatPath = DeviceRoot + "/Tube/M_Tube.mat";
    const string BrokenTubeFbxPath = DeviceRoot + "/BrokenTube/BrokenTube.fbx";
    const string BrokenTubeMatPath = DeviceRoot + "/BrokenTube/M_BrokenTube.mat";
    const string VentFbxPath = DeviceRoot + "/Vent/Vent.fbx";
    const string VentMatPath = DeviceRoot + "/Vent/M_Vent.mat";

    const float Plate = 1f;
    const float Gap = 0.1f;
    const float Step = Plate + Gap;

    // Scene lighting configuration. Tweak before running Build Sample Hull.
    // Unified minimum fill so nothing renders as pure black.
    static readonly Color AmbientLightColor = new Color(0.05f, 0.05f, 0.05f);
    static readonly Color RoomLightColor = new Color(1f, 0.84f, 0.66f);
    const float RoomLightIntensity = 3f;
    const float RoomLightRange = 10f;
    const float Thickness = 0.1f;
    const float FrameProud = 0.2f;

    const float RoomSpanX = 9.8f;
    const float HalfDepth = 3.25f;
    const float DeckHeight = 3.2f;
    const float PartitionZ = 0.05f;
    const float SideInnerX = 4.9f;
    const float SideEndX = 13.65f;
    const float SideWallZ = 2.2f;
    const float DoorWidth = 1f;
    const float DoorHeight = 2.1f;
    const float PanelOpenWidth = 0.2f;

    const int LadderSections = 3;
    const float SectionHeight = 1.1f;
    const float LadderBar = 0.1f;
    const float PillarZ = 0.45f;
    const float RungLength = 0.8f;
    const float LadderWidth = 1f;

    struct FaceSpec
    {
        public string name;
        public Vector3 origin;
        public Vector3 u;
        public Vector3 v;
        public Vector3 normal;
        public int cellsU;
        public int cellsV;
        public bool box;
        public float lenU;
        public float lenV;
        public bool hasDoorways;
        public float doorwayWidth;
        public float doorwayHeight;
        public float[] doorwayZ;
        public int[] skipCells;
        public int tilesU;
        public int tilesV;
        public bool vMaxWalled;
        public List<FillerSpec> fillers;
    }

    struct FillerSpec
    {
        public bool isBlock;
        public float uBegin;
        public float uEnd;
        public float v;
    }

    [MenuItem("Abyssal Echo/Build Sample Hull")]
    public static void Build()
    {
        int playerLayer = EnsureLayer("PlayerBody");
        int hullLayer = EnsureLayer("Hull");
        int equipmentLayer = EnsureLayer("Equipment");
        int interactableLayer = EnsureLayer("Interactable");
        int waterLayer = EnsureLayer("WaterSurface");
        if (playerLayer < 0 || hullLayer < 0 || equipmentLayer < 0 ||
            interactableLayer < 0 || waterLayer < 0)
        {
            Debug.LogError("No free user layers (8-31); cannot create the required custom layers");
            return;
        }

        ConfigureDiverImport();
        ConfigureCharacterTextures();
        EnsureTextureRepeat();

        Mesh cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        Material wallMaterial = BuildWallMaterial();
        Material floorMaterial = BuildFloorMaterial();
        List<LadderSlot> ladderSlots = CollectLadderSlots();
        List<FaceSpec> faces = BuildFaceSpecs(ladderSlots);
        BuildLadder(cubeMesh);

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EnsureFolder(ArchitectureRoot);
        PurgeStaleMeshes();

        GameObject root = new GameObject("Hull");

        GameObject architecture = new GameObject("Architecture");
        architecture.transform.SetParent(root.transform, false);

        GameObject rooms = new GameObject("Rooms");
        rooms.transform.SetParent(root.transform, false);
        CreateRoomAnchors(rooms.transform);

        HashSet<BoxKey> globalSeen = new HashSet<BoxKey>();
        GlobalBucket wallBucket = new GlobalBucket
        {
            parts = new List<CombineInstance>(),
            seen = globalSeen
        };
        GlobalBucket floorBucket = new GlobalBucket
        {
            parts = new List<CombineInstance>(),
            seen = globalSeen
        };

        List<ColliderSpec> colliders = new List<ColliderSpec>();
        _frameCube = cubeMesh;
        foreach (FaceSpec face in faces)
        {
            bool vertical = face.name.Contains("Wall") || face.name.Contains("Bulkhead");
            GlobalBucket target = vertical ? wallBucket : floorBucket;
            CollectFace(face, target, colliders);
        }

        Mesh hullMesh = BuildHullMesh(wallBucket.parts, floorBucket.parts);
        SaveMesh(hullMesh, "Hull");
        CreateHullObject(hullMesh,
            new[] { wallMaterial, floorMaterial },
            architecture.transform, hullLayer, colliders);

        PlaceLadders(faces, architecture.transform, hullLayer, interactableLayer);
        Dictionary<string, SlidingPanel> panels =
            CreateSlidingPanels(faces, architecture, cubeMesh, interactableLayer, equipmentLayer);

        root.AddComponent<WorldAxes>();

        PlayerMotor motor = CreatePlayer(playerLayer, waterLayer);
        FloodedUnderwaterPostProcess underwater = CreateMainCameraRig(motor);
        List<JunctionBox> junctions = new List<JunctionBox>();
        List<LeakPoint> leaks =
            CreateWallDevices(faces, root.transform, equipmentLayer, interactableLayer, junctions);
        FloodingEnvironmentController environment =
            CreateFloodSystem(root, motor, panels, waterLayer, underwater, leaks);
        CreateNavigationTerminal(faces, root.transform, environment,
            interactableLayer);
        CreatePumps(faces, root.transform, equipmentLayer);
        GameObject dockerModel = CreateLargeDevices(faces, root.transform, equipmentLayer);
        CreateGameplaySystems(faces, root.transform, motor, environment,
            dockerModel, interactableLayer, junctions);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = AmbientLightColor;
        RenderSettings.skybox = null;
        SetBlackReflection();

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Six-compartment hull generated: {ScenePath}");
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

    static List<FaceSpec> BuildFaceSpecs(List<LadderSlot> ladderSlots)
    {
        List<FaceSpec> faces = new List<FaceSpec>();
        AddHorizontalSlabs(faces, ladderSlots);
        AddMiddleWalls(faces);
        AddSideWalls(faces, -1f, "Left");
        AddSideWalls(faces, 1f, "Right");
        AddBulkheads(faces);
        return faces;
    }

    static void AddHorizontalSlabs(List<FaceSpec> faces, List<LadderSlot> ladderSlots)
    {
        float[] levels = { -0.05f, 3.15f, 6.35f };
        string[] levelNames = { "Floor", "Deck", "Roof" };
        for (int l = 0; l < levels.Length; l++)
        {
            float y = levels[l];
            bool deck = l == 1;

            FaceSpec middle = Grid($"Middle_{levelNames[l]}",
                new Vector3(-SideInnerX, y, -HalfDepth),
                Vector3.right, Vector3.forward, Vector3.up, 9, 6);
            if (deck)
            {
                middle.vMaxWalled = true;
                middle.skipCells = SkipCellsFor(ladderSlots, middle.name);
            }
            faces.Add(middle);

            FaceSpec left = Grid($"Left_{levelNames[l]}",
                new Vector3(-SideEndX, y, -SideWallZ - 0.05f),
                Vector3.right, Vector3.forward, Vector3.up, 8, 4);
            left.fillers = SideFillersFor(left, true);
            if (deck)
                left.skipCells = SkipCellsFor(ladderSlots, left.name);
            faces.Add(left);

            FaceSpec right = Grid($"Right_{levelNames[l]}",
                new Vector3(SideInnerX, y, -SideWallZ - 0.05f),
                Vector3.right, Vector3.forward, Vector3.up, 8, 4);
            right.fillers = SideFillersFor(right, false);
            if (deck)
                right.skipCells = SkipCellsFor(ladderSlots, right.name);
            faces.Add(right);
        }
    }

    static List<FillerSpec> SideFillersFor(FaceSpec face, bool blockAtSlabEdge)
    {
        float seamV = face.lenV + Gap * 0.5f;
        List<FillerSpec> fillers = new List<FillerSpec>
        {
            new FillerSpec
            {
                isBlock = false,
                uBegin = Gap * 0.5f,
                uEnd = face.lenU,
                v = seamV
            },
            new FillerSpec
            {
                isBlock = true,
                uBegin = blockAtSlabEdge ? 0f : face.lenU + Gap * 0.5f,
                v = seamV
            }
        };
        return fillers;
    }

    static int[] SkipCellsFor(List<LadderSlot> slots, string faceName)
    {
        List<int> cells = new List<int>();
        for (int s = 0; s < slots.Count; s++)
        {
            if (slots[s].faceName != faceName)
                continue;
            cells.Add(slots[s].i);
            cells.Add(slots[s].j);
        }
        return cells.ToArray();
    }

    static void AddMiddleWalls(List<FaceSpec> faces)
    {
        float[] bases = { 0f, DeckHeight };
        string[] tags = { "Lower", "Upper" };
        for (int d = 0; d < bases.Length; d++)
        {
            float y = bases[d];
            faces.Add(Grid($"Middle_Wall_A_{tags[d]}",
                new Vector3(-SideInnerX, y, -HalfDepth + 0.05f),
                Vector3.right, Vector3.up, -Vector3.forward, 9, 3));
            faces.Add(Grid($"Middle_Wall_B_{tags[d]}",
                new Vector3(SideInnerX, y, HalfDepth - 0.05f),
                -Vector3.right, Vector3.up, Vector3.forward, 9, 3));
            faces.Add(Grid($"Middle_Wall_Partition_{tags[d]}",
                new Vector3(-SideInnerX, y, PartitionZ),
                Vector3.right, Vector3.up, -Vector3.forward, 9, 3));
        }
    }

    static void AddSideWalls(List<FaceSpec> faces, float dir, string side)
    {
        float xNear = dir * SideInnerX;
        float xFar = dir * SideEndX;

        float[] bases = { 0f, DeckHeight };
        string[] tags = { "Lower", "Upper" };
        for (int d = 0; d < bases.Length; d++)
        {
            float y = bases[d];
            float aX = dir > 0f ? xNear : xFar;
            faces.Add(Grid($"{side}_Wall_A_{tags[d]}",
                new Vector3(aX, y, -SideWallZ),
                Vector3.right, Vector3.up, -Vector3.forward, 8, 3));
            float bX = dir > 0f ? xFar : xNear;
            faces.Add(Grid($"{side}_Wall_B_{tags[d]}",
                new Vector3(bX, y, SideWallZ),
                -Vector3.right, Vector3.up, Vector3.forward, 8, 3));
            faces.Add(Grid($"{side}_Wall_End_{tags[d]}",
                new Vector3(xFar, y, -SideWallZ - 0.05f),
                Vector3.forward, Vector3.up, dir * Vector3.right, 4, 3));
        }
    }

    static void AddBulkheads(List<FaceSpec> faces)
    {
        float[] bulkX = { -0.5f * RoomSpanX, 0.5f * RoomSpanX };
        string[] ids = { "Bulkhead_L", "Bulkhead_R" };
        for (int i = 0; i < bulkX.Length; i++)
        {
            faces.Add(Box($"{ids[i]}_Lower",
                new Vector3(bulkX[i], DeckHeight * 0.5f, 0f)));
            faces.Add(BulkheadWithDoors($"{ids[i]}_Upper",
                new Vector3(bulkX[i], DeckHeight * 1.5f, 0f)));
        }
    }

    static FaceSpec Grid(string name, Vector3 origin,
                         Vector3 u, Vector3 v, Vector3 normal,
                         int cellsU, int cellsV)
    {
        float lenU = cellsU * Step - Gap;
        float lenV = cellsV * Step - Gap;
        return new FaceSpec
        {
            name = name,
            origin = origin,
            u = u,
            v = v,
            normal = normal,
            cellsU = cellsU,
            cellsV = cellsV,
            lenU = lenU,
            lenV = lenV,
            tilesU = TilingFor(lenU),
            tilesV = TilingFor(lenV)
        };
    }

    static int TilingFor(float length)
    {
        int tiles = Mathf.RoundToInt(length / 3.2f);
        return Mathf.Max(1, tiles);
    }

    static FaceSpec Box(string name, Vector3 center)
    {
        return new FaceSpec
        {
            name = name,
            origin = center,
            u = Vector3.forward,
            v = Vector3.up,
            normal = Vector3.right,
            box = true,
            lenU = 6.5f,
            lenV = DeckHeight,
            tilesU = TilingFor(6.5f),
            tilesV = TilingFor(DeckHeight)
        };
    }

    static FaceSpec BulkheadWithDoors(string name, Vector3 center)
    {
        FaceSpec face = Box(name, center);
        face.hasDoorways = true;
        face.doorwayWidth = DoorWidth;
        face.doorwayHeight = DoorHeight;
        face.doorwayZ = new[] { 1.6f, -1.6f };
        return face;
    }

    struct BodyBox
    {
        public Vector3 center;
        public Vector3 size;
    }

    struct Interval
    {
        public float begin;
        public float end;
    }

    static Vector3 FaceWorldSize(FaceSpec face, float uLen,
                                 float normalLen, float vLen)
    {
        Vector3 raw = face.u * uLen + face.normal * normalLen + face.v * vLen;
        return new Vector3(Mathf.Abs(raw.x), Mathf.Abs(raw.y), Mathf.Abs(raw.z));
    }

    static List<BodyBox> CollectParts(FaceSpec face)
    {
        List<BodyBox> boxes = new List<BodyBox>();

        if (face.skipCells == null)
        {
            AddBodyBox(boxes, face, 0f, face.lenU, 0f, face.lenV);
            return boxes;
        }

        List<Interval> holeU = HoleUIntervals(face);
        holeU.Sort((a, b) => a.begin.CompareTo(b.begin));
        List<Interval> mergedU = MergeIntervals(holeU);

        float cursor = 0f;
        for (int n = 0; n < mergedU.Count; n++)
        {
            float bandBegin = mergedU[n].begin;
            float bandEnd = mergedU[n].end;

            if (bandBegin > cursor)
                AddBodyBox(boxes, face, cursor, bandBegin, 0f, face.lenV);

            List<Interval> vIntervals = HoleVInBand(face, bandBegin, bandEnd);
            float vCursor = 0f;
            for (int m = 0; m < vIntervals.Count; m++)
            {
                float vBegin = vIntervals[m].begin;
                float vEnd = vIntervals[m].end;
                if (vBegin > vCursor)
                    AddBodyBox(boxes, face, bandBegin, bandEnd, vCursor, vBegin);
                vCursor = Mathf.Max(vCursor, vEnd);
            }
            if (face.lenV > vCursor)
                AddBodyBox(boxes, face, bandBegin, bandEnd, vCursor, face.lenV);

            cursor = bandEnd;
        }
        if (face.lenU > cursor)
            AddBodyBox(boxes, face, cursor, face.lenU, 0f, face.lenV);

        return boxes;
    }

    static void AddBodyBox(List<BodyBox> boxes, FaceSpec face,
                           float uBegin, float uEnd,
                           float vBegin, float vEnd)
    {
        float uLen = uEnd - uBegin;
        float vLen = vEnd - vBegin;
        Vector3 center = face.origin
            + face.u * (uBegin + uLen * 0.5f)
            + face.v * (vBegin + vLen * 0.5f);
        boxes.Add(new BodyBox
        {
            center = center,
            size = FaceWorldSize(face, uLen, Thickness, vLen)
        });
    }

    static List<Interval> HoleUIntervals(FaceSpec face)
    {
        List<Interval> intervals = new List<Interval>();
        for (int k = 0; k < face.skipCells.Length; k += 2)
        {
            int i = face.skipCells[k];
            float begin = i * Step;
            intervals.Add(new Interval { begin = begin, end = begin + Plate });
        }
        return intervals;
    }

    static List<Interval> HoleVInBand(FaceSpec face, float uBegin, float uEnd)
    {
        List<Interval> intervals = new List<Interval>();
        for (int k = 0; k < face.skipCells.Length; k += 2)
        {
            int i = face.skipCells[k];
            int j = face.skipCells[k + 1];
            float holeUBegin = i * Step;
            float holeUEnd = holeUBegin + Plate;
            bool overlaps = holeUEnd > uBegin && holeUBegin < uEnd;
            if (!overlaps)
                continue;
            float vBegin = j * Step;
            intervals.Add(new Interval { begin = vBegin, end = vBegin + Plate });
        }
        intervals.Sort((a, b) => a.begin.CompareTo(b.begin));
        return MergeIntervals(intervals);
    }

    static List<Interval> MergeIntervals(List<Interval> sorted)
    {
        List<Interval> merged = new List<Interval>();
        for (int i = 0; i < sorted.Count; i++)
        {
            int lastIndex = merged.Count - 1;
            if (merged.Count == 0 || sorted[i].begin > merged[lastIndex].end)
            {
                merged.Add(sorted[i]);
            }
            else
            {
                Interval last = merged[lastIndex];
                last.end = Mathf.Max(last.end, sorted[i].end);
                merged[lastIndex] = last;
            }
        }
        return merged;
    }

    struct WallSeg
    {
        public float center;
        public float length;
    }

    static List<WallSeg> DoorSegments(FaceSpec face)
    {
        List<WallSeg> segs = new List<WallSeg>();
        float halfU = face.lenU * 0.5f;
        float halfW = face.doorwayWidth * 0.5f;
        float[] sortedZ = (float[])face.doorwayZ.Clone();
        System.Array.Sort(sortedZ);

        float cursor = -halfU;
        for (int i = 0; i < sortedZ.Length; i++)
        {
            float segEnd = sortedZ[i] - halfW;
            if (segEnd > cursor)
            {
                segs.Add(new WallSeg
                {
                    center = (segEnd + cursor) * 0.5f,
                    length = segEnd - cursor
                });
            }
            cursor = sortedZ[i] + halfW;
        }
        if (halfU > cursor)
        {
            segs.Add(new WallSeg
            {
                center = (halfU + cursor) * 0.5f,
                length = halfU - cursor
            });
        }
        return segs;
    }

    static List<BodyBox> CollectBox(FaceSpec face)
    {
        List<BodyBox> boxes = new List<BodyBox>();

        if (!face.hasDoorways)
        {
            AddCenteredBox(boxes, face, face.origin, face.lenU, face.lenV);
            return boxes;
        }

        float lintelV = face.doorwayHeight * 0.5f;
        float lintelH = face.lenV - face.doorwayHeight;
        AddCenteredBox(boxes, face, face.origin + face.v * lintelV,
                       face.lenU, lintelH);

        float doorV = (face.doorwayHeight - face.lenV) * 0.5f;
        List<WallSeg> segs = DoorSegments(face);
        for (int i = 0; i < segs.Count; i++)
        {
            Vector3 center = face.origin + face.u * segs[i].center + face.v * doorV;
            AddCenteredBox(boxes, face, center, segs[i].length, face.doorwayHeight);
        }

        return boxes;
    }

    static void AddCenteredBox(List<BodyBox> boxes, FaceSpec face,
                               Vector3 center, float uLen, float vLen)
    {
        boxes.Add(new BodyBox
        {
            center = center,
            size = FaceWorldSize(face, uLen, Thickness, vLen)
        });
    }

    static Mesh _frameCube;

    struct BoxKey
    {
        public Vector3Int center;
        public Vector3Int size;

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = center.x * 73856093;
                hash ^= center.y * 19349663;
                hash ^= center.z * 83492791;
                hash ^= size.x * 3571;
                hash ^= size.y * 5953;
                hash ^= size.z * 7919;
                return hash;
            }
        }

        public override bool Equals(object obj)
        {
            if (!(obj is BoxKey))
                return false;
            BoxKey other = (BoxKey)obj;
            return center == other.center && size == other.size;
        }
    }

    struct GlobalBucket
    {
        public List<CombineInstance> parts;
        public HashSet<BoxKey> seen;
    }

    struct ColliderSpec
    {
        public Vector3 center;
        public Vector3 size;
    }

    static void CollectFace(FaceSpec face,
                            GlobalBucket bucket, List<ColliderSpec> colliders)
    {
        List<BodyBox> bodyBoxes = face.box
            ? CollectBox(face)
            : CollectParts(face);

        List<CombineInstance> faceParts = new List<CombineInstance>();
        for (int n = 0; n < bodyBoxes.Count; n++)
        {
            Vector3 center = bodyBoxes[n].center;
            Vector3 size = bodyBoxes[n].size;
            EmitBox(faceParts, bucket.seen, center, size);
            colliders.Add(new ColliderSpec { center = center, size = size });
        }

        CollectFrameParts(face, faceParts, bucket.seen);

        EmitFillers(face, faceParts, bucket.seen);

        Mesh faceMesh = CombineFace(face.name, faceParts);
        BakeFaceUV(faceMesh, face);
        bucket.parts.Add(new CombineInstance
        {
            mesh = faceMesh,
            transform = Matrix4x4.identity
        });
    }

    static Mesh BuildHullMesh(List<CombineInstance> wallParts,
                              List<CombineInstance> floorParts)
    {
        Mesh wallMesh = CombineFace("Hull_Wall", wallParts);
        Mesh floorMesh = CombineFace("Hull_Floor", floorParts);
        Mesh hull = MergeTwoSubMeshes("Hull", wallMesh, floorMesh);
        Object.DestroyImmediate(wallMesh);
        Object.DestroyImmediate(floorMesh);
        DestroyFaceMeshes(wallParts);
        DestroyFaceMeshes(floorParts);
        return hull;
    }

    static void DestroyFaceMeshes(List<CombineInstance> parts)
    {
        for (int i = 0; i < parts.Count; i++)
            Object.DestroyImmediate(parts[i].mesh);
    }

    static void CreateHullObject(Mesh mesh, Material[] materials,
                                 Transform parent, int layer,
                                 List<ColliderSpec> colliders)
    {
        GameObject go = new GameObject("HullMesh");
        go.transform.SetParent(parent, false);
        go.layer = layer;

        MeshFilter filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;

        for (int i = 0; i < colliders.Count; i++)
        {
            BoxCollider collider = go.AddComponent<BoxCollider>();
            collider.center = colliders[i].center;
            collider.size = colliders[i].size;
        }
    }

    static void CollectFrameParts(FaceSpec face,
                                  List<CombineInstance> parts,
                                  HashSet<BoxKey> seen)
    {
        if (face.box)
        {
            if (face.hasDoorways)
                EmitDoorFrame(face, parts, seen);
            return;
        }

        if (face.skipCells == null)
            return;

        for (int k = 0; k < face.skipCells.Length; k += 2)
        {
            int i = face.skipCells[k];
            int j = face.skipCells[k + 1];
            EmitHatchRim(face, i, j, parts, seen);
        }
    }

    static void EmitFillers(FaceSpec face, List<CombineInstance> parts,
                            HashSet<BoxKey> seen)
    {
        if (face.fillers == null)
            return;
        for (int i = 0; i < face.fillers.Count; i++)
        {
            FillerSpec filler = face.fillers[i];
            if (filler.isBlock)
            {
                Vector3 blockCenter = FacePoint(face, filler.uBegin, filler.v, 0f);
                EmitAligned(parts, seen, blockCenter,
                            face.u, Gap, face.normal, Thickness, face.v, Gap);
            }
            else
            {
                float barLength = filler.uEnd - filler.uBegin;
                float barU = (filler.uBegin + filler.uEnd) * 0.5f;
                Vector3 barCenter = FacePoint(face, barU, filler.v, 0f);
                EmitAligned(parts, seen, barCenter,
                            face.u, barLength, face.normal, Thickness, face.v, Gap);
            }
        }
    }

    static Mesh MergeTwoSubMeshes(string name, Mesh a, Mesh b)
    {
        Mesh mesh = new Mesh { name = name };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        int countA = a.vertexCount;
        int total = countA + b.vertexCount;
        Vector3[] vertices = new Vector3[total];
        Vector3[] normals = new Vector3[total];
        Vector2[] uv = new Vector2[total];

        System.Array.Copy(a.vertices, 0, vertices, 0, countA);
        System.Array.Copy(a.normals, 0, normals, 0, countA);
        System.Array.Copy(a.uv, 0, uv, 0, countA);
        System.Array.Copy(b.vertices, 0, vertices, countA, b.vertexCount);
        System.Array.Copy(b.normals, 0, normals, countA, b.vertexCount);
        System.Array.Copy(b.uv, 0, uv, countA, b.vertexCount);

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uv;

        int[] trianglesB = b.triangles;
        for (int k = 0; k < trianglesB.Length; k++)
            trianglesB[k] += countA;

        mesh.subMeshCount = 2;
        mesh.SetTriangles(a.triangles, 0);
        mesh.SetTriangles(trianglesB, 1);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void EmitHatchRim(FaceSpec face, int i, int j,
                             List<CombineInstance> parts,
                             HashSet<BoxKey> seen)
    {
        float alongU = i * Step + Plate * 0.5f;
        float alongV = j * Step + Plate * 0.5f;
        Vector3 center = face.origin + face.u * alongU + face.v * alongV;
        int[] sides = { -1, 1 };
        float seamOffset = (Plate + Gap) * 0.5f;

        foreach (int sV in sides)
        {
            if (!InBounds(face, i, j + sV))
                continue;
            Vector3 bar = center + face.v * (sV * seamOffset);
            EmitAlongBar(bar, face.u,
                         i == 0, i == face.cellsU - 1,
                         face.v, face.normal, parts, seen);
        }

        foreach (int sU in sides)
        {
            if (!InBounds(face, i + sU, j))
                continue;
            Vector3 bar = center + face.u * (sU * seamOffset);
            EmitAlongBar(bar, face.v,
                         j == 0, j == face.cellsV - 1,
                         face.u, face.normal, parts, seen);
        }

        foreach (int sU in sides)
        {
            foreach (int sV in sides)
            {
                if (!InBounds(face, i + sU, j + sV))
                    continue;
                Vector3 node = center + face.u * (sU * seamOffset)
                                      + face.v * (sV * seamOffset);
                EmitAligned(parts, seen, node,
                            face.u, Gap, face.v, Gap,
                            face.normal, FrameProud);
            }
        }
    }

    static bool InBounds(FaceSpec face, int i, int j)
    {
        return i >= 0 && i < face.cellsU && j >= 0 && j < face.cellsV;
    }

    static void EmitAlongBar(Vector3 center, Vector3 along,
                             bool clipMin, bool clipMax,
                             Vector3 across, Vector3 normal,
                             List<CombineInstance> parts,
                             HashSet<BoxKey> seen)
    {
        float alongLength = 1f;
        Vector3 position = center;

        if (clipMin)
        {
            alongLength -= Gap * 0.5f;
            position += along * (Gap * 0.25f);
        }
        if (clipMax)
        {
            alongLength -= Gap * 0.5f;
            position -= along * (Gap * 0.25f);
        }

        EmitAligned(parts, seen, position,
                    along, alongLength, across, Gap, normal, FrameProud);
    }

    static void EmitDoorFrame(FaceSpec face,
                              List<CombineInstance> parts,
                              HashSet<BoxKey> seen)
    {
        float baseY = face.origin.y - face.lenV * 0.5f;

        for (int d = 0; d < face.doorwayZ.Length; d++)
        {
            Vector3 doorCenter = face.origin + face.u * face.doorwayZ[d];

            int[] jambs = { -1, 1 };
            foreach (int side in jambs)
            {
                Vector3 jambCenter = doorCenter + face.u * (side * 0.5f);
                jambCenter.y = baseY + face.doorwayHeight * 0.5f;
                EmitAligned(parts, seen, jambCenter,
                            face.normal, FrameProud,
                            face.v, face.doorwayHeight, face.u, Gap);
            }

            Vector3 lintelCenter = doorCenter;
            lintelCenter.y = baseY + face.doorwayHeight + Gap * 0.5f;
            EmitAligned(parts, seen, lintelCenter,
                        face.normal, FrameProud,
                        face.v, Gap, face.u, face.doorwayWidth + Gap);
        }
    }

    static void EmitAligned(List<CombineInstance> parts,
                            HashSet<BoxKey> seen,
                            Vector3 center,
                            Vector3 a1, float l1,
                            Vector3 a2, float l2,
                            Vector3 a3, float l3)
    {
        Vector3 raw = a1 * l1 + a2 * l2 + a3 * l3;
        Vector3 size = new Vector3(Mathf.Abs(raw.x), Mathf.Abs(raw.y), Mathf.Abs(raw.z));
        EmitBox(parts, seen, center, size);
    }

    static void EmitBox(List<CombineInstance> parts, HashSet<BoxKey> emitted,
                        Vector3 center, Vector3 size)
    {
        BoxKey key = new BoxKey
        {
            center = new Vector3Int(
                Mathf.RoundToInt(center.x * 100f),
                Mathf.RoundToInt(center.y * 100f),
                Mathf.RoundToInt(center.z * 100f)),
            size = new Vector3Int(
                Mathf.RoundToInt(size.x * 100f),
                Mathf.RoundToInt(size.y * 100f),
                Mathf.RoundToInt(size.z * 100f))
        };
        if (!emitted.Add(key))
            return;

        Matrix4x4 matrix = new Matrix4x4();
        matrix.SetColumn(0, Vector3.right * size.x);
        matrix.SetColumn(1, Vector3.up * size.y);
        matrix.SetColumn(2, Vector3.forward * size.z);
        matrix.SetColumn(3, new Vector4(center.x, center.y, center.z, 1f));
        parts.Add(new CombineInstance
        {
            mesh = _frameCube,
            transform = matrix
        });
    }

    static Mesh CombineFace(string name, List<CombineInstance> parts)
    {
        Mesh mesh = new Mesh { name = name };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.CombineMeshes(parts.ToArray(), true, true);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void BakeFaceUV(Mesh mesh, FaceSpec face)
    {
        Vector3[] vertices = mesh.vertices;
        Vector2[] uvs = new Vector2[vertices.Length];

        for (int n = 0; n < vertices.Length; n++)
        {
            Vector3 offset = vertices[n] - face.origin;
            float uLocal = Vector3.Dot(offset, face.u);
            float vLocal = Vector3.Dot(offset, face.v);

            float u01 = uLocal / face.lenU;
            float v01 = vLocal / face.lenV;
            if (face.box)
            {
                u01 += 0.5f;
                v01 += 0.5f;
            }

            uvs[n] = new Vector2(u01 * face.tilesU, v01 * face.tilesV);
        }

        mesh.uv = uvs;
    }

    static void EnsureTextureRepeat()
    {
        SetRepeat(WallTexturePath);
        SetRepeat(FloorTexturePath);
    }

    static void SetRepeat(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null || importer.wrapMode == TextureWrapMode.Repeat)
            return;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.SaveAndReimport();
    }

    static void SaveMesh(Mesh mesh, string name)
    {
        string path = ArchitectureRoot + "/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
            AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
    }

    static void CreateRoomAnchors(Transform parent)
    {
        float sideX = 9.275f;
        CreateAnchor(parent, "LifeSupport", new Vector3(-sideX, 1.6f, 0f));
        CreateAnchor(parent, "Ballast1", new Vector3(0f, 1.6f, -1.6f));
        CreateAnchor(parent, "Ballast2", new Vector3(0f, 1.6f, 1.6f));
        CreateAnchor(parent, "Reactor", new Vector3(sideX, 1.6f, 0f));
        CreateAnchor(parent, "Bridge", new Vector3(-sideX, 4.8f, 0f));
        CreateAnchor(parent, "Storage", new Vector3(0f, 4.8f, -1.6f));
        CreateAnchor(parent, "Airlock", new Vector3(0f, 4.8f, 1.6f));
        CreateAnchor(parent, "Engine", new Vector3(sideX, 4.8f, 0f));
    }

    static void CreateAnchor(Transform parent, string name, Vector3 position)
    {
        GameObject anchor = new GameObject(name);
        anchor.transform.SetParent(parent, false);
        anchor.transform.localPosition = position;
    }


    static Dictionary<string, SlidingPanel> CreateSlidingPanels(List<FaceSpec> faces, GameObject architecture,
                                    Mesh cubeMesh, int interactableLayer, int equipmentLayer)
    {
        Material steel = BuildDoorSteelMaterial();
        GameObject panelsRoot = new GameObject("Panels");
        panelsRoot.transform.SetParent(architecture.transform, false);
        Dictionary<string, SlidingPanel> panels = new Dictionary<string, SlidingPanel>();

        float[] bulkX = { -0.5f * RoomSpanX, 0.5f * RoomSpanX };
        string[] bulkIds = { "BulkheadL", "BulkheadR" };
        float[] doorwayZ = { 1.6f, -1.6f };
        string[] doorSides = { "North", "South" };
        for (int b = 0; b < bulkX.Length; b++)
        {
            for (int d = 0; d < doorwayZ.Length; d++)
            {
                Vector3 center = new Vector3(bulkX[b], DeckHeight + DoorHeight * 0.5f, doorwayZ[d]);
                string doorName = "Door_" + bulkIds[b] + "_" + doorSides[d];
                panels[doorName] = CreateSlidingPanel(panelsRoot.transform,
                    doorName,
                    cubeMesh, steel, center,
                    new Vector3(Thickness, DoorHeight, DoorWidth),
                    new Vector3(Thickness, DoorHeight, PanelOpenWidth),
                    new Vector3(0f, 0f, 0.5f * (DoorWidth - PanelOpenWidth)),
                    interactableLayer, equipmentLayer);
            }
        }

        List<LadderSlot> slots = CollectLadderSlots();
        for (int s = 0; s < slots.Count; s++)
        {
            FaceSpec face = FindFace(faces, slots[s].faceName);
            Vector3 cellCenter = FacePoint(face,
                slots[s].i * Step + Plate * 0.5f,
                slots[s].j * Step + Plate * 0.5f, 0f);
            float deckTopY = face.origin.y + Thickness * 0.5f;
            Vector3 center = new Vector3(cellCenter.x, deckTopY + Thickness * 0.5f, cellCenter.z);
            SlidingPanel hatch = CreateSlidingPanel(panelsRoot.transform, "Hatch_" + slots[s].ladderName,
                cubeMesh, steel, center,
                new Vector3(Plate, Thickness, Plate),
                new Vector3(Plate, Thickness, PanelOpenWidth),
                new Vector3(0f, 0f, -0.5f * (Plate - PanelOpenWidth)),
                interactableLayer, equipmentLayer);
            panels["Hatch_" + slots[s].ladderName] = hatch;

            Transform ladderNode = architecture.transform.Find(slots[s].ladderName);
            if (ladderNode != null)
            {
                Ladder ladder = ladderNode.GetComponentInChildren<Ladder>(true);
                if (ladder != null)
                    ladder.SetHatch(hatch);
            }
        }

        return panels;
    }

    static SlidingPanel CreateSlidingPanel(Transform parent, string name, Mesh cubeMesh, Material material,
                                   Vector3 center, Vector3 closedScale, Vector3 openScale,
                                   Vector3 openLocalPosition, int interactableLayer, int equipmentLayer)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = center;
        root.layer = interactableLayer;

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = closedScale;

        GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = name + "_Panel";
        panel.transform.SetParent(root.transform, false);
        panel.transform.localPosition = Vector3.zero;
        panel.layer = equipmentLayer;
        panel.GetComponent<MeshRenderer>().sharedMaterial = material;

        SlidingPanel slider = root.AddComponent<SlidingPanel>();
        slider.Configure(panel.transform, closedScale, openScale, openLocalPosition, false);
        AddInteractableHint(root, false, name);
        return slider;
    }

    static Material BuildDoorSteelMaterial()
    {
        return BuildMetalMaterial(DoorMaterialPath, Shader.Find("AbyssalEcho/VisionCone"),
            new Color(0.74f, 0.75f, 0.77f), 1.0f, 0.5f);
    }


    struct CompartmentBounds
    {
        public string id;
        public float floorY;
        // Interior of the room the player actually walks in. The side rooms are
        // 8.75 x 4.45 inside their walls, smaller than the 9.8 x 6.4 slab they
        // sit on, so the flood trigger box and the water plane both use these.
        public float centerX;
        public float centerZ;
        public float sizeX;
        public float sizeZ;
    }

    static List<CompartmentBounds> CollectCompartmentBounds()
    {
        return new List<CompartmentBounds>
        {
            new CompartmentBounds { id = "LifeSupport", floorY = 0f, centerX = -9.275f, centerZ = -0.025f, sizeX = 8.75f, sizeZ = 4.45f },
            new CompartmentBounds { id = "Ballast1", floorY = 0f, centerX = 0f, centerZ = -1.6f, sizeX = 9.8f, sizeZ = 3.3f },
            new CompartmentBounds { id = "Ballast2", floorY = 0f, centerX = 0f, centerZ = 1.65f, sizeX = 9.8f, sizeZ = 3.2f },
            new CompartmentBounds { id = "Reactor", floorY = 0f, centerX = 9.275f, centerZ = -0.025f, sizeX = 8.75f, sizeZ = 4.45f },
            new CompartmentBounds { id = "Bridge", floorY = DeckHeight, centerX = -9.275f, centerZ = -0.025f, sizeX = 8.75f, sizeZ = 4.45f },
            new CompartmentBounds { id = "Storage", floorY = DeckHeight, centerX = 0f, centerZ = -1.6f, sizeX = 9.8f, sizeZ = 3.3f },
            new CompartmentBounds { id = "Airlock", floorY = DeckHeight, centerX = 0f, centerZ = 1.65f, sizeX = 9.8f, sizeZ = 3.2f },
            new CompartmentBounds { id = "Engine", floorY = DeckHeight, centerX = 9.275f, centerZ = -0.025f, sizeX = 8.75f, sizeZ = 4.45f }
        };
    }

    static FloodingEnvironmentController CreateFloodSystem(GameObject root, PlayerMotor motor,
                                  Dictionary<string, SlidingPanel> panels, int waterLayer,
                                  FloodedUnderwaterPostProcess underwater,
                                  List<LeakPoint> leaks)
    {
        GameObject flooding = new GameObject("Flooding");
        flooding.transform.SetParent(root.transform, false);

        List<CompartmentBounds> specs = CollectCompartmentBounds();
        Dictionary<string, CompartmentFloodController> rooms =
            new Dictionary<string, CompartmentFloodController>();
        CompartmentFloodController[] controllers = new CompartmentFloodController[specs.Count];

        for (int i = 0; i < specs.Count; i++)
        {
            CompartmentBounds spec = specs[i];
            GameObject node = new GameObject("Flood_" + spec.id);
            node.transform.SetParent(flooding.transform, false);
            node.transform.localPosition = new Vector3(spec.centerX, spec.floorY, spec.centerZ);

            BoxCollider bounds = node.AddComponent<BoxCollider>();
            bounds.isTrigger = true;
            bounds.size = new Vector3(spec.sizeX, DeckHeight, spec.sizeZ);
            bounds.center = new Vector3(0f, DeckHeight * 0.5f, 0f);

            WaterSurfaceDriver waterSurface = CreateWaterSurface(flooding.transform, spec, waterLayer);

            CompartmentFloodController compartment = node.AddComponent<CompartmentFloodController>();
            Renderer waterRenderer = waterSurface != null ? waterSurface.GetComponent<Renderer>() : null;
            compartment.Configure(spec.id, node.transform, bounds,
                waterSurface, waterRenderer, LeaksForRoom(leaks, spec.id));
            rooms[spec.id] = compartment;
            controllers[i] = compartment;
        }

        FloodingEnvironmentController environment = flooding.AddComponent<FloodingEnvironmentController>();
        environment.Configure(motor, underwater, controllers,
            null, null, null, null, null, null);
        environment.ConfigureWaterLinks(
            BuildVerticalLinks(rooms, panels),
            BuildHorizontalLinks(rooms, panels));
        environment.SetLeaks(leaks != null ? leaks.ToArray() : new LeakPoint[0]);
        return environment;
    }

    static LeakPoint[] LeaksForRoom(List<LeakPoint> leaks, string compartmentId)
    {
        if (leaks == null)
            return new LeakPoint[0];
        int count = 0;
        foreach (LeakPoint leak in leaks)
            if (leak != null && leak.CompartmentId == compartmentId)
                count++;
        LeakPoint[] result = new LeakPoint[count];
        int index = 0;
        foreach (LeakPoint leak in leaks)
            if (leak != null && leak.CompartmentId == compartmentId)
                result[index++] = leak;
        return result;
    }

    static WaterSurfaceDriver CreateWaterSurface(Transform parent, CompartmentBounds spec, int waterLayer)
    {
        Mesh grid = AssetDatabase.LoadAssetAtPath<Mesh>(WaterGridMeshPath);
        Material material = AssetDatabase.LoadAssetAtPath<Material>(WaterSurfaceMaterialPath);
        if (grid == null || material == null)
        {
            Debug.LogError("Missing water surface assets: " + WaterGridMeshPath + " / " + WaterSurfaceMaterialPath);
            return null;
        }

        GameObject node = new GameObject("Water_" + spec.id);
        node.transform.SetParent(parent, false);
        node.transform.localPosition = new Vector3(spec.centerX, spec.floorY, spec.centerZ);
        node.layer = waterLayer;

        MeshFilter filter = node.AddComponent<MeshFilter>();
        filter.sharedMesh = grid;
        MeshRenderer renderer = node.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = true;
        material.shader = Shader.Find(WaterSurfaceShaderName);
        renderer.sharedMaterial = material;

        Vector3 gridSize = grid.bounds.size;
        // Pull the plane 0.1 m in from every wall so it clears the proud frames.
        const float surfaceInset = 0.1f;
        float surfaceX = Mathf.Max(spec.sizeX - surfaceInset * 2f, 0.1f);
        float surfaceZ = Mathf.Max(spec.sizeZ - surfaceInset * 2f, 0.1f);
        node.transform.localScale = new Vector3(
            surfaceX / Mathf.Max(gridSize.x, 0.01f), 1f,
            surfaceZ / Mathf.Max(gridSize.z, 0.01f));

        WaterSurfaceDriver driver = node.AddComponent<WaterSurfaceDriver>();
        driver.Configure(renderer, 0.12f, 2.1f, 1.15f, 0f);
        return driver;
    }

    static FloodingEnvironmentController.VerticalWaterLink[] BuildVerticalLinks(
        Dictionary<string, CompartmentFloodController> rooms,
        Dictionary<string, SlidingPanel> panels)
    {
        string[] uppers = { "Bridge", "Storage", "Airlock", "Engine" };
        string[] lowers = { "LifeSupport", "Ballast1", "Ballast2", "Reactor" };
        string[] hatches = { "Hatch_Ladder_B5", "Hatch_Ladder_J7", "Hatch_Ladder_J4", "Hatch_Ladder_Z5" };

        FloodingEnvironmentController.VerticalWaterLink[] links =
            new FloodingEnvironmentController.VerticalWaterLink[uppers.Length];
        for (int i = 0; i < links.Length; i++)
        {
            links[i] = new FloodingEnvironmentController.VerticalWaterLink
            {
                upper = rooms[uppers[i]],
                lower = rooms[lowers[i]],
                hatch = panels[hatches[i]]
            };
        }
        return links;
    }

    static FloodingEnvironmentController.HorizontalWaterLink[] BuildHorizontalLinks(
        Dictionary<string, CompartmentFloodController> rooms,
        Dictionary<string, SlidingPanel> panels)
    {
        string[] sidesA = { "Bridge", "Bridge", "Engine", "Engine" };
        string[] sidesB = { "Storage", "Airlock", "Storage", "Airlock" };
        string[] doors = { "Door_BulkheadL_South", "Door_BulkheadL_North",
                           "Door_BulkheadR_South", "Door_BulkheadR_North" };

        FloodingEnvironmentController.HorizontalWaterLink[] links =
            new FloodingEnvironmentController.HorizontalWaterLink[sidesA.Length];
        for (int i = 0; i < links.Length; i++)
        {
            links[i] = new FloodingEnvironmentController.HorizontalWaterLink
            {
                compartmentA = rooms[sidesA[i]],
                compartmentB = rooms[sidesB[i]],
                door = panels[doors[i]]
            };
        }
        return links;
    }

    static FaceSpec FindFace(List<FaceSpec> faces, string name)
    {
        for (int i = 0; i < faces.Count; i++)
        {
            if (faces[i].name == name)
                return faces[i];
        }
        return faces[0];
    }


    struct LadderSlot
    {
        public string faceName;
        public int i;
        public int j;
        public string ladderName;
    }

    struct Placement
    {
        public Vector3 position;
        public Quaternion rotation;
    }

    static List<LadderSlot> CollectLadderSlots()
    {
        return new List<LadderSlot>
        {
            new LadderSlot { faceName = "Middle_Deck", i = 0, j = 5, ladderName = "Ladder_J4" },
            new LadderSlot { faceName = "Middle_Deck", i = 0, j = 2, ladderName = "Ladder_J7" },
            new LadderSlot { faceName = "Left_Deck", i = 0, j = 3, ladderName = "Ladder_B5" },
            new LadderSlot { faceName = "Right_Deck", i = 7, j = 3, ladderName = "Ladder_Z5" }
        };
    }

    static Vector3 FacePoint(FaceSpec face, float uLocal, float vLocal, float nLocal)
    {
        return face.origin + face.u * uLocal + face.v * vLocal + face.normal * nLocal;
    }

    static float HoleVMaxLocal(FaceSpec face, int j)
    {
        float holeVEnd = j * Step + Plate;
        bool touchesEdge = holeVEnd >= face.lenV;
        if (touchesEdge && face.vMaxWalled)
            return face.lenV - Thickness;
        return holeVEnd;
    }

    static Placement LadderPlacement(FaceSpec face, int i, int j)
    {
        float uLocal = i * Step + Plate * 0.5f;
        float vLocal = HoleVMaxLocal(face, j) - LadderBar * 0.5f;
        float floorTopN = -DeckHeight + Thickness * 0.5f;

        Placement placement;
        placement.position = FacePoint(face, uLocal, vLocal, floorTopN);
        placement.rotation = Quaternion.LookRotation(face.u, face.normal);
        return placement;
    }

    static int FindFaceIndex(List<FaceSpec> faces, string name)
    {
        for (int i = 0; i < faces.Count; i++)
        {
            if (faces[i].name == name)
                return i;
        }
        return -1;
    }

    static void PlaceLadders(List<FaceSpec> faces, Transform parent,
                             int layer, int interactableLayer)
    {
        GameObject prefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(LadderPrefabPath);
        if (prefab == null)
            return;

        List<LadderSlot> slots = CollectLadderSlots();
        for (int s = 0; s < slots.Count; s++)
        {
            int faceIndex = FindFaceIndex(faces, slots[s].faceName);
            if (faceIndex < 0)
            {
                Debug.LogError($"Cannot find the face for ladder opening: {slots[s].faceName}");
                continue;
            }
            FaceSpec face = faces[faceIndex];

            Placement placement = LadderPlacement(face, slots[s].i, slots[s].j);
            GameObject instance = (GameObject)Object.Instantiate(
                prefab, placement.position, placement.rotation, parent);
            instance.name = slots[s].ladderName;
            SetLayerRecursively(instance, layer);
            Transform bottom = instance.transform.Find("Bottom");
            Transform top = instance.transform.Find("Top");
            if (bottom != null)
                bottom.gameObject.layer = interactableLayer;
            if (top != null)
                top.gameObject.layer = interactableLayer;
        }
    }

    static void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        Transform transform = go.transform;
        for (int i = 0; i < transform.childCount; i++)
            SetLayerRecursively(transform.GetChild(i).gameObject, layer);
    }

    static Material BuildFloorMaterial()
    {
        EnsureFolder(WallTextureRoot);
        if (!File.Exists(FloorTexturePath))
        {
            string source = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "..", "model", "floor_celling.png"));
            File.Copy(source, FloorTexturePath);
            AssetDatabase.ImportAsset(FloorTexturePath, ImportAssetOptions.ForceUpdate);
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(FloorMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("AbyssalEcho/VisionCone"));
            AssetDatabase.CreateAsset(material, FloorMaterialPath);
        }
        material.shader = Shader.Find("AbyssalEcho/VisionCone");
        material.SetTexture("_MainTex",
            AssetDatabase.LoadAssetAtPath<Texture>(FloorTexturePath));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Metallic", 0.4f);
        material.SetFloat("_Glossiness", 0.4f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static PlayerMotor CreatePlayer(int playerLayer, int waterLayer)
    {
        GameObject player = new GameObject("Player");
        player.layer = playerLayer;
        player.transform.position = new Vector3(-8.7f, DeckHeight, -0.6f);

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.3f;
        controller.skinWidth = 0.05f;
        controller.center = new Vector3(0f, 0.9f, 0f);

        PlayerMotor motor = player.AddComponent<PlayerMotor>();

        Light flashlight = BuildFlashlight(player.transform, playerLayer);
        FlashlightToggle toggle = player.AddComponent<FlashlightToggle>();
        SetObjectField(toggle, "flashlight", flashlight);

        player.AddComponent<PlayerBattery>();

        player.AddComponent<PlayerFuelRods>();

        player.AddComponent<PlayerRepairKits>();

        Material diverMaterial = BuildDiverMaterial();
        RuntimeAnimatorController diverController = BuildDiverAnimator();
        Animator animator = InstantiateDiver(
            player.transform, diverMaterial, diverController, playerLayer);

        PlayerAnimatorDriver animDriver = player.AddComponent<PlayerAnimatorDriver>();
        SetObjectField(animDriver, "motor", motor);
        SetObjectField(animDriver, "animator", animator);

        player.AddComponent<PlayerInteractor>();

        VisionConeController cone = player.AddComponent<VisionConeController>();
        SetObjectField(cone, "motor", motor);

        VisionConeDepthRenderer depth = player.AddComponent<VisionConeDepthRenderer>();
        SetObjectField(depth, "motor", motor);
        Shader occShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/AbyssalEcho/Shaders/OcclusionDepth.shader");
        SetObjectField(depth, "occlusionDepthShader", occShader);
        SetLayerMaskField(depth, "cullingMask",
            ~((1 << playerLayer) | (1 << waterLayer) | (1 << EnsureLayer("Particles"))));

        return motor;
    }

    static Light BuildFlashlight(Transform parent, int playerLayer)
    {
        GameObject lightGo = new GameObject("Flashlight");
        lightGo.transform.SetParent(parent, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0.15f);

        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Spot;
        light.range = 30f;
        light.spotAngle = 120f;
        light.intensity = 0f;
        light.color = new Color(0.85f, 0.92f, 1f);
        light.enabled = true;
        light.shadows = LightShadows.Hard;
        light.shadowStrength = 0.8f;
        light.cullingMask = ~(1 << playerLayer);
        return light;
    }

    static FloodedUnderwaterPostProcess CreateMainCameraRig(PlayerMotor motor)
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

        FloodedUnderwaterPostProcess underwater = cameraGo.AddComponent<FloodedUnderwaterPostProcess>();
        Material underwaterMaterial = AssetDatabase.LoadAssetAtPath<Material>(FloodedUnderwaterMaterialPath);
        if (underwaterMaterial != null)
            SetObjectField(underwater, "effectMaterial", underwaterMaterial);
        else
            Debug.LogError("Missing underwater filter material: " + FloodedUnderwaterMaterialPath);
        BuildBloom(cameraGo);
        return underwater;
    }

    // Post Processing stack v2 bloom (workshop 11 approach). The profile lives
    // as an asset so the threshold/intensity can be tweaked in the Inspector.
    static void BuildBloom(GameObject cameraGo)
    {
        PostProcessLayer postLayer = cameraGo.AddComponent<PostProcessLayer>();
        postLayer.volumeTrigger = cameraGo.transform;
        postLayer.volumeLayer = 1; // Default layer
        PostProcessResources resources = AssetDatabase.LoadAssetAtPath<PostProcessResources>(
            "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
        if (resources != null)
        {
            SerializedObject so = new SerializedObject(postLayer);
            so.FindProperty("m_Resources").objectReferenceValue = resources;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogError("PostProcessResources.asset not found; bloom is unavailable.");
        }

        PostProcessProfile profile = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(BloomProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<PostProcessProfile>();
            AssetDatabase.CreateAsset(profile, BloomProfilePath);
        }
        Bloom bloom = profile.GetSetting<Bloom>();
        if (bloom == null)
            bloom = profile.AddSettings<Bloom>();
        bloom.enabled.Override(true);
        // Threshold 1: only HDR output (the sparks' brightness lift) blooms,
        // the rest of the scene stays untouched.
        bloom.threshold.Override(1f);
        bloom.intensity.Override(1.4f);
        EditorUtility.SetDirty(profile);

        GameObject volumeGo = new GameObject("BloomVolume");
        volumeGo.layer = 0; // Default layer, matches postLayer.volumeLayer.
        PostProcessVolume volume = volumeGo.AddComponent<PostProcessVolume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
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

    static void PurgeStaleMeshes()
    {
        string[] guids = AssetDatabase.FindAssets("t:Mesh", new[] { ArchitectureRoot });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            AssetDatabase.DeleteAsset(path);
        }
    }

    static void SetBlackReflection()
    {
        const string cubePath = ArchitectureRoot + "/BlackReflection.cubemap";
        Cubemap blackCube = AssetDatabase.LoadAssetAtPath<Cubemap>(cubePath);
        if (blackCube == null)
        {
            blackCube = new Cubemap(1, TextureFormat.RGBA32, false);
            CubemapFace[] faces =
            {
                CubemapFace.PositiveX, CubemapFace.NegativeX,
                CubemapFace.PositiveY, CubemapFace.NegativeY,
                CubemapFace.PositiveZ, CubemapFace.NegativeZ
            };
            for (int i = 0; i < faces.Length; i++)
            {
                blackCube.SetPixel(faces[i], 0, 0, Color.black);
            }
            blackCube.Apply();
            AssetDatabase.CreateAsset(blackCube, cubePath);
        }
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = blackCube;
    }

    static Material BuildWallMaterial()
    {
        EnsureFolder(WallTextureRoot);
        if (!File.Exists(WallTexturePath))
        {
            string source = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "..", "model", "wall.png"));
            File.Copy(source, WallTexturePath);
            AssetDatabase.ImportAsset(WallTexturePath, ImportAssetOptions.ForceUpdate);
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(WallMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("AbyssalEcho/VisionCone"));
            AssetDatabase.CreateAsset(material, WallMaterialPath);
        }
        material.shader = Shader.Find("AbyssalEcho/VisionCone");
        material.SetTexture("_MainTex",
            AssetDatabase.LoadAssetAtPath<Texture>(WallTexturePath));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Metallic", 0.2f);
        material.SetFloat("_Glossiness", 0.35f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void BuildLadder(Mesh cubeMesh)
    {
        EnsureFolder(MaterialRoot);
        EnsureFolder(LadderRoot);

        Shader metalShader = Shader.Find("AbyssalEcho/VisionCone");
        Material iron = BuildMetalMaterial(IronMaterialPath, metalShader,
            new Color(0.13f, 0.13f, 0.14f), 0.85f, 0.5f);
        Material aluminium = BuildMetalMaterial(AluminiumMaterialPath, metalShader,
            new Color(0.74f, 0.75f, 0.77f), 1.0f, 0.3f);

        List<CombineInstance> pillarParts = new List<CombineInstance>(LadderSections * 2);
        List<CombineInstance> rungParts = new List<CombineInstance>(LadderSections);
        for (int s = 0; s < LadderSections; s++)
        {
            float baseY = s * SectionHeight;
            AddLadderBox(pillarParts, cubeMesh, -PillarZ,
                baseY + SectionHeight * 0.5f, SectionHeight, LadderBar);
            AddLadderBox(pillarParts, cubeMesh, PillarZ,
                baseY + SectionHeight * 0.5f, SectionHeight, LadderBar);
            AddLadderBox(rungParts, cubeMesh, 0f,
                baseY + SectionHeight - LadderBar *0.5f, LadderBar, RungLength);
        }

        Mesh ironMesh = CombineFace("LadderIron", pillarParts);
        Mesh aluminiumMesh = CombineFace("LadderAluminium", rungParts);
        SaveMeshAt(ironMesh, LadderRoot + "/Iron.asset");
        SaveMeshAt(aluminiumMesh, LadderRoot + "/Aluminium.asset");

        GameObject temp = new GameObject("Ladder");
        AddMeshPart(temp, "Iron", ironMesh, iron);
        AddMeshPart(temp, "Aluminium", aluminiumMesh, aluminium);

        temp.AddComponent<Ladder>();
        AddLadderSection(temp, "Bottom", 0.55f, true);
        AddLadderSection(temp, "Top", 2.75f, false);

        PrefabUtility.SaveAsPrefabAsset(temp, LadderPrefabPath);
        Object.DestroyImmediate(temp);
    }

    static void AddLadderSection(GameObject ladder, string name,
                                 float centerY, bool climbUp)
    {
        GameObject section = new GameObject(name);
        section.transform.SetParent(ladder.transform, false);
        BoxCollider collider = section.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        collider.center = new Vector3(0f, centerY, 0f);
        collider.size = new Vector3(0.2f, SectionHeight, LadderWidth);
        LadderSection ladderSection = section.AddComponent<LadderSection>();
        SerializedObject serialized = new SerializedObject(ladderSection);
        serialized.FindProperty("climbUp").boolValue = climbUp;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static Material BuildMetalMaterial(string path, Shader shader,
                                       Color baseColor, float metallic, float glossiness)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.SetColor("_BaseColor", baseColor);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", glossiness);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void AddLadderBox(List<CombineInstance> parts, Mesh cubeMesh,
                             float z, float y, float sy, float sz)
    {
        Matrix4x4 matrix = new Matrix4x4();
        matrix.SetColumn(0, Vector3.right * LadderBar);
        matrix.SetColumn(1, Vector3.up * sy);
        matrix.SetColumn(2, Vector3.forward * sz);
        matrix.SetColumn(3, new Vector4(0f, y, z, 1f));
        parts.Add(new CombineInstance { mesh = cubeMesh, transform = matrix });
    }

    static void SaveMeshAt(Mesh mesh, string path)
    {
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null)
            AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
    }

    static void AddMeshPart(GameObject parent, string name, Mesh mesh, Material material)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(parent.transform, false);
        MeshFilter filter = part.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
    }

    static void ConfigureDiverImport()
    {
        ModelImporter importer =
            AssetImporter.GetAtPath(DiverFbxPath) as ModelImporter;
        if (importer == null)
            return;

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips.Length == 0)
            clips = importer.defaultClipAnimations;
        clips[0].name = "Walk";
        clips[0].loopTime = true;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    static void ConfigureCharacterTextures()
    {
        SetNormalMap(CharacterRoot + "/normal.jpg");
        SetLinearTexture(CharacterRoot + "/metallicSmoothness.png");
    }

    static void SetNormalMap(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null || importer.textureType == TextureImporterType.NormalMap)
            return;
        importer.textureType = TextureImporterType.NormalMap;
        importer.SaveAndReimport();
    }

    static void SetLinearTexture(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null || !importer.sRGBTexture)
            return;
        importer.sRGBTexture = false;
        importer.SaveAndReimport();
    }

    static Material BuildDiverMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(DiverMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, DiverMaterialPath);
        }
        material.shader = Shader.Find("Standard");
        material.SetTexture("_MainTex",
            AssetDatabase.LoadAssetAtPath<Texture>(CharacterRoot + "/baseColor.jpg"));
        material.SetTexture("_BumpMap",
            AssetDatabase.LoadAssetAtPath<Texture>(CharacterRoot + "/normal.jpg"));
        material.SetTexture("_MetallicGlossMap",
            AssetDatabase.LoadAssetAtPath<Texture>(CharacterRoot + "/metallicSmoothness.png"));
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICGLOSSMAP");
        material.SetFloat("_Metallic", 1f);
        material.SetColor("_EmissionColor", Color.black);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        EditorUtility.SetDirty(material);
        return material;
    }

    static RuntimeAnimatorController BuildDiverAnimator()
    {
        AnimatorController controller =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(DiverAnimatorPath);
        if (controller != null)
            return controller;

        controller = AnimatorController.CreateAnimatorControllerAtPath(DiverAnimatorPath);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsJogging", AnimatorControllerParameterType.Bool);

        AnimationClip walkClip = FindDiverClip();
        AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DiverIdleClipPath);
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        AnimatorState idle = stateMachine.AddState("Idle");
        idle.motion = idleClip;
        AnimatorState walk = stateMachine.AddState("Walk");
        walk.motion = walkClip;
        AnimatorState jog = stateMachine.AddState("Jog");
        jog.motion = walkClip;
        jog.speed = 1.5f;
        stateMachine.defaultState = idle;

        AnimatorStateTransition toWalk = idle.AddTransition(walk);
        toWalk.hasExitTime = false;
        toWalk.duration = 0.1f;
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

        AnimatorStateTransition toIdle = walk.AddTransition(idle);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.1f;
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

        AnimatorStateTransition toJog = walk.AddTransition(jog);
        toJog.hasExitTime = false;
        toJog.duration = 0.1f;
        toJog.AddCondition(AnimatorConditionMode.If, 0f, "IsJogging");

        AnimatorStateTransition toWalkFromJog = jog.AddTransition(walk);
        toWalkFromJog.hasExitTime = false;
        toWalkFromJog.duration = 0.1f;
        toWalkFromJog.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsJogging");

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static AnimationClip FindDiverClip()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(DiverFbxPath);
        for (int i = 0; i < assets.Length; i++)
        {
            AnimationClip clip = assets[i] as AnimationClip;
            if (clip != null && !clip.name.StartsWith("__"))
                return clip;
        }
        return null;
    }

    static Animator InstantiateDiver(Transform parent, Material material,
                                    RuntimeAnimatorController controller, int layer)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DiverFbxPath);
        GameObject model = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        model.name = "DiverModel";
        model.transform.SetParent(parent, false);

        Animator animator = model.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        List<Renderer> renderers =
            new List<Renderer>(model.GetComponentsInChildren<Renderer>(true));
        Bounds rawBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Count; i++)
            rawBounds.Encapsulate(renderers[i].bounds);
        float scale = 1.8f / rawBounds.size.y;
        model.transform.localScale = Vector3.one * scale;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Count; i++)
            bounds.Encapsulate(renderers[i].bounds);
        Vector3 localCenter = model.transform.InverseTransformPoint(bounds.center);
        Vector3 localMin = model.transform.InverseTransformPoint(
            bounds.min.x, bounds.min.y, bounds.min.z);
        model.transform.localPosition =
            new Vector3(-localCenter.x, -localMin.y, -localCenter.z);

        for (int i = 0; i < renderers.Count; i++)
            renderers[i].sharedMaterial = material;
        SetLayerRecursive(model.transform, layer);
        return animator;
    }

    static void SetLayerRecursive(Transform transform, int layer)
    {
        transform.gameObject.layer = layer;
        foreach (Transform child in transform)
            SetLayerRecursive(child, layer);
    }

    static void CreateNavigationTerminal(List<FaceSpec> faces, Transform root,
                                         FloodingEnvironmentController environment,
                                         int interactableLayer)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NavigationTerminalFbxPath);
        if (prefab == null)
        {
            Debug.LogError("Missing navigation terminal model: " + NavigationTerminalFbxPath);
            return;
        }

        Material material = LoadDeviceMaterial(NavigationTerminalMatPath);
        if (material == null)
            return;

        FaceSpec deck = FindFace(faces, "Left_Deck");
        Vector3 cellCenter = FacePoint(deck,
            (2 + 3) * 0.5f * Step + Plate * 0.5f,
            3 * Step + Plate * 0.5f,
            Thickness * 0.5f);

        GameObject devices = new GameObject("Devices");
        devices.transform.SetParent(root, false);
        // centerOnZ: centre the model on the wall plane so its back half sinks
        // into the wall instead of protruding 1.9m into the room.
        GameObject model = PlaceDeviceModel(prefab, "NavigationTerminal", material,
            devices.transform, new Vector3(cellCenter.x, cellCenter.y, SideWallZ),
            180f, interactableLayer, 2 * Step, true);

        NavigationUI ui = NavigationUI.CreateDefault(root);
        ui.Configure(environment);
        AddInteractableHint(model, false, "NavigationTerminal");
    }

    static Material LoadDeviceMaterial(string matPath)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (material == null)
        {
            Debug.LogError("Missing equipment material: " + matPath);
            return null;
        }
        if (material.shader == null || material.shader.name != DeviceShaderName)
            material.shader = Shader.Find(DeviceShaderName);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Metallic", 0.2f);
        material.SetFloat("_Glossiness", 0.35f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void CreatePumps(List<FaceSpec> faces, Transform root, int layer)
    {
        GameObject pump = AssetDatabase.LoadAssetAtPath<GameObject>(PumpFbxPath);
        GameObject ballastPump = AssetDatabase.LoadAssetAtPath<GameObject>(BallastPumpFbxPath);
        if (pump == null || ballastPump == null)
        {
            Debug.LogError("Missing pump model: " + PumpFbxPath + " / " + BallastPumpFbxPath);
            return;
        }
        Material pumpMaterial = LoadDeviceMaterial(PumpMatPath);
        Material ballastMaterial = LoadDeviceMaterial(BallastPumpMatPath);
        if (pumpMaterial == null || ballastMaterial == null)
            return;

        Transform devices = root.Find("Devices");
        if (devices == null)
        {
            GameObject node = new GameObject("Devices");
            node.transform.SetParent(root, false);
            devices = node.transform;
        }

        PlacePump(pump, pumpMaterial, devices, faces, "Pump_B8",
            "Left_Deck", 0, 0, layer);
        PlacePump(pump, pumpMaterial, devices, faces, "Pump_Z8",
            "Right_Deck", 7, 0, layer);
        PlacePump(pump, pumpMaterial, devices, faces, "Pump_R6",
            "Middle_Deck", 8, 3, layer);
        PlacePump(pump, pumpMaterial, devices, faces, "Pump_R9",
            "Middle_Deck", 8, 0, layer);
        PlacePump(pump, pumpMaterial, devices, faces, "Pump_Lower_B8",
            "Left_Floor", 0, 0, layer);
        PlacePump(pump, pumpMaterial, devices, faces, "Pump_Lower_Z8",
            "Right_Floor", 7, 0, layer);

        PlaceBallastPump(ballastPump, ballastMaterial, devices, faces,
            "BallastPump_Q5", 4, layer);
        PlaceBallastPump(ballastPump, ballastMaterial, devices, faces,
            "BallastPump_Q8", 1, layer);
    }

    static void PlacePump(GameObject prefab, Material material, Transform parent,
                          List<FaceSpec> faces, string deviceName,
                          string faceName, int i, int j, int layer)
    {
        FaceSpec face = FindFace(faces, faceName);
        Vector3 cell = FacePoint(face,
            i * Step + Plate * 0.5f,
            j * Step + Plate * 0.5f,
            Thickness * 0.5f);
        PlaceDeviceModel(prefab, deviceName, material, parent, cell,
            180f, layer, 0.5f * Step, true);
    }

    static void PlaceBallastPump(GameObject prefab, Material material,
                                 Transform parent, List<FaceSpec> faces,
                                 string deviceName, int j, int layer)
    {
        FaceSpec face = FindFace(faces, "Middle_Floor");
        Vector3 cell = FacePoint(face,
            7 * Step + (2 * Step - Gap) * 0.5f,
            j * Step + Plate * 0.5f,
            Thickness * 0.5f);
        PlaceDeviceModel(prefab, deviceName, material, parent, cell,
            0f, layer, 2 * Step, true);
    }

    static GameObject CreateLargeDevices(List<FaceSpec> faces, Transform root, int layer)
    {
        PlaceGridDevice(faces, root, layer,
            "OxygenGenerator", OxygenGeneratorFbxPath, OxygenGeneratorMatPath,
            "Left_Floor", 5, 3, 1, 2, 180f, 2.5f);
        PlaceGridDevice(faces, root, layer,
            "ReactorCore", ReactorCoreFbxPath, ReactorCoreMatPath,
            "Right_Floor", 1, 3, 1, 2, 0f, 2.5f);
        PlaceGridDevice(faces, root, layer,
            "Engine", EngineFbxPath, EngineMatPath,
            "Right_Deck", 4, 4, 1, 2, 0f, 4f);
        PlaceGridDevice(faces, root, layer,
            "Med", MedFbxPath, MedMatPath,
            "Left_Floor", -1, 2, 1, 2, 90f, 1.5f);
        PlaceGridDevice(faces, root, layer,
            "Cabinet", CabinetFbxPath, CabinetMatPath,
            "Middle_Deck", 2, 3, -2, 3, 0f, 2.5f);
        return PlaceGridDevice(faces, root, layer,
            "Docker", DockerFbxPath, DockerMatPath,
            "Middle_Deck", 3, 3, 5, 1, 180f, 3f, true);
    }

    static GameObject PlaceGridDevice(List<FaceSpec> faces, Transform root, int layer,
                                      string deviceName, string fbxPath, string matPath,
                                      string faceName, int iLow, int cols,
                                      int jLow, int rows, float yaw, float lengthCells,
                                      bool backToWall = false)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (prefab == null)
        {
            Debug.LogError("Missing equipment model: " + fbxPath);
            return null;
        }
        Material material = LoadDeviceMaterial(matPath);
        if (material == null)
            return null;

        FaceSpec face = FindFace(faces, faceName);
        Vector3 cell = FacePoint(face,
            iLow * Step + (cols * Step - Gap) * 0.5f,
            jLow * Step + (rows * Step - Gap) * 0.5f,
            Thickness * 0.5f);
        if (backToWall)
            cell.z = HalfDepth - Thickness;
        GameObject model = PlaceDeviceModel(prefab, deviceName, material, GetDevicesNode(root),
            cell, yaw, layer, lengthCells * Step, !backToWall);
        return model;
    }

    static void CreateGameplaySystems(List<FaceSpec> faces, Transform root,
                                      PlayerMotor motor,
                                      FloodingEnvironmentController environment,
                                      GameObject dockerModel, int interactableLayer,
                                      List<JunctionBox> junctions)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoleCUiPrefabPath);
        if (prefab == null)
        {
            Debug.LogError("Missing RoleC_UI prefab: " + RoleCUiPrefabPath);
            return;
        }

        GameObject systems = new GameObject("GameplaySystems");
        systems.transform.SetParent(root, false);

        GameObject uiObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        uiObject.transform.SetParent(systems.transform, false);
        RoleCGameBridge bridge = uiObject.GetComponent<RoleCGameBridge>();
        RoleCUI ui = uiObject.GetComponent<RoleCUI>();
        if (bridge == null || ui == null)
        {
            Debug.LogError("RoleC_UI prefab lacks the RoleCGameBridge/RoleCUI components");
            return;
        }
        ui.BackendComponent = bridge;

        if (dockerModel == null)
            Debug.LogError("Missing docking port model; trade terminal not attached");
        else
        {
            RoleCTerminal trade = dockerModel.AddComponent<RoleCTerminal>();
            trade.UI = ui;
            SetLayerRecursive(dockerModel.transform, interactableLayer);
            AddInteractableHint(dockerModel, false, "Docker");
        }

        FaceSpec deck = FindFace(faces, "Middle_Deck");
        Vector3 arrivalCell = FacePoint(deck,
            5 * Step + Plate * 0.5f,
            4 * Step + Plate * 0.5f,
            Thickness * 0.5f);
        GameObject arrival = new GameObject("ArrivalPoint");
        arrival.transform.SetParent(systems.transform, false);
        arrival.transform.position = arrivalCell + new Vector3(0f, 1f, 0f);
        BoxCollider arrivalZone = arrival.AddComponent<BoxCollider>();
        arrivalZone.isTrigger = true;
        arrivalZone.size = new Vector3(0.8f, 2f, 0.8f);
        arrival.layer = interactableLayer;
        RoleBArrivalPoint arrivalPoint = arrival.AddComponent<RoleBArrivalPoint>();

        Vector3 spawnCell = FacePoint(deck,
            4 * Step + Plate * 0.5f,
            4 * Step + Plate * 0.5f,
            Thickness * 0.5f);
        // Run 1 starts next to the bridge breach, inside the flooded bridge.
        FaceSpec bridgeDeck = FindFace(faces, "Left_Deck");
        Vector3 bridgeSpawnCell = FacePoint(bridgeDeck,
            4 * Step + Plate * 0.5f,
            1 * Step + Plate * 0.5f,
            Thickness * 0.5f);
        Transform[] spawns = new Transform[3];
        for (int i = 0; i < spawns.Length; i++)
        {
            GameObject spawn = new GameObject("TransitSpawn_" + (i + 1));
            spawn.transform.SetParent(systems.transform, false);
            Vector3 cell = i == 0 ? bridgeSpawnCell : spawnCell;
            spawn.transform.position = cell + new Vector3((i - 1) * 0.6f, 0.1f, 0f);
            spawns[i] = spawn.transform;
        }

        PowerSystem powerSystem = systems.AddComponent<PowerSystem>();
        PowerSystemUI powerUI = systems.AddComponent<PowerSystemUI>();
        powerUI.Player = motor;
        ReactorController reactor = AddPowerController<ReactorController>(
            root, "Devices/ReactorCore", interactableLayer, "ReactorCore");
        CapacitorController capM = AddPowerController<CapacitorController>(
            root, "Devices/Capacitor_M7", interactableLayer);
        CapacitorController capN = AddPowerController<CapacitorController>(
            root, "Devices/Capacitor_N7", interactableLayer);
        PowerDistributionPanel distPanel = AddPowerController<PowerDistributionPanel>(
            root, "Devices/ElectricPanel_L7", interactableLayer, "ElectricPanel_L7");
        ApplianceController oxygen = AddPowerController<ApplianceController>(
            root, "Devices/OxygenGenerator", interactableLayer);
        if (oxygen != null)
            oxygen.Configure("LifeSupport", "OxygenGenerator", "Oxygen Generator", distPanel, powerUI);
        ApplianceController engine = AddPowerController<ApplianceController>(
            root, "Devices/Engine", interactableLayer);
        if (engine != null)
            engine.Configure("Engine", "Engine", "Engine", distPanel, powerUI);
        ApplianceController ballast1 = AddPowerController<ApplianceController>(
            root, "Devices/BallastPump_Q8", interactableLayer);
        if (ballast1 != null)
            ballast1.Configure("Ballast1", "Pump", "Ballast Pump 1", distPanel, powerUI);
        ApplianceController ballast2 = AddPowerController<ApplianceController>(
            root, "Devices/BallastPump_Q5", interactableLayer);
        if (ballast2 != null)
            ballast2.Configure("Ballast2", "Pump", "Ballast Pump 2", distPanel, powerUI);
        ApplianceController roomPumpBridge = AddPowerController<ApplianceController>(
            root, "Devices/Pump_B8", interactableLayer, "Pump_B8");
        if (roomPumpBridge != null)
            roomPumpBridge.Configure("Bridge", "Pump", "Room Pump Bridge", distPanel, powerUI);
        ApplianceController roomPumpEngine = AddPowerController<ApplianceController>(
            root, "Devices/Pump_Z8", interactableLayer);
        if (roomPumpEngine != null)
            roomPumpEngine.Configure("Engine", "Pump", "Room Pump Engine", distPanel, powerUI);
        ApplianceController roomPumpAirlock = AddPowerController<ApplianceController>(
            root, "Devices/Pump_R6", interactableLayer);
        if (roomPumpAirlock != null)
            roomPumpAirlock.Configure("Airlock", "Pump", "Room Pump Airlock", distPanel, powerUI);
        ApplianceController roomPumpStorage = AddPowerController<ApplianceController>(
            root, "Devices/Pump_R9", interactableLayer);
        if (roomPumpStorage != null)
            roomPumpStorage.Configure("Storage", "Pump", "Room Pump Storage", distPanel, powerUI);
        ApplianceController roomPumpLife = AddPowerController<ApplianceController>(
            root, "Devices/Pump_Lower_B8", interactableLayer, "Pump_Lower_B8");
        if (roomPumpLife != null)
            roomPumpLife.Configure("LifeSupport", "Pump", "Room Pump Life Support", distPanel, powerUI);
        ApplianceController roomPumpReactor = AddPowerController<ApplianceController>(
            root, "Devices/Pump_Lower_Z8", interactableLayer);
        if (roomPumpReactor != null)
            roomPumpReactor.Configure("Reactor", "Pump", "Room Pump Reactor", distPanel, powerUI);
        BindPumpSound(ballast1, powerSystem, environment);
        BindPumpSound(ballast2, powerSystem, environment);
        BindPumpSound(roomPumpBridge, powerSystem, environment);
        BindPumpSound(roomPumpEngine, powerSystem, environment);
        BindPumpSound(roomPumpAirlock, powerSystem, environment);
        BindPumpSound(roomPumpStorage, powerSystem, environment);
        BindPumpSound(roomPumpLife, powerSystem, environment);
        BindPumpSound(roomPumpReactor, powerSystem, environment);
        ApplianceController navigation = AddPowerController<ApplianceController>(
            root, "Devices/NavigationTerminal", interactableLayer, "NavigationTerminal");
        if (navigation != null)
        {
            navigation.Configure("Bridge", "NavigationTerminal", "Navigation", distPanel, powerUI);
            navigation.BindPowerSystem(powerSystem);
        }
        string[] roomIds = { "LifeSupport", "Ballast1", "Ballast2", "Reactor",
                             "Bridge", "Storage", "Airlock", "Engine" };
        string[] applianceIds = {
            "OxygenGenerator", "Pump", "WallLight", "Vent",           // LifeSupport
            "Pump", "Pump",
            "Pump", "WallLight", "Vent",                                 // Reactor
            "NavigationTerminal", "Pump", "WallLight", "Vent",          // Bridge
            "Pump", "WallLight", "Vent",                                 // Storage
            "Pump", "WallLight", "Vent",                                 // Airlock
            "Engine", "Pump", "WallLight", "Vent"                        // Engine
        };
        string[] applianceRooms = {
            "LifeSupport", "LifeSupport", "LifeSupport", "LifeSupport",
            "Ballast1", "Ballast2",
            "Reactor", "Reactor", "Reactor",
            "Bridge", "Bridge", "Bridge", "Bridge",
            "Storage", "Storage", "Storage",
            "Airlock", "Airlock", "Airlock",
            "Engine", "Engine", "Engine", "Engine"
        };
        // Recommended (level 1) load totals 400W and full load totals 800W.
        // Engine and ballast pumps add 0-300W / 0-500W to the 100W / 300W
        // base load, so two rods cover recommended gear and four cover full gear.
        // A ballast pump draws roughly three room pumps at the same setting,
        // matching its double flow rate without an extreme power gap.
        float[] roomPumpLoads = { 0f, 6f, 10f, 14f };
        float[] oxygenGeneratorLoads = { 0f, 30f, 90f };
        float[] ventLoads = { 0f, 4f };
        float[] sonarLoads = new float[31];
        for (int i = 0; i < sonarLoads.Length; i++)
            sonarLoads[i] = i == 0 ? 0f : Mathf.RoundToInt(10f + (i - 1) * 62f / 29f);
        float[][] applianceLoadPerLevel = {
            oxygenGeneratorLoads,
            roomPumpLoads,
            new float[] { 0f, 5f },
            ventLoads,
            new float[] { 0f, 20f, 25f, 30f },
            new float[] { 0f, 20f, 25f, 30f },
            roomPumpLoads,
            new float[] { 0f, 5f },
            ventLoads,
            sonarLoads,
            roomPumpLoads,
            new float[] { 0f, 5f },
            ventLoads,
            roomPumpLoads,
            new float[] { 0f, 5f },
            ventLoads,
            roomPumpLoads,
            new float[] { 0f, 5f },
            ventLoads,
            new float[] { 0f, 260f, 350f, 440f },
            roomPumpLoads,
            new float[] { 0f, 5f },
            ventLoads
        };
        int[] applianceDefaults = new int[applianceIds.Length];
        int[] applianceMinLevels = new int[applianceIds.Length];
        applianceMinLevels[4] = -3;
        applianceMinLevels[5] = -3;
        applianceMinLevels[19] = -3;
        const float ballastPumpBaseRate = RoomPumpBinding.BallastFullRatePerSecond;
        float roomPumpBaseRate = RoomPumpBinding.FullRatePerSecond;
        float[] applianceBaseRates = new float[applianceIds.Length];
        for (int i = 0; i < applianceBaseRates.Length; i++)
            if (applianceIds[i] == "Pump")
                applianceBaseRates[i] =
                    (applianceRooms[i] == "Ballast1" || applianceRooms[i] == "Ballast2")
                        ? ballastPumpBaseRate : roomPumpBaseRate;
        if (distPanel != null)
            distPanel.Configure(applianceIds, applianceRooms, applianceLoadPerLevel,
                                applianceDefaults, roomIds, applianceMinLevels, applianceBaseRates);
        powerSystem.Configure(reactor, new[] { capM, capN }, distPanel, powerUI);
        BindJunctionBoxes(junctions, distPanel, powerSystem, environment);

        BindWallLight(root, "Devices/WallLight_Q4", powerSystem, "Airlock");
        BindWallLight(root, "Devices/WallLight_H5", powerSystem, "Bridge");
        BindWallLight(root, "Devices/WallLight_U5", powerSystem, "Engine");
        BindWallLight(root, "Devices/WallLight_Q7", powerSystem, "Storage");
        BindWallLight(root, "Devices/WallLight_Lower_E5", powerSystem, "LifeSupport");
        BindWallLight(root, "Devices/WallLight_Lower_U5", powerSystem, "Reactor");

        SubmarinePropulsion propulsion = systems.AddComponent<SubmarinePropulsion>();
        EngineGearBinding propulsionBinding = systems.AddComponent<EngineGearBinding>();
        propulsionBinding.Configure(propulsion, powerSystem, "Engine", "Engine");
        RoomPumpBinding roomPumpBinding = systems.AddComponent<RoomPumpBinding>();
        // Base scene: every room pump discharges overboard. Ballast routing is
        // optional and is not applied here.
        roomPumpBinding.Configure(powerSystem, environment);
        OxygenPlantBinding oxygenPlant = systems.AddComponent<OxygenPlantBinding>();
        oxygenPlant.Configure(powerSystem, environment);
        if (oxygen != null)
            oxygen.SetEffectSource(oxygenPlant);
        BindVent(root, "Devices/Vent_Q4", interactableLayer, powerSystem, "Airlock", "Vent Airlock");
        BindVent(root, "Devices/Vent_H5", interactableLayer, powerSystem, "Bridge", "Vent Bridge");
        BindVent(root, "Devices/Vent_U5", interactableLayer, powerSystem, "Engine", "Vent Engine");
        BindVent(root, "Devices/Vent_Q7", interactableLayer, powerSystem, "Storage", "Vent Storage");
        BindVent(root, "Devices/Vent_Lower_E5", interactableLayer, powerSystem, "LifeSupport", "Vent Life Support");
        BindVent(root, "Devices/Vent_Lower_U5", interactableLayer, powerSystem, "Reactor", "Vent Reactor");
        BindDeviceSound(root, "Devices/OxygenGenerator", powerSystem,
            "LifeSupport", "OxygenGenerator", "oxygen_plant", true, 0.35f);
        BindDeviceSound(root, "Devices/ReactorCore", powerSystem,
            "", "", "reactor", true, 0.45f);
        BindDeviceSound(root, "Devices/NavigationTerminal", powerSystem,
            "Bridge", "NavigationTerminal", "sonar_device", false, 0.5f);
        if (engine != null)
            engine.SetEffectSource(propulsion);

        RoleBGameController controller = systems.AddComponent<RoleBGameController>();
        controller.Configure(bridge, environment, motor, spawns, powerSystem,
            engine != null ? engine.transform : null,
            navigation != null ? navigation.transform : null);
        controller.ConfigureHazards(StartingHazards());
        arrivalPoint.Controller = controller;

        TransitDirector transitDirector = systems.AddComponent<TransitDirector>();
        transitDirector.ConfigureRoutes(TransitDirector.DefaultRoutes());
        TransitRuntime transitRuntime = systems.AddComponent<TransitRuntime>();
        controller.Transit = transitDirector;
        transitRuntime.Configure(transitDirector, controller, propulsion, environment,
                navigation);
        VoyageEventDirector voyageEvents = systems.AddComponent<VoyageEventDirector>();
        voyageEvents.Configure(controller, environment, transitDirector, powerSystem, propulsion);
        NavigationUI[] navConsoles = Object.FindObjectsByType<NavigationUI>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        NavigationUI navConsole = navConsoles.Length > 0 ? navConsoles[0] : null;
        if (navConsole != null)
        {
            navConsole.SetPropulsion(propulsion);
            navConsole.SetPowerUI(powerUI);
            navConsole.SetTransit(transitDirector);
            navConsole.SetTerminal(navigation);
            navConsole.SetRemoteAppliances(engine, ballast1, ballast2);
        }
        else
            Debug.LogError("NavigationUI not found (including inactive objects): sonar level/radar/remote subpage references will be missing");

        RoleBDebugControls debug = systems.AddComponent<RoleBDebugControls>();
        debug.Controller = controller;
    }

    // Breaches open when each transit starts; later ones come from VoyageEventDirector.
    static TransitHazards[] StartingHazards()
    {
        return new[] {
            new TransitHazards { LeakIds = new[] { "Tube_F5" } },
            new TransitHazards { LeakIds = new[] { "Tube_F5" } },
            new TransitHazards { LeakIds = new[] { "Tube_Lower_F5" } },
            new TransitHazards { LeakIds = new string[0] }
        };
    }

    static List<LeakPoint> CreateWallDevices(List<FaceSpec> faces, Transform root,
                                             int layer, int interactableLayer,
                                             List<JunctionBox> junctions)
    {
        List<LeakPoint> leaks = new List<LeakPoint>();

        float middleNorthZ = HalfDepth - Thickness;
        float sideNorthZ = SideWallZ - Thickness * 0.5f;
        float partitionSouthZ = PartitionZ - Thickness * 0.5f;


        AddJunctionBox(PlaceWallDevice(faces, root, layer,
            "JunctionBox_P4", JunctionBoxFbxPath, JunctionBoxMatPath,
            "Middle_Deck", 6, middleNorthZ),
            "Airlock", interactableLayer, junctions);
        PlaceWallLight(faces, root, interactableLayer,
            "WallLight_Q4", "Middle_Deck", 7, middleNorthZ);
        PlaceWallDevice(faces, root, layer,
            "Vent_Q4", VentFbxPath, VentMatPath,
            "Middle_Deck", 7, middleNorthZ, 1f, 0);
        PlaceTubeVertical(faces, root, layer,
            "Tube_R4", "Middle_Deck", 8, middleNorthZ,
            "Airlock", interactableLayer, leaks);

        PlaceTubeVertical(faces, root, layer,
            "Tube_F5", "Left_Deck", 4, sideNorthZ,
            "Bridge", interactableLayer, leaks);
        AddJunctionBox(PlaceWallDevice(faces, root, layer,
            "JunctionBox_G5", JunctionBoxFbxPath, JunctionBoxMatPath,
            "Left_Deck", 5, sideNorthZ),
            "Bridge", interactableLayer, junctions);
        PlaceWallLight(faces, root, interactableLayer,
            "WallLight_H5", "Left_Deck", 6, sideNorthZ);
        PlaceWallDevice(faces, root, layer,
            "Vent_H5", VentFbxPath, VentMatPath,
            "Left_Deck", 6, sideNorthZ, 1f, 0);

        AddJunctionBox(PlaceWallDevice(faces, root, layer,
            "JunctionBox_T5", JunctionBoxFbxPath, JunctionBoxMatPath,
            "Right_Deck", 1, sideNorthZ),
            "Engine", interactableLayer, junctions);
        PlaceWallLight(faces, root, interactableLayer,
            "WallLight_U5", "Right_Deck", 2, sideNorthZ);
        PlaceWallDevice(faces, root, layer,
            "Vent_U5", VentFbxPath, VentMatPath,
            "Right_Deck", 2, sideNorthZ, 1f, 0);
        PlaceTubeVertical(faces, root, layer,
            "Tube_V5", "Right_Deck", 3, sideNorthZ,
            "Engine", interactableLayer, leaks);

        PlaceWallDevice(faces, root, layer,
            "ElectricPanel_L7", ElectricPanelFbxPath, ElectricPanelMatPath,
            "Middle_Deck", 2, partitionSouthZ);
        PlaceFloorDevice(faces, root, layer,
            "Capacitor_M7", CapacitorFbxPath, CapacitorMatPath,
            "Middle_Deck", 3, 2);
        PlaceFloorDevice(faces, root, layer,
            "Capacitor_N7", CapacitorFbxPath, CapacitorMatPath,
            "Middle_Deck", 4, 2);
        AddJunctionBox(PlaceWallDevice(faces, root, layer,
            "JunctionBox_P7", JunctionBoxFbxPath, JunctionBoxMatPath,
            "Middle_Deck", 6, partitionSouthZ),
            "Storage", interactableLayer, junctions);
        PlaceWallLight(faces, root, interactableLayer,
            "WallLight_Q7", "Middle_Deck", 7, partitionSouthZ);
        PlaceWallDevice(faces, root, layer,
            "Vent_Q7", VentFbxPath, VentMatPath,
            "Middle_Deck", 7, partitionSouthZ, 1f, 0);
        PlaceTubeVertical(faces, root, layer,
            "Tube_R7", "Middle_Deck", 8, partitionSouthZ,
            "Storage", interactableLayer, leaks);

        AddJunctionBox(PlaceWallDevice(faces, root, layer,
            "JunctionBox_Lower_D5", JunctionBoxFbxPath, JunctionBoxMatPath,
            "Left_Floor", 2, sideNorthZ),
            "LifeSupport", interactableLayer, junctions);
        PlaceWallLight(faces, root, interactableLayer,
            "WallLight_Lower_E5", "Left_Floor", 3, sideNorthZ);
        PlaceWallDevice(faces, root, layer,
            "Vent_Lower_E5", VentFbxPath, VentMatPath,
            "Left_Floor", 3, sideNorthZ, 1f, 0);
        PlaceTubeVertical(faces, root, layer,
            "Tube_Lower_F5", "Left_Floor", 4, sideNorthZ,
            "LifeSupport", interactableLayer, leaks);

        AddJunctionBox(PlaceWallDevice(faces, root, layer,
            "JunctionBox_Lower_T5", JunctionBoxFbxPath, JunctionBoxMatPath,
            "Right_Floor", 1, sideNorthZ),
            "Reactor", interactableLayer, junctions);
        PlaceWallLight(faces, root, interactableLayer,
            "WallLight_Lower_U5", "Right_Floor", 2, sideNorthZ);
        PlaceWallDevice(faces, root, layer,
            "Vent_Lower_U5", VentFbxPath, VentMatPath,
            "Right_Floor", 2, sideNorthZ, 1f, 0);
        PlaceTubeVertical(faces, root, layer,
            "Tube_Lower_V5", "Right_Floor", 3, sideNorthZ,
            "Reactor", interactableLayer, leaks);

        return leaks;
    }

    static void PlaceWallLight(List<FaceSpec> faces, Transform root, int layer,
                               string deviceName, string faceName, int i, float wallZ)
    {
        GameObject wallLight = PlaceWallDevice(faces, root, layer,
            deviceName, WallLightFbxPath, WallLightMatPath, faceName, i, wallZ, 0.5f);
        if (wallLight == null)
            return;
        AddWallLightBulb(wallLight);
        // The bulb sits inside the fixture mesh; with hard shadows the fixture
        // would shadow its own light, so the mesh must not cast shadows.
        foreach (Renderer fixtureRenderer in wallLight.GetComponentsInChildren<Renderer>(true))
        {
            fixtureRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        WallLightSwitch lightSwitch = wallLight.AddComponent<WallLightSwitch>();
        lightSwitch.Configure(wallLight.GetComponentInChildren<Light>(true));
    }

    static GameObject PlaceWallDevice(List<FaceSpec> faces, Transform root, int layer,
                                      string deviceName, string fbxPath, string matPath,
                                      string faceName, int i, float wallZ,
                                      float scale = 1f, int heightSteps = 1)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (prefab == null)
        {
            Debug.LogError("Missing equipment model: " + fbxPath);
            return null;
        }
        Material material = LoadDeviceMaterial(matPath);
        if (material == null)
            return null;

        FaceSpec face = FindFace(faces, faceName);
        Vector3 cell = FacePoint(face, i * Step + Plate * 0.5f, 0f, 0f);
        float floorY = faceName.Contains("Deck") ? DeckHeight : 0f;
        Vector3 foot = new Vector3(cell.x, floorY + Step * heightSteps, wallZ);
        return PlaceDeviceModel(prefab, deviceName, material, GetDevicesNode(root),
            foot, 180f, layer, 0f, false, scale);
    }

    static void AddWallLightBulb(GameObject wallLight)
    {
        if (wallLight == null)
            return;
        Bounds bounds = MeasureRenderBounds(wallLight);
        GameObject bulb = new GameObject("WallLightBulb");
        bulb.transform.SetParent(wallLight.transform, false);
        Vector3 center = bounds.center;
        float surfaceZ = bounds.min.z;
        bulb.transform.position = new Vector3(
            center.x, center.y, (surfaceZ + center.z) * 0.5f);
        Light light = bulb.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = RoomLightColor;
        light.range = RoomLightRange;
        light.intensity = RoomLightIntensity;
        light.shadows = LightShadows.Hard;
    }

    static void PlaceFloorDevice(List<FaceSpec> faces, Transform root, int layer,
                                 string deviceName, string fbxPath, string matPath,
                                 string faceName, int i, int j)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (prefab == null)
        {
            Debug.LogError("Missing equipment model: " + fbxPath);
            return;
        }
        Material material = LoadDeviceMaterial(matPath);
        if (material == null)
            return;

        FaceSpec face = FindFace(faces, faceName);
        Vector3 cell = FacePoint(face,
            i * Step + Plate * 0.5f,
            j * Step + Plate * 0.5f,
            Thickness * 0.5f);
        float floorY = faceName.Contains("Deck") ? DeckHeight : 0f;
        PlaceDeviceModel(prefab, deviceName, material, GetDevicesNode(root),
            new Vector3(cell.x, floorY, cell.z), 180f, layer, 0f, true);
    }

    static void PlaceTubeVertical(List<FaceSpec> faces, Transform root, int layer,
                                  string deviceName, string faceName,
                                  int i, float wallZ, string compartmentId,
                                  int interactableLayer, List<LeakPoint> leaks)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TubeFbxPath);
        if (prefab == null)
        {
            Debug.LogError("Missing equipment model: " + TubeFbxPath);
            return;
        }
        Material material = LoadDeviceMaterial(TubeMatPath);
        if (material == null)
            return;

        FaceSpec face = FindFace(faces, faceName);
        Vector3 cell = FacePoint(face, i * Step + Plate * 0.5f, 0f, 0f);
        float floorY = faceName.Contains("Deck") ? DeckHeight : 0f;

        GameObject model = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        model.name = deviceName;
        model.transform.SetParent(GetDevicesNode(root), false);

        ApplyMaterialToAllSlots(model, material);

        model.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        Bounds bounds = MeasureRenderBounds(model);
        Vector3 rootScale = model.transform.localScale;
        rootScale.z *= DeckHeight / bounds.size.y;
        model.transform.localScale = rootScale;

        if (model.GetComponent<MeshRenderer>() == null
            && (!Mathf.Approximately(rootScale.x, 1f)
                || !Mathf.Approximately(rootScale.y, 1f)
                || !Mathf.Approximately(rootScale.z, 1f)))
        {
            foreach (Transform child in model.transform)
                child.localScale = Vector3.Scale(child.localScale, rootScale);
            model.transform.localScale = Vector3.one;
        }

        bounds = MeasureRenderBounds(model);
        Vector3 offset = new Vector3(cell.x - bounds.center.x,
            floorY - bounds.min.y, wallZ - bounds.max.z);
        model.transform.position += offset;

        Bounds local = LocalBounds(model, MeasureRenderBounds(model));
        BoxCollider collider = model.AddComponent<BoxCollider>();
        collider.center = local.center;
        collider.size = local.size;
        SetLayerRecursive(model.transform, layer);

        GameObject brokenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrokenTubeFbxPath);
        if (brokenPrefab == null)
        {
            Debug.LogError("Missing equipment model: " + BrokenTubeFbxPath);
            return;
        }
        Material brokenMaterial = LoadDeviceMaterial(BrokenTubeMatPath);
        if (brokenMaterial == null)
            return;
        GameObject broken = PrefabUtility.InstantiatePrefab(brokenPrefab) as GameObject;
        broken.name = deviceName + "_Broken";
        broken.transform.SetParent(model.transform.parent, false);
        ApplyMaterialToAllSlots(broken, brokenMaterial);

        const float brokenRadialScale = 0.375f;
        Bounds rawBroken = MeasureRenderBounds(broken);
        broken.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        Vector3 brokenScale = broken.transform.localScale;
        if (rawBroken.size.z >= rawBroken.size.x
            && rawBroken.size.z >= rawBroken.size.y)
            broken.transform.localScale = new Vector3(
                brokenScale.x * brokenRadialScale,
                brokenScale.y * brokenRadialScale, brokenScale.z);
        else if (rawBroken.size.x >= rawBroken.size.y)
            broken.transform.localScale = new Vector3(
                brokenScale.x, brokenScale.y * brokenRadialScale,
                brokenScale.z * brokenRadialScale);
        else
            broken.transform.localScale = new Vector3(
                brokenScale.x * brokenRadialScale, brokenScale.y,
                brokenScale.z * brokenRadialScale);

        Bounds tubeCenter = MeasureRenderBounds(model);
        Bounds brokenBounds = MeasureRenderBounds(broken);
        broken.transform.position += tubeCenter.center - brokenBounds.center;

        LeakPoint leakPoint = model.AddComponent<LeakPoint>();
        leakPoint.Configure(deviceName, compartmentId,
            broken.GetComponentsInChildren<Renderer>(true));
        model.AddComponent<LeakSound>();
        leaks.Add(leakPoint);

        SetLayerRecursive(broken.transform, interactableLayer);
        Bounds brokenLocal = LocalBounds(broken, MeasureRenderBounds(broken));
        BoxCollider brokenCollider = broken.AddComponent<BoxCollider>();
        brokenCollider.center = brokenLocal.center;
        brokenCollider.size = brokenLocal.size;
        LeakRepair repair = broken.AddComponent<LeakRepair>();
        repair.SetLeak(leakPoint);
        // Hints stay off in the clean base scene; story tasks enable them later.
        AddInteractableHint(broken, false, deviceName);
    }

    static void ApplyMaterialToAllSlots(GameObject model, Material material)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] slots = new Material[renderer.sharedMaterials.Length];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = material;
            renderer.sharedMaterials = slots;
        }
    }

    static Transform GetDevicesNode(Transform root)
    {
        Transform devices = root.Find("Devices");
        if (devices == null)
        {
            GameObject node = new GameObject("Devices");
            node.transform.SetParent(root, false);
            devices = node.transform;
        }
        return devices;
    }

    static void AddJunctionBox(GameObject model, string roomId, int interactableLayer,
                               List<JunctionBox> junctions)
    {
        if (model == null)
            return;
        JunctionBox box = model.AddComponent<JunctionBox>();
        box.Setup(roomId, Step);
        Bounds bounds = LocalBounds(model, MeasureRenderBounds(model));
        GameObject zone = new GameObject("RepairZone");
        zone.transform.SetParent(model.transform, false);
        BoxCollider zoneCollider = zone.AddComponent<BoxCollider>();
        // Interaction-only collider, made a trigger so it never blocks the player. Sized to the
        // model's own local bounds like every other interactable; padding here would be scaled
        // up by the device prefab's large scale and overshoot badly.
        zoneCollider.isTrigger = true;
        zoneCollider.center = bounds.center;
        zoneCollider.size = bounds.size;
        zone.layer = interactableLayer;
        JunctionBoxRepair repair = zone.AddComponent<JunctionBoxRepair>();
        repair.SetBox(box);
        box.SetSparks(BuildSparkEffect(model.transform, MeasureRenderBounds(model)));
        AddInteractableHint(model);
        junctions.Add(box);
    }

    // Fault sparks for a junction box: short-lived amber points that fall under
    // gravity and fade out. Every module is configured in code; the material is
    // Unity's built-in default particle material, which must be assigned
    // explicitly (edit-mode AddComponent leaves the renderer slot empty, and an
    // empty slot renders nothing).
    static ParticleSystem BuildSparkEffect(Transform parent, Bounds worldBounds)
    {
        GameObject node = new GameObject("Sparks");
        // Particles is excluded from the vision-cone occlusion depth camera,
        // so sparks never write depth that hides the player or the room.
        node.layer = EnsureLayer("Particles");
        // All boxes hang on north-side walls, so the face toward the room is the
        // world min-z face; emit just off that face, outside the box mesh.
        node.transform.position = new Vector3(worldBounds.center.x,
            worldBounds.center.y, worldBounds.min.z + 0.03f);
        node.transform.SetParent(parent, true);
        // The device prefabs carry a large import scale; compensate so the
        // world-space sizes below stay true.
        Vector3 parentScale = parent.lossyScale;
        node.transform.localScale = new Vector3(
            parentScale.x != 0f ? 1f / parentScale.x : 1f,
            parentScale.y != 0f ? 1f / parentScale.y : 1f,
            parentScale.z != 0f ? 1f / parentScale.z : 1f);
        ParticleSystem sparks = node.AddComponent<ParticleSystem>();

        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 0.4f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
        main.startColor = new Color(1f, 0.75f, 0.25f);
        main.gravityModifier = 2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 64;
        // Hierarchy mode multiplies particle size by the FULL hierarchy scale
        // (100 x 0.01 compensation = 1). The default Local mode would use only
        // this node's 0.01 local scale and shrink the sparks to sub-millimetre
        // dots, which is why nothing was visible.
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        // Bursts are emitted from JunctionBox.UpdateSparks; no continuous rate.
        var emission = sparks.emission;
        emission.rateOverTime = 0f;

        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.08f;

        var fade = sparks.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        fade.color = gradient;

        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = LoadSparkMaterial();
        // Sparks must never shade the room or block the player's view.
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return sparks;
    }

    // The spark shader is ours (AbyssalEcho/SparkParticle): the built-in default
    // particle material rendered magenta in this project, and a procedural
    // falloff removes any texture dependency.
    static Material LoadSparkMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(SparkMaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("AbyssalEcho/SparkParticle"));
            AssetDatabase.CreateAsset(material, SparkMaterialPath);
        }
        material.shader = Shader.Find("AbyssalEcho/SparkParticle");
        material.SetFloat("_Brightness", 2.5f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void BindJunctionBoxes(List<JunctionBox> boxes, PowerDistributionPanel panel,
                                  PowerSystem powerSystem,
                                  FloodingEnvironmentController environment)
    {
        if (boxes == null)
            return;
        foreach (JunctionBox box in boxes)
            if (box != null)
                box.Bind(powerSystem, environment);
        if (panel != null)
            panel.BindJunctionBoxes(boxes.ToArray());
    }

    static void BindPumpSound(ApplianceController pump, PowerSystem powerSystem,
                              FloodingEnvironmentController environment)
    {
        if (pump == null)
            return;
        pump.gameObject.AddComponent<PumpSound>().Configure(powerSystem, environment);
    }

    static void BindDeviceSound(Transform root, string path, PowerSystem powerSystem,
                                string compartmentId, string applianceId, string cue,
                                bool spatial, float volumeScale)
    {
        Transform model = root.Find(path);
        if (model == null)
        {
            Debug.LogError("Missing audio equipment model: " + path);
            return;
        }
        DeviceSound sound = model.GetComponent<DeviceSound>();
        if (sound == null)
            sound = model.gameObject.AddComponent<DeviceSound>();
        sound.Configure(powerSystem, compartmentId, applianceId, cue, spatial, volumeScale);
    }

    static void BindWallLight(Transform root, string path,
                              PowerSystem powerSystem, string compartmentId)
    {
        Transform model = root.Find(path);
        if (model == null)
        {
            Debug.LogError("Missing wall light model: " + path);
            return;
        }
        WallLightSwitch lightSwitch = model.GetComponent<WallLightSwitch>();
        if (lightSwitch != null)
            lightSwitch.BindPower(powerSystem, compartmentId);
    }

    static void BindVent(Transform root, string path, int interactableLayer,
                         PowerSystem powerSystem, string compartmentId, string displayName)
    {
        Transform model = root.Find(path);
        if (model == null)
        {
            Debug.LogError("Missing vent model: " + path);
            return;
        }
        SetLayerRecursive(model, interactableLayer);
        VentSwitch vent = model.GetComponent<VentSwitch>();
        if (vent == null)
            vent = model.gameObject.AddComponent<VentSwitch>();
        vent.Configure(powerSystem, compartmentId, displayName);
        DeviceSound sound = model.GetComponent<DeviceSound>();
        if (sound == null)
            sound = model.gameObject.AddComponent<DeviceSound>();
        sound.Configure(powerSystem, compartmentId, "Vent", "vent", true, 0.3f);
    }

    static T AddPowerController<T>(Transform root, string path, int interactableLayer,
        string hintId = "")
        where T : Component
    {
        Transform model = root.Find(path);
        if (model == null)
        {
            Debug.LogError("Missing power equipment model: " + path);
            return null;
        }
        T controller = model.GetComponent<T>();
        if (controller == null)
            controller = model.gameObject.AddComponent<T>();
        SetLayerRecursive(model, interactableLayer);
        AddInteractableHint(model.gameObject, false, hintId);
        return controller;
    }

    // Yellow breathing hint on an interaction point. The pulse itself is part of
    // the VisionCone shader, so this component only writes _HintLevel per
    // renderer; the shared device material stays untouched.
    //
    // Every interaction point carries the component but starts disabled, which
    // is the switch a task system flips later. `on` is only used to preview the
    // effect on a single point. `id` is what the quest graph matches against.
    static void AddInteractableHint(GameObject model, bool on = false, string id = "")
    {
        if (model == null)
            return;
        InteractableHint hint = model.GetComponent<InteractableHint>();
        if (hint == null)
            hint = model.AddComponent<InteractableHint>();
        hint.Hosts = model.GetComponentsInChildren<Renderer>(true);
        hint.TargetId = string.IsNullOrEmpty(id) ? model.name : id;
        hint.enabled = on;
    }

    static GameObject PlaceDeviceModel(GameObject prefab, string deviceName,
                                 Material material, Transform parent,
                                 Vector3 footPosition, float yaw, int layer,
                                 float targetLengthX, bool centerOnZ,
                                 float uniformScale = 1f)
    {
        GameObject model = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        model.name = deviceName;
        model.transform.SetParent(parent, false);
        Bounds rawBounds = MeasureRenderBounds(model);
        model.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            Material[] slots = new Material[renderer.sharedMaterials.Length];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = material;
            renderer.sharedMaterials = slots;
        }

        float scaleFactor = (targetLengthX > 0f
            ? targetLengthX / rawBounds.size.x
            : 1f) * uniformScale;
        model.transform.localScale = model.transform.localScale * scaleFactor;
        Vector3 rootScale = model.transform.localScale;
        if (model.GetComponent<MeshRenderer>() == null
            && !Mathf.Approximately(rootScale.x, 1f))
        {
            foreach (Transform child in model.transform)
                child.localScale = Vector3.Scale(child.localScale, rootScale);
            model.transform.localScale = Vector3.one;
        }

        Bounds bounds = MeasureRenderBounds(model);
        Debug.Log(deviceName + ": raw length (local x) " + rawBounds.size.x.ToString("0.00")
            + "m ×" + scaleFactor.ToString("0.###") + " -> world "
            + bounds.size.x.ToString("0.00") + "(x) × "
            + bounds.size.z.ToString("0.00") + "(z) × "
            + bounds.size.y.ToString("0.00") + "(y), renderers "
            + renderers.Length + ", material " + material.name);

        Vector3 zTarget = centerOnZ
            ? new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)
            : new Vector3(bounds.center.x, bounds.min.y, bounds.max.z);
        Vector3 offset = footPosition - zTarget;
        model.transform.position += offset;

        Bounds local = LocalBounds(model, MeasureRenderBounds(model));
        BoxCollider collider = model.AddComponent<BoxCollider>();
        collider.center = local.center;
        collider.size = local.size;
        SetLayerRecursive(model.transform, layer);
        return model;
    }

    static Bounds MeasureRenderBounds(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static Bounds LocalBounds(GameObject root, Bounds world)
    {
        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;
        Vector3 half = world.size * 0.5f;
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = world.center
                        + new Vector3(x * half.x, y * half.y, z * half.z);
                    Vector3 local = root.transform.InverseTransformPoint(corner);
                    min = Vector3.Min(min, local);
                    max = Vector3.Max(max, local);
                }
        return new Bounds((min + max) * 0.5f, max - min);
    }

    static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
            Directory.CreateDirectory(path);
    }
}
