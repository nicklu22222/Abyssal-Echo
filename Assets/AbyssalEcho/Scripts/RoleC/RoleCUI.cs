using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AbyssalEcho.RoleC
{
    // A single independent prefab. It builds its own Canvas, never a gameplay scene.
    public class RoleCUI : MonoBehaviour
    {
        public MonoBehaviour BackendComponent;
        public Font DisplayFont;
        private ShopBalance balance = new ShopBalance();
        public bool CompactTelemetry = false; // GDD default: resources live in the command console.
        public VoyageSnapshot Snapshot { get; private set; }
        public bool BlocksPlayerInput { get; private set; }
        private enum Page { None, Pause, Settings, Help, Credits }
        private Page page, settingsReturn;
        private IRoleCBackend backend;
        private RoleCAudio audioFeedback;
        private Camera sceneCamera;
        private int sceneCameraMask;
        private CameraClearFlags sceneCameraClearFlags;
        private Color sceneCameraBackground;
        private bool sceneHidden;
        private Image blockerImage;
        private Font font;
        private Transform canvas;
        private GameObject menu, hud, pause, settings, help, credits, shop, result, blocker;
        private GameObject repairGroup, telemetry;
        private Text route, prompt, warning, hull, room, oxygen, repairText;
        private Text battery;
        private Text shopReadout, resultTitle, resultBody, notice;
        private Text radio, console;
        private GameObject consoleBox;
        private ScrollRect consoleScroll;
        private float storyScrollHeld;
        private float lastStoryScrollDirection;
        private Scrollbar consoleScrollbar;
        private string lastConsole = "";
        private Text checklist;
        private string lastChecklist = "";
        private Image repairFill;
        private Button buyHull, buyRod, buyKit, loadMenu, loadResult;
        private Text telemetryReadout;
        private Text hullOffer, rodOffer, kitOffer;
        private bool hasMode;
        private VoyageMode lastMode;
        private float noticeUntil;
        private string prototypePrompt = "";
        public void SetPrototypePrompt(string words) { prototypePrompt = words ?? ""; }
        private static readonly Color Teal = new Color(.035f, .11f, .13f, .97f);
        private static readonly Color Ink = new Color(.06f, .19f, .21f, 1f);
        private static readonly Color Amber = new Color(1f, .76f, .36f, 1f);
        private static readonly Color Pale = new Color(.77f, .92f, .88f, 1f);
        private static readonly Color Red = new Color(1f, .43f, .36f, 1f);

        private void Awake()
        {
            backend = BackendComponent as IRoleCBackend;
            sceneCamera = Camera.main;
            if (sceneCamera != null)
            {
                sceneCameraMask = sceneCamera.cullingMask;
                sceneCameraClearFlags = sceneCamera.clearFlags;
                sceneCameraBackground = sceneCamera.backgroundColor;
            }
            if (backend != null) balance = backend.ReadShopBalance() ?? new ShopBalance();
            font = DisplayFont != null ? DisplayFont : Resources.Load<Font>("Inter-Regular");
            audioFeedback = GetComponent<RoleCAudio>();
            if (audioFeedback == null) audioFeedback = gameObject.AddComponent<RoleCAudio>();
            audioFeedback.EnsureInitialised();
            Build();
            if (backend == null) Announce("Assign an IRoleCBackend component in the Inspector.", false);
            Refresh();
        }
        private void Start() { Refresh(); }
        private void Update()
        {
            if (RoleB.ReviewAccess.IsOpen) return;
            bool pausePressed = false;
            float storyScrollDirection = 0f;
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            pausePressed = keyboard != null && (keyboard.pKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame);
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.isPressed) storyScrollDirection += 1f;
                if (keyboard.downArrowKey.isPressed) storyScrollDirection -= 1f;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            pausePressed = Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape);
            if (Input.GetKey(KeyCode.UpArrow)) storyScrollDirection += 1f;
            if (Input.GetKey(KeyCode.DownArrow)) storyScrollDirection -= 1f;
#endif
            if (pausePressed && Snapshot != null && Snapshot.Mode == VoyageMode.Transit)
            {
                if (page == Page.None) Open(Page.Pause);
                else if (page == Page.Settings) Open(settingsReturn);
                else Open(Page.None);
            }
            if (consoleScroll != null && consoleBox.activeSelf && storyScrollDirection != 0f)
            {
                // Holding an arrow ramps the scroll speed from a precise nudge
                // to a fast review speed; releasing or reversing resets the ramp.
                if (storyScrollDirection != lastStoryScrollDirection) storyScrollHeld = 0f;
                lastStoryScrollDirection = storyScrollDirection;
                storyScrollHeld += Time.unscaledDeltaTime;
                float speed = Mathf.Lerp(0.65f, 3.0f, Mathf.Clamp01(storyScrollHeld / 1.5f));
                consoleScroll.verticalNormalizedPosition = Mathf.Clamp01(
                    consoleScroll.verticalNormalizedPosition + storyScrollDirection * Time.unscaledDeltaTime * speed);
            }
            else
            {
                storyScrollHeld = 0f;
                lastStoryScrollDirection = 0f;
            }
            Refresh();
        }
        private GameObject Box(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false); var rt = (RectTransform)obj.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(width, height);
            var img = obj.GetComponent<Image>(); img.color = color; img.raycastTarget = false; return obj;
        }
        private Text Label(Transform parent, string words, float x, float y, float w, float h, int size = 22, Color? color = null)
        {
            var obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false); var rt = (RectTransform)obj.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
            Text t = obj.GetComponent<Text>(); t.font = font; t.text = words; t.fontSize = size;
            t.color = color ?? Pale; t.raycastTarget = false; t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }
        private Button ActionButton(Transform parent, string words, float x, float y, float w, Action action, bool fullscreen = false)
        {
            var obj = Box(words, parent, x, y, w, 44, Ink); obj.GetComponent<Image>().raycastTarget = true;
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = obj.GetComponent<Image>();
            ColorBlock colors = button.colors; colors.highlightedColor = new Color(.7f, .85f, .8f);
            colors.pressedColor = new Color(.45f, .65f, .6f); colors.disabledColor = new Color(.4f, .4f, .4f);
            button.colors = colors;
            var label = Label(obj.transform, words, 10, 0, w - 20, 44, 20, Amber);
            label.alignment = TextAnchor.MiddleCenter;
            button.onClick.AddListener(() => { audioFeedback.UnlockFromUserGesture(); action?.Invoke(); });
            // Browsers grant fullscreen only inside a user gesture, and Unity WebGL applies the
            // request on the next mouse event: ask on press so the release can grant it.
            if (fullscreen)
            {
                var trigger = obj.AddComponent<EventTrigger>();
                var press = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                press.callback.AddListener(_ => Screen.fullScreen = !Screen.fullScreen);
                trigger.triggers.Add(press);
            }
            return button;
        }
        private Slider Range(Transform parent, float x, float y, float w, float max, bool whole, float initial)
        {
            var track = Box("Slider", parent, x, y, w, 26, Ink);
            track.GetComponent<Image>().raycastTarget = true;
            var slider = track.AddComponent<Slider>(); slider.minValue = 0; slider.maxValue = max;
            slider.wholeNumbers = whole;
            var handle = Box("Handle", track.transform, 0, 0, 18, 26, Amber);
            handle.GetComponent<Image>().raycastTarget = true;
            slider.handleRect = (RectTransform)handle.transform; slider.targetGraphic = handle.GetComponent<Image>();
            slider.SetValueWithoutNotify(initial); return slider;
        }
        private GameObject Panel(string name, string title)
        {
            var p = Box(name, canvas, 320, 106, 640, 528, Teal);
            p.GetComponent<Image>().raycastTarget = true;
            Box("Rule", p.transform, 24, 76, 592, 2, Amber);
            Label(p.transform, title, 24, 18, 592, 50, 30, Amber); return p;
        }
        private void Build()
        {
            var root = new GameObject("RoleC Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false); canvas = root.transform;
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // Keep the reference layout centred on tall/wide displays and in fullscreen.
            var layout = new GameObject("1280x720 Layout", typeof(RectTransform)); layout.transform.SetParent(canvas, false);
            var layoutRect = (RectTransform)layout.transform;
            layoutRect.anchorMin = layoutRect.anchorMax = layoutRect.pivot = new Vector2(.5f, .5f);
            layoutRect.sizeDelta = new Vector2(1280, 720); canvas = layout.transform;
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("RoleC EventSystem", typeof(EventSystem)); events.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
                events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                events.AddComponent<StandaloneInputModule>();
#endif
            }
            hud = Box("Minimal HUD", canvas, 0, 0, 1280, 720, Color.clear);
            route = Label(hud.transform, "", 26, 16, 820, 36, 24, Amber);
            var guidance = Box("Current objective", hud.transform, 16, 54, 784, 120, new Color(.025f, .075f, .085f, .88f));
            checklist = Label(guidance.transform, "", 12, 8, 760, 104, 18, Pale);
            checklist.alignment = TextAnchor.UpperLeft;
            checklist.horizontalOverflow = HorizontalWrapMode.Wrap;
            checklist.verticalOverflow = VerticalWrapMode.Truncate;
            warning = Label(hud.transform, "", 260, 180, 760, 54, 22, Red); warning.alignment = TextAnchor.MiddleCenter;
            prompt = Label(hud.transform, "", 210, 618, 860, 42, 24, Amber); prompt.alignment = TextAnchor.MiddleCenter;
            telemetry = Box("Optional telemetry", hud.transform, 26, 244, 214, 80, Teal);
            Label(telemetry.transform, "Telemetry", 12, 0, 190, 32, 18, Amber);
            telemetryReadout = Label(telemetry.transform, "", 12, 32, 190, 44, 18);
            hull = Label(hud.transform, "", 820, 16, 434, 30, 20, Amber);
            room = Label(hud.transform, "", 820, 46, 434, 26, 20, Amber);
            room.horizontalOverflow = HorizontalWrapMode.Overflow;
            oxygen = Label(hud.transform, "", 820, 76, 434, 30, 20, Amber);
            battery = Label(hud.transform, "", 820, 106, 434, 30, 20, Amber);
            // Newest line sits at the bottom; older lines scroll out of the masked top edge.
            // Own canvas below the power (90) and navigation (100) panels, so an open panel
            // covers the console instead of the console hiding the panel's buttons.
            var echoRoot = new GameObject("ECHO Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            echoRoot.transform.SetParent(transform, false);
            var echoCanvas = echoRoot.GetComponent<Canvas>();
            echoCanvas.renderMode = RenderMode.ScreenSpaceOverlay; echoCanvas.sortingOrder = 75;
            var echoScaler = echoRoot.GetComponent<CanvasScaler>(); echoScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            echoScaler.referenceResolution = new Vector2(1280, 720); echoScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var echoLayout = new GameObject("1280x720 Layout", typeof(RectTransform)); echoLayout.transform.SetParent(echoRoot.transform, false);
            var echoRect = (RectTransform)echoLayout.transform;
            echoRect.anchorMin = echoRect.anchorMax = echoRect.pivot = new Vector2(.5f, .5f); echoRect.sizeDelta = new Vector2(1280, 720);
            consoleBox = Box("ECHO console", echoLayout.transform, 26, 500, 520, 108, new Color(.035f, .11f, .13f, .78f));
            consoleBox.GetComponent<Image>().raycastTarget = true;
            consoleBox.AddComponent<RectMask2D>();
            console = Label(consoleBox.transform, "", 12, 4, 464, 100, 16, Amber);
            console.alignment = TextAnchor.UpperLeft;
            console.verticalOverflow = VerticalWrapMode.Overflow;
            var consoleFit = console.gameObject.AddComponent<ContentSizeFitter>();
            consoleFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            consoleScroll = consoleBox.AddComponent<ScrollRect>();
            consoleScroll.content = console.rectTransform;
            consoleScroll.viewport = consoleBox.GetComponent<RectTransform>();
            consoleScroll.horizontal = false;
            consoleScroll.movementType = ScrollRect.MovementType.Clamped;
            consoleScroll.scrollSensitivity = 24f;
            GameObject scrollTrack = Box("Story scrollbar", consoleBox.transform, 492, 4, 16, 100, Ink);
            scrollTrack.GetComponent<Image>().raycastTarget = true;
            consoleScrollbar = scrollTrack.AddComponent<Scrollbar>();
            GameObject scrollHandle = Box("Handle", scrollTrack.transform, 0, 0, 16, 24, Amber);
            scrollHandle.GetComponent<Image>().raycastTarget = true;
            consoleScrollbar.handleRect = scrollHandle.GetComponent<RectTransform>();
            consoleScrollbar.targetGraphic = scrollHandle.GetComponent<Image>();
            consoleScrollbar.direction = Scrollbar.Direction.BottomToTop;
            consoleScroll.verticalScrollbar = consoleScrollbar;
            consoleScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            repairGroup = Box("Repair progress", hud.transform, 390, 548, 500, 58, Teal);
            repairText = Label(repairGroup.transform, "", 14, 0, 472, 30, 20, Amber);
            Box("Repair track", repairGroup.transform, 14, 36, 472, 10, Ink);
            repairFill = Box("Repair fill", repairGroup.transform, 14, 36, 472, 10, Amber).GetComponent<Image>();

            // Full-screen stretch blocker: HUD buttons cannot be clicked behind a modal.
            blocker = Box("Modal blocker", root.transform, 0, 0, 1280, 720, new Color(0, 0, 0, .62f));
            blockerImage = blocker.GetComponent<Image>();
            var br = (RectTransform)blocker.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one;
            br.offsetMin = br.offsetMax = Vector2.zero; blocker.GetComponent<Image>().raycastTarget = true;
            blocker.transform.SetAsFirstSibling(); // Will move directly before layout's modal panels below.
            // Blocker must sit after HUD but before modal panels, in the same layout hierarchy.
            blocker.transform.SetParent(canvas, false);
            br.anchorMin = new Vector2(-2, -2); br.anchorMax = new Vector2(3, 3); br.offsetMin = br.offsetMax = Vector2.zero;
            blocker.transform.SetAsLastSibling();
            menu = Panel("Main menu", "ABYSSAL ECHO");
            Label(menu.transform, "Story: deliver the Nereid core. Endless: sail, salvage, resupply.", 24, 96, 592, 66, 24);
            Label(menu.transform, "WASD: move   Click: interact / repair / consoles\nF: flashlight   P / Esc: pause", 24, 178, 592, 74, 21);
            ActionButton(menu.transform, "Story mode", 24, 280, 285, () => { backend?.NewGame(VoyageGameMode.Story); Open(Page.None); });
            ActionButton(menu.transform, "Endless mode", 331, 280, 285, () => { backend?.NewGame(VoyageGameMode.Endless); Open(Page.None); });
            // Both modes share the single station save slot.
            loadMenu = ActionButton(menu.transform, "Load save", 24, 334, 285, () => { backend?.LoadSave(); Open(Page.None); });
            ActionButton(menu.transform, "Controls", 331, 334, 285, () => Open(Page.Help));
            ActionButton(menu.transform, "Settings", 24, 388, 285, () => OpenSettings());
            ActionButton(menu.transform, "Fullscreen", 331, 388, 285, null, true);
            ActionButton(menu.transform, "Credits", 24, 442, 592, () => Open(Page.Credits));
            pause = Panel("Pause", "VOYAGE PAUSED");
            ActionButton(pause.transform, "Resume", 24, 116, 592, () => Open(Page.None));
            ActionButton(pause.transform, "Controls", 24, 174, 592, () => Open(Page.Help));
            ActionButton(pause.transform, "Settings", 24, 232, 592, () => OpenSettings());
            ActionButton(pause.transform, "Fullscreen", 24, 290, 592, null, true);
            ActionButton(pause.transform, "Return to menu", 24, 348, 592, () => { backend?.ReturnToMenu(); Open(Page.None); });
            Label(pause.transform, "P also pauses in fullscreen. Esc may be used by the browser.", 24, 424, 592, 58, 20);
            BuildSettings(); BuildHelp(); BuildCredits(); BuildShop();
            result = Panel("Outcome", "TRANSIT REPORT");
            resultTitle = Label(result.transform, "", 24, 94, 592, 58, 32, Amber);
            resultBody = Label(result.transform, "", 24, 164, 592, 202, 23);
            loadResult = ActionButton(result.transform, "Load save", 24, 384, 285, () => { backend?.LoadSave(); Open(Page.None); });
            ActionButton(result.transform, "New game", 331, 384, 285, () => { backend?.NewGame(Snapshot.GameMode); Open(Page.None); });
            ActionButton(result.transform, "Return to menu", 24, 438, 592, () => { backend?.ReturnToMenu(); Open(Page.None); });
            notice = Label(canvas, "", 220, 6, 840, 48, 22, Amber); notice.alignment = TextAnchor.MiddleCenter;
        }
        private void BuildSettings()
        {
            settings = Panel("Settings", "AUDIO SETTINGS");
            string[] labels = { "Master volume", "Sound effects", "Ambience" };
            float[] values = { audioFeedback.Master, audioFeedback.Effects, audioFeedback.Ambience };
            for (int i = 0; i < 3; i++)
            {
                int index = i; Label(settings.transform, labels[i], 24, 108 + i * 94, 260, 32, 23);
                var slider = Range(settings.transform, 24, 150 + i * 94, 592, 1f, false, values[i]);
                slider.onValueChanged.AddListener(value => {
                    if (index == 0) audioFeedback.SetMaster(value);
                    else if (index == 1) audioFeedback.SetEffects(value);
                    else audioFeedback.SetAmbience(value);
                });
            }
            ActionButton(settings.transform, "Sound test", 24, 402, 285, () => audioFeedback.Play("sonar"));
            ActionButton(settings.transform, "Back", 331, 402, 285, () => { audioFeedback.SaveVolumes(); Open(settingsReturn); });
            Label(settings.transform, "Drag left to mute a category. Settings persist on this browser.", 24, 466, 592, 44, 18);
        }
        private void BuildHelp()
        {
            help = Panel("Controls", "CONTROLS & OBJECTIVE");
            Label(help.transform, "W A S D    Move on the current deck\nClick           Interact / climb a ladder / start repair\nRMB / Esc   Cancel repair (keeps half progress)\nMouse       Choose power routing and supplies\nR                Repair hull (instant, uses a repair kit)\nF                Flashlight   F3: performance   F10: review\nUp / Down    Scroll ECHO story log\nP / Esc       Pause (use P in fullscreen)", 24, 96, 592, 258, 22);
            Label(help.transform, "Seal leaks, balance power and reach each station. Resupply while docked. Submarine integrity or oxygen at zero ends the transit; load the station save or start a new game.", 24, 372, 592, 100, 21);
            ActionButton(help.transform, "Back", 24, 482, 592, () => Open(Snapshot != null && Snapshot.Mode == VoyageMode.Transit ? Page.Pause : Page.None));
        }
        private void BuildCredits()
        {
            credits = Panel("Credits", "CREDITS");
            Label(credits.transform,
                "MODELS\nAll .fbx models (equipment, props, diver) — generated with Tencent Hunyuan 3D\nSubmarine hull and compartment layout — procedurally generated in code\n\nAUDIO\nSound effects and ambience — Pixabay (pixabay.com), Pixabay Content License\n\nFONT\nInter — Rasmus Andersson, SIL Open Font License\n\nBuilt with Unity 6.",
                24, 96, 592, 340, 20);
            ActionButton(credits.transform, "Back", 24, 482, 592, () => Open(Page.None));
        }
        private void BuildShop()
        {
            shop = Panel("Trade", "DOCKED / RESUPPLY TERMINAL");
            shopReadout = Label(shop.transform, "", 24, 92, 592, 56, 21);
            var viewport = Box("Radio log / scroll", shop.transform, 24, 150, 592, 86, Ink);
            viewport.GetComponent<Image>().raycastTarget = true; viewport.AddComponent<RectMask2D>();
            radio = Label(viewport.transform, "", 10, 0, 572, 86, 18);
            radio.alignment = TextAnchor.UpperLeft;
            radio.rectTransform.anchorMax = new Vector2(1, 1);
            radio.rectTransform.sizeDelta = new Vector2(-20, 86);
            var fit = radio.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.AddComponent<ScrollRect>(); scroll.content = radio.rectTransform;
            scroll.viewport = (RectTransform)viewport.transform; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 24;
            hullOffer = Label(shop.transform, "", 24, 240, 390, 44, 22, Amber);
            buyHull = ActionButton(shop.transform, "Buy patch", 436, 240, 180, () => Buy(SupplyItem.HullPatch));
            rodOffer = Label(shop.transform, "", 24, 290, 390, 44, 22, Amber);
            buyRod = ActionButton(shop.transform, "Buy fuel rod", 436, 290, 180, () => Buy(SupplyItem.FuelRod));
            kitOffer = Label(shop.transform, "", 24, 340, 390, 44, 22, Amber);
            buyKit = ActionButton(shop.transform, "Buy repair kit", 436, 340, 180, () => Buy(SupplyItem.RepairKit));
            Label(shop.transform, "Patches apply immediately. Kits are carried and used with R.", 24, 390, 592, 36, 18);
            ActionButton(shop.transform, "Depart station", 24, 430, 285, () => backend?.DepartStation());
            ActionButton(shop.transform, "Settings", 331, 430, 285, () => OpenSettings());
            ActionButton(shop.transform, "Return to menu", 24, 478, 592, () => { backend?.ReturnToMenu(); Open(Page.None); });
        }
        private void OpenSettings() { settingsReturn = page; Open(Page.Settings); }
        public void ShowResupplyTerminal()
        { if (backend != null && backend.ReadSnapshot().Mode == VoyageMode.Docked) Open(Page.None); }
        private void Open(Page target)
        {
            if (page == Page.Settings && target != Page.Settings) audioFeedback.SaveVolumes();
            page = target;
            backend?.SetPaused(target == Page.Pause || target == Page.Settings || target == Page.Help || target == Page.Credits);
            Refresh();
        }
        private void Buy(SupplyItem item)
        {
            if (backend == null) return;
            string message; bool ok = backend.TryBuy(item, out message);
            Announce(message, ok); audioFeedback.Play(ok ? "purchase" : "denied"); Refresh();
        }
        private void Announce(string words, bool ok)
        { if (notice == null) return; notice.text = words; notice.color = ok ? Amber : Red; noticeUntil = Time.unscaledTime + 4; }
        private void Refresh()
        {
            if (backend != null) Snapshot = backend.ReadSnapshot();
            if (Snapshot == null) Snapshot = new VoyageSnapshot();
            bool mainMenu = Snapshot.Mode == VoyageMode.Menu;
            SetSceneHidden(mainMenu);
            if (blockerImage != null)
                blockerImage.color = mainMenu ? Color.black : new Color(0, 0, 0, .62f);
            if (!hasMode || lastMode != Snapshot.Mode)
            {
                page = Page.None; backend?.SetPaused(false); lastMode = Snapshot.Mode; hasMode = true;
            }
            bool transit = Snapshot.Mode == VoyageMode.Transit;
            bool modal = page != Page.None || !transit;
            BlocksPlayerInput = modal;
            backend?.SetUiInputBlocked(BlocksPlayerInput);
            hud.SetActive(transit); blocker.SetActive(modal);
            menu.SetActive(Snapshot.Mode == VoyageMode.Menu && page == Page.None);
            pause.SetActive(page == Page.Pause); settings.SetActive(page == Page.Settings);
            help.SetActive(page == Page.Help);
            credits.SetActive(page == Page.Credits);
            shop.SetActive(Snapshot.Mode == VoyageMode.Docked && page == Page.None);
            result.SetActive((Snapshot.Mode == VoyageMode.Failed || Snapshot.Mode == VoyageMode.Completed) && page == Page.None);
            telemetry.SetActive(CompactTelemetry);
            telemetryReadout.text = "Hull " + Snapshot.Hull01.ToString("P0") + "  O2 " + Snapshot.Oxygen01.ToString("P0")
                + "  BAT " + Snapshot.Battery01.ToString("P0");
            route.text = Snapshot.GameMode == VoyageGameMode.Endless
                ? "ENDLESS " + Snapshot.Run.ToString() + "   " + Snapshot.FromStation + " → " + Snapshot.ToStation
                : "TRANSIT " + Snapshot.Run.ToString() + "/4   " + Snapshot.FromStation + " → " + Snapshot.ToStation;
            prompt.text = !string.IsNullOrEmpty(Snapshot.Prompt) ? Snapshot.Prompt : prototypePrompt;
            warning.text = Snapshot.Oxygen01 <= .25f ? "LOW OXYGEN — restore life support" :
                Snapshot.Hull01 <= .3f ? "INTEGRITY CRITICAL" :
                Snapshot.ActiveLeaks > 0 ? "LEAK DETECTED / " + Snapshot.ActiveLeaks.ToString() + " active" : "";
            repairGroup.SetActive(Snapshot.IsRepairing);
            repairText.text = "DURABILITY " + Mathf.RoundToInt(Mathf.Clamp01(Snapshot.Repair01) * 100f) + " / 100   RMB cancel";
            repairFill.rectTransform.sizeDelta = new Vector2(472 * Mathf.Clamp01(Snapshot.Repair01), 10);
            hull.text = "SUBMARINE INTEGRITY " + Snapshot.Hull01.ToString("P0");
            room.text = Snapshot.CurrentRoom.Length > 0
                ? "ROOM " + RoomName(Snapshot.CurrentRoom)
                    + " (O\u2082 Conc. " + Snapshot.RoomOxygenMoles.ToString("F1") + " mol/m\u00B3)"
                : "";
            // One line, but each value warns independently through rich text.
            oxygen.text = "OXYGEN " + LowValue(Snapshot.Oxygen01.ToString("P0"), Snapshot.Oxygen01 <= .25f)
                + "   BATTERY " + LowValue(Snapshot.Battery01.ToString("P0"), Snapshot.Battery01 <= .15f);
            battery.text = "RODS " + Snapshot.FuelRods.ToString() + "   KITS " + Snapshot.RepairKits.ToString();
            hullOffer.text = "Hull +" + balance.HullPatchAmount.ToString("P0") + " / " + balance.HullPatchCost.ToString() + " scrap";
            rodOffer.text = "Fuel rod x1 / " + balance.FuelRodCost.ToString() + " scrap";
            kitOffer.text = "Repair kit +" + balance.HullPatchAmount.ToString("P0") + " / " + balance.RepairKitCost.ToString() + " scrap";
            shopReadout.text = Snapshot.ToStation + "  |  Scrap " + Snapshot.Scrap.ToString() +
                "\nHull " + Snapshot.Hull01.ToString("P0") + "   O2 " + Snapshot.Oxygen01.ToString("P0")
                + "   Rods " + Snapshot.FuelRods.ToString() + "/" + balance.FuelRodMax.ToString()
                + "   Kits " + Snapshot.RepairKits.ToString() + "/" + balance.RepairKitMax.ToString();
            radio.text = Snapshot.RadioMessage;
            console.text = Snapshot.ConsoleLog;
            consoleBox.SetActive(transit && !string.IsNullOrEmpty(Snapshot.ConsoleLog));
            string guidanceText = !string.IsNullOrEmpty(Snapshot.Checklist) ? Snapshot.Checklist :
                    (Snapshot.GameMode == VoyageGameMode.Endless
                        ? "<color=#FFCF72><b>CURRENT OBJECTIVE: Reach the next waypoint</b></color>\nPress F for light. Keep the boat powered and repair leaks.\nUse Bridge Navigation to reach the green TARGET, then dock at Airlock."
                        : "<color=#FFCF72><b>CURRENT OBJECTIVE: Prepare to inspect the boat</b></color>\nPress F for light. WASD moves; aim with the mouse and left-click nearby equipment.");
            if (guidanceText != lastChecklist)
            {
                checklist.text = guidanceText;
                lastChecklist = guidanceText;
            }
            if (Snapshot.ConsoleLog != lastConsole)
            {
                if (transit && !string.IsNullOrEmpty(Snapshot.ConsoleLog)) audioFeedback.Play("power");
                lastConsole = Snapshot.ConsoleLog;
                Canvas.ForceUpdateCanvases();
                consoleScroll.verticalNormalizedPosition = 0f;
            }
            buyHull.interactable = Snapshot.Mode == VoyageMode.Docked && Snapshot.Scrap >= balance.HullPatchCost && Snapshot.Hull01 < 1f;
            buyRod.interactable = Snapshot.Mode == VoyageMode.Docked
                && Snapshot.Scrap >= balance.FuelRodCost && Snapshot.FuelRods < balance.FuelRodMax;
            buyKit.interactable = Snapshot.Mode == VoyageMode.Docked
                && Snapshot.Scrap >= balance.RepairKitCost && Snapshot.RepairKits < balance.RepairKitMax;
            bool hasSave = backend != null && backend.HasSave();
            loadMenu.interactable = hasSave;
            bool failed = Snapshot.Mode == VoyageMode.Failed;
            resultTitle.text = failed ? "TRANSIT FAILED" : "CARGO DELIVERED / GRADE " + RoleCRules.Grade(Snapshot);
            resultBody.text = failed ? Snapshot.FailureReason + "\nFailed attempts: " + Snapshot.FailedAttempts.ToString() +
                (hasSave ? "\nLoad the save to resume from " + Snapshot.FromStation + "." : "") :
                "Cargo delivered: " + (Snapshot.CargoDelivered ? "Yes" : "No") +
                "\nHull " + Snapshot.Hull01.ToString("P0") + "  |  O2 " + Snapshot.Oxygen01.ToString("P0") +
                "\nElapsed " + Snapshot.ElapsedSeconds.ToString("0") + "s  |  Retries " + Snapshot.FailedAttempts.ToString() +
                (string.IsNullOrEmpty(Snapshot.RadioMessage) ? "" : "\n\n" + Snapshot.RadioMessage);
            resultBody.fontSize = failed ? 23 : 18;
            loadResult.gameObject.SetActive(failed && hasSave);
            if (Time.unscaledTime > noticeUntil && backend != null) notice.text = "";
            audioFeedback.Present(Snapshot);
        }
        private static string LowValue(string text, bool low)
        {
            return low ? "<color=#FF6E5C>" + text + "</color>" : text;
        }
        // Compartment ids are code names, so split the two that read badly.
        private static string RoomName(string id)
        {
            if (id == "LifeSupport") return "Life Support";
            if (id == "Ballast1") return "Ballast 1";
            if (id == "Ballast2") return "Ballast 2";
            return id;
        }
        // Keep an enabled camera so Unity never shows "No cameras rendering";
        // it simply clears to black without drawing any scene objects.
        private void SetSceneHidden(bool hidden)
        {
            if (sceneCamera == null || sceneHidden == hidden)
                return;
            sceneHidden = hidden;
            if (hidden)
            {
                sceneCamera.cullingMask = 0;
                sceneCamera.clearFlags = CameraClearFlags.SolidColor;
                sceneCamera.backgroundColor = Color.black;
            }
            else
            {
                sceneCamera.cullingMask = sceneCameraMask;
                sceneCamera.clearFlags = sceneCameraClearFlags;
                sceneCamera.backgroundColor = sceneCameraBackground;
            }
        }

        private void OnDisable()
        {
            backend?.SetPaused(false);
            backend?.SetUiInputBlocked(false);
            SetSceneHidden(false);
        }
    }
}
