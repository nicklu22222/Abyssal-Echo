using System.Collections.Generic;
using System.Text;
using AbyssalEcho.Environment;
using AbyssalEcho.Power;
using AbyssalEcho.Propulsion;
using AbyssalEcho.RoleB;
using AbyssalEcho.RoleC;
using AbyssalEcho.Transit;
using UnityEngine;

namespace AbyssalEcho.Events
{
    // Runs the scripted voyage as a DAG: every node unlocks when the nodes listed
    // in Requires are finished, and each node carries its own parts (story beats,
    // timed hazards and checklist tasks). Tasks stay highlighted and listed on the
    // HUD until their check holds, then the node unlocks the next branch.
    // Hazards re-arm after loading a station save; story beats are shown once per voyage.
    [DisallowMultipleComponent, DefaultExecutionOrder(110)]
    public class VoyageEventDirector : MonoBehaviour
    {
        [SerializeField] private RoleBGameController controller;
        [SerializeField] private FloodingEnvironmentController environment;
        [SerializeField] private TransitDirector transit;
        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private SubmarinePropulsion propulsion;
        [SerializeField] private FlashlightToggle flashlight;
        private JunctionBox[] junctionBoxes;
        [SerializeField] private StationRadioLog[] dockingLogs = VoyageEventScript.DefaultDockingLogs();
        [SerializeField, TextArea(2, 6)] private string deliveryLog = VoyageEventScript.DeliveryLog;
        [SerializeField] private string perfectGradeLine = VoyageEventScript.PerfectGradeLine;
        [SerializeField, Min(1)] private int consoleLines = 4;

        private QuestNode[] nodes = QuestScript.DefaultNodes();
        private readonly HashSet<string> completed = new HashSet<string>();
        private readonly HashSet<string> fired = new HashSet<string>();
        private readonly HashSet<string> seenStory = new HashSet<string>();
        private readonly HashSet<string> armed = new HashSet<string>();
        private readonly HashSet<string> satisfiedTasks = new HashSet<string>();
        private readonly Dictionary<string, bool> taskStates = new Dictionary<string, bool>();
        private readonly HashSet<string> highlighted = new HashSet<string>();
        private readonly List<string> console = new List<string>();
        private readonly List<string> trippedRooms = new List<string>();
        private readonly List<InteractableHint> hints = new List<InteractableHint>();
        private string checklist = "";
        private float nextChecklistTime;
        private int run;
        private int runLoot;
        private float transitSeconds;
        private float routeMileage;
        private bool active, subscribed;
        private bool breakerToggled;
        private VoyageMode lastMode = VoyageMode.Menu;

        public int Run { get { return run; } }
        public float TransitSeconds { get { return transitSeconds; } }

        public void Configure(RoleBGameController newController, FloodingEnvironmentController newEnvironment,
            TransitDirector newTransit, PowerSystem newPowerSystem, SubmarinePropulsion newPropulsion)
        {
            Unsubscribe();
            controller = newController; environment = newEnvironment; transit = newTransit;
            powerSystem = newPowerSystem; propulsion = newPropulsion;
            if (isActiveAndEnabled) Subscribe();
        }

        private void Awake()
        {
            if (controller == null) controller = FindFirstObjectByType<RoleBGameController>();
            if (environment == null) environment = FindFirstObjectByType<FloodingEnvironmentController>();
            if (transit == null) transit = FindFirstObjectByType<TransitDirector>();
            if (powerSystem == null) powerSystem = FindFirstObjectByType<PowerSystem>();
            if (propulsion == null) propulsion = FindFirstObjectByType<SubmarinePropulsion>();
            if (flashlight == null) flashlight = FindFirstObjectByType<FlashlightToggle>();
            junctionBoxes = FindObjectsByType<JunctionBox>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (nodes == null || nodes.Length == 0) nodes = QuestScript.DefaultNodes();
            if (dockingLogs == null || dockingLogs.Length < 3)
                dockingLogs = VoyageEventScript.DefaultDockingLogs();
        }

        private void OnEnable() { Subscribe(); }
        private void OnDisable() { Unsubscribe(); }

