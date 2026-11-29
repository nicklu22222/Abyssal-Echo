using System;
using AbyssalEcho.Environment;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AbyssalEcho.Power
{
    public class PowerSystemUI : MonoBehaviour
    {
        public PlayerMotor Player;
        public Font DisplayFont;

        private enum Panel { None, Reactor, Capacitor, Appliance, Distribution }
        private Panel panel;

        private Font font;
        private Transform canvas;
        private GameObject reactorPanel, capacitorPanel, appliancePanel, distributionPanel, blocker;
        private Text[] rodSlotLabels;
        private Button[] rodInsertButtons;
        private Button[] rodEjectButtons;
        private Text gearReadout, reactorOutput, spareReadout;
        private Text insertHint;
        private PlayerFuelRods cachedRods;
        private Text capMode, capRate, capCharge, capFlow, suitBattery;
        private Image capFill;
        private CapacitorController currentCapacitor;
        private ApplianceController currentAppliance;
        private Text applianceName, applianceLevel, applianceLoad, applianceLevelsList;
        private Text o2TankReadout;
        private Image o2PlantFill;
        private GameObject o2RefillGroup;
        private OxygenPlantBinding cachedOxygenPlant;
        private FloodingEnvironmentController cachedEnvironment;
        private Text demandReadout, availableReadout, balanceReadout, safeSurplusReadout;
        private Text[] roomLabels;
        private Button[] roomButtons;
        private Text[] roomToggleLabels;
        private PowerSystem cachedSystem;
        private PlayerBattery cachedBattery;
        // Panel visibility last applied; -1 is no valid Panel, so the first
        // refresh always configures the built objects.
        private Panel configuredPanel = (Panel)(-1);
        private bool ownsControl;
        private Action panelReturn;
        private Panel parentPanel;
        // Inserting fuel rods is a physical action; it is only allowed when
        // this UI session started at the reactor console itself.
        private bool originAtReactor;
        private int openedFrame = -1;
        private Action holdAction;
        private float holdNextRepeat;

        private const float HoldRepeatDelay = 0.45f;
        private const float HoldRepeatInterval = 0.08f;
        // Panel readouts repaint at 20 Hz; button clicks still trigger an
        // immediate refresh, so controls never feel laggy.
        private const float RefreshInterval = 0.05f;
        private float nextRefresh;

        private static readonly Color Teal = new Color(.035f, .11f, .13f, .97f);
        private static readonly Color Ink = new Color(.06f, .19f, .21f, 1f);
        private static readonly Color Amber = new Color(1f, .76f, .36f, 1f);
        private static readonly Color Pale = new Color(.77f, .92f, .88f, 1f);
        private static readonly Color Red = new Color(1f, .43f, .36f, 1f);
        private static readonly Color Green = new Color(.36f, .85f, .43f, 1f);

        public void OpenReactor(ReactorController reactor)
        {
            BeginSession(null, true);
            Open(Panel.Reactor);
        }

        public void OpenCapacitor(CapacitorController cap)
        {
            currentCapacitor = cap;
            BeginSession(null, false);
            Open(Panel.Capacitor);
        }

        public void OpenDistribution(PowerDistributionPanel dist)
        {
            BeginSession(null, false);
            Open(Panel.Distribution);
        }

        // Distribution opened from another console (e.g. navigation). onReturn
        // resumes that console when the chain is closed one level at a time.
        public void OpenDistributionSub(Action onReturn)
        {
            BeginSession(onReturn, false);
            Open(Panel.Distribution);
        }

        public void OpenAppliance(ApplianceController app)
        {
            currentAppliance = app;
            BeginSession(null, false);
            Open(Panel.Appliance);
        }

        public void OpenApplianceSub(ApplianceController app, Action onReturn)
        {
            currentAppliance = app;
            BeginSession(onReturn, false);
            Open(Panel.Appliance);
        }

        private void BeginSession(Action onReturn, bool atReactor)
        {
            panelReturn = onReturn;
            parentPanel = Panel.None;
            originAtReactor = atReactor;
        }

        public void Close()
        {
            panel = Panel.None;
            panelReturn = null;
            parentPanel = Panel.None;
            originAtReactor = false;
            ReleasePlayer();
            Refresh();
        }

        private void Open(Panel target)
        {
            panel = target;
            openedFrame = Time.frameCount;
            HoldPlayer();
            nextRefresh = Time.unscaledTime + RefreshInterval;
            Refresh();
        }

        private void RequestCurrentClose()
        {
            if (parentPanel != Panel.None)
            {
                Panel parent = parentPanel;
                parentPanel = Panel.None;
                Open(parent);
                return;
            }
            Action callback = panelReturn;
            Close();
            if (callback != null)
                callback();
        }

        private void HoldPlayer()
        {
            if (ownsControl || Player == null)
                return;
            Player.HoldControl();
            ownsControl = true;
        }

        private void ReleasePlayer()
        {
            if (!ownsControl || Player == null)
                return;
            Player.ReleaseControl();
            ownsControl = false;
        }

        private void Awake()
        {
            font = DisplayFont != null ? DisplayFont : Resources.Load<Font>("Inter-Regular");
            Build();
            cachedSystem = GetComponent<PowerSystem>();
            roomToggleLabels = new Text[roomButtons.Length];
            for (int i = 0; i < roomButtons.Length; i++)
                roomToggleLabels[i] = roomButtons[i].GetComponentInChildren<Text>();
        }

        private void Update()
        {
            if (panel != Panel.None && openedFrame != Time.frameCount
                && InteractionCancel.Triggered)
            {
                RequestCurrentClose();
            }
            if (holdAction != null && panel != Panel.None
                && Time.unscaledTime >= holdNextRepeat)
            {
                holdAction();
                holdNextRepeat = Time.unscaledTime + HoldRepeatInterval;
            }
            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            Refresh();
        }

        private void OnDisable() { Close(); }

        private GameObject Box(string name, Transform parent, float x, float y, float w, float h, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rt = (RectTransform)obj.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            var img = obj.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return obj;
        }

        private Text Label(Transform parent, string words, float x, float y, float w, float h, int size, Color color)
        {
            var obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rt = (RectTransform)obj.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            Text t = obj.GetComponent<Text>();
            t.font = font;
            t.text = words;
            t.fontSize = size;
            t.color = color;
            t.raycastTarget = false;
            t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        private Button ActionButton(Transform parent, string words, float x, float y, float w, Action action)
        {
            var obj = Box(words, parent, x, y, w, 44, Ink);
            obj.GetComponent<Image>().raycastTarget = true;
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = obj.GetComponent<Image>();
            var colors = button.colors;
            colors.highlightedColor = new Color(.7f, .85f, .8f);
            colors.pressedColor = new Color(.45f, .65f, .6f);
            button.colors = colors;
            var label = Label(obj.transform, words, 10, 0, w - 20, 44, 20, Amber);
            label.alignment = TextAnchor.MiddleCenter;
            button.onClick.AddListener(() => { if (action != null) action(); });
            return button;
        }

        // Same look as ActionButton, but holding the button keeps applying the action
        // after a short delay. Levels clamp at min/max; there is no wrap-around.
        private Button HoldButton(Transform parent, string words, float x, float y, float w, Action action)
        {
            Button button = ActionButton(parent, words, x, y, w, action);
            EventTrigger trigger = button.gameObject.AddComponent<EventTrigger>();
            AddHoldEntry(trigger, EventTriggerType.PointerDown, () => BeginHold(action));
            AddHoldEntry(trigger, EventTriggerType.PointerUp, EndHold);
            AddHoldEntry(trigger, EventTriggerType.PointerExit, EndHold);
            return button;
        }

        private static void AddHoldEntry(EventTrigger trigger, EventTriggerType type, Action action)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = type;
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        private void BeginHold(Action action)
        {
            holdAction = action;
            holdNextRepeat = Time.unscaledTime + HoldRepeatDelay;
        }

        private void EndHold()
        {
            holdAction = null;
        }

        private GameObject MakePanel(string name, string title)
        {
            var p = Box(name, canvas, 320, 106, 640, 528, Teal);
            p.GetComponent<Image>().raycastTarget = true;
            Box("Rule", p.transform, 24, 76, 592, 2, Amber);
            Label(p.transform, title, 24, 18, 592, 50, 30, Amber);
            return p;
        }

        private void Build()
        {
            var root = new GameObject("Power Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            canvas = root.transform;
            var canvasComp = root.GetComponent<Canvas>();
            canvasComp.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasComp.sortingOrder = 90;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var layout = new GameObject("1280x720 Layout", typeof(RectTransform));
            layout.transform.SetParent(canvas, false);
            var layoutRect = (RectTransform)layout.transform;
            layoutRect.anchorMin = layoutRect.anchorMax = layoutRect.pivot = new Vector2(.5f, .5f);
            layoutRect.sizeDelta = new Vector2(1280, 720);
            canvas = layout.transform;
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("Power EventSystem", typeof(EventSystem));
                events.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM
                events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                events.AddComponent<StandaloneInputModule>();
#endif
            }
            blocker = Box("Modal blocker", root.transform, 0, 0, 1280, 720, new Color(0, 0, 0, .55f));
            var br = (RectTransform)blocker.transform;
            br.anchorMin = Vector2.zero;
            br.anchorMax = Vector2.one;
            br.offsetMin = br.offsetMax = Vector2.zero;
            blocker.GetComponent<Image>().raycastTarget = true;
            blocker.transform.SetParent(canvas, false);
            br.anchorMin = new Vector2(-2, -2);
            br.anchorMax = new Vector2(3, 3);
            br.offsetMin = br.offsetMax = Vector2.zero;
            blocker.transform.SetAsLastSibling();
            BuildReactorPanel();
            BuildCapacitorPanel();
            BuildAppliancePanel();
            BuildDistributionPanel();
        }

        private void BuildReactorPanel()
        {
            reactorPanel = MakePanel("ReactorPanel", "REACTOR CORE");
            int slots = ResolveRodSlotCount();
            rodSlotLabels = new Text[slots];
            rodInsertButtons = new Button[slots];
            rodEjectButtons = new Button[slots];
            const float RowTop = 88f;
            const float RowHeight = 50f;
            for (int i = 0; i < slots; i++)
            {
                int index = i;
                float y = RowTop + i * RowHeight;
                rodSlotLabels[i] = Label(reactorPanel.transform, "", 24, y, 240, 44, 18, Pale);
                rodInsertButtons[i] = ActionButton(reactorPanel.transform, "INSERT", 272, y, 160,
                    () => InsertReactorRod(index));
                rodEjectButtons[i] = ActionButton(reactorPanel.transform, "EJECT", 440, y, 176,
                    () => EjectReactorRod(index));
            }
            float infoTop = RowTop + slots * RowHeight + 24f;
            gearReadout = Label(reactorPanel.transform, "", 24, infoTop, 592, 30, 22, Amber);
            reactorOutput = Label(reactorPanel.transform, "", 24, infoTop + 32, 592, 30, 22, Amber);
            spareReadout = Label(reactorPanel.transform, "", 24, infoTop + 64, 592, 26, 18, Pale);
            insertHint = Label(reactorPanel.transform, "", 24, 408, 592, 14, 12, Red);
            insertHint.alignment = TextAnchor.MiddleCenter;
            HoldButton(reactorPanel.transform, "GEAR -", 24, 426, 140, () => ChangeReactorGear(-1));
            HoldButton(reactorPanel.transform, "GEAR +", 174, 426, 140, () => ChangeReactorGear(1));
            ActionButton(reactorPanel.transform, "CLOSE", 24, 476, 592, () => RequestCurrentClose());
        }

        // The slot count is baked into the scene; fall back to the C# default
        // if the power system is not wired up when the panel is built.
        private int ResolveRodSlotCount()
        {
            PowerSystem system = cachedSystem;
            if (system != null && system.Reactor != null)
                return Mathf.Max(1, system.Reactor.RodSlotCount);
            return 4;
        }

        private void BuildCapacitorPanel()
        {
            capacitorPanel = MakePanel("CapacitorPanel", "CAPACITOR BANK");
            capMode = Label(capacitorPanel.transform, "", 24, 96, 592, 36, 24, Amber);
            capRate = Label(capacitorPanel.transform, "", 24, 140, 592, 36, 22, Amber);
            capCharge = Label(capacitorPanel.transform, "", 24, 184, 592, 36, 22, Pale);
            Box("Charge track", capacitorPanel.transform, 24, 230, 592, 24, Ink);
            capFill = Box("Charge fill", capacitorPanel.transform, 24, 230, 0, 24, Green).GetComponent<Image>();
            capFill.GetComponent<Image>().raycastTarget = false;
            capFlow = Label(capacitorPanel.transform, "", 24, 266, 592, 36, 22, Amber);
            suitBattery = Label(capacitorPanel.transform, "", 24, 312, 592, 30, 20, Pale);
            ActionButton(capacitorPanel.transform, "RECHARGE SUIT BATTERY", 24, 354, 592, () => TryRechargeSuit());
            ActionButton(capacitorPanel.transform, "CLOSE", 24, 482, 592, () => RequestCurrentClose());
        }

        private void BuildDistributionPanel()
        {
            distributionPanel = MakePanel("DistributionPanel", "POWER DISTRIBUTION");
            var distRt = (RectTransform)distributionPanel.transform;
            distRt.sizeDelta = new Vector2(640, 528);
            demandReadout = Label(distributionPanel.transform, "", 24, 96, 592, 28, 22, Amber);
            availableReadout = Label(distributionPanel.transform, "", 24, 126, 592, 28, 22, Amber);
            balanceReadout = Label(distributionPanel.transform, "", 24, 156, 592, 28, 22, Pale);
            safeSurplusReadout = Label(distributionPanel.transform, "", 24, 184, 592, 24, 16, Pale);
            Label(distributionPanel.transform, "ROOM POWER", 24, 212, 592, 24, 18, Amber);
            roomLabels = new Text[8];
            roomButtons = new Button[8];
            for (int i = 0; i < 8; i++)
            {
                int index = i;
                int col = i < 4 ? 0 : 1;
                int row = i % 4;
                float x = 24f + col * 310f;
                float y = 238f + row * 44f;
                roomLabels[i] = Label(distributionPanel.transform, "", x, y, 190, 38, 16, Pale);
                roomButtons[i] = ActionButton(distributionPanel.transform, "", x + 200, y, 100,
                    () => ToggleRoom(index));
            }
            ActionButton(distributionPanel.transform, "REACTOR CORE", 24, 420, 592,
                () => OpenSubReactor());
            ActionButton(distributionPanel.transform, "CLOSE", 24, 470, 592, () => RequestCurrentClose());
        }

        private void BuildAppliancePanel()
        {
            appliancePanel = MakePanel("AppliancePanel", "APPLIANCE");
            applianceName = Label(appliancePanel.transform, "", 24, 86, 592, 32, 24, Amber);
            applianceLevel = Label(appliancePanel.transform, "", 24, 124, 592, 30, 20, Pale);
            applianceLoad = Label(appliancePanel.transform, "", 24, 160, 592, 26, 18, Pale);
            Box("Rule", appliancePanel.transform, 24, 194, 592, 2, Amber);
            applianceLevelsList = Label(appliancePanel.transform, "", 24, 204, 592, 220, 15, Pale);
            applianceLevelsList.alignment = TextAnchor.UpperLeft;
            applianceLevelsList.verticalOverflow = VerticalWrapMode.Overflow;
            o2RefillGroup = new GameObject("O2RefillGroup", typeof(RectTransform));
            o2RefillGroup.transform.SetParent(appliancePanel.transform, false);
            var groupRt = (RectTransform)o2RefillGroup.transform;
            groupRt.anchorMin = groupRt.anchorMax = groupRt.pivot = new Vector2(0, 1);
            groupRt.anchoredPosition = Vector2.zero;
            groupRt.sizeDelta = new Vector2(592, 230);
            o2TankReadout = Label(o2RefillGroup.transform, "", 24, 290, 592, 34, 16, Pale);
            Box("O2 plant track", o2RefillGroup.transform, 24, 328, 592, 8, Ink);
            o2PlantFill = Box("O2 plant fill", o2RefillGroup.transform, 24, 328, 0, 8, Green).GetComponent<Image>();
            o2PlantFill.raycastTarget = false;
            ActionButton(o2RefillGroup.transform,
                "REFILL O2 TANK", 24, 356, 592, () => TryRefillO2Tank());
            o2RefillGroup.SetActive(false);
            HoldButton(appliancePanel.transform, "LEVEL -", 24, 430, 140, () => CycleAppliance(-1));
            HoldButton(appliancePanel.transform, "LEVEL +", 174, 430, 140, () => CycleAppliance(1));
            ActionButton(appliancePanel.transform, "CLOSE", 324, 430, 292, () => RequestCurrentClose());
        }

        private void CycleAppliance(int delta)
        {
            if (currentAppliance == null)
                return;
            int max = currentAppliance.MaxLevel;
            int min = currentAppliance.MinLevel;
            if (max <= 0 && min >= 0)
                return;
            int target = Mathf.Clamp(currentAppliance.Level + delta, min, max);
            currentAppliance.SetLevel(target);
        }

        // Reactor view opened from the distribution panel; ESC returns there.
        private void OpenSubReactor()
        {
            parentPanel = Panel.Distribution;
            Open(Panel.Reactor);
        }

        private void ChangeReactorGear(int delta)
        {
            PowerSystem system = cachedSystem;
            if (system == null || system.Reactor == null)
                return;
            system.Reactor.SetGear(system.Reactor.Gear + delta);
        }

        private void InsertReactorRod(int index)
        {
            if (!originAtReactor)
                return;
            PowerSystem system = cachedSystem;
            if (system == null || system.Reactor == null)
                return;
            PlayerFuelRods rods = PlayerFuelRods;
            if (rods == null || rods.Count <= 0)
                return;
            if (!system.Reactor.InsertRod(index))
                return;
            rods.TryConsumeRod();
        }

        // Ejecting discards the rod; it is only available at the reactor itself.
        private void EjectReactorRod(int index)
        {
            if (!originAtReactor)
                return;
            PowerSystem system = cachedSystem;
            if (system == null || system.Reactor == null)
                return;
            system.Reactor.EjectRod(index);
        }

        private PlayerFuelRods PlayerFuelRods
        {
            get
            {
                if (cachedRods == null && Player != null)
                    cachedRods = Player.GetComponent<PlayerFuelRods>();
                return cachedRods;
            }
        }

        private PlayerBattery PlayerBattery
        {
            get
            {
                if (cachedBattery == null && Player != null)
                    cachedBattery = Player.GetComponent<PlayerBattery>();
                return cachedBattery;
            }
        }

        private void TryRechargeSuit()
        {
            if (currentCapacitor == null || Player == null)
                return;
            PlayerBattery battery = PlayerBattery;
            if (battery == null)
                return;

            float need = battery.MaxCharge - battery.Charge;
            if (need <= 0.01f)
                return;

            float drawn = currentCapacitor.DrawCharge(need);
            battery.Recharge(drawn);
        }

        private OxygenPlantBinding OxygenPlant
        {
            get
            {
                if (cachedOxygenPlant == null)
                    cachedOxygenPlant = FindFirstObjectByType<OxygenPlantBinding>();
                return cachedOxygenPlant;
            }
        }

        private FloodingEnvironmentController Environment
        {
            get
            {
                if (cachedEnvironment == null)
                    cachedEnvironment = FindFirstObjectByType<FloodingEnvironmentController>();
                return cachedEnvironment;
            }
        }

        private static bool IsOxygenGenerator(ApplianceController app)
        {
            return app != null
                && app.CompartmentId == OxygenPlantBinding.GeneratorRoom
                && app.ApplianceId == OxygenPlantBinding.GeneratorAppliance;
        }

        private void TryRefillO2Tank()
        {
            OxygenPlantBinding plant = OxygenPlant;
            FloodingEnvironmentController env = Environment;
            if (plant == null || env == null)
                return;
            float need = env.TankCapacity - env.TankMoles;
            if (need <= 0.01f)
                return;
            float drawn = plant.DrawStored(need);
            env.AddTankOxygenMoles(drawn);
        }

        private void ToggleRoom(int index)
        {
            PowerSystem system = cachedSystem;
            if (system == null || system.Panel == null)
                return;
            string roomId = system.Panel.GetRoomId(index);
            system.Panel.ToggleRoom(roomId);
        }

        private void Refresh()
        {
            // Panel visibility only changes on open/close; skip the SetActive calls
            // for the nineteen other repaints every second.
            if (configuredPanel != panel)
            {
                blocker.SetActive(panel != Panel.None);
                reactorPanel.SetActive(panel == Panel.Reactor);
                capacitorPanel.SetActive(panel == Panel.Capacitor);
                appliancePanel.SetActive(panel == Panel.Appliance);
                distributionPanel.SetActive(panel == Panel.Distribution);
                configuredPanel = panel;
            }
            PowerSystem system = cachedSystem;
            if (panel == Panel.Reactor && system != null && system.Reactor != null)
                RefreshReactor(system.Reactor);
            if (panel == Panel.Capacitor && currentCapacitor != null)
                RefreshCapacitor(currentCapacitor);
            if (panel == Panel.Appliance && currentAppliance != null)
                RefreshAppliance(currentAppliance);
            if (panel == Panel.Distribution && system != null && system.Panel != null)
                RefreshDistribution(system.Panel, system);
        }

        // Only reassign a legacy Text when the string changed, so a steady
        // readout does not dirty the canvas twenty times a second.
        private static void SetLabel(Text label, string value)
        {
            if (label.text != value)
                label.text = value;
        }

        private void RefreshReactor(ReactorController reactor)
        {
            int slots = Mathf.Min(reactor.RodSlotCount, rodSlotLabels.Length);
            for (int i = 0; i < slots; i++)
            {
                ReactorController.RodState state = reactor.GetRodState(i);
                bool empty = state == ReactorController.RodState.Empty;
                string line = "ROD " + (i + 1).ToString() + "  ";
                if (empty)
                {
                    line += "EMPTY";
                    rodSlotLabels[i].color = Pale;
                }
                else if (state == ReactorController.RodState.Active)
                {
                    line += "BURNING " + reactor.GetRodRemaining(i).ToString("0") + "s";
                    rodSlotLabels[i].color = Green;
                }
                else
                {
                    line += "SPENT";
                    rodSlotLabels[i].color = Red;
                }
                SetLabel(rodSlotLabels[i], line);
            }
            PlayerFuelRods rods = PlayerFuelRods;
            int spare = rods != null ? rods.Count : 0;
            int spareMax = rods != null ? rods.Capacity : 10;
            SetLabel(spareReadout, "SPARE RODS " + spare.ToString() + "/" + spareMax.ToString());
            for (int i = 0; i < slots; i++)
            {
                bool empty = reactor.GetRodState(i) == ReactorController.RodState.Empty;
                rodInsertButtons[i].interactable = originAtReactor && empty && spare > 0;
                rodEjectButtons[i].interactable = originAtReactor && !empty;
            }
            SetLabel(gearReadout, "GEAR " + reactor.Gear.ToString() + "/" + reactor.GearMax.ToString()
                + "   PER ROD " + reactor.WattsPerRod.ToString("0") + "W");
            SetLabel(reactorOutput, "OUTPUT " + reactor.CurrentOutput.ToString("0") + "W"
                + "   ACTIVE " + reactor.ActiveRodCount.ToString() + "/" + reactor.RodSlotCount.ToString());
            if (insertHint != null)
                SetLabel(insertHint, originAtReactor ? "" : "ROD ACTIONS ONLY AT REACTOR");
        }

        private void RefreshCapacitor(CapacitorController cap)
        {
            float flow = cap.NetFlow;
            string status = flow > 0.1f ? "DISCHARGING" : (flow < -0.1f ? "CHARGING" : "IDLE");
            SetLabel(capMode, "MODE AUTO — " + status);
            SetLabel(capRate, "CHARGE " + cap.MaxChargeRate.ToString("0") + "W MAX   DISCHARGE "
                + cap.MaxDischargeRate.ToString("0") + "W MAX");
            SetLabel(capCharge, "STORED " + cap.Charge.ToString("0") + "/" + cap.Capacity.ToString("0") + "Ws"
                + "  " + (cap.Charge01 * 100f).ToString("0") + "%");
            float fillW = 592f * cap.Charge01;
            var fillRt = capFill.rectTransform;
            fillRt.sizeDelta = new Vector2(fillW, 24);
            SetLabel(capFlow, "BUS FLOW " + (flow >= 0 ? "+" : "") + flow.ToString("0") + "W");

            PlayerBattery battery = Player != null ? PlayerBattery : null;
            if (battery != null)
            {
                float need = battery.MaxCharge - battery.Charge;
                string suitStatus = need <= 0.01f ? "FULLY CHARGED" : "NEED " + need.ToString("0") + "Ws";
                SetLabel(suitBattery, "SUIT BATTERY " + battery.Charge.ToString("0") + "/" + battery.MaxCharge.ToString("0")
                    + "Ws  " + suitStatus);
                suitBattery.color = battery.Charge01 < 0.15f ? Red : Pale;
            }
            else
            {
                SetLabel(suitBattery, "SUIT BATTERY —");
                suitBattery.color = Pale;
            }
        }

        private void RefreshDistribution(PowerDistributionPanel dist, PowerSystem system)
        {
            SetLabel(demandReadout, "DEMAND " + dist.TotalDemand.ToString("0") + "W");
            SetLabel(availableReadout, "AVAILABLE " + system.AvailablePower.ToString("0") + "W");
            float flow = system.TotalCapacitorFlow;
            float generation = system.BaseAvailablePower + Mathf.Max(0f, flow);
            float consumption = dist.TotalDemand + Mathf.Max(0f, -flow);
            float balance = generation - consumption;
            if (balance > system.OverloadThresholdWatts)
            {
                SetLabel(balanceReadout, "OVERLOAD +" + balance.ToString("0") + "W — JUNCTIONS STRESSED");
                balanceReadout.color = Amber;
            }
            else if (balance < -0.5f)
            {
                SetLabel(balanceReadout, "DEFICIT " + (-balance).ToString("0") + "W — CAPS COMPENSATING");
                balanceReadout.color = Red;
            }
            else
            {
                SetLabel(balanceReadout, "BALANCED");
                balanceReadout.color = Green;
            }
            SetLabel(safeSurplusReadout, "SAFE SURPLUS " + system.OverloadThresholdWatts.ToString("0") + "W");
            safeSurplusReadout.color = balance > system.OverloadThresholdWatts ? Red : Pale;
            for (int i = 0; i < 8 && i < dist.RoomCount; i++)
            {
                string id = dist.GetRoomId(i);
                bool broken = dist.IsRoomBroken(id);
                bool powered = dist.IsRoomPowered(id);
                float load = dist.GetRoomLoad(id);
                string state = broken ? "BROKEN" : (powered ? "ON" : "OFF");
                SetLabel(roomLabels[i], id + "  " + state + "  " + load.ToString("0") + "W");
                roomLabels[i].color = broken ? Red : (powered ? Green : Pale);
                if (roomToggleLabels[i] != null)
                    SetLabel(roomToggleLabels[i], "TOGGLE");
            }
        }

        private void RefreshAppliance(ApplianceController app)
        {
            SetLabel(applianceName, app.DisplayName);
            int level = app.Level;
            int max = app.MaxLevel;
            int min = app.MinLevel;
            float load = app.Load;
            float baseRate = app.BaseRate;
            string rangeText = min < 0
                ? min.ToString() + "/" + max.ToString()
                : "0/" + max.ToString();
            string levelLine = "LEVEL " + FormatSignedLevel(level) + "  (" + rangeText + ")";
            string customEffect = app.EffectAt(level);
            string effectNow = customEffect != null ? customEffect : FormatEffect(level, baseRate, min, max);
            if (!string.IsNullOrEmpty(effectNow))
                levelLine += "    " + effectNow;
            SetLabel(applianceLevel, levelLine);
            applianceLevel.color = level != 0 ? Green : Pale;
            bool hasPower = cachedSystem == null || cachedSystem.Panel == null
                || cachedSystem.Panel.IsRoomPowered(app.CompartmentId);
            SetLabel(applianceLoad, "DRAW " + load.ToString("0") + "W" + (hasPower ? "" : "   NO POWER"));
            applianceLoad.color = hasPower ? Pale : Red;
            SetLabel(applianceLevelsList, BuildLevelsList(app, level));
            bool oxygenGenerator = IsOxygenGenerator(app);
            if (o2RefillGroup.activeSelf != oxygenGenerator)
                o2RefillGroup.SetActive(oxygenGenerator);
            if (oxygenGenerator)
                RefreshO2TankReadout();
        }

        private void RefreshO2TankReadout()
        {
            OxygenPlantBinding plant = OxygenPlant;
            FloodingEnvironmentController env = Environment;
            if (plant == null || env == null)
            {
                SetLabel(o2TankReadout, "O2 PLANT —");
                o2TankReadout.color = Pale;
                o2PlantFill.rectTransform.sizeDelta = new Vector2(0f, 8);
                return;
            }
            float plant01 = plant.StorageCapacity > 0f
                ? Mathf.Clamp01(plant.StoredMoles / plant.StorageCapacity) : 0f;
            SetLabel(o2TankReadout, "O2 PLANT STORED " + plant.StoredMoles.ToString("0")
                + "/" + plant.StorageCapacity.ToString("0") + " mol");
            o2TankReadout.color = plant01 < 0.15f ? Red : Pale;
            o2PlantFill.rectTransform.sizeDelta = new Vector2(592f * plant01, 8);
        }

        private static string FormatSignedLevel(int level)
        {
            string sign = level > 0 ? "+" : (level < 0 ? "-" : " ");
            return sign + Mathf.Abs(level).ToString();
        }

        private static string FormatEffect(int level, float baseRate, int min, int max)
        {
            if (baseRate <= 0f)
                return "";
            int maxAbs = Math.Max(Math.Abs(min), max);
            if (maxAbs <= 0)
                return level == 0 ? "OFF" : "";
            float rate = (Mathf.Abs(level) / (float)maxAbs) * baseRate;
            if (level == 0)
                return "OFF";
            if (level > 0)
                return "DRAIN " + rate.ToString("0.00") + " m³/s";
            return "FILL " + rate.ToString("0.00") + " m³/s";
        }

        private string BuildLevelsList(ApplianceController app, int currentLevel)
        {
            var sb = new System.Text.StringBuilder();
            int min = app.MinLevel;
            int max = app.MaxLevel;
            float baseRate = app.BaseRate;
            int maxAbs = Math.Max(Math.Abs(min), max);
            for (int lv = max; lv >= min; lv--)
            {
                string marker = lv == currentLevel ? ">>" : "  ";
                string lvStr = FormatSignedLevel(lv);
                float load = app.LoadAt(lv);
                string effect = app.EffectAt(lv);
                if (effect == null)
                {
                    if (baseRate <= 0f)
                        effect = "—";
                    else if (lv == 0)
                        effect = "OFF";
                    else
                    {
                        float rate = maxAbs > 0 ? (Mathf.Abs(lv) / (float)maxAbs) * baseRate : 0f;
                        effect = lv > 0
                            ? "DRAIN " + rate.ToString("0.00") + " m³/s"
                            : "FILL " + rate.ToString("0.00") + " m³/s";
                    }
                }
                sb.AppendLine(marker + " " + lvStr + "  " + load.ToString("0").PadLeft(3) + "W  " + effect);
            }
            return sb.ToString();
        }
    }
}
