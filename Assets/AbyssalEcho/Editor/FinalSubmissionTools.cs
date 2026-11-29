using System;
using System.IO;
using System.Linq;
using AbyssalEcho.Environment;
using AbyssalEcho.RoleB;
using AbyssalEcho.RoleC;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AbyssalEcho.Editor
{
    public static class FinalSubmissionTools
    {
        public const string ScenePath = "Assets/StartScene.unity";
        public const string GameScenePath = "Assets/GameScene.unity";
        public const string EffectFolder = "Assets/AbyssalEcho/Resources/Effects";
        public const string EffectPath = EffectFolder + "/WaterLeakSpray.prefab";

        [MenuItem("Abyssal Echo/Release/Generate Leak Particle Prefab")]
        public static void GenerateLeakParticles()
        {
            Directory.CreateDirectory(EffectFolder);
            AssetDatabase.Refresh();
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/AbyssalEcho/Shaders/LeakSpray.shader");
            Require(shader != null, "Particle shader exists");
            string materialPath = EffectFolder + "/M_WaterLeakSpray.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.shader = shader;
            material.SetColor("_Tint", new Color(.35f, .85f, 1f, .8f));
            var host = new GameObject("WaterLeakSpray");
            try
            {
                var ps = host.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.duration = 1f; main.loop = true; main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .65f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.4f);
                main.startSize = new ParticleSystem.MinMaxCurve(.04f, .09f);
                main.startColor = Color.white;
                main.gravityModifier = .45f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 64;
                var emission = ps.emission; emission.rateOverTime = 32f;
                var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 12f; shape.radius = .025f;
                var size = ps.sizeOverLifetime; size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f,
                    new AnimationCurve(new Keyframe(0,.6f), new Keyframe(.25f,1), new Keyframe(1,0)));
                var color = ps.colorOverLifetime; color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
                    new[] { new GradientAlphaKey(.85f,0), new GradientAlphaKey(.65f,.65f), new GradientAlphaKey(0,1) });
                color.color = gradient;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 1.4f; renderer.velocityScale = .05f;
                PrefabUtility.SaveAsPrefabAsset(host, EffectPath);
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssets();
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [MenuItem("Abyssal Echo/Release/Validate Committed StartScene")]
        public static void Validate()
        {
            Require(File.Exists(ScenePath), "StartScene exists");
            Require(EditorBuildSettings.scenes.Length > 0 && EditorBuildSettings.scenes[0].enabled &&
                EditorBuildSettings.scenes[0].path == ScenePath, "StartScene is the first enabled build scene");
            long bytes = Directory.GetFiles("Assets", "*", SearchOption.AllDirectories).Sum(p => new FileInfo(p).Length);
            Require(bytes <= 250000000L, "Assets size <= 250 MB (" + bytes + " bytes)");
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            var game = UnityEngine.Object.FindFirstObjectByType<RoleBGameController>();
            Require(game != null, "Authoritative voyage controller exists");
            Require(UnityEngine.Object.FindFirstObjectByType<PlayerMotor>() != null, "Player motor exists");
            Require(Camera.main != null, "MainCamera exists");
            Require(UnityEngine.Object.FindFirstObjectByType<Transit.TransitDirector>() != null, "Three-run director exists");
            var leaks = UnityEngine.Object.FindObjectsByType<LeakPoint>(FindObjectsSortMode.None);
            Require(leaks.Length >= 6, "At least six interactive leak locations");
            foreach (var point in leaks)
            {
                Require(!string.IsNullOrWhiteSpace(point.LeakId), "Leak has a stable ID");
                Require(point.VisualPosition.sqrMagnitude > .001f, "Leak visual position resolves: " + point.LeakId);
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/AbyssalEcho/Environment/Materials/M_WaterSurface.mat");
            Require(material != null && material.shader.name == "AbyssalEcho/WaterSurfaceVisionCone", "Integrated water shader is assigned");
            Require(material.FindPass("FORWARD_BASE") >= 0 && material.FindPass("FORWARD_ADD") >= 0, "Water base/add passes exist");
            Require(AssetDatabase.LoadAssetAtPath<Shader>("Assets/AbyssalEcho/Shaders/VisionCone.shader") != null, "Vision shader exists");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EffectPath);
            Require(prefab != null && prefab.GetComponent<ParticleSystem>() != null, "Custom particle prefab exists");
            RunSimulationChecks();
            RunInteractionChecks();
            ValidateGuidance();
            Debug.Log("FINAL_VALIDATION_SUCCESS AssetsBytes=" + bytes + " Leaks=" + leaks.Length);
        }

        public static void PrepareAndValidate()
        {
            GenerateLeakParticles();
            Validate();
        }

        // Public command-line entry, deliberately uses the committed gameplay scene,
        // never HullBuilder or a generated demonstration scene.
        public static void BuildWebGL()
        {
            PrepareAndValidate();
            Directory.CreateDirectory("Builds/FinalWebGL");
            var compression = PlayerSettings.WebGL.compressionFormat;
            var fallback = PlayerSettings.WebGL.decompressionFallback;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = new[] { ScenePath, GameScenePath }, locationPathName = "Builds/FinalWebGL",
                    target = BuildTarget.WebGL, options = BuildOptions.None });
                Require(report.summary.result == BuildResult.Succeeded, "Release WebGL build succeeds");
                Debug.Log("FINAL_WEBGL_BUILD_SUCCESS bytes=" + report.summary.totalSize);
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
            }
        }

        public static void ValidateGuidance()
        {
            Require(!Events.GameplayGuidance.ReactorReady(1, 20) &&
                !Events.GameplayGuidance.ReactorReady(2, 0) &&
                Events.GameplayGuidance.ReactorReady(2, 1), "Reactor tutorial requires rods and gear");
            Require(!Events.GameplayGuidance.HasDocked(new VoyageSnapshot { Mode = VoyageMode.Transit }) &&
                Events.GameplayGuidance.HasDocked(new VoyageSnapshot { Mode = VoyageMode.Docked }),
                "Entering the target zone is not docking");
            int count = 0;
            foreach (var node in Events.QuestScript.DefaultNodes())
                foreach (var part in node.Parts)
                {
                    if (part.Kind != Events.QuestPartKind.Task) continue;
                    string text = Events.GameplayGuidance.ForTask(part, false, "Test station");
                    Require(text.Contains("CURRENT OBJECTIVE:") && !text.Contains("Approach the highlighted equipment"),
                        "Task has specific instructions: " + part.Id);
                    if (part.Id.EndsWith(".dock.arrive"))
                    {
                        Require(part.Check == Events.QuestCheck.Docked, "Dock task requires actual docking");
                        Require(Events.GameplayGuidance.ForTask(part, true, "Test station").Contains("not docked yet"),
                            "Docking instructions change inside target zone");
                    }
                    count++;
                }
            Require(count > 20, "All story transits have guidance coverage");
            Debug.Log("GAMEPLAY_GUIDANCE_VALIDATION_SUCCESS tasks=" + count);
        }

        private static void RunSimulationChecks()
        {
            var sim = new RoleBSimulation(new RoleBSettings());
            Require(sim.ReadSnapshot().Mode == VoyageMode.Menu, "Starts at menu");
            sim.StartVoyage(VoyageGameMode.Story);
            sim.SetEnvironment(1, .2f, 100);
            Require(!sim.ArriveAtStation(1), "Unsealed leak blocks docking");
            sim.SetEnvironment(0, .2f, 100);
            Require(sim.ArriveAtStation(1) && sim.DepartStation(), "Run 1 docks and departs to Run 2");
            Require(sim.ReadSnapshot().Run == 2, "Run 2 selected");
            sim.SetEnvironment(0, 0, 100);
            Require(sim.ArriveAtStation(2) && sim.DepartStation(), "Run 2 docks and departs to Run 3");
            sim.SetEnvironment(0, 0, 100);
            Require(sim.ArriveAtStation(3) && sim.DepartStation(), "Run 3 docks and departs to Run 4");
            sim.SetEnvironment(0, 0, 100);
            Require(sim.ArriveAtStation(4) && sim.ReadSnapshot().CargoDelivered, "Run 4 delivers cargo");
            sim.StartReviewRun(3);
            Require(sim.ReadSnapshot().Run == 3 && sim.ReadSnapshot().ReviewMode, "Review shortcut is explicitly marked");
            sim.DamageHull(1);
            Require(sim.ReadSnapshot().Mode == VoyageMode.Failed, "Failure is reported");
            sim.ReturnToMenu(); sim.StartVoyage(VoyageGameMode.Story);
            Require(!sim.ReadSnapshot().ReviewMode, "Normal voyage clears review mode");
            sim.SetEnvironment(0, 0, 100);
            sim.SetPaused(true); var before = sim.ReadSnapshot(); sim.Tick(10, 10);
            Require(sim.ReadSnapshot().ElapsedSeconds == before.ElapsedSeconds, "Pause freezes simulation");
            sim.SetPaused(false); sim.SetRepair(true, .5f); sim.CancelRepair();
            Require(!sim.ReadSnapshot().IsRepairing, "Repair state cancels");
            var wallet = new SupplyAccount { Docked = false, Scrap = 40, Hull01 = .5f };
            Require(!RoleCShop.TryPurchase(wallet, SupplyItem.HullPatch, new ShopBalance(), out _), "Shop rejects purchases in transit");
            wallet.Docked = true;
            Require(RoleCShop.TryPurchase(wallet, SupplyItem.HullPatch, new ShopBalance(), out _) && wallet.Hull01 > .5f,
                "Docked purchase restores hull");
        }

        private static void RunInteractionChecks()
        {
            // Isolated physics checks do not edit the committed scene or pretend
            // to be participant retests. Use a distant origin to avoid its hull.
            var original = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var temporary = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(temporary);
            try
            {
                Vector3 origin = new Vector3(1000, 1000, 1000);
                var player = new GameObject("InteractionCheckPlayer");
                player.transform.position = origin;
                var interactor = player.AddComponent<PlayerInteractor>();
                var battery = player.AddComponent<PlayerBattery>();
                battery.SetCharge(200f);
                // Awake supplies the same layer masks used by normal runtime.
                interactor.SendMessage("Awake");
                var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
                target.layer = LayerMask.NameToLayer("Interactable");
                target.transform.position = origin + Vector3.forward * 1.5f;
                var leak = target.AddComponent<LeakPoint>();
                leak.Configure("check", "check", Array.Empty<Renderer>());
                leak.SetOpen(true);
                var repair = target.AddComponent<LeakRepair>();
                repair.SetLeak(leak);
                Physics.SyncTransforms();
                var ray = new Ray(origin, Vector3.forward);
                Require(ReferenceEquals(interactor.InspectTarget(ray, origin, Vector3.forward, out string text), repair) &&
                    text.Contains("[LMB]"), "Nearby visible leak is actionable");
                target.transform.position = origin + Vector3.forward * 3f;
                Physics.SyncTransforms();
                Require(interactor.InspectTarget(ray, origin, Vector3.forward, out text) == null &&
                    text.Contains("Move closer"), "Distant visible leak gives range feedback, not interaction");
                target.transform.position = origin + Vector3.forward * 7f;
                Physics.SyncTransforms();
                Require(interactor.InspectTarget(ray, origin, Vector3.forward, out text) == null &&
                    string.IsNullOrEmpty(text), "Beyond preview radius does not identify target");
                target.transform.position = origin + Vector3.forward * 1.5f;
                Physics.SyncTransforms();
                Require(interactor.InspectTarget(ray, origin, Vector3.back, out text) == null &&
                    string.IsNullOrEmpty(text), "Target behind diver does not gain a label");
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.layer = LayerMask.NameToLayer("Hull");
                wall.transform.position = origin + Vector3.forward * .65f;
                wall.transform.localScale = new Vector3(1, 1, .1f);
                Physics.SyncTransforms();
                Require(interactor.InspectTarget(ray, origin, Vector3.forward, out text) == null &&
                    string.IsNullOrEmpty(text), "Hull occlusion prevents identifying target");
                UnityEngine.Object.DestroyImmediate(wall);
                Physics.SyncTransforms();
                battery.SetCharge(0f);
                Require(interactor.InspectTarget(ray, origin, Vector3.forward, out text) == null &&
                    text.Contains("Battery empty"), "Empty battery explains unavailable welding");
                battery.SetCharge(200f);
                Require(ReferenceEquals(interactor.InspectTarget(ray, origin, Vector3.forward, out text), repair),
                    "Recharging restores interaction availability");
                leak.SetOpen(false);
                Require(interactor.InspectTarget(ray, origin, Vector3.forward, out text) == null,
                    "Sealed pipe cannot start a repair");
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(temporary, true);
            }
        }

        private static void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException("FINAL_VALIDATION_FAILED: " + description);
            Debug.Log("FINAL_CHECK_PASS: " + description);
        }
    }
}
