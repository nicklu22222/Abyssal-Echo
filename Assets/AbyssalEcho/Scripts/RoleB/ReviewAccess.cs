using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AbyssalEcho.RoleB
{
    // Optional release-build shortcuts for a time-bounded review session.
    // They are labelled and isolated from the ordinary Start voyage route.
    public sealed class ReviewAccess : MonoBehaviour
    {
        private RoleBGameController controller;
        private bool showMenu, showPerformance;
        private float sampleSeconds, sampleFps;
        private int frames;
        private GUIStyle text;
        private bool wasPaused;
        private GraphicRaycaster[] blockedRaycasters;
        public static bool IsOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var game = FindFirstObjectByType<RoleBGameController>();
            if (game != null && game.GetComponent<ReviewAccess>() == null)
                game.gameObject.AddComponent<ReviewAccess>();
        }
        public static void Toggle()
        {
            var review = FindFirstObjectByType<ReviewAccess>();
            if (review != null) review.SetVisible(!review.showMenu);
        }
        private void SetVisible(bool visible)
        {
            if (visible == showMenu) return;
            showMenu = visible;
            IsOpen = visible;
            if (visible)
            {
                wasPaused = controller.ReadSnapshot().Paused;
                controller.SetPaused(true);
                // IMGUI does not block uGUI raycasts: prevent clicks reaching menus below.
                var active = new System.Collections.Generic.List<GraphicRaycaster>();
                foreach (var raycaster in FindObjectsByType<GraphicRaycaster>(FindObjectsSortMode.None))
                    if (raycaster.enabled) { active.Add(raycaster); raycaster.enabled = false; }
                blockedRaycasters = active.ToArray();
            }
            else
            {
                if (blockedRaycasters != null)
                    foreach (var raycaster in blockedRaycasters)
                        if (raycaster != null) raycaster.enabled = true;
                blockedRaycasters = null;
                controller.SetPaused(wasPaused);
            }
        }
        private void OnDisable()
        {
            if (showMenu && controller != null) SetVisible(false);
            IsOpen = false;
        }
        private void Awake() { controller = GetComponent<RoleBGameController>(); }
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.f10Key.wasPressedThisFrame) SetVisible(!showMenu);
                if (keyboard.f3Key.wasPressedThisFrame) showPerformance = !showPerformance;
            }
            sampleSeconds += Time.unscaledDeltaTime;
            frames++;
            if (sampleSeconds >= 1f)
            {
                sampleFps = frames / sampleSeconds;
                frames = 0; sampleSeconds = 0;
            }
        }
        private void OnGUI()
        {
            if (controller == null || controller.Simulation == null) return;
            if (text == null) text = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            if (showPerformance)
                GUI.Label(new Rect(12, Screen.height - 32, 300, 30),
                    "FPS (1 s): " + sampleFps.ToString("0.0"), text);
            if (!showMenu) return;
            float x = Mathf.Max(8, (Screen.width - 460) * .5f);
            float y = Mathf.Max(8, (Screen.height - 330) * .5f);
            Color previousColor = GUI.color;
            GUI.color = new Color(.02f, .06f, .07f, 1f);
            GUI.DrawTexture(new Rect(x, y, 460, 330), Texture2D.whiteTexture);
            GUI.color = previousColor;
            GUI.Box(new Rect(x, y, 460, 330), "OPTIONAL REVIEW SHORTCUTS / F10");
            GUI.Label(new Rect(x+18, y+30, 424, 52),
                "For a review session within 10 minutes. Starting a review leg resets the voyage. This is not a normal-play completion.", text);
            for (int run = 1; run <= 3; run++)
                if (GUI.Button(new Rect(x+18, y+88+(run-1)*40, 424, 34), "Review Run " + run))
                { SetVisible(false); controller.StartReviewRun(run); }
            if (GUI.Button(new Rect(x+18, y+208, 424, 34), "Preview final ending (explicit skip)"))
            { SetVisible(false); controller.StartReviewRun(3); controller.ReviewDock(); }
            if (controller.ReadSnapshot().ReviewMode &&
                GUI.Button(new Rect(x+18, y+248, 208, 34), "Skip to docking / result"))
            { SetVisible(false); controller.SetPaused(false); controller.ReviewDock(); }
            if (GUI.Button(new Rect(x+234, y+248, 208, 34), "Close / continue")) SetVisible(false);
            GUI.Label(new Rect(x+18, y+290, 424, 28), "F3 toggles measured FPS. Normal play is unchanged.", text);
        }
    }
}