        private void Subscribe()
        {
            if (subscribed || controller == null) return;
            controller.TransitStarted += OnTransitStarted;
            controller.SaveLoaded += OnSaveLoaded;
            controller.SnapshotPublishing += Decorate;
            if (transit != null) transit.LootCollected += OnLootCollected;
            if (powerSystem != null && powerSystem.Panel != null)
                powerSystem.Panel.BreakerToggled += OnBreakerToggled;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed) return;
            if (controller != null)
            {
                controller.TransitStarted -= OnTransitStarted;
                controller.SaveLoaded -= OnSaveLoaded;
                controller.SnapshotPublishing -= Decorate;
                if (transit != null) transit.LootCollected -= OnLootCollected;
            }
            if (powerSystem != null && powerSystem.Panel != null)
                powerSystem.Panel.BreakerToggled -= OnBreakerToggled;
            subscribed = false;
        }

        private void OnTransitStarted(int newRun)
        {
            if (newRun == 1) ResetVoyage();
            if (controller.ReadSnapshot().GameMode == VoyageGameMode.Endless) return;
            BeginRun(newRun);
        }

        private void OnSaveLoaded(int loadedRun)
        {
            if (controller.ReadSnapshot().GameMode == VoyageGameMode.Endless) return;
            BeginRun(loadedRun);
            Post("ECHO", "Station save loaded. Resuming from {from}.");
        }

        private void BeginRun(int newRun)
        {
            RestoreTrippedRooms();
            run = newRun;
            runLoot = 0;
            breakerToggled = false;
            transitSeconds = 0f;
            routeMileage = 0f;
            completed.Clear();
            fired.Clear();
            armed.Clear();
            satisfiedTasks.Clear();
            taskStates.Clear();
            checklist = "";
            nextChecklistTime = 0f;
            CollectHints();
            active = true;
        }

        private void ResetVoyage()
        {
            RestoreTrippedRooms();
            completed.Clear(); fired.Clear(); seenStory.Clear(); console.Clear();
            armed.Clear();
            satisfiedTasks.Clear();
            taskStates.Clear();
            checklist = "";
            highlighted.Clear();
            SetAllHints(false);
            active = false; run = 0; transitSeconds = 0f; routeMileage = 0f; breakerToggled = false;
        }

        private void OnLootCollected(int scrap, int rods, int kits)
        {
            runLoot++;
        }

        private void OnBreakerToggled(string roomId)
        {
            breakerToggled = true;
        }

        private void Update()
        {
            if (controller == null || controller.Simulation == null) return;
            VoyageSnapshot state = controller.ReadSnapshot();
            if (state.Mode == VoyageMode.Menu && lastMode != VoyageMode.Menu) ResetVoyage();
            lastMode = state.Mode;
            if (!active || !controller.Simulation.IsRunning || state.Paused) return;

            transitSeconds += Time.deltaTime;
            if (transit != null && transit.TraveledDistance > routeMileage)
                routeMileage = transit.TraveledDistance;
            Evaluate(state);

            if (Time.unscaledTime >= nextChecklistTime)
            {
                nextChecklistTime = Time.unscaledTime + 0.1f;
                checklist = BuildChecklist(state);
            }
            ApplyHints(state);
        }

        // ---------------------------------------------------------------- graph

