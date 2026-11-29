using System;
using System.Collections.Generic;
using UnityEngine;

namespace AbyssalEcho.Events
{
    // A quest graph: nodes sit on a DAG, each node owns several parts.
    // A node unlocks when every node in Requires is finished, so story beats,
    // timed hazards and checklist tasks can be split into separate parts instead
    // of one flat event list.
    public enum QuestPartKind
    {
        Story,
        Task,
        Hazard
    }

    public enum QuestTrigger
    {
        Seconds,
        Distance,
        Condition
    }

    public enum QuestAction
    {
        None,
        OpenLeak,
        TripRoom
    }

    public enum QuestCheck
    {
        None,
        FlashlightOn,
        BreakerToggled,
        AllBreakersClosed,
        ReactorRunning,
        Underway,
        LeaksSealed,
        LeaksOpen,
        LeakOpen,
        RoomPowered,
        RoomUnpowered,
        InTargetZone,
        HullDamaged,
        CapacitorsOnGrid,
        CompartmentDrained,
        CompartmentFlooded,
        CompartmentWet,
        HatchOpen,
        PumpRunning,
        PumpAtMax,
        JunctionRepaired,
        TankFull,
        LootCollected,
        SilentReply,
        Docked
    }

    [Serializable]
    public class QuestPart
    {
        public QuestPartKind Kind;
        public string Id;
        public QuestTrigger Trigger;
        public float At;
        public QuestCheck Check;
        public QuestCheck Gate;
        public QuestAction Action;
        public string Target;
        public string Speaker = "ECHO";
        [TextArea] public string Text;
        public bool Story;
        [Tooltip("InteractableHint id highlighted while this task is still open.")]
        public string HintTarget;
    }

    [Serializable]
    public class QuestNode
    {
        public string Id;
        [Range(0, 4)] public int Run;
        public string[] Requires;
        public QuestPart[] Parts;
    }

    // The Fourth Echo: four authored transits. The three record nodes are optional,
    // but completing all of them unlocks the reply branch in the final approach.
    public static class QuestScript
    {
        public static QuestNode[] DefaultNodes()
        {
            List<QuestNode> all = new List<QuestNode>();
            all.AddRange(RunOne());
            all.AddRange(RunTwo());
            all.AddRange(RunThree());
            all.AddRange(RunFour());
            return all.ToArray();
        }

