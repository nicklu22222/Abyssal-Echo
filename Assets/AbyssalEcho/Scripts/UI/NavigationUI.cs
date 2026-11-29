
using System;
using System.Collections.Generic;
using AbyssalEcho.Environment;
using AbyssalEcho.Power;
using AbyssalEcho.Propulsion;
using AbyssalEcho.Transit;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AbyssalEcho
{
    public class NavigationUI : MonoBehaviour
    {
        private const float RadarCenterY = 30f;
        private const float RadarRadius = 268f;
        private const int RingCount = 6;
        private const float RingPixelThickness = 3f;
        private const float EdgeDotDiameter = 12f;
        private const float EdgeDotInset = 10f;
        private const float MetersPerLevel = 20f;
        private const float HoldRepeatDelay = 0.45f;
        private const float HoldRepeatInterval = 0.08f;
        // Sonar sweep cadence: the scope is redrawn at 20 Hz like a real set, which
        // keeps movement looking smooth while avoiding a full contact rebuild at 60 Hz.
        private const float RadarRefreshInterval = 0.05f;

        static readonly Color buttonColor = new Color(0.1f, 0.2f, 0.22f);
        static readonly Color activeButtonColor = new Color(0.25f, 0.42f, 0.4f);
        static readonly Color telemetryColor = new Color(0.7f, 0.85f, 0.85f);
        static readonly Color accentColor = new Color(0.95f, 0.75f, 0.25f);
        static readonly Color ringColor = new Color(0.2f, 0.42f, 0.42f, 0.9f);
        static readonly Color crossColor = new Color(0.15f, 0.3f, 0.3f, 0.8f);
        static readonly Color contactColor = new Color(0.3f, 0.9f, 0.9f);
        static readonly Color rockColor = new Color(0.58f, 0.62f, 0.66f);
        static readonly Color driftColor = new Color(0.95f, 0.75f, 0.25f);
        static readonly Color targetColor = new Color(0.3f, 0.85f, 0.4f);
        static readonly Color ownColor = new Color(0.95f, 0.35f, 0.3f);

        public static bool IsOpen { get; private set; }

        [SerializeField] private FloodingEnvironmentController environment;
        [SerializeField] private SubmarinePropulsion propulsion;
        [SerializeField] private TransitDirector transit;
        [SerializeField] private PowerSystemUI powerUI;
        [SerializeField] private ApplianceController terminal;
        [SerializeField] private ApplianceController remoteEngine;
        [SerializeField] private ApplianceController remoteBallast1;
        [SerializeField] private ApplianceController remoteBallast2;

        [SerializeField] private PlayerMotor motor;

        private GameObject blocker;
        private GameObject panel;
        private Font font;
        private Text telemetryLine1;
        private Text telemetryLine2;
        private RectTransform ringsLayer;
        private RectTransform contactsLayer;
        private readonly Text[] ringLabels = new Text[RingCount];
        private float ringLabelRange = -1f;
        private Text sonarStatus;
        private Text sonarReadout;
        private Action holdAction;
        private float holdNextRepeat;

        private Sprite circleSprite;
        private readonly Dictionary<int, Sprite> thinRingCache =
            new Dictionary<int, Sprite>();
        private readonly Dictionary<int, Sprite> zoneSpriteCache =
            new Dictionary<int, Sprite>();
        private readonly List<Sprite> generatedSprites = new List<Sprite>();
        private readonly List<TransitEventSpec> contactBuffer =
            new List<TransitEventSpec>();

        // Contact nodes are pooled: a sweep only reconfigures the nodes it needs and
        // hides the leftovers, instead of destroying and rebuilding every graphic.
        private readonly List<RadarContact> contactPool = new List<RadarContact>();
        private int contactPoolUsed;
        private float nextRadarRefresh;

        // One reusable radar graphic: an Image plus an optional caption underneath.
        private class RadarContact
        {
            public RectTransform Rect;
            public Image Image;
            public Text Label;
        }

        private bool suspended;
        private int skipCancelFrame = -1;

        public void Configure(FloodingEnvironmentController target)
        {
            environment = target;
        }

        public void SetPropulsion(SubmarinePropulsion target)
        {
            propulsion = target;
        }

        public void SetTransit(TransitDirector target)
        {
            transit = target;
        }

        public void SetPowerUI(PowerSystemUI target)
        {
            powerUI = target;
        }

        public void SetTerminal(ApplianceController target)
        {
            terminal = target;
        }

        public void SetRemoteAppliances(ApplianceController engine,
                                        ApplianceController ballast1,
                                        ApplianceController ballast2)
        {
            remoteEngine = engine;
            remoteBallast1 = ballast1;
            remoteBallast2 = ballast2;
        }

        public void SetMotor(PlayerMotor target)
        {
            motor = target;
        }

        public void Open()
        {
            ResumeVisual();
            gameObject.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            EnsureLayout();
            IsOpen = true;
            if (motor != null)
                motor.HoldControl();
            // Paint a frame immediately rather than waiting out the sweep interval.
            nextRadarRefresh = 0f;
        }

        private void EnsureLayout()
        {
            if (panel != null)
                return;
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);
            if (font == null)
                font = CreateFont();
            BuildLayout(transform);
        }

        private void OnDisable()
        {
            IsOpen = false;
            if (motor != null)
                motor.ReleaseControl();
        }

        private void OnDestroy()
        {
            if (!Application.isPlaying)
                return;
            foreach (Sprite sprite in generatedSprites)
            {
                if (sprite == null)
                    continue;
                if (sprite.texture != null)
                    Destroy(sprite.texture);
                Destroy(sprite);
            }
            generatedSprites.Clear();
            thinRingCache.Clear();
            zoneSpriteCache.Clear();
        }

        private void SuspendVisual()
        {
            suspended = true;
            if (blocker != null)
                blocker.SetActive(false);
            if (panel != null)
                panel.SetActive(false);
        }

        private void ResumeVisual()
        {
            suspended = false;
            skipCancelFrame = Time.frameCount;
            if (blocker != null)
                blocker.SetActive(true);
            if (panel != null)
                panel.SetActive(true);
        }

        private void OpenApplianceSub(ApplianceController appliance)
        {
            if (appliance == null || powerUI == null)
                return;
            SuspendVisual();
            powerUI.OpenApplianceSub(appliance, ResumeVisual);
        }

        private void OpenPowerSub()
        {
            if (powerUI == null)
                return;
            SuspendVisual();
            powerUI.OpenDistributionSub(ResumeVisual);
        }

        private void AdjustSonarLevel(int delta)
        {
            if (terminal != null)
                terminal.SetLevel(terminal.Level + delta);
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

        private void Update()
        {
            if (suspended)
                return;
            if (holdAction != null && Time.unscaledTime >= holdNextRepeat)
            {
                holdAction();
                holdNextRepeat = Time.unscaledTime + HoldRepeatInterval;
            }
            if (skipCancelFrame != Time.frameCount && InteractionCancel.Triggered)
            {
                Close();
                return;
            }
            if (Time.unscaledTime < nextRadarRefresh)
                return;
            nextRadarRefresh = Time.unscaledTime + RadarRefreshInterval;
            RefreshTelemetry();
            RefreshRadar();
        }

        // Only reassign a legacy Text when the string actually changed, so an
        // unchanged readout does not dirty the canvas every sweep.
        private static void SetLabel(Text label, string value)
        {
            if (label.text != value)
                label.text = value;
        }

        private void RefreshTelemetry()
        {
            string depthText = environment != null
                ? environment.SubmarineDepth.ToString("0") + " m"
                : "--";
            string speedText;
            if (propulsion != null)
            {
                float speed = propulsion.CurrentSpeed;
                string direction = speed > 0.05f ? "AHEAD"
                    : speed < -0.05f ? "ASTERN" : "STOP";
                speedText = Mathf.Abs(speed).ToString("0.0") + " m/s " + direction;
            }
            else
                speedText = "--";
            SetLabel(telemetryLine1, "DEPTH  " + depthText + "      SPEED  " + speedText);

            string ballast1 = GetBallastPercent("Ballast1");
            string ballast2 = GetBallastPercent("Ballast2");
            SetLabel(telemetryLine2, "BALLAST 1  " + ballast1 + "      BALLAST 2  " + ballast2);
        }

        private string GetBallastPercent(string compartmentId)
        {
            if (environment == null)
                return "--";
            float level = environment.GetCompartmentWaterLevel01(compartmentId);
            return (level * 100f).ToString("0") + "%";
        }

        private float SensorRange
        {
            get
            {
                if (terminal == null || !terminal.IsPowered)
                    return 0f;
                return terminal.Level * MetersPerLevel;
            }
        }

        private void RefreshRadar()
        {
            // Start every sweep with all pooled nodes free; plots below claim them
            // in order and anything left unclaimed is hidden at the end.
            contactPoolUsed = 0;

            float range = SensorRange;
            int currentLevel = terminal != null ? terminal.Level : 0;
            SetLabel(sonarReadout, "SONAR\n" + range.ToString("0") + "m");

            UpdateRingLabels(range);

            float ownDepth = transit != null ? transit.CurrentDepth : 0f;
            float traveled = transit != null ? transit.TraveledDistance : 0f;
            TransitRouteSettings route = transit != null ? transit.CurrentRoute : null;

            // Own boat: a red dot at the hull's true size on the same scale as the
            // contacts. With no live range the ring scale is undefined, so fall back
            // to a plain fixed dot.
            float hullRadius = transit != null ? transit.SubmarineHullRadius : 10f;
            float ownDiameter = range > 0f ? hullRadius * 2f / range * RadarRadius : 14f;
            PlotRadarDot(Vector2.zero, ownDiameter, ownColor, "");

            if (range <= 0f)
            {
                HideUnusedContacts();
                SetLabel(sonarStatus, currentLevel == 0
                    ? "SONAR STANDBY  (PRESS SONAR +)"
                    : "SONAR OFFLINE  (NO POWER)");
                sonarStatus.color = driftColor;
                return;
            }

            if (route != null)
            {
                float targetDistance = (route.TargetDistanceMin + route.TargetDistanceMax) * 0.5f;
                float targetDepth = (route.TargetDepthMin + route.TargetDepthMax) * 0.5f;
                Vector2 targetPos = RadarPosition(targetDistance - traveled,
                    targetDepth - ownDepth, range);
                float targetRadiusPx = route.TargetRadius / range * RadarRadius;
                float centreDistance = targetPos.magnitude;
                if (centreDistance <= RadarRadius + targetRadiusPx)
                {
                    // At least partly inside the scope: draw the real circle and let the
                    // mask clip the part that overflows the edge.
                    PlotRadarRing(targetPos,
                        new Vector2(targetRadiusPx * 2f, targetRadiusPx * 2f),
                        targetColor, "TARGET");
                }
                else
                {
                    // Fully outside: a fixed-size dot on the scope edge marks its bearing.
                    Vector2 edgePos = targetPos / centreDistance
                        * (RadarRadius - EdgeDotInset);
                    PlotRadarDot(edgePos, EdgeDotDiameter, targetColor, "TARGET");
                }
            }

            if (transit != null)
            {
                transit.GetContacts(range, contactBuffer);
                foreach (TransitEventSpec contact in contactBuffer)
                {
                    float relative = contact.Distance - traveled;
                    Vector2 position = RadarPosition(relative,
                        contact.Depth - ownDepth, range);
                    if (contact.Radius > 0f)
                    {
                        // Creature or loot: a round dot at true size.
                        float diameterPx = contact.Radius * 2f / range * RadarRadius;
                        PlotRadarDot(position, diameterPx, contactColor, "");
                    }
                    else
                    {
                        PlotRadarPolygon(position,
                            contact.ZoneVertices, range,
                            contact.Type == TransitHazardType.Rock ? rockColor : contactColor);
                    }
                }
            }

            HideUnusedContacts();
            if (transit != null && transit.InTargetZone)
            {
                SetLabel(sonarStatus, "IN TARGET ZONE - SEAL LEAKS AND USE THE AIRLOCK");
                sonarStatus.color = targetColor;
            }
            else
            {
                SetLabel(sonarStatus, "RANGE " + range.ToString("0") + "m");
                sonarStatus.color = telemetryColor;
            }
        }

        private void UpdateRingLabels(float range)
        {
            if (Mathf.Approximately(range, ringLabelRange))
                return;
            ringLabelRange = range;
            float step = range / RingCount;
            for (int i = 0; i < RingCount; i++)
                ringLabels[i].text = range > 0f
                    ? (step * (i + 1)).ToString("0.0")
                    : "";
        }

        // Flat plot: left is ahead, up is shallower, down is deeper. Both axes share one
        // scale, so a fixed outline stays fixed and a sphere stays a circle. Positions are
        // not clamped; the circular mask clips whatever falls outside the scope.
        private Vector2 RadarPosition(float relativeDistance, float depthDelta, float range)
        {
            float scale = RadarRadius / range;
            return new Vector2(-relativeDistance * scale, -depthDelta * scale);
        }

        // Claim the next pooled graphic, growing the pool on the busiest sweep.
        private RadarContact AcquireContact()
        {
            RadarContact contact;
            if (contactPoolUsed < contactPool.Count)
            {
                contact = contactPool[contactPoolUsed];
            }
            else
            {
                GameObject node = new GameObject("Contact");
                node.transform.SetParent(contactsLayer, false);
                // Adding the Graphic first upgrades the Transform to a RectTransform.
                Image nodeImage = node.AddComponent<Image>();
                contact = new RadarContact
                {
                    Rect = (RectTransform)node.transform,
                    Image = nodeImage
                };
                GameObject labelNode = new GameObject("Label");
                labelNode.transform.SetParent(node.transform, false);
                Text label = labelNode.AddComponent<Text>();
                label.font = font;
                label.fontSize = 11;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.raycastTarget = false;
                contact.Label = label;
                contactPool.Add(contact);
            }
            contactPoolUsed++;
            contact.Image.gameObject.SetActive(true);
            return contact;
        }

        // Nodes not claimed by this sweep stay hidden until a busier one reuses them.
        private void HideUnusedContacts()
        {
            for (int i = contactPoolUsed; i < contactPool.Count; i++)
                contactPool[i].Image.gameObject.SetActive(false);
        }

        private void SetContactLabel(RadarContact contact, string text, Color color,
                                      Vector2 localPosition, Vector2 size)
        {
            Text label = contact.Label;
            if (string.IsNullOrEmpty(text))
            {
                label.gameObject.SetActive(false);
                return;
            }
            label.gameObject.SetActive(true);
            SetLabel(label, text);
            label.color = color;
            label.rectTransform.anchoredPosition = localPosition;
            label.rectTransform.sizeDelta = size;
        }

        private void PlotRadarDot(Vector2 localPosition, float diameter,
                                   Color color, string label)
        {
            RadarContact contact = AcquireContact();
            Image image = contact.Image;
            image.sprite = circleSprite;
            image.color = color;
            image.raycastTarget = false;
            contact.Rect.localScale = Vector3.one;
            contact.Rect.sizeDelta = new Vector2(diameter, diameter);
            contact.Rect.anchoredPosition = localPosition;
            SetContactLabel(contact, label, new Color(0.75f, 0.9f, 0.9f),
                new Vector2(0f, -diameter * 0.5f - 8f), new Vector2(110f, 14f));
        }

        private void PlotRadarRing(Vector2 localPosition,
                                    Vector2 size, Color color, string label)
        {
            RadarContact contact = AcquireContact();
            Image image = contact.Image;
            image.sprite = GetThinRingSprite(size.x);
            image.raycastTarget = false;
            image.color = color;
            contact.Rect.localScale = Vector3.one;
            contact.Rect.sizeDelta = size;
            contact.Rect.anchoredPosition = localPosition;
            SetContactLabel(contact, label, color,
                new Vector2(0f, -size.y * 0.5f - 8f), new Vector2(110f, 14f));
        }

        private void PlotRadarPolygon(Vector2 localPosition,
                                      Vector2[] zoneVertices, float range,
                                      Color color)
        {
            if (zoneVertices == null || zoneVertices.Length < 3)
                return;
            // The radar draws -distance to the right and -depth downwards, so the outline is
            // baked mirrored on both axes; the sprite then matches the radar frame exactly.
            Vector2[] spriteVertices = new Vector2[zoneVertices.Length];
            Vector2 first = new Vector2(-zoneVertices[0].x, -zoneVertices[0].y);
            spriteVertices[0] = first;
            float minX = first.x;
            float maxX = first.x;
            float minY = first.y;
            float maxY = first.y;
            for (int i = 1; i < zoneVertices.Length; i++)
            {
                Vector2 spriteVertex = new Vector2(-zoneVertices[i].x, -zoneVertices[i].y);
                spriteVertices[i] = spriteVertex;
                minX = Mathf.Min(minX, spriteVertex.x);
                maxX = Mathf.Max(maxX, spriteVertex.x);
                minY = Mathf.Min(minY, spriteVertex.y);
                maxY = Mathf.Max(maxY, spriteVertex.y);
            }
            Vector2 min = new Vector2(minX - 1f, minY - 1f);
            Vector2 max = new Vector2(maxX + 1f, maxY + 1f);
            int width = Mathf.Max(2, Mathf.CeilToInt(max.x - min.x));
            int height = Mathf.Max(2, Mathf.CeilToInt(max.y - min.y));
            float scale = RadarRadius / range;
            RadarContact contact = AcquireContact();
            Image image = contact.Image;
            image.sprite = GetZoneSprite(spriteVertices, min, width, height);
            image.raycastTarget = false;
            image.color = new Color(color.r, color.g, color.b, 0.55f);
            contact.Rect.sizeDelta = new Vector2(width, height);
            contact.Rect.localScale = new Vector3(scale, scale, 1f);
            Vector2 centre = (min + max) * 0.5f;
            contact.Rect.anchoredPosition = localPosition
                + new Vector2(centre.x * scale, centre.y * scale);
            SetContactLabel(contact, "", Color.white, Vector2.zero, Vector2.zero);
        }

        // Zone outline baked once at 1 px per metre, then scaled at draw time.
        private Sprite GetZoneSprite(Vector2[] zoneVertices, Vector2 min,
                                     int width, int height)
        {
            int key = width * 100000 + height;
            for (int i = 0; i < zoneVertices.Length; i++)
                key = key * 31 + Mathf.RoundToInt(zoneVertices[i].x * 4f)
                    + Mathf.RoundToInt(zoneVertices[i].y * 8f) * 7;
            Sprite sprite;
            if (zoneSpriteCache.TryGetValue(key, out sprite))
                return sprite;
            Color32 filled = new Color32(255, 255, 255, 255);
            Color32 empty = new Color32(0, 0, 0, 0);
            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool inside = IsInsideZone(zoneVertices,
                        min.x + x + 0.5f, min.y + y + 0.5f);
                    pixels[y * width + x] = inside ? filled : empty;
                }
            }
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply();
            sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f), 1f);
            zoneSpriteCache.Add(key, sprite);
            generatedSprites.Add(sprite);
            return sprite;
        }

        private static bool IsInsideZone(Vector2[] vertices, float pointX, float pointY)
        {
            bool inside = false;
            int count = vertices.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2 a = vertices[i];
                Vector2 b = vertices[j];
                if ((a.y > pointY) == (b.y > pointY))
                    continue;
                if (pointX < (b.x - a.x) * (pointY - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private Sprite GetThinRingSprite(float diameter)
        {
            int key = Mathf.Max(1, Mathf.RoundToInt(diameter));
            Sprite sprite;
            if (!thinRingCache.TryGetValue(key, out sprite))
            {
                sprite = CreateThinRingSprite(key, RingPixelThickness, 128);
                thinRingCache.Add(key, sprite);
                generatedSprites.Add(sprite);
            }
            return sprite;
        }

        public static NavigationUI CreateDefault(Transform parent)
        {
            GameObject root = new GameObject("NavigationUI");
            root.transform.SetParent(parent, false);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            root.AddComponent<GraphicRaycaster>();

            NavigationUI ui = root.AddComponent<NavigationUI>();
            if (ui.panel == null)
            {
                ui.font = CreateFont();
                ui.BuildLayout(root.transform);
            }
            root.SetActive(false);
            return ui;
        }

        static Font CreateFont()
        {
            return Resources.Load<Font>("Inter-Regular");
        }

        private void BuildLayout(Transform root)
        {
            circleSprite = CreateFilledCircleSprite(128);
            generatedSprites.Add(circleSprite);

            blocker = new GameObject("Blocker");
            blocker.transform.SetParent(root, false);
            Image blockerImage = blocker.AddComponent<Image>();
            blockerImage.color = new Color(0f, 0f, 0f, 0.65f);
            blockerImage.rectTransform.sizeDelta = new Vector2(4000f, 4000f);

            panel = new GameObject("Panel");
            panel.transform.SetParent(root, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.06f, 0.09f, 0.12f);
            panelImage.rectTransform.sizeDelta = new Vector2(800f, 760f);

            CreateText(panel.transform, "NAVIGATION / SONAR", 30, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0f, 352f),
                new Vector2(500f, 38f));

            CreateButton(panel.transform, "POWER", 315f, 352f,
                () => OpenPowerSub());

            BuildRadar(panel.transform);

            telemetryLine1 = CreateText(panel.transform, "", 18, telemetryColor,
                TextAnchor.MiddleCenter, new Vector2(0f, -246f),
                new Vector2(752f, 24f));
            telemetryLine2 = CreateText(panel.transform, "", 18, telemetryColor,
                TextAnchor.MiddleCenter, new Vector2(0f, -272f),
                new Vector2(752f, 24f));

            CreateHoldButton(panel.transform, "SONAR -", -315f, -310f,
                () => AdjustSonarLevel(-1));
            sonarReadout = CreateText(panel.transform, "SONAR\n--", 13, accentColor,
                TextAnchor.MiddleCenter, new Vector2(-189f, -310f),
                new Vector2(110f, 40f));
            CreateHoldButton(panel.transform, "SONAR +", -63f, -310f,
                () => AdjustSonarLevel(1));
            CreateButton(panel.transform, "ENGINE", 63f, -310f,
                () => OpenApplianceSub(remoteEngine));
            CreateButton(panel.transform, "BALLAST PUMP 1", 189f, -310f,
                () => OpenApplianceSub(remoteBallast1));
            CreateButton(panel.transform, "BALLAST PUMP 2", 315f, -310f,
                () => OpenApplianceSub(remoteBallast2));

            CreateWideButton(panel.transform, "CLOSE  (RIGHT CLICK / ESC)",
                0f, -350f, Close);
        }

        private void BuildRadar(Transform parent)
        {
            GameObject radar = new GameObject("Radar");
            radar.transform.SetParent(parent, false);
            RectTransform radarRect = radar.AddComponent<RectTransform>();
            radarRect.anchoredPosition = new Vector2(0f, RadarCenterY);
            radarRect.sizeDelta = new Vector2(RadarRadius * 2f, RadarRadius * 2f);

            CreateBar(radar.transform, new Vector2(2f, RadarRadius * 2f),
                Vector2.zero, crossColor);
            CreateBar(radar.transform, new Vector2(RadarRadius * 2f, 2f),
                Vector2.zero, crossColor);

            GameObject rings = new GameObject("Rings");
            rings.transform.SetParent(radar.transform, false);
            ringsLayer = rings.AddComponent<RectTransform>();
            ringsLayer.anchoredPosition = Vector2.zero;
            ringsLayer.sizeDelta = Vector2.zero;
            ringLabelRange = -1f;
            // Ring distance labels sit on an invisible radial line 25 degrees
            // counter-clockwise from due right, just outside their own ring.
            float labelAngle = 25f * Mathf.Deg2Rad;
            Vector2 labelDir = new Vector2(Mathf.Cos(labelAngle), Mathf.Sin(labelAngle));
            for (int i = 1; i <= RingCount; i++)
            {
                float diameter = (float)i / RingCount * RadarRadius * 2f;
                GameObject ring = new GameObject("Ring_" + i);
                ring.transform.SetParent(ringsLayer, false);
                Sprite ringSprite = CreateThinRingSprite(diameter, RingPixelThickness, 512);
                generatedSprites.Add(ringSprite);
                Image image = ring.AddComponent<Image>();
                image.sprite = ringSprite;
                image.color = ringColor;
                image.raycastTarget = false;
                image.rectTransform.sizeDelta = new Vector2(diameter, diameter);
                ringLabels[i - 1] = CreateText(ring.transform, "", 11, ringColor,
                    TextAnchor.MiddleCenter, labelDir * (diameter * 0.5f + 9f),
                    new Vector2(70f, 14f));
            }

            CreateText(radar.transform, "SHALLOW", 11, ringColor,
                TextAnchor.MiddleCenter, new Vector2(0f, RadarRadius * 0.62f),
                new Vector2(70f, 14f));
            CreateText(radar.transform, "DEEP", 11, ringColor,
                TextAnchor.MiddleCenter, new Vector2(0f, -RadarRadius * 0.62f),
                new Vector2(60f, 14f));
            CreateText(radar.transform, "FORWARD", 11, ringColor,
                TextAnchor.MiddleCenter, new Vector2(-RadarRadius * 0.62f, 0f),
                new Vector2(80f, 14f));
            CreateText(radar.transform, "BACKWARD", 11, ringColor,
                TextAnchor.MiddleCenter, new Vector2(RadarRadius * 0.62f, 0f),
                new Vector2(80f, 14f));

            GameObject contacts = new GameObject("Contacts");
            // Stencil mask clips every contact graphic to the outer radar circle, so a
            // shape half inside the scope only renders its inside part.
            GameObject clip = new GameObject("ContactsClip");
            clip.transform.SetParent(radar.transform, false);
            RectTransform clipRect = clip.AddComponent<RectTransform>();
            clipRect.anchoredPosition = Vector2.zero;
            clipRect.sizeDelta = new Vector2(RadarRadius * 2f, RadarRadius * 2f);
            Image clipImage = clip.AddComponent<Image>();
            // High-res mask texture: a low-res one leaves jagged steps on the scope edge.
            clipImage.sprite = CreateFilledCircleSprite(512);
            generatedSprites.Add(clipImage.sprite);
            clipImage.raycastTarget = false;
            Mask clipMask = clip.AddComponent<Mask>();
            clipMask.showMaskGraphic = false;
            contacts.transform.SetParent(clip.transform, false);
            contactsLayer = contacts.AddComponent<RectTransform>();
            contactsLayer.anchoredPosition = Vector2.zero;
            contactsLayer.sizeDelta = Vector2.zero;

            sonarStatus = CreateText(radar.transform, "", 13, telemetryColor,
                TextAnchor.MiddleCenter, new Vector2(0f, -RadarRadius + 18f),
                new Vector2(RadarRadius * 1.9f, 18f));
        }

        private static Sprite CreateFilledCircleSprite(int size)
        {
            float radiusOuter = size * 0.5f - 2f;
            float center = (size - 1) * 0.5f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            Color32 white32 = new Color32(255, 255, 255, 255);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    pixels[y * size + x] = dx * dx + dy * dy <= radiusOuter * radiusOuter
                        ? white32 : new Color32(0, 0, 0, 0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture,
                new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateThinRingSprite(float renderedDiameter,
                                                    float pixelThickness, int size)
        {
            float center = (size - 1) * 0.5f;
            float radiusOuter = center - 2f;
            float band = pixelThickness * size / Mathf.Max(1f, renderedDiameter);
            if (band < 1f)
                band = 1f;
            float radiusInner = radiusOuter - band;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            Color32 white32 = new Color32(255, 255, 255, 255);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    pixels[y * size + x] = distance <= radiusOuter && distance >= radiusInner
                        ? white32 : new Color32(0, 0, 0, 0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture,
                new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private Image CreateButton(Transform parent, string content,
                                    float x, float y, Action action, int textSize = 14)
        {
            GameObject node = new GameObject("Button_" + content);
            node.transform.SetParent(parent, false);
            Image image = node.AddComponent<Image>();
            image.color = buttonColor;
            image.rectTransform.sizeDelta = new Vector2(120f, 40f);
            image.rectTransform.anchoredPosition = new Vector2(x, y);
            Button button = node.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action?.Invoke());
            CreateText(node.transform, content, textSize, accentColor,
                TextAnchor.MiddleCenter, Vector2.zero,
                new Vector2(116f, 40f));
            return image;
        }

        // A normal button that also repeats its action while held down.
        private void CreateHoldButton(Transform parent, string content,
                                      float x, float y, Action action)
        {
            Image image = CreateButton(parent, content, x, y, action);
            EventTrigger trigger = image.gameObject.AddComponent<EventTrigger>();
            AddHoldEntry(trigger, EventTriggerType.PointerDown, () => BeginHold(action));
            AddHoldEntry(trigger, EventTriggerType.PointerUp, EndHold);
            AddHoldEntry(trigger, EventTriggerType.PointerExit, EndHold);
        }

        private static void AddHoldEntry(EventTrigger trigger, EventTriggerType type,
                                         UnityEngine.Events.UnityAction callback)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry();
            entry.eventID = type;
            entry.callback.AddListener(data => callback());
            trigger.triggers.Add(entry);
        }

        private void CreateWideButton(Transform parent, string content,
                                      float x, float y, Action action)
        {
            GameObject node = new GameObject("Button_Close");
            node.transform.SetParent(parent, false);
            Image image = node.AddComponent<Image>();
            image.color = buttonColor;
            image.rectTransform.sizeDelta = new Vector2(752f, 36f);
            image.rectTransform.anchoredPosition = new Vector2(x, y);
            Button button = node.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => action?.Invoke());
            CreateText(node.transform, content, 16, accentColor,
                TextAnchor.MiddleCenter, Vector2.zero,
                new Vector2(748f, 36f));
        }

        private static void CreateBar(Transform parent, Vector2 size,
                                      Vector2 position, Color color)
        {
            GameObject bar = new GameObject("Bar");
            bar.transform.SetParent(parent, false);
            Image image = bar.AddComponent<Image>();
            image.color = color;
            image.rectTransform.sizeDelta = size;
            image.rectTransform.anchoredPosition = position;
        }

        Text CreateText(Transform parent, string content, int textSize,
                        Color color, TextAnchor anchor,
                        Vector2 position, Vector2 sizeDelta)
        {
            GameObject node = new GameObject("Text");
            node.transform.SetParent(parent, false);
            Text text = node.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = textSize;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.sizeDelta = sizeDelta;
            text.rectTransform.anchoredPosition = position;
            return text;
        }
    }
}
