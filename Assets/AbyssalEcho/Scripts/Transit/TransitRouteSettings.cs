using System;

namespace AbyssalEcho.Transit
{
    [Serializable]
    public class TransitRouteSettings
    {
        public float TargetDistanceMin = 900f;
        public float TargetDistanceMax = 1100f;
        public float TargetDepthMin = 270f;
        public float TargetDepthMax = 330f;

        // Radius of the spherical docking zone, centred between the target bands.
        public float TargetRadius = 75f;

        // Playable extent along the distance axis. The hull spawns at distance 0
        // and neither it nor any hazard can travel past these limits.
        public float BoundaryDistanceMin = -600f;
        public float BoundaryDistanceMax = 600f;

        public int EventCount = 1;
        public int RockCount;
        public int FriendlyCreatureCount;
        public int AggressiveCreatureCount;
        public int LootCount = 1;
        public float DriftMinSpeed = 0.5f;
        public float DriftMaxSpeed = 1.5f;
    }
}