        private static QuestNode[] RunOne()
        {
            QuestNode boot = Node("r1.boot", 1, null,
                Story("r1.boot.1", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "Contract: deliver the Nereid pressure core to Vent Terminus.", true),
                Story("r1.boot.2", QuestTrigger.Seconds, 4f, QuestCheck.None,
                    "Do not answer unregistered channels. The bridge is already flooding.", true));

            QuestNode flashlight = Node("r1.flashlight", 1, new string[] { "r1.boot" },
                Story("r1.flashlight.hint", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "Emergency lighting is low. Use your suit flashlight to inspect the hull.", false),
                Task("r1.flashlight.task", "Turn on your flashlight (F)",
                    QuestCheck.FlashlightOn, "", ""));

            QuestNode breaker = Node("r1.breaker", 1, new string[] { "r1.power" },
                Story("r1.breaker.hint", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "Every room bus is open. Close all six breakers at Distribution to wake the boat.", false),
                Task("r1.breaker.task", "At Distribution (mid deck), close all six room breakers",
                    QuestCheck.AllBreakersClosed, "", "ElectricPanel_L7"));

            QuestNode weld = Node("r1.weld", 1, new string[] { "r1.flashlight" },
                BreachTask("r1.weld.task", "Seal the breach in Bridge (upper left)", "Tube_F5", "Tube_F5"));

            QuestNode flood = Node("r1.flood", 1, new string[] { "r1.weld" },
                Story("r1.flood.hint", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "UNKNOWN> Give the bridge water somewhere to go. Open Hatch_Ladder_B5 above Life Support.", true),
                Task("r1.flood.hatch", "Open Hatch_Ladder_B5 in Bridge (upper left)",
                    QuestCheck.HatchOpen, "Hatch_Ladder_B5", "Hatch_Ladder_B5"),
                Task("r1.flood.water", "Let the water down into Life Support (lower left)",
                    QuestCheck.CompartmentWet, "LifeSupport", "Hatch_Ladder_B5"));

            QuestNode power = Node("r1.power", 1, new string[] { "r1.flood" },
                Story("r1.power.hint", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "The reactor is cold. Load two or three fuel rods in Reactor, lower right, then raise its gear.", false),
                Task("r1.power.task", "Load at least 2 rods and raise the reactor gear (lower right)",
                    QuestCheck.ReactorRunning, "", "ReactorCore"));

            QuestNode pump = Node("r1.pump", 1, new string[] { "r1.breaker" },
                Story("r1.pump.hint", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "The flood killed Life Support's junction box. Boxes only wear while carrying current: flood water over the box, or surplus above the 100W safe margin. Repair it, then run the pump at maximum.", true),
                Task("r1.pump.repair", "Repair the junction box in Life Support (lower left)",
                    QuestCheck.JunctionRepaired, "LifeSupport", "JunctionBox_Lower_D5"),
                Task("r1.pump.max", "Set the pump in Life Support to maximum level",
                    QuestCheck.PumpAtMax, "LifeSupport", "Pump_Lower_B8"),
                Task("r1.pump.drain", "Drain Life Support below 0.15 m overboard",
                    QuestCheck.CompartmentDrained, "LifeSupport", "Pump_Lower_B8"));

            QuestNode oxygen = Node("r1.oxygen", 1, new string[] { "r1.pump" },
                Task("r1.oxygen.task", "Refill the suit tank at Life Support's oxygen generator (lower left)",
                    QuestCheck.TankFull, "", "OxygenGenerator"));

            QuestNode nav = Node("r1.nav", 1, new string[] { "r1.power" },
                Story("r1.nav.radar.1", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "Radar: drifting cyan polygons are ice; static grey polygons are rock. Round dots are creatures or salvage.", false),
                Story("r1.nav.radar.2", QuestTrigger.Seconds, 8f, QuestCheck.None,
                    "No contact labels out here. Watch movement: a hostile dot turns toward you after a sonar ping.", false),
                Story("r1.nav.power", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "Before departure, balance the reactor gear and appliance levels against demand. Keep surplus within the 100W safe margin; a deficit drains the capacitors.", false),
                Task("r1.nav.task", "Use Navigation in Bridge (upper left): engine, ballast and sonar",
                    QuestCheck.Underway, "", "NavigationTerminal"));

            QuestNode storage = Node("r1.storage", 1, new string[] { "r1.weld" },
                Hazard("r1.storage.hazard", QuestTrigger.Distance, 225f, QuestCheck.None,
                    QuestAction.OpenLeak, "Tube_R7",
                    "Pressure fatigue on the storage bulkhead: an old weld just let go. Breach in Storage."),
                BreachTask("r1.storage.task", "Seal the breach in Storage (upper centre)", "Tube_R7", "Tube_R7"));

            QuestNode record = Node("r1.record", 1, new string[] { "r1.boot" },
                Story("r1.record.hint", QuestTrigger.Distance, 300f, QuestCheck.None,
                    "A drifting recorder is repeating our maintenance channel.", true),
                Task("r1.record.task", "OPTIONAL: recover the first drifting record",
                    QuestCheck.LootCollected, "", ""),
                Story("r1.record.log", QuestTrigger.Condition, 0f, QuestCheck.LootCollected,
                    "RECORD 1> Nereid never existed. Check who signed the manifest.", true));

            QuestNode dock = Node("r1.dock", 1,
                new string[] { "r1.weld", "r1.flood", "r1.power", "r1.pump", "r1.nav", "r1.storage" },
                Story("r1.dock.zone", QuestTrigger.Condition, 0f, QuestCheck.InTargetZone,
                    "{to} in docking range. Seal every breach, then use the airlock.", false),
                Task("r1.dock.sealed", "No open leaks before docking",
                    QuestCheck.LeaksSealed, "", ""),
                Task("r1.dock.arrive", "Reach {to} and use the docker in Airlock (mid deck)",
                    QuestCheck.Docked, "", "Docker"));

            return new QuestNode[] { boot, flashlight, weld, flood, power, breaker, pump, oxygen, nav, storage, record, dock };
        }

