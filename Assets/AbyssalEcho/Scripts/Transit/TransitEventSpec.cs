using System;
using UnityEngine;

namespace AbyssalEcho.Transit
{
    public enum TransitHazardType { Iceberg, FriendlyCreature, AggressiveCreature, Loot, Rock }

    [Serializable]
    public class TransitEventSpec
    {
        public TransitHazardType Type;
        public float Distance;
        public float Depth;

        // Fixed contacts start visible. Scheduled contacts wait for every enabled
        // trigger: route mileage, elapsed seconds, and optionally submarine position.
        public bool Spawned = true;
        public bool ScheduledSpawn;
        public float SpawnAtDistance;
        public float SpawnAtSeconds;
        public bool UseSubmarinePositionTrigger;
        public Vector2 SubmarineTriggerPosition;
        public float SubmarineTriggerRadius = 60f;

        // On activation, reinterpret Distance/Depth as an offset from the hull.
        public bool SpawnRelativeToSubmarine;

        // Zone outline as (distance, depth) offsets from the centre, in winding order.
        public Vector2[] ZoneVertices;

        // > 0 for creatures: the zone is a sphere of this radius instead of a polygon.
        public float Radius;

        public float DistanceVelocity;
        public float DepthVelocity;         // m/s
        public bool Moving;
        public bool Resolved;
        public bool Struck;

        // Loot state: continuous seconds the hull has spent inside the pickup.
        public float LootProgress;

        // Drift state: icebergs and loot keep a steady speed under a heading that
        // swings around a seeded preferred direction, so each one curves its own way.
        // SpawnDistance/SpawnDepth anchor the leash that keeps a drifter near where
        // it started.
        public float DriftPhase;
        public float DriftSeedA;
        public float DriftSeedB;
        public float DriftSpeed;
        public float SpawnDistance;
        public float SpawnDepth;

        // Creature state: wander seeds, sonar provocation and hull-contact seconds.
        public float WanderPhase;
        public float WanderSeedA;
        public float WanderSeedB;
        public bool Provoked;
        public float ContactTime;
        public float ProvokeTimer;      // seconds of aggression left without a fresh ping
        public float StunTimer;         // > 0: frozen and harmless
        public float StunCooldownTimer; // > 0: cannot be stunned again yet

        public float DistanceExtent
        {
            get
            {
                float extent = Radius;
                if (ZoneVertices == null)
                    return extent;
                for (int i = 0; i < ZoneVertices.Length; i++)
                    extent = Mathf.Max(extent, Mathf.Abs(ZoneVertices[i].x));
                return extent;
            }
        }

        // Zone test: the reported point enters the vertex polygon (or the sphere).
        public bool Overlaps(float traveledDistance, float submarineDepth)
        {
            float pointX = traveledDistance - Distance;
            float pointY = submarineDepth - Depth;
            if (Radius > 0f)
                return pointX * pointX + pointY * pointY <= Radius * Radius;
            if (ZoneVertices == null || ZoneVertices.Length < 3)
                return false;
            bool inside = false;
            int count = ZoneVertices.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2 a = ZoneVertices[i];
                Vector2 b = ZoneVertices[j];
                if ((a.y > pointY) == (b.y > pointY))
                    continue;
                float crossX = (b.x - a.x) * (pointY - a.y) / (b.y - a.y) + a.x;
                if (pointX < crossX)
                    inside = !inside;
            }
            return inside;
        }

        // Contact test for a round hull: true when a circle of hullRadius centred on
        // the reported point reaches the zone, so a grazing pass counts as a hit.
        // The zone outline itself is unchanged; only the hull is given a size.
        public bool Touches(float traveledDistance, float submarineDepth, float hullRadius)
        {
            Vector2 point = new Vector2(traveledDistance - Distance, submarineDepth - Depth);
            if (Radius > 0f)
            {
                float reach = Radius + hullRadius;
                return point.sqrMagnitude <= reach * reach;
            }
            if (ZoneVertices == null || ZoneVertices.Length < 3)
                return false;
            return DistanceToOutline(point, ZoneVertices) <= hullRadius;
        }

        // Smallest gap between the two outlines in the (distance, depth) plane.
        // Positive means they are clear of each other, zero or less means contact.
        public float DistanceTo(TransitEventSpec other)
        {
            Vector2 toOther = new Vector2(other.Distance - Distance, other.Depth - Depth);
            if (Radius > 0f)
            {
                if (other.Radius > 0f)
                    return toOther.magnitude - (Radius + other.Radius);
                return DistanceToOutline(-toOther, other.ZoneVertices) - Radius;
            }
            if (other.Radius > 0f)
                return DistanceToOutline(toOther, ZoneVertices) - other.Radius;
            return OutlineGap(ZoneVertices, other.ZoneVertices, toOther);
        }