        private void Evaluate(VoyageSnapshot state)
        {
            TrackTaskCompletion(state);
            float distance = RouteDistance;
            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int i = 0; i < nodes.Length; i++)
                {
                    QuestNode node = nodes[i];
                    if (node == null || completed.Contains(node.Id)) continue;
                    if (!MatchesRun(node)) continue;
                    if (!Unlocked(node)) continue;
                    Arm(node, state);
                    RunParts(node, distance, state);
                    if (NodeDone(node, state))
                    {
                        completed.Add(node.Id);
                        if (node.Id == "r1.record" || node.Id == "r2.record"
                            || node.Id == "r3.record" || node.Id == "r4.reply")
                            controller.Simulation.SetStoryFlag(node.Id);
                        changed = true;
                    }
                }
            }
        }

        private bool MatchesRun(QuestNode node)
        {
            return node.Run == 0 || node.Run == run;
        }

        private bool Unlocked(QuestNode node)
        {
            if (node.Requires == null) return true;
            for (int i = 0; i < node.Requires.Length; i++)
            {
                string required = node.Requires[i];
                if (required.StartsWith("flag:"))
                {
                    if (!controller.Simulation.HasStoryFlag(required.Substring(5))) return false;
                }
                else if (!completed.Contains(required))
                    return false;
            }
            return true;
        }

        private void TrackTaskCompletion(VoyageSnapshot state)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                QuestNode node = nodes[i];
                if (node == null || completed.Contains(node.Id) || !MatchesRun(node)) continue;
                bool unlocked = Unlocked(node);
                for (int p = 0; p < node.Parts.Length; p++)
                {
                    QuestPart part = node.Parts[p];
                    if (part == null || part.Kind != QuestPartKind.Task) continue;
                    bool now = Holds(part.Check, part.Target, state);
                    bool previous;
                    if (!taskStates.TryGetValue(part.Id, out previous)) previous = now;
                    bool track = part.Gate == QuestCheck.None || (unlocked && IsArmed(part));
                    if (track && now && (unlocked || !previous)) satisfiedTasks.Add(part.Id);
                    taskStates[part.Id] = now;
                }
            }
        }

        private bool TaskDone(QuestPart part, VoyageSnapshot state)
        {
            if (satisfiedTasks.Contains(part.Id)) return true;
            if (!Holds(part.Check, part.Target, state)) return false;
            satisfiedTasks.Add(part.Id);
            return true;
        }

        // A gated part stays hidden until its gate has held once. A breach task only
        // enters the checklist after the breach is actually open, and a power task
        // only after the bus has actually tripped.
        private void Arm(QuestNode node, VoyageSnapshot state)
        {
            for (int i = 0; i < node.Parts.Length; i++)
            {
                QuestPart part = node.Parts[i];
                if (part == null || part.Gate == QuestCheck.None) continue;
                if (armed.Contains(part.Id)) continue;
                if (Holds(part.Gate, part.Target, state)) armed.Add(part.Id);
            }
        }

        private bool IsArmed(QuestPart part)
        {
            return part.Gate == QuestCheck.None || armed.Contains(part.Id);
        }

        private void RunParts(QuestNode node, float distance, VoyageSnapshot state)
        {
            for (int i = 0; i < node.Parts.Length; i++)
            {
                QuestPart part = node.Parts[i];
                if (part == null || fired.Contains(part.Id)) continue;

                if (part.Kind == QuestPartKind.Story)
                {
                    if (!Due(part, distance)) continue;
                    if (seenStory.Contains(part.Id))
                    {
                        fired.Add(part.Id);
                        continue;
                    }
                    if (!Holds(part.Check, part.Target, state))
                    {
                        // A timed hint is only useful at its moment; a gated story
                        // beat waits until its gate opens.
                        if (part.Trigger != QuestTrigger.Condition) fired.Add(part.Id);
                        continue;
                    }
                    Post(part.Speaker, part.Text);
                    fired.Add(part.Id);
                    if (part.Story) seenStory.Add(part.Id);
                }
                else if (part.Kind == QuestPartKind.Hazard)
                {
                    if (!Due(part, distance)) continue;
                    if (!Holds(part.Gate, part.Target, state)) continue;
                    FireHazard(part);
                    fired.Add(part.Id);
                }
            }
        }

        private bool NodeDone(QuestNode node, VoyageSnapshot state)
        {
            for (int i = 0; i < node.Parts.Length; i++)
            {
                QuestPart part = node.Parts[i];
                if (part == null) continue;
                if (part.Kind == QuestPartKind.Task)
                {
                    if (!IsArmed(part)) return false;
                    if (!TaskDone(part, state)) return false;
                }
                else if (part.Kind == QuestPartKind.Story)
                {
                    // A timed story beat belongs to its node, so the node waits for
                    // it. A condition beat may never happen and never blocks.
                    if (part.Trigger != QuestTrigger.Condition && !fired.Contains(part.Id)) return false;
                }
                else if (part.Kind == QuestPartKind.Hazard)
                {
                    if (!fired.Contains(part.Id)) return false;
                }
            }
            return true;
        }

        // Furthest metres reached along the route this run. Reversing does not
        // give mileage back, so a trigger never rewinds once it has passed.
        private float RouteDistance
        {
            get { return routeMileage; }
        }

        private bool Due(QuestPart part, float distance)
        {
            if (part.Trigger == QuestTrigger.Seconds) return transitSeconds >= part.At;
            if (part.Trigger == QuestTrigger.Distance) return distance >= part.At;
            return true;
        }

        private bool Holds(QuestCheck check, string target, VoyageSnapshot state)
        {
            int openLeaks = environment != null ? environment.TotalOpenLeakCount : state.ActiveLeaks;
            switch (check)
            {
                case QuestCheck.FlashlightOn:
                    return flashlight != null && flashlight.IsOn;
                case QuestCheck.BreakerToggled:
                    return breakerToggled;
                case QuestCheck.AllBreakersClosed:
                    return powerSystem != null && powerSystem.Panel != null &&
                        powerSystem.Panel.AllBreakersClosed();
                case QuestCheck.ReactorRunning:
                    return powerSystem != null && powerSystem.Reactor != null &&
                        GameplayGuidance.ReactorReady(powerSystem.Reactor.ActiveRodCount, powerSystem.Reactor.Gear);
                case QuestCheck.Underway:
                    return transit != null && transit.TraveledDistance >= 10f &&
                        (propulsion == null || Mathf.Abs(propulsion.CurrentSpeed) >= 0.1f);
                case QuestCheck.LeaksOpen:
                    return openLeaks > 0;
                case QuestCheck.LeaksSealed:
                    if (string.IsNullOrEmpty(target)) return openLeaks == 0;
                    return environment != null && !environment.IsLeakOpen(target);
                case QuestCheck.LeakOpen:
                    return environment != null && environment.IsLeakOpen(target);
                case QuestCheck.RoomPowered:
                    return powerSystem != null && powerSystem.Panel != null &&
                        powerSystem.Panel.IsRoomPowered(target);
                case QuestCheck.RoomUnpowered:
                    return powerSystem != null && powerSystem.Panel != null &&
                        !powerSystem.Panel.IsRoomPowered(target);
                case QuestCheck.InTargetZone:
                    return transit != null && transit.InTargetZone;
                case QuestCheck.Docked:
                    return GameplayGuidance.HasDocked(state);
                case QuestCheck.HullDamaged:
                    return state.Hull01 < 0.9f;
                case QuestCheck.CapacitorsOnGrid:
                    return powerSystem != null && powerSystem.CapacitorsOnGrid;
                case QuestCheck.CompartmentDrained:
                    return environment != null && environment.GetCompartmentWaterLevel(target) < 0.15f;
                case QuestCheck.CompartmentFlooded:
                    return environment != null && environment.GetCompartmentWaterLevel(target) >= 0.9f;
                case QuestCheck.CompartmentWet:
                    return environment != null && environment.GetCompartmentWaterLevel(target) >= 0.25f;
                case QuestCheck.HatchOpen:
                    return environment != null && environment.IsWaterOpeningOpen(target);
                case QuestCheck.PumpRunning:
                    return powerSystem != null && powerSystem.GetApplianceLevel01(target, "Pump") > 0f;
                case QuestCheck.PumpAtMax:
                    return powerSystem != null && powerSystem.GetApplianceLevel01(target, "Pump") >= 0.99f;
                case QuestCheck.JunctionRepaired:
                    if (junctionBoxes == null) return false;
                    foreach (JunctionBox box in junctionBoxes)
                        if (box != null && box.RoomId == target)
                            return !box.IsBroken;
                    return false;
                case QuestCheck.TankFull:
                    return environment != null && environment.TankCapacity > 0f
                        && environment.TankMoles >= environment.TankCapacity * 0.95f;
                case QuestCheck.LootCollected:
                    return runLoot > 0;
                case QuestCheck.SilentReply:
                    return transit != null && transit.InTargetZone && !state.SonarActive;
                default:
                    return true;
            }
        }

        private void FireHazard(QuestPart part)
        {
            if (part.Action == QuestAction.OpenLeak)
            {
                if (environment == null || !environment.OpenLeak(part.Target))
                    Debug.LogWarning("Quest " + part.Id + ": leak not found or already open: " + part.Target, this);
            }
            else if (part.Action == QuestAction.TripRoom)
            {
                PowerDistributionPanel panel = powerSystem != null ? powerSystem.Panel : null;
                if (panel == null || !panel.IsRoomPowered(part.Target)) return;
                panel.ToggleRoom(part.Target);
                if (!trippedRooms.Contains(part.Target)) trippedRooms.Add(part.Target);
            }
            if (!string.IsNullOrEmpty(part.Text)) Post(part.Speaker, part.Text);
        }

        private void RestoreTrippedRooms()
        {
            PowerDistributionPanel panel = powerSystem != null ? powerSystem.Panel : null;
            if (panel != null)
                foreach (string room in trippedRooms)
                    if (!panel.IsRoomPowered(room)) panel.ToggleRoom(room);
            trippedRooms.Clear();
        }

        // ------------------------------------------------------------ checklist

        private string BuildChecklist(VoyageSnapshot state)
        {
            // Show the opening action immediately, even while the initial radio
            // lines are playing. Other goals still obey the existing quest graph.
            if (run == 1 && !completed.Contains("r1.flashlight") && (flashlight == null || !flashlight.IsOn))
                return GameplayGuidance.ForTask(new QuestPart { Id = "r1.flashlight.task" }, false, state.ToStation);
            QuestPart optional = null;
            for (int i = 0; i < nodes.Length; i++)
            {
                QuestNode node = nodes[i];
                if (node == null || completed.Contains(node.Id)) continue;
                if (!MatchesRun(node) || !Unlocked(node)) continue;
                for (int p = 0; p < node.Parts.Length; p++)
                {
                    QuestPart part = node.Parts[p];
                    if (part == null || part.Kind != QuestPartKind.Task) continue;
                    if (!IsArmed(part)) continue;
                    if (TaskDone(part, state)) continue;
                    if (part.Text.StartsWith("OPTIONAL:"))
                    {
                        if (optional == null) optional = part;
                        continue;
                    }
                    return GameplayGuidance.ForTask(part, transit != null && transit.InTargetZone, state.ToStation);
                }
            }
            // Optional records must not replace the route objective while
            // distance-triggered required events are still waiting to activate.
            if (transit != null && transit.InTargetZone && optional != null)
                return GameplayGuidance.ForTask(optional, true, state.ToStation);
            return GameplayGuidance.Travel(state.ToStation);
        }

        private string Fill(string text, VoyageSnapshot state)
        {
            if (string.IsNullOrEmpty(text) || state == null) return text;
            return text.Replace("{from}", state.FromStation).Replace("{to}", state.ToStation);
        }

        // --------------------------------------------------------------- hints

        private void CollectHints()
        {
            hints.Clear();
            InteractableHint[] found = FindObjectsByType<InteractableHint>(FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
                if (found[i] != null) hints.Add(found[i]);
        }

        private void ApplyHints(VoyageSnapshot state)
        {
            highlighted.Clear();
            for (int i = 0; i < nodes.Length; i++)
            {
                QuestNode node = nodes[i];
                if (node == null || completed.Contains(node.Id)) continue;
                if (!MatchesRun(node) || !Unlocked(node)) continue;
                for (int p = 0; p < node.Parts.Length; p++)
                {
                    QuestPart part = node.Parts[p];
                    if (part == null || part.Kind != QuestPartKind.Task) continue;
                    if (!IsArmed(part)) continue;
                    if (string.IsNullOrEmpty(part.HintTarget)) continue;
                    if (TaskDone(part, state)) continue;
                    highlighted.Add(part.HintTarget);
                }
            }
            for (int i = 0; i < hints.Count; i++)
            {
                InteractableHint hint = hints[i];
                if (hint == null || string.IsNullOrEmpty(hint.TargetId)) continue;
                bool on = highlighted.Contains(hint.TargetId);
                if (hint.enabled != on) hint.enabled = on;
            }
        }

        private void SetAllHints(bool on)
        {
            for (int i = 0; i < hints.Count; i++)
                if (hints[i] != null) hints[i].enabled = on;
        }

        // ----------------------------------------------------------------- log

        private void Post(string speaker, string text)
        {
            VoyageSnapshot state = controller != null ? controller.ReadSnapshot() : null;
            console.Add((string.IsNullOrEmpty(speaker) ? "ECHO" : speaker) + "> " + Fill(text, state));
            while (console.Count > consoleLines) console.RemoveAt(0);
        }

        // Runs inside RoleBGameController.Publish, before the snapshot reaches the UI.
        private void Decorate(VoyageSnapshot snapshot)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < console.Count; i++)
            {
                if (i > 0) builder.Append('\n');
                builder.Append(console[i]);
            }
            snapshot.ConsoleLog = builder.ToString();
            snapshot.Checklist = checklist;

            if (snapshot.Mode == VoyageMode.Docked && dockingLogs != null &&
                snapshot.Run >= 1 && snapshot.Run <= dockingLogs.Length && dockingLogs[snapshot.Run - 1] != null)
                snapshot.RadioMessage = dockingLogs[snapshot.Run - 1].Text;
            else if (snapshot.Mode == VoyageMode.Completed)
                snapshot.RadioMessage = (controller.Simulation.HasStoryFlag("r4.reply")
                    ? VoyageEventScript.ReplyDeliveryLog : deliveryLog) +
                    (RoleCRules.Grade(snapshot) == "S" && !string.IsNullOrEmpty(perfectGradeLine) ? "\n" + perfectGradeLine : "");
        }
    }
}