        private static QuestNode[] RunTwo()
        {
            QuestNode boot = Node("r2.boot", 2, null,
                Story("r2.boot.1", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "CORE PLAYBACK> At 130 metres, the engine room opens.", true),
                Story("r2.boot.2", QuestTrigger.Seconds, 5f, QuestCheck.None,
                    "MARROW> Nereid has no registry. Your core does. Under Echo-4.", true));

            QuestNode bridge = Node("r2.bridge", 2, new string[] { "r2.boot" },
                BreachTask("r2.bridge.task", "Seal the breach in Bridge (upper left)", "Tube_F5", "Tube_F5"));

            QuestNode engine = Node("r2.engine", 2, new string[] { "r2.boot" },
                Hazard("r2.engine.hazard", QuestTrigger.Distance, 130f, QuestCheck.None,
                    QuestAction.OpenLeak, "Tube_V5", "The playback was right: the engine-room pipe burst under route pressure. Breach in Engine."),
                BreachTask("r2.engine.task", "Seal the breach in Engine (upper right)", "Tube_V5", "Tube_V5"));

            QuestNode capacitors = Node("r2.capacitors", 2, new string[] { "r2.boot" },
                Story("r2.capacitors.hint", QuestTrigger.Seconds, 12f, QuestCheck.None,
                    "Keep Storage closed on the distribution panel, or the capacitors cannot help the grid.", false),
                Task("r2.capacitors.task", "At Distribution (mid deck), connect capacitors through Storage",
                    QuestCheck.CapacitorsOnGrid, "Storage", "ElectricPanel_L7"));

            QuestNode surge = Node("r2.surge", 2, new string[] { "r2.engine", "r2.capacitors" },
                Hazard("r2.surge.hazard", QuestTrigger.Distance, 250f, QuestCheck.None,
                    QuestAction.TripRoom, "Engine",
                    "Induction spike from the relay field: Engine bus tripped. Powered junction boxes are wearing under the overload."),
                TripTask("r2.surge.task", "At Distribution (mid deck), restore Engine power and reduce load",
                    "Engine", "ElectricPanel_L7"));

            QuestNode life = Node("r2.life", 2, new string[] { "r2.surge" },
                Hazard("r2.life.hazard", QuestTrigger.Distance, 380f, QuestCheck.None,
                    QuestAction.TripRoom, "LifeSupport",
                    "The surge walked down the bus: Life Support tripped. Room air and tank refilling are now limited."),
                TripTask("r2.life.task", "At Distribution (mid deck), restore Life Support power",
                    "LifeSupport", "ElectricPanel_L7"));

            QuestNode creature = Node("r2.creature", 2, new string[] { "r2.surge" },
                Story("r2.creature.1", QuestTrigger.Distance, 430f, QuestCheck.None,
                    "KET> Large contact is copying your sonar. Ping it close at maximum gain, or go quiet.", true),
                Story("r2.creature.2", QuestTrigger.Distance, 450f, QuestCheck.None,
                    "KET> It is not attacking the nearest hull. It is following the loudest one.", true));

            QuestNode airlock = Node("r2.airlock", 2, new string[] { "r2.life" },
                Hazard("r2.airlock.hazard", QuestTrigger.Distance, 520f, QuestCheck.None,
                    QuestAction.OpenLeak, "Tube_R4",
                    "A pressure cycle cracked the airlock feed pipe. Close doors to slow the spread while you work."),
                BreachTask("r2.airlock.task", "Seal the breach in Airlock (mid deck)", "Tube_R4", "Tube_R4"));

            QuestNode record = Node("r2.record", 2, new string[] { "r2.boot" },
                Task("r2.record.task", "OPTIONAL: recover the second drifting record",
                    QuestCheck.LootCollected, "", ""),
                Story("r2.record.log", QuestTrigger.Condition, 0f, QuestCheck.LootCollected,
                    "RECORD 2> The creature repeats the pulse that leads Echo-4 away from the trench.", true));

            QuestNode dock = Node("r2.dock", 2,
                new string[] { "r2.bridge", "r2.engine", "r2.capacitors", "r2.surge", "r2.life", "r2.airlock" },
                Story("r2.dock.zone", QuestTrigger.Condition, 0f, QuestCheck.InTargetZone,
                    "{to} in docking range. Seal every breach, then use the airlock.", false),
                Task("r2.dock.sealed", "No open leaks before docking",
                    QuestCheck.LeaksSealed, "", ""),
                Task("r2.dock.arrive", "Reach {to} and use the docker in Airlock (mid deck)",
                    QuestCheck.Docked, "", "Docker"));

            return new QuestNode[] { boot, bridge, engine, capacitors, surge, life, creature, airlock, record, dock };
        }

