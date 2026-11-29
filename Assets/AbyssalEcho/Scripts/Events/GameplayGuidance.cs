using AbyssalEcho.RoleC;

namespace AbyssalEcho.Events
{
    // Presentation only: recommendations do not move the player, change power,
    // or complete tasks. The quest director remains the source of task progress.
    public static class GameplayGuidance
    {
        public static bool ReactorReady(int activeRods, int gear) => activeRods >= 2 && gear > 0;

        public static bool HasDocked(VoyageSnapshot state) => state != null &&
            (state.Mode == VoyageMode.Docked || state.Mode == VoyageMode.Completed);

        public static string Card(string title, string instructions) =>
            "<color=#FFCF72><b>CURRENT OBJECTIVE: " + title + "</b></color>\n" + instructions;

        public static string ForTask(QuestPart task, bool inTargetZone, string destination)
        {
            string id = task.Id;
            switch (id)
            {
                case "r1.flashlight.task":
                    return Card("Turn on your flashlight",
                        "Press F. Move the mouse to aim your light.\nWASD moves; left-click uses nearby equipment.");
                case "r1.weld.task":
                case "r2.bridge.task":
                case "r4.bridge.task":
                    return Leak("Bridge", "upper left");
                case "r1.flood.hatch":
                    return Card("Open the Bridge floor hatch",
                        "Bridge, upper left: approach the highlighted hatch above Life Support and left-click it.\nThis lets water flow downstairs; it does not pump water overboard.");
                case "r1.flood.water":
                    return Card("Let the Bridge water flow downstairs",
                        "Keep the Bridge floor hatch open. Wait for water to enter Life Support below.\nNext, restore power so its pump can drain the water overboard.");
                case "r1.power.task":
                    return Card("Start the reactor",
                        "Reactor, lower right: click the core. INSERT at least 2 fuel rods, then use GEAR +.\nWatch output; avoid excessive surplus when reconnecting equipment.");
                case "r1.breaker.task":
                    return Card("Reconnect the room power buses",
                        "Distribution, mid deck: click the highlighted panel. Close all six room breakers.\nGenerating power alone does not connect it to each room.");
                case "r1.pump.repair":
                    return Card("Repair Life Support's junction box",
                        "Life Support, lower left: approach the highlighted box and left-click once to weld.\nWait for completion; RMB cancels. Welding needs suit battery charge.");
                case "r1.pump.max":
                    return Card("Run the Life Support pump",
                        "Life Support, lower left: click the highlighted pump. Use LEVEL + to reach maximum DRAIN.\nThe room breaker and junction box must supply power.");
                case "r1.pump.drain":
                    return Card("Drain Life Support",
                        "Keep its pump at maximum DRAIN until water falls below 0.15 m.\nIf water is not falling, check room power and the junction box.");
                case "r1.oxygen.task":
                    return Card("Refill your suit oxygen tank",
                        "Life Support, lower left: click the oxygen generator, then REFILL O2 TANK.\nIt needs power and stored oxygen. Watch suit OXYGEN, not just room air.");
                case "r1.nav.task":
                    return Card("Get underway using Navigation",
                        "Bridge, upper left: click Navigation, then ENGINE for forward thrust and SONAR +.\nUse ballast FILL to dive / DRAIN to rise; follow the green TARGET.");
                case "r1.storage.task":
                    return Leak("Storage", "upper centre");
                case "r2.engine.task":
                case "r4.engine.task":
                    return Leak("Engine", "upper right");
                case "r2.capacitors.task":
                    return Card("Connect the capacitors to the grid",
                        "Distribution, mid deck: keep the Storage breaker closed so its capacitors can support the grid.\nInspect their mode and charge if power is still unavailable.");
                case "r2.surge.task":
                    return Power("Engine");
                case "r2.life.task":
                case "r3.trip.task":
                case "r4.life.task":
                    return Power("Life Support");
                case "r2.airlock.task":
                    return Leak("Airlock", "mid deck");
                case "r3.life.task":
                    return Leak("Life Support", "lower left");
                case "r3.reactor.task":
                    return Leak("Reactor", "lower right");
                case "r3.deep.task":
                    return Card("Add flooding weight for the deep station",
                        "Fill both ballast tanks, then open Storage's highlighted hatch above Ballast 1.\nKeep filling so backflow raises Storage water to 0.9 m; monitor hull and oxygen.");
                case "r4.reply.task":
                    return Card("Optional: transmit the recovered records",
                        "Enter the green target zone with sonar OFF before docking.\nThis branch requires all three earlier records; normal delivery is still available.");
            }

            if (id.EndsWith(".dock.arrive"))
                return inTargetZone
                    ? Card("Dock at " + destination,
                        "You are in range, but not docked yet. Seal all leaks, then go to Airlock (mid deck).\nLeft-click its docking device. After resupply, choose Depart station.")
                    : Travel(destination);
            if (id.EndsWith(".dock.sealed"))
                return Card("Seal the remaining leaks before docking",
                    "Follow the blue spray and repair each active pipe.\nWhen clear and inside the green target zone, use Airlock's docking device.");
            if (id.EndsWith(".record.task"))
                return Card("Optional: recover a drifting record",
                    "Navigation: approach a salvage contact and remain in collection range.\nThis is optional; you can continue toward the station.");
            return Card(task.Text, "Approach the highlighted equipment and read its interaction prompt.");
        }

        public static string Travel(string destination) => Card("Navigate to " + destination,
            "Bridge Navigation: use forward ENGINE thrust and SONAR + to locate the green TARGET.\nBallast FILL dives / DRAIN rises. Enter the target zone, then dock at Airlock.");

        private static string Leak(string room, string location) => Card("Seal the " + room + " leak",
            room + ", " + location + ": find the blue spray / highlighted pipe. Move within 2 m and left-click ONCE.\nWait for welding to finish; RMB cancels. Sealing stops inflow, not existing water.");

        private static string Power(string room) => Card("Restore " + room + " power",
            "Distribution, mid deck: reconnect the " + room + " breaker.\nIf it cannot supply power, inspect that room's junction box and balance generation/load.");
    }
}
