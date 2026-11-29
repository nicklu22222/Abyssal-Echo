
using System.Collections.Generic;
using AbyssalEcho.Power;
using UnityEngine;

namespace AbyssalEcho.Environment
{
    public class RoomPumpBinding : MonoBehaviour
    {
        public const float FullRatePerSecond = 1f;
        public const float BallastFullRatePerSecond = FullRatePerSecond * 2f;

        // A route with no target discharges straight into the sea.
        public const string OceanTarget = "";

        private static readonly string[] SourceRooms =
        {
            "LifeSupport", "Bridge", "Storage",
            "Reactor", "Airlock", "Engine"
        };

        [System.Serializable]
        public class PumpRoute
        {
            public string sourceRoom;
            // Leave empty to pump overboard instead of into a ballast tank.
            public string targetRoom = OceanTarget;
        }

        [SerializeField] private PowerSystem powerSystem;
        [SerializeField] private FloodingEnvironmentController environment;
        [SerializeField] private PumpRoute[] routes = new PumpRoute[0];

        private readonly Dictionary<string, string> routeLookup = new Dictionary<string, string>();

        public static bool IsRoomPumpSource(string compartmentId)
        {
            foreach (string id in SourceRooms)
                if (id == compartmentId)
                    return true;
            return false;
        }

        public void Configure(PowerSystem newPowerSystem,
                              FloodingEnvironmentController newEnvironment,
                              PumpRoute[] newRoutes = null)
        {
            powerSystem = newPowerSystem;
            environment = newEnvironment;
            routes = newRoutes ?? new PumpRoute[0];
            BuildRouteLookup();
        }

        // Runtime override; an empty target switches the pump back to the sea.
        public void SetRoute(string sourceRoom, string targetRoom)
        {
            if (string.IsNullOrEmpty(sourceRoom))
                return;
            routeLookup[sourceRoom] = string.IsNullOrEmpty(targetRoom)
                ? OceanTarget : targetRoom;
        }

        public string GetRouteTarget(string sourceRoom)
        {
            if (string.IsNullOrEmpty(sourceRoom))
                return OceanTarget;
            string target;
            return routeLookup.TryGetValue(sourceRoom, out target) ? target : OceanTarget;
        }

        public bool DrainsToBallast(string sourceRoom)
        {
            return !string.IsNullOrEmpty(GetRouteTarget(sourceRoom));
        }

        private void Awake()
        {
            BuildRouteLookup();
        }

        private void BuildRouteLookup()
        {
            routeLookup.Clear();
            if (routes == null)
                return;
            foreach (PumpRoute route in routes)
            {
                if (route == null || string.IsNullOrEmpty(route.sourceRoom))
                    continue;
                routeLookup[route.sourceRoom] = string.IsNullOrEmpty(route.targetRoom)
                    ? OceanTarget : route.targetRoom;
            }
        }

        private void Update()
        {
            if (powerSystem == null || environment == null)
                return;
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            foreach (string sourceId in SourceRooms)
            {
                float level01 = powerSystem.GetApplianceLevel01(sourceId, "Pump");
                if (level01 <= 0f)
                    continue;

                CompartmentFloodController source = environment.GetCompartment(sourceId);
                if (source == null || !source.IsSimulationEnabled)
                    continue;

                float requested = level01 * FullRatePerSecond * deltaTime;
                string targetId = GetRouteTarget(sourceId);
                if (string.IsNullOrEmpty(targetId))
                {
                    source.RemoveWaterVolume(Mathf.Min(requested, source.WaterVolume));
                    continue;
                }

                CompartmentFloodController target = environment.GetCompartment(targetId);
                if (target == null)
                    continue;

                float volume = Mathf.Min(requested,
                    source.WaterVolume, target.FreeVolume);
                if (volume <= 0.00001f)
                    continue;

                float removed = source.RemoveWaterVolume(volume);
                target.AddWaterVolume(removed);
            }
        }
    }
}