        // Nearest point on the outline to a position given in this zone's own
        // frame. Only meaningful for polygons; a sphere returns the position.
        public Vector2 ClosestBoundaryPoint(Vector2 position)
        {
            if (ZoneVertices == null || ZoneVertices.Length < 3)
                return position;
            Vector2 closest = ZoneVertices[0];
            float closestSquared = float.MaxValue;
            int count = ZoneVertices.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2 candidate = ClosestPointOnSegment(position, ZoneVertices[j], ZoneVertices[i]);
                float squared = (position - candidate).sqrMagnitude;
                if (squared < closestSquared)
                {
                    closestSquared = squared;
                    closest = candidate;
                }
            }
            return closest;
        }

        // True when a position given in this zone's own frame sits inside the outline.
        public bool ContainsPoint(Vector2 position)
        {
            if (Radius > 0f)
                return position.sqrMagnitude <= Radius * Radius;
            if (ZoneVertices == null || ZoneVertices.Length < 3)
                return false;
            bool inside = false;
            int count = ZoneVertices.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2 a = ZoneVertices[i];
                Vector2 b = ZoneVertices[j];
                if ((a.y > position.y) == (b.y > position.y))
                    continue;
                float crossX = (b.x - a.x) * (position.y - a.y) / (b.y - a.y) + a.x;
                if (position.x < crossX)
                    inside = !inside;
            }
            return inside;
        }

        // Distance from a point to the outline, given in the outline's own frame.
        // Zero when the point is inside, so that any overlap reads as contact.
        private static float DistanceToOutline(Vector2 point, Vector2[] vertices)
        {
            if (vertices == null || vertices.Length < 3)
                return 0f;
            if (IsInsideOutline(point, vertices))
                return 0f;
            float closest = float.MaxValue;
            int count = vertices.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                float distance = (point - ClosestPointOnSegment(point, vertices[j], vertices[i])).magnitude;
                closest = Mathf.Min(closest, distance);
            }
            return closest;
        }

        // Separating-axis gap between two convex outlines. Both vertex sets are
        // given in their own frames; bOffset shifts the second into the first's.
        private static float OutlineGap(Vector2[] aVertices, Vector2[] bVertices, Vector2 bOffset)
        {
            if (aVertices == null || aVertices.Length < 3
                || bVertices == null || bVertices.Length < 3)
                return 0f;
            float widest = Mathf.Max(
                ProjectionGap(aVertices, bVertices, bOffset, aVertices),
                ProjectionGap(aVertices, bVertices, bOffset, bVertices));
            return widest;
        }

        // Largest gap between the two shapes projected onto the edge normals of
        // edgeSource. Widest of those is the true separation when they are apart.
        private static float ProjectionGap(Vector2[] aVertices, Vector2[] bVertices,
                                            Vector2 bOffset, Vector2[] edgeSource)
        {
            float widest = float.MinValue;
            int count = edgeSource.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2 edge = edgeSource[i] - edgeSource[j];
                Vector2 axis = new Vector2(-edge.y, edge.x);
                if (axis.sqrMagnitude < 0.000001f)
                    continue;
                axis.Normalize();
                float gap = AxisGap(aVertices, bVertices, bOffset, axis);
                widest = Mathf.Max(widest, gap);
            }
            return widest;
        }

        private static float AxisGap(Vector2[] aVertices, Vector2[] bVertices,
                                     Vector2 bOffset, Vector2 axis)
        {
            float aMin = float.MaxValue;
            float aMax = float.MinValue;
            for (int i = 0; i < aVertices.Length; i++)
            {
                float projected = Vector2.Dot(aVertices[i], axis);
                aMin = Mathf.Min(aMin, projected);
                aMax = Mathf.Max(aMax, projected);
            }
            float bMin = float.MaxValue;
            float bMax = float.MinValue;
            for (int i = 0; i < bVertices.Length; i++)
            {
                float projected = Vector2.Dot(bVertices[i] + bOffset, axis);
                bMin = Mathf.Min(bMin, projected);
                bMax = Mathf.Max(bMax, projected);
            }
            return Mathf.Max(aMin - bMax, bMin - aMax);
        }

        private static bool IsInsideOutline(Vector2 point, Vector2[] vertices)
        {
            bool inside = false;
            int count = vertices.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2 a = vertices[i];
                Vector2 b = vertices[j];
                if ((a.y > point.y) == (b.y > point.y))
                    continue;
                float crossX = (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x;
                if (point.x < crossX)
                    inside = !inside;
            }
            return inside;
        }

        private static Vector2 ClosestPointOnSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            if (lengthSquared < 0.000001f)
                return a;
            float along = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSquared);
            return a + ab * along;
        }
    }
}