        private static QuestNode[] RunThree()
        {
            QuestNode boot = Node("r3.boot", 3, null,
                Story("r3.boot.1", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "K-12 lies below 335 metres. Full ballast alone stops at 300.", true),
                Story("r3.boot.2", QuestTrigger.Seconds, 6f, QuestCheck.None,
                    "Fill both ballast tanks, then open a ballast hatch and keep flooding. Let the upper room take the water.", false));

            QuestNode life = Node("r3.life", 3, new string[] { "r3.boot" },
                BreachTask("r3.life.task", "Seal the breach in Life Support (lower left)",
                    "Tube_Lower_F5", "Tube_Lower_F5"));

            QuestNode deep = Node("r3.deep", 3, new string[] { "r3.boot" },
                Story("r3.deep.hint", QuestTrigger.Seconds, 12f, QuestCheck.None,
                    "Storage sits above Ballast 1. Open their hatch with the ballast pump filling; backflow adds depth.", false),
                Task("r3.deep.task", "In Storage (upper centre), backfill through Hatch_Ladder_J7 to 0.9 m",
                    QuestCheck.CompartmentFlooded, "Storage", "Hatch_Ladder_J7"));

            QuestNode reactor = Node("r3.reactor", 3, new string[] { "r3.life" },
                Hazard("r3.reactor.hazard", QuestTrigger.Distance, 160f, QuestCheck.None,
                    QuestAction.OpenLeak, "Tube_Lower_V5", "Deep pressure flexed the hull: the reactor compartment pipe breached."),
                BreachTask("r3.reactor.task", "Seal the breach in Reactor (lower right)",
                    "Tube_Lower_V5", "Tube_Lower_V5"));

            QuestNode trip = Node("r3.trip", 3, new string[] { "r3.reactor" },
                Hazard("r3.trip.hazard", QuestTrigger.Distance, 300f, QuestCheck.None,
                    QuestAction.TripRoom, "LifeSupport",
                    "Another deep-pressure surge: Life Support bus tripped. Preserve one breathable compartment."),
                TripTask("r3.trip.task", "At Distribution (mid deck), restore Life Support power",
                    "LifeSupport", "ElectricPanel_L7"));

            QuestNode pressure = Node("r3.pressure", 3, new string[] { "r3.deep" },
                Story("r3.pressure.1", QuestTrigger.Distance, 420f, QuestCheck.None,
                    "Pressure is now eating the hull even without a breach. Do not loiter below the route.", true),
                Story("r3.pressure.2", QuestTrigger.Distance, 450f, QuestCheck.None,
                    "CORE PLAYBACK> You used a repair kit here. Then you welded the reactor. In that order.", true));

            QuestNode record = Node("r3.record", 3, new string[] { "r3.boot" },
                Task("r3.record.task", "OPTIONAL: recover the third drifting record",
                    QuestCheck.LootCollected, "", ""),
                Story("r3.record.log", QuestTrigger.Condition, 0f, QuestCheck.LootCollected,
                    "RECORD 3> Do not deliver the core. Transmit all three records before docking.", true));

            QuestNode dock = Node("r3.dock", 3,
                new string[] { "r3.life", "r3.deep", "r3.reactor", "r3.trip" },
                Story("r3.dock.zone", QuestTrigger.Condition, 0f, QuestCheck.InTargetZone,
                    "{to} in docking range. Seal every breach, then use the airlock.", false),
                Task("r3.dock.sealed", "No open leaks before docking",
                    QuestCheck.LeaksSealed, "", ""),
                Task("r3.dock.arrive", "Reach {to} and use the docker in Airlock (mid deck)",
                    QuestCheck.Docked, "", "Docker"));

            return new QuestNode[] { boot, life, deep, reactor, trip, pressure, record, dock };
        }

