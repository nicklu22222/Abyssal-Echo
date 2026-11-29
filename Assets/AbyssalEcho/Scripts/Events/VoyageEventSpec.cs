using System;
using UnityEngine;

namespace AbyssalEcho.Events
{
    [Serializable]
    public class StationRadioLog
    {
        public string Station;
        [TextArea(3, 8)] public string Text;
    }

    // Station-side copy that is not part of the quest graph: the resupply log per
    // dock, the final delivery log and the perfect-grade line.
    public static class VoyageEventScript
    {
        public static StationRadioLog[] DefaultDockingLogs()
        {
            return new[]
            {
                new StationRadioLog { Station = "Relay 5", Text =
                    "MARROW: Manifest signed. Don't ask me what's in the core. I don't know and I'm not opening it.\n" +
                    "KET (RELAY 9): Cutting in. Bet it's the last survey of the ice ceiling. Nobody sends a hull out for nothing.\n" +
                    "ECHO: Resupply available. Next leg: Relay 9." },
                new StationRadioLog { Station = "Relay 9", Text =
                    "KET: Your core is transmitting under Echo-4's call sign. Keep Storage powered; you will need the capacitors.\n" +
                    "ECHO: Resupply available. Next leg: K-12 Listening Post." },
                new StationRadioLog { Station = "K-12 Listening Post", Text =
                    "K-12 AUTOMATED: No keeper on duty. The lower microphone has been hearing this conversation for years.\n" +
                    "ECHO: Final resupply before Vent Terminus." },
            };
        }

        public const string DeliveryLog =
            "VENT TERMINUS: Receipt acknowledged. 1 data core.\n" +
            "ECHO: Delivery logged. Powering down diagnostics to conserve the budget.";

        public const string ReplyDeliveryLog =
            "VENT TERMINUS: Core not received. Your transmission was.\n" +
            "ECHO: I did receive it. Eventually.";

        public const string PerfectGradeLine = "VENT TERMINUS: Thank you, 4-Bell.";
    }
}