        private static QuestNode[] RunFour()
        {
            QuestNode boot = Node("r4.boot", 4, null,
                Story("r4.boot.1", QuestTrigger.Seconds, 0f, QuestCheck.None,
                    "CORE PLAYBACK> First they cut oxygen. Then the bridge opens. Do not wait for the order.", true),
                Story("r4.boot.2", QuestTrigger.Seconds, 6f, QuestCheck.None,
                    "VENT TERMINUS> Bring the core home, Echo-4. This is your first voyage.", true));

            QuestNode bridge = Node("r4.bridge", 4, new string[] { "r4.boot" },
                Hazard("r4.bridge.hazard", QuestTrigger.Distance, 180f, QuestCheck.None,
                    QuestAction.OpenLeak, "Tube_F5", "The bridge pipe gives way exactly as the playback warned. Breach in Bridge."),
                BreachTask("r4.bridge.task", "Seal the breach in Bridge (upper left)", "Tube_F5", "Tube_F5"));

            QuestNode life = Node("r4.life", 4, new string[] { "r4.bridge" },
                Hazard("r4.life.hazard", QuestTrigger.Distance, 320f, QuestCheck.None,
                    QuestAction.TripRoom, "LifeSupport", "The Terminus handshake spiked the grid: Life Support bus tripped."),
                TripTask("r4.life.task", "At Distribution (mid deck), restore Life Support power",
                    "LifeSupport", "ElectricPanel_L7"));

            QuestNode engine = Node("r4.engine", 4, new string[] { "r4.life" },
                Hazard("r4.engine.hazard", QuestTrigger.Distance, 520f, QuestCheck.None,
                    QuestAction.OpenLeak, "Tube_V5", "Hull fatigue again: the engine-room pipe breached under pressure."),
                BreachTask("r4.engine.task", "Seal the breach in Engine (upper right)", "Tube_V5", "Tube_V5"));

            QuestNode reply = Node("r4.reply", 4,
                new string[] { "flag:r1.record", "flag:r2.record", "flag:r3.record" },
                Story("r4.reply.hint", QuestTrigger.Distance, 700f, QuestCheck.None,
                    "All three records agree. Enter the terminal zone with sonar offline to transmit them.", true),
                Task("r4.reply.task", "OPTIONAL: enter the target zone with sonar offline and reply",
                    QuestCheck.SilentReply, "", "NavigationTerminal"),
                Story("r4.reply.sent", QuestTrigger.Condition, 0f, QuestCheck.SilentReply,
                    "ECHO> Records transmitted. This voyage will not begin uninformed again.", true));

            QuestNode dock = Node("r4.dock", 4,
                new string[] { "r4.bridge", "r4.life", "r4.engine" },
                Story("r4.dock.zone", QuestTrigger.Condition, 0f, QuestCheck.InTargetZone,
                    "{to} in docking range. Deliver the core, or reply first.", false),
                Task("r4.dock.sealed", "No open leaks before docking",
                    QuestCheck.LeaksSealed, "", ""),
                Task("r4.dock.arrive", "Reach {to} and use the docker in Airlock (mid deck)",
                    QuestCheck.Docked, "", "Docker"));

            return new QuestNode[] { boot, bridge, life, engine, reply, dock };
        }

        private static QuestNode Node(string id, int run, string[] requires, params QuestPart[] parts)
        {
            QuestNode node = new QuestNode();
            node.Id = id;
            node.Run = run;
            node.Requires = requires == null ? new string[0] : requires;
            node.Parts = parts;
            return node;
        }

        private static QuestPart Story(string id, QuestTrigger trigger, float at,
            QuestCheck check, string text, bool once)
        {
            QuestPart part = new QuestPart();
            part.Id = id;
            part.Kind = QuestPartKind.Story;
            part.Trigger = trigger;
            part.At = at;
            part.Check = check;
            part.Text = text;
            part.Story = once;
            return part;
        }

        private static QuestPart Task(string id, string text, QuestCheck check, string target, string hint)
        {
            QuestPart part = new QuestPart();
            part.Id = id;
            part.Kind = QuestPartKind.Task;
            part.Text = text;
            part.Check = check;
            part.Target = target;
            part.HintTarget = hint;
            return part;
        }

        private static QuestPart BreachTask(string id, string text, string leakId, string hint)
        {
            QuestPart part = Task(id, text, QuestCheck.LeaksSealed, leakId, hint);
            part.Gate = QuestCheck.LeakOpen;
            return part;
        }

        private static QuestPart TripTask(string id, string text, string roomId, string hint)
        {
            QuestPart part = Task(id, text, QuestCheck.RoomPowered, roomId, hint);
            part.Gate = QuestCheck.RoomUnpowered;
            return part;
        }

        private static QuestPart Hazard(string id, QuestTrigger trigger, float at, QuestCheck gate,
            QuestAction action, string target, string text)
        {
            QuestPart part = new QuestPart();
            part.Id = id;
            part.Kind = QuestPartKind.Hazard;
            part.Trigger = trigger;
            part.At = at;
            part.Gate = gate;
            part.Action = action;
            part.Target = target;
            part.Text = text;
            return part;
        }
    }
}
