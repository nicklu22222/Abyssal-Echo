using System;
using System.Collections.Generic;
using UnityEngine;

namespace AbyssalEcho.Transit
{
    public class TransitDirector : MonoBehaviour
    {
        [SerializeField] private TransitRouteSettings[] routes = DefaultRoutes();

        // Targets stay inside the ballast range (full tanks = 300 m, the pressure threshold).
        // Run 3 sits just above it, so water from unsealed breaches pushes the hull into
        // pressure damage. Distances give ~2:20 / 3:00 / 4:00 at full ahead (4 m/s).
        public static TransitRouteSettings[] DefaultRoutes()
        {
            return new[] {
                new TransitRouteSettings {
                    TargetDistanceMin = 500f, TargetDistanceMax = 650f,
                    TargetDepthMin = 120f, TargetDepthMax = 180f,
                    BoundaryDistanceMin = -600f, BoundaryDistanceMax = 600f,
                    EventCount = 8, FriendlyCreatureCount = 2, LootCount = 1 },
                new TransitRouteSettings {
                    TargetDistanceMin = 650f, TargetDistanceMax = 800f,
                    TargetDepthMin = 200f, TargetDepthMax = 250f,
                    BoundaryDistanceMin = -1200f, BoundaryDistanceMax = 1200f,
                    EventCount = 16, FriendlyCreatureCount = 4, AggressiveCreatureCount = 1, LootCount = 2 },
                new TransitRouteSettings {
                    TargetDistanceMin = 850f, TargetDistanceMax = 1000f,
                    TargetDepthMin = 250f, TargetDepthMax = 295f,
                    BoundaryDistanceMin = -1800f, BoundaryDistanceMax = 1800f,
                    EventCount = 24, FriendlyCreatureCount = 6, AggressiveCreatureCount = 2, LootCount = 3 }
            };
        }

        public void ConfigureRoutes(TransitRouteSettings[] newRoutes)
        {
            routes = newRoutes;
        }

        // Iceberg zone outline: a sharp spike. Distance maps to the radar's
        // horizontal axis and depth to the vertical one, so the depth half-height is
        // kept well above the distance half-width to make the silhouette tall and pointed.
        [SerializeField] private float eventDistanceHalfWidth = 15f;
        [SerializeField] private float eventDepthHalfHeight = 50f;
        [SerializeField] private float impactHullDamage = 0.25f;
        [SerializeField] private int impactLeakCount = 2;
        [SerializeField] private int seedSalt = 1234567;

        // Spawn spacing. Each hazard is placed at the most open of several random
        // candidates, so nothing starts on top of anything else.
        [SerializeField] private int placementAttempts = 48;
        [SerializeField] private float spawnClearance = 8f;

        // Movement spacing. Creatures steer around the ice; drifting bergs yield
        // to whatever is about to run into them.
        [SerializeField] private float creatureAvoidMargin = 6f;
        [SerializeField] private float creatureAvoidSpeed = 1.2f;
        [SerializeField] private float icebergAvoidMargin = 4f;
        [SerializeField] private float icebergAvoidSpeed = 1f;

        // Collision size: the hull counts as a 10 m circle, so a contact is a round
        // overlap (a grazing pass touches) rather than a single point.
        [SerializeField] private float submarineHullRadius = 10f;

        // Drift motion for icebergs and loot: a steady speed under a heading that
        // swings around a random preferred direction, so they cross the field.
        [SerializeField] private float driftWobbleRate = 0.25f;
        [SerializeField] private float driftWobbleAmount = 1.1f;

        // Leash: a drifter is drawn back toward its spawn anchor once it strays past
        // this radius, so it circles its origin rather than drifting off or grinding
        // along the map edge. The pull ramps in over the falloff band.
        [SerializeField] private float driftLeashRadius = 100f;
        [SerializeField] private float driftLeashFalloff = 50f;

        // Playable water column. Every hazard and the hull itself stay inside it.
        [SerializeField, Min(0f)] private float minDepth = 0f;
        [SerializeField, Min(0f)] private float maxDepth = 1000f;

        // Loot: a drifting 40 m circle. Staying inside it for lootDwellSeconds pays
        // out scrap, fuel rods and repair kits; a bigger payout is quadratically
        // less likely, so a full haul is rare.
        [SerializeField] private float lootRadius = 20f;
        [SerializeField] private float lootDwellSeconds = 20f;
        [SerializeField] private int lootScrapMin = 20;
        [SerializeField] private int lootScrapMax = 50;
        [SerializeField] private int lootRodMax = 3;
        [SerializeField] private int lootKitMax = 1;

        // Creatures: 20 m glow spheres. The aggressive kind turns hostile when an
        // active sonar beam touches it within provokeRange, then chases at 1.2x the
        // submarine's top speed (4 m/s at max gear: 100 kN thrust / 25 kN drag).
        // Aggression lapses after provokeDuration seconds without a fresh ping, and a
        // point-blank ping at max sonar gear stuns it instead.
        [SerializeField] private float creatureRadius = 10f;
        [SerializeField] private float provokeRange = 100f;
        [SerializeField] private float submarineTopSpeed = 4f;
        [SerializeField] private float aggressiveSpeedFactor = 1.2f;
        [SerializeField] private float creatureWanderSpeed = 0.8f;
        [SerializeField] private float attackDamagePerSecond = 0.015f;
        [SerializeField] private float attackSecondsPerLeak = 10f;
        [SerializeField] private float provokeDuration = 20f;
        [SerializeField] private float stunRange = 20f;
        [SerializeField] private int stunSonarLevel = 30;
        [SerializeField] private float stunDuration = 10f;
        [SerializeField] private float stunCooldown = 20f;

        private readonly List<TransitEventSpec> events = new List<TransitEventSpec>();
        private System.Random rng;
        private int currentRun;
        private TransitRouteSettings activeRoute;
        private float elapsedSeconds;
        private float furthestDistance;

        public float TraveledDistance { get; private set; }
        public float CurrentDepth { get; private set; }
        // True on any frame a provoked creature is latched onto the hull.
        public bool CreatureAttacking { get; private set; }
        // Rocked up each iceberg collision on this leg, so the audio layer can
        // tell a fresh impact from a leak that was already open.
        public int ImpactCount { get; private set; }
        public IReadOnlyList<TransitEventSpec> Events => events;
        public float ImpactHullDamage => impactHullDamage;
        public int ImpactLeakCount => impactLeakCount;
        public float AttackDamagePerSecond => attackDamagePerSecond;
        public bool HorizontalBlocked { get; private set; }
        public bool VerticalBlocked { get; private set; }
        public float SubmarineHullRadius
        {
            get { return submarineHullRadius; }
        }

        public TransitRouteSettings CurrentRoute
        {
            get { return activeRoute; }
        }

        public event Action<TransitEventSpec> HazardStruck;
        // Raised every frame a provoked creature is latched on, and each time its
        // accumulated contact time earns another leak.
        public event Action<TransitEventSpec> CreatureContactTick;
        public event Action<TransitEventSpec> CreatureBreach;
        // Raised once when the hull finishes dwelling inside a loot pickup, carrying
        // the scrap, fuel rods and repair kits it pays out.
        public event Action<int, int, int> LootCollected;

        public void BeginTransit(int run, bool storyMode)
        {
            minDepth = Mathf.Max(0f, minDepth);
            maxDepth = Mathf.Max(minDepth, maxDepth);
            currentRun = Mathf.Max(1, run);
            activeRoute = storyMode ? TransitStoryEvents.Route(currentRun) : EndlessRoute(currentRun);
            TraveledDistance = 0f;
            CurrentDepth = 0f;
            elapsedSeconds = 0f;
            furthestDistance = 0f;
            HorizontalBlocked = false;
            VerticalBlocked = false;
            CreatureAttacking = false;
            ImpactCount = 0;
            events.Clear();
            rng = new System.Random(unchecked(seedSalt * 31 + currentRun * 73856093));
            if (storyMode)
                TransitStoryEvents.Populate(currentRun, events);
            else
                GenerateEvents(activeRoute);
        }

        // Endless legs keep their own seed and slowly add denser terrain and more
        // aggressive contacts, while leaving a reachable resupply sphere each time.
        private static TransitRouteSettings EndlessRoute(int run)
        {
            int tier = Mathf.Max(0, run - 1);
            float target = 560f + Mathf.Min(tier * 35f, 350f);
            return new TransitRouteSettings {
                TargetDistanceMin = target, TargetDistanceMax = target + 90f,
                TargetDepthMin = 130f + Mathf.Min(tier * 15f, 150f),
                TargetDepthMax = 190f + Mathf.Min(tier * 15f, 150f),
                BoundaryDistanceMin = -700f - tier * 100f,
                BoundaryDistanceMax = target + 350f,
                EventCount = 24 + Mathf.Min(tier * 4, 40),
                RockCount = 4 + Mathf.Min(tier, 12),
                FriendlyCreatureCount = 2 + Mathf.Min(tier / 2, 4),
                AggressiveCreatureCount = Mathf.Min(tier / 2, 5),
                LootCount = 2 + tier % 3,
                DriftMinSpeed = 0.35f, DriftMaxSpeed = 1.2f
            };
        }

        public void Tick(float deltaTime, float signedSpeed, float submarineDepth,
                         float sonarRange, int sonarLevel)
        {
            TransitRouteSettings route = CurrentRoute;
            if (route == null || deltaTime <= 0f)
                return;
            elapsedSeconds += deltaTime;
            float previousDistance = TraveledDistance;
            float previousDepth = CurrentDepth;
            float nextDistance = Mathf.Clamp(previousDistance + signedSpeed * deltaTime,
                route.BoundaryDistanceMin, route.BoundaryDistanceMax);
            float nextDepth = Mathf.Clamp(submarineDepth, minDepth, maxDepth);
            MoveSubmarine(previousDistance, previousDepth, nextDistance, nextDepth);
            furthestDistance = Mathf.Max(furthestDistance, TraveledDistance);
            CreatureAttacking = false;
            for (int i = 0; i < events.Count; i++)
            {
                TransitEventSpec hazard = events[i];
                if (hazard.Resolved)
                    continue;
                if (!hazard.Spawned && !TryActivateSpawn(hazard))
                    continue;
                if (hazard.Type == TransitHazardType.AggressiveCreature)
                    TickAggressive(hazard, deltaTime, sonarRange, sonarLevel);
                else if (hazard.Type == TransitHazardType.FriendlyCreature)
                    Wander(hazard, deltaTime);
                else if (hazard.Type == TransitHazardType.Loot)
                    TickLoot(hazard, deltaTime);
                else if (hazard.Moving)
                {
                    UpdateDrift(hazard, deltaTime);
                    Vector2 avoid = EventRepulsion(hazard, icebergAvoidMargin, icebergAvoidSpeed);
                    MoveHazard(hazard,
                        hazard.DistanceVelocity * deltaTime + avoid.x * deltaTime,
                        hazard.DepthVelocity * deltaTime + avoid.y * deltaTime);
                }

                bool contact = hazard.Touches(TraveledDistance, CurrentDepth, submarineHullRadius);
                if (contact && hazard.Type == TransitHazardType.Iceberg)
                {
                    hazard.Resolved = true;
                    hazard.Struck = true;
                    ImpactCount++;
                    HazardStruck?.Invoke(hazard);
                }
                else if (contact && hazard.Type == TransitHazardType.AggressiveCreature
                         && hazard.Provoked)
                {
                    hazard.ContactTime += deltaTime;
                    CreatureAttacking = true;
                    CreatureContactTick?.Invoke(hazard);
                    if (hazard.ContactTime >= attackSecondsPerLeak)
                    {
                        hazard.ContactTime -= attackSecondsPerLeak;
                        CreatureBreach?.Invoke(hazard);
                    }
                }
            }
        }

        private bool TryActivateSpawn(TransitEventSpec hazard)
        {
            if (!hazard.ScheduledSpawn)
            {
                hazard.Spawned = true;
                return true;
            }
            if (furthestDistance < hazard.SpawnAtDistance
                || elapsedSeconds < hazard.SpawnAtSeconds)
                return false;
            if (hazard.UseSubmarinePositionTrigger)
            {
                Vector2 offset = new Vector2(TraveledDistance, CurrentDepth)
                    - hazard.SubmarineTriggerPosition;
                float radius = Mathf.Max(0f, hazard.SubmarineTriggerRadius);
                if (offset.sqrMagnitude > radius * radius)
                    return false;
            }
            if (hazard.SpawnRelativeToSubmarine)
            {
                hazard.Distance += TraveledDistance;
                hazard.Depth += CurrentDepth;
                ClampToBounds(hazard);
                hazard.SpawnDistance = hazard.Distance;
                hazard.SpawnDepth = hazard.Depth;
            }
            hazard.Spawned = true;
            return true;
        }

        // Drifts randomly until provoked, then homes in on the submarine faster than
        // it can run. Aggression is refreshed while the sonar beam keeps touching it
        // and lapses provokeDuration seconds after the last ping. A ping at max sonar
        // gear within stunRange overloads it: frozen, harmless and no longer hostile.
        private void TickAggressive(TransitEventSpec hazard, float deltaTime,
                                    float sonarRange, int sonarLevel)
        {
            float offsetDistance = hazard.Distance - TraveledDistance;
            float offsetDepth = hazard.Depth - CurrentDepth;
            float separation = Mathf.Sqrt(offsetDistance * offsetDistance
                + offsetDepth * offsetDepth);

            if (hazard.StunTimer > 0f)
            {
                hazard.StunTimer -= deltaTime;
                hazard.Provoked = false;
                hazard.ProvokeTimer = 0f;
                if (hazard.StunTimer <= 0f)
                    hazard.StunCooldownTimer = stunCooldown;
                return;
            }
            if (hazard.StunCooldownTimer > 0f)
                hazard.StunCooldownTimer -= deltaTime;

            if (hazard.StunCooldownTimer <= 0f && sonarLevel >= stunSonarLevel
                && separation <= stunRange)
            {
                hazard.StunTimer = stunDuration;
                hazard.ContactTime = 0f;
                return;
            }

            bool beamOnIt = sonarRange > 0f && separation <= provokeRange
                && separation <= sonarRange;
            if (beamOnIt)
            {
                hazard.Provoked = true;
                hazard.ProvokeTimer = provokeDuration;
            }
            else if (hazard.Provoked)
            {
                hazard.ProvokeTimer -= deltaTime;
                if (hazard.ProvokeTimer <= 0f)
                    hazard.Provoked = false;
            }

            if (!hazard.Provoked)
            {
                Wander(hazard, deltaTime);
                return;
            }
            if (separation < 0.001f)
                return;
            float step = submarineTopSpeed * aggressiveSpeedFactor * deltaTime;
            float chaseDistance = offsetDistance / separation * step;
            float chaseDepth = offsetDepth / separation * step;
            Vector2 avoid = EventRepulsion(hazard, creatureAvoidMargin, creatureAvoidSpeed);
            MoveHazard(hazard, avoid.x * deltaTime - chaseDistance,
                avoid.y * deltaTime - chaseDepth);
        }

        // Smooth free-roaming swim with no attraction back to the spawn point.
        private void Wander(TransitEventSpec hazard, float deltaTime)
        {
            hazard.WanderPhase += deltaTime;
            float t = hazard.WanderPhase;
            float heading = hazard.WanderSeedA
                + Mathf.Sin(t * 0.23f + hazard.WanderSeedB) * 2.4f
                + Mathf.Sin(t * 0.07f + hazard.WanderSeedB * 0.5f) * 1.2f;
            float drift = Mathf.Cos(heading) * creatureWanderSpeed * deltaTime;
            float rise = Mathf.Sin(heading) * creatureWanderSpeed * deltaTime;
            Vector2 avoid = EventRepulsion(hazard, creatureAvoidMargin, creatureAvoidSpeed);
            MoveHazard(hazard, drift + avoid.x * deltaTime, rise + avoid.y * deltaTime);
        }

        // Static rocks behave like the route boundary. The hull and moving contacts
        // can slide along one free axis, but never integrate through the outline.
        private void MoveSubmarine(float oldDistance, float oldDepth,
            float nextDistance, float nextDepth)
        {
            HorizontalBlocked = false;
            VerticalBlocked = false;
            if (!RockContact(nextDistance, nextDepth))
            {
                TraveledDistance = nextDistance;
                CurrentDepth = nextDepth;
                return;
            }
            if (!RockContact(nextDistance, oldDepth))
            {
                TraveledDistance = nextDistance;
                CurrentDepth = oldDepth;
                VerticalBlocked = true;
                return;
            }
            if (!RockContact(oldDistance, nextDepth))
            {
                TraveledDistance = oldDistance;
                CurrentDepth = nextDepth;
                HorizontalBlocked = true;
                return;
            }
            TraveledDistance = oldDistance;
            CurrentDepth = oldDepth;
            HorizontalBlocked = true;
            VerticalBlocked = true;
        }

        private bool RockContact(float distance, float depth)
        {
            for (int i = 0; i < events.Count; i++)
            {
                TransitEventSpec rock = events[i];
                if (!rock.Spawned || rock.Resolved || rock.Type != TransitHazardType.Rock)
                    continue;
                if (rock.Touches(distance, depth, submarineHullRadius))
                    return true;
            }
            return false;
        }

        private void MoveHazard(TransitEventSpec hazard, float deltaDistance, float deltaDepth)
        {
            float nextDistance = hazard.Distance + deltaDistance;
            float nextDepth = hazard.Depth + deltaDepth;
            if (HazardClearOfRocks(hazard, nextDistance, nextDepth))
            {
                hazard.Distance = nextDistance;
                hazard.Depth = nextDepth;
            }
            else if (HazardClearOfRocks(hazard, nextDistance, hazard.Depth))
                hazard.Distance = nextDistance;
            else if (HazardClearOfRocks(hazard, hazard.Distance, nextDepth))
                hazard.Depth = nextDepth;
            ClampToBounds(hazard);
        }

        private bool HazardClearOfRocks(TransitEventSpec hazard, float distance, float depth)
        {
            float oldDistance = hazard.Distance;
            float oldDepth = hazard.Depth;
            hazard.Distance = distance;
            hazard.Depth = depth;
            bool clear = true;
            for (int i = 0; i < events.Count; i++)
            {
                TransitEventSpec rock = events[i];
                if (!rock.Spawned || rock.Resolved || rock.Type != TransitHazardType.Rock)
                    continue;
                if (rock.DistanceTo(hazard) < 0f)
                {
                    clear = false;
                    break;
                }
            }
            hazard.Distance = oldDistance;
            hazard.Depth = oldDepth;
            return clear;
        }

        // Keeps a hazard inside the playable box: the route's distance band on the
        // horizontal axis and the shared water column on the vertical one.
        private void ClampToBounds(TransitEventSpec hazard)
        {
            TransitRouteSettings route = CurrentRoute;
            if (route == null)
                return;
            hazard.Distance = Mathf.Clamp(hazard.Distance,
                route.BoundaryDistanceMin, route.BoundaryDistanceMax);
            hazard.Depth = Mathf.Clamp(hazard.Depth, minDepth, maxDepth);
        }

        // Drift motion shared by icebergs and loot. Speed is steady, but the heading
        // swings around a seeded preferred angle, so each one crosses the field on
        // its own curving path instead of running dead straight.
        private void UpdateDrift(TransitEventSpec hazard, float deltaTime)
        {
            hazard.DriftPhase += deltaTime;
            float t = hazard.DriftPhase;
            float angle = hazard.DriftSeedA
                + Mathf.Sin(t * driftWobbleRate + hazard.DriftSeedB) * driftWobbleAmount;
            float driftDistance = Mathf.Cos(angle);
            float driftDepth = Mathf.Sin(angle);

            // Leash: once the drifter strays past driftLeashRadius from its spawn
            // anchor the heading bends back toward it, so the path curves home like a
            // dog on a long lead instead of running off or grinding along the edge.
            float strayDistance = hazard.Distance - hazard.SpawnDistance;
            float strayDepth = hazard.Depth - hazard.SpawnDepth;
            float strayed = Mathf.Sqrt(strayDistance * strayDistance + strayDepth * strayDepth);
            if (strayed > driftLeashRadius)
            {
                float weight = Mathf.Clamp01((strayed - driftLeashRadius) / driftLeashFalloff);
                float homeDistance = -strayDistance / strayed;
                float homeDepth = -strayDepth / strayed;
                driftDistance = Mathf.Lerp(driftDistance, homeDistance, weight);
                driftDepth = Mathf.Lerp(driftDepth, homeDepth, weight);
                float length = Mathf.Sqrt(driftDistance * driftDistance + driftDepth * driftDepth);
                if (length < 0.0001f)
                {
                    driftDistance = homeDistance;
                    driftDepth = homeDepth;
                }
                else
                {
                    driftDistance /= length;
                    driftDepth /= length;
                }
            }
            hazard.DistanceVelocity = driftDistance * hazard.DriftSpeed;
            hazard.DepthVelocity = driftDepth * hazard.DriftSpeed;
        }

        // A drifting pickup. The hull has to sit inside the circle for
        // lootDwellSeconds without leaving; the timer resets the moment it drifts out.
        private void TickLoot(TransitEventSpec hazard, float deltaTime)
        {
            UpdateDrift(hazard, deltaTime);
            Vector2 avoid = EventRepulsion(hazard, icebergAvoidMargin, icebergAvoidSpeed);
            MoveHazard(hazard,
                hazard.DistanceVelocity * deltaTime + avoid.x * deltaTime,
                hazard.DepthVelocity * deltaTime + avoid.y * deltaTime);
            if (hazard.Overlaps(TraveledDistance, CurrentDepth))
                hazard.LootProgress += deltaTime;
            else
                hazard.LootProgress = 0f;
            if (hazard.LootProgress < lootDwellSeconds)
                return;
            hazard.Resolved = true;
            int scrap = QuadraticPick(lootScrapMin, lootScrapMax);
            int rods = QuadraticPick(0, lootRodMax);
            int kits = QuadraticPick(0, lootKitMax);
            LootCollected?.Invoke(scrap, rods, kits);
        }

        // Draws an integer in [minValue, maxValue] with a quadratic falloff: the
        // lowest count is the most likely and the highest the least, but the
        // probability of each step still comes out above zero.
        private int QuadraticPick(int minValue, int maxValue)
        {
            if (maxValue <= minValue)
                return minValue;
            int span = maxValue - minValue + 1;
            float total = 0f;
            for (int i = 0; i < span; i++)
            {
                int weight = span - i;
                total += weight * weight;
            }
            float roll = (float)rng.NextDouble() * total;
            float running = 0f;
            for (int i = 0; i < span; i++)
            {
                int weight = span - i;
                running += weight * weight;
                if (roll < running)
                    return minValue + i;
            }
            return maxValue;
        }

        // Conservative bounding radius of one iceberg, used to skip far pairs
        // before the exact shape tests.
        private float IceExtent
        {
            get
            {
                float halfWidth = eventDistanceHalfWidth * 1.8f;
                float halfHeight = eventDepthHalfHeight * 1.5f;
                return Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight);
            }
        }

        // Velocity that steers a moving hazard clear of every other hazard it is
        // closing on, as (distance, depth) in m/s. A sphere is pushed straight out
        // along the line of centres; a polygon is pushed off its nearest edge. The
        // pushes sum and fade with how deep the intrusion is, so they ease off as
        // the shapes part. Zero when the space around is clear.
        private Vector2 EventRepulsion(TransitEventSpec hazard, float margin, float speed)
        {
            float pushDistance = 0f;
            float pushDepth = 0f;
            for (int i = 0; i < events.Count; i++)
            {
                TransitEventSpec other = events[i];
                if (other == hazard || other.Resolved || !other.Spawned)
                    continue;
                float offsetDistance = hazard.Distance - other.Distance;
                float offsetDepth = hazard.Depth - other.Depth;
                float reach = BodyExtent(other) + BodyExtent(hazard) + margin;
                if (Mathf.Abs(offsetDistance) > reach || Mathf.Abs(offsetDepth) > reach)
                    continue;
                float gap = other.DistanceTo(hazard);
                if (gap >= margin)
                    continue;
                Vector2 local = new Vector2(offsetDistance, offsetDepth);
                Vector2 away;
                if (other.Radius > 0f)
                {
                    if (local.sqrMagnitude < 0.0001f)
                        continue;
                    away = local.normalized;
                }
                else
                {
                    Vector2 closest = other.ClosestBoundaryPoint(local);
                    if (other.ContainsPoint(local))
                        away = closest - local;
                    else
                        away = local - closest;
                    if (away.sqrMagnitude < 0.0001f)
                        continue;
                    away.Normalize();
                }
                float intrusion = Mathf.Clamp01(1f - gap / margin);
                pushDistance += away.x * intrusion;
                pushDepth += away.y * intrusion;
            }
            return new Vector2(pushDistance, pushDepth) * speed;
        }

        // Bounding radius of one hazard, used to skip far pairs cheaply.
        private float BodyExtent(TransitEventSpec hazard)
        {
            return BodyHalfExtent(hazard.Type);
        }

        // Half-size of one hazard, used to keep spawns (and their even grid) clear of
        // the map edge by the body's own radius.
        private float BodyHalfExtent(TransitHazardType type)
        {
            if (type == TransitHazardType.Iceberg || type == TransitHazardType.Rock)
                return IceExtent;
            if (type == TransitHazardType.Loot)
                return lootRadius;
            return creatureRadius;
        }

        // Docking zone: a sphere around the centre of the target bands.
        public bool InTargetZone
        {
            get
            {
                TransitRouteSettings route = CurrentRoute;
                if (route == null)
                    return false;
                float centreDistance = (route.TargetDistanceMin + route.TargetDistanceMax) * 0.5f;
                float centreDepth = (route.TargetDepthMin + route.TargetDepthMax) * 0.5f;
                float offsetDistance = TraveledDistance - centreDistance;
                float offsetDepth = CurrentDepth - centreDepth;
                float radius = route.TargetRadius;
                return offsetDistance * offsetDistance + offsetDepth * offsetDepth
                    <= radius * radius;
            }
        }

        public List<TransitEventSpec> GetContacts(float sensorRange, List<TransitEventSpec> buffer)
        {
            buffer.Clear();
            foreach (TransitEventSpec hazard in events)
            {
                if (hazard.Resolved || !hazard.Spawned)
                    continue;
                // including contacts astern; the radar mask does the fine clipping.
                float dx = hazard.Distance - TraveledDistance;
                float dy = hazard.Depth - CurrentDepth;
                float reach = sensorRange + hazard.DistanceExtent;
                if (dx * dx + dy * dy <= reach * reach)
                    buffer.Add(hazard);
            }
            return buffer;
        }

        private void GenerateEvents(TransitRouteSettings route)
        {
            if (route == null)
                return;
            float distanceStart = Mathf.Min(route.BoundaryDistanceMin, route.BoundaryDistanceMax);
            float distanceEnd = Mathf.Max(route.BoundaryDistanceMin, route.BoundaryDistanceMax);
            float depthStart = Mathf.Min(minDepth, maxDepth);
            float depthEnd = Mathf.Max(minDepth, maxDepth);
            PlaceEvenly(route.RockCount, TransitHazardType.Rock,
                distanceStart, distanceEnd, depthStart, depthEnd, route);
            PlaceEvenly(route.EventCount, TransitHazardType.Iceberg,
                distanceStart, distanceEnd, depthStart, depthEnd, route);
            PlaceEvenly(route.FriendlyCreatureCount, TransitHazardType.FriendlyCreature,
                distanceStart, distanceEnd, depthStart, depthEnd, route);
            PlaceEvenly(route.AggressiveCreatureCount, TransitHazardType.AggressiveCreature,
                distanceStart, distanceEnd, depthStart, depthEnd, route);
            PlaceEvenly(route.LootCount, TransitHazardType.Loot,
                distanceStart, distanceEnd, depthStart, depthEnd, route);
        }

        // Even coverage: each hazard type is spread across the whole box on its own.
        // The box is cut into a loose grid holding roughly one hazard per cell, the
        // grid is inset by the body size so nothing pokes past the map edge, and one
        // hazard is dropped into each cell at the most open point.
        private void PlaceEvenly(int count, TransitHazardType type, float distanceStart,
            float distanceEnd, float depthStart, float depthEnd, TransitRouteSettings route)
        {
            if (count <= 0)
                return;
            float inset = BodyHalfExtent(type);
            distanceStart += inset;
            distanceEnd -= inset;
            depthStart += inset;
            depthEnd -= inset;
            float width = Mathf.Max(1f, distanceEnd - distanceStart);
            float height = Mathf.Max(1f, depthEnd - depthStart);
            int columns = Mathf.CeilToInt(Mathf.Sqrt(count * width / height));
            columns = Mathf.Clamp(columns, 1, count);
            int rows = Mathf.CeilToInt((float)count / columns);

            // Shuffle the cell order so the singles are scattered over the grid
            // rather than laid down row by row.
            int cellCount = columns * rows;
            int[] cells = new int[cellCount];
            for (int i = 0; i < cellCount; i++)
                cells[i] = i;
            for (int i = cellCount - 1; i > 0; i--)
            {
                int swap = rng.Next(i + 1);
                int held = cells[i];
                cells[i] = cells[swap];
                cells[swap] = held;
            }

            float cellWidth = width / columns;
            float cellHeight = height / rows;
            for (int n = 0; n < count; n++)
            {
                int cell = cells[n];
                int column = cell % columns;
                int row = cell / columns;
                float cellDistanceStart = distanceStart + column * cellWidth;
                float cellDepthStart = depthStart + row * cellHeight;
                TransitEventSpec placed = PlaceInCell(type, cellDistanceStart,
                    cellDistanceStart + cellWidth, cellDepthStart, cellDepthStart + cellHeight, route);
                if (placed != null)
                    events.Add(placed);
            }
        }

        // Best-of-N placement inside one grid cell. Ordinary terrain needs three
        // submarine widths of clear water between outlines; if its cell cannot
        // provide that gap, skip it rather than creating an accidental blockage.
        private TransitEventSpec PlaceInCell(TransitHazardType type, float distanceStart,
            float distanceEnd, float depthStart, float depthEnd, TransitRouteSettings route)
        {
            TransitEventSpec best = null;
            float bestClearance = float.MinValue;
            bool terrain = IsTerrain(type);
            float requiredClearance = terrain ? submarineHullRadius * 6f : spawnClearance;
            for (int attempt = 0; attempt < placementAttempts; attempt++)
            {
                TransitEventSpec candidate = NewEvent(type, distanceStart, distanceEnd,
                    depthStart, depthEnd, route);
                ClampToBounds(candidate);
                float clearance = ClearanceOf(candidate, terrain);
                if (clearance > bestClearance)
                {
                    bestClearance = clearance;
                    best = candidate;
                }
                if (bestClearance >= requiredClearance)
                    break;
            }
            return !terrain || bestClearance >= requiredClearance ? best : null;
        }

        private TransitEventSpec NewEvent(TransitHazardType type, float distanceStart,
            float distanceEnd, float depthStart, float depthEnd, TransitRouteSettings route)
        {
            if (type == TransitHazardType.Iceberg)
                return NewIceberg(distanceStart, distanceEnd, depthStart, depthEnd, route);
            if (type == TransitHazardType.Rock)
                return NewRock(distanceStart, distanceEnd, depthStart, depthEnd);
            if (type == TransitHazardType.Loot)
                return NewLoot(distanceStart, distanceEnd, depthStart, depthEnd, route);
            return NewCreature(type, distanceStart, distanceEnd, depthStart, depthEnd);
        }

        // Every iceberg drifts. Speed comes from the route's drift band and the
        // heading is seeded, so each one takes its own slow, curving path.
        private TransitEventSpec NewIceberg(float distanceStart, float distanceEnd,
            float depthStart, float depthEnd, TransitRouteSettings route)
        {
            float driftSpan = Mathf.Max(0f, route.DriftMaxSpeed - route.DriftMinSpeed);
            float distance = RandomInBand(distanceStart, distanceEnd);
            float depth = RandomInBand(depthStart, depthEnd);
            return new TransitEventSpec
            {
                Type = TransitHazardType.Iceberg,
                Distance = distance,
                Depth = depth,
                SpawnDistance = distance,
                SpawnDepth = depth,
                ZoneVertices = ScaleZone(RotateZone(
                    RandomIceZone(),
                    (float)rng.NextDouble() * Mathf.PI * 2f),
                    0.65f + (float)rng.NextDouble() * 0.9f,
                    0.7f + (float)rng.NextDouble() * 0.75f),
                Moving = true,
                DriftSpeed = route.DriftMinSpeed + (float)rng.NextDouble() * driftSpan,
                DriftSeedA = (float)rng.NextDouble() * Mathf.PI * 2f,
                DriftSeedB = (float)rng.NextDouble() * Mathf.PI * 2f
            };
        }

        private TransitEventSpec NewRock(float distanceStart, float distanceEnd,
            float depthStart, float depthEnd)
        {
            float distance = RandomInBand(distanceStart, distanceEnd);
            float depth = RandomInBand(depthStart, depthEnd);
            return new TransitEventSpec
            {
                Type = TransitHazardType.Rock,
                Distance = distance,
                Depth = depth,
                SpawnDistance = distance,
                SpawnDepth = depth,
                ZoneVertices = ScaleZone(RotateZone(
                    rng.Next(2) == 0
                        ? RockZone(eventDistanceHalfWidth * 1.5f, eventDepthHalfHeight * 0.7f)
                        : CrystalZone(eventDistanceHalfWidth * 1.5f, eventDepthHalfHeight * 0.7f),
                    (float)rng.NextDouble() * Mathf.PI * 2f),
                    0.75f + (float)rng.NextDouble() * 0.75f,
                    0.75f + (float)rng.NextDouble() * 0.65f),
                Moving = false
            };
        }

        private TransitEventSpec NewCreature(TransitHazardType type, float distanceStart,
            float distanceEnd, float depthStart, float depthEnd)
        {
            float distance = RandomInBand(distanceStart, distanceEnd);
            float depth = RandomInBand(depthStart, depthEnd);
            return new TransitEventSpec
            {
                Type = type,
                Distance = distance,
                Depth = depth,
                SpawnDistance = distance,
                SpawnDepth = depth,
                Radius = creatureRadius,
                WanderSeedA = (float)rng.NextDouble() * Mathf.PI * 2f,
                WanderSeedB = (float)rng.NextDouble() * Mathf.PI * 2f
            };
        }

        // Loot drifts on the same rule as the ice, so it can be chased down rather
        // than sitting still.
        private TransitEventSpec NewLoot(float distanceStart, float distanceEnd,
            float depthStart, float depthEnd, TransitRouteSettings route)
        {
            float driftSpan = Mathf.Max(0f, route.DriftMaxSpeed - route.DriftMinSpeed);
            float distance = RandomInBand(distanceStart, distanceEnd);
            float depth = RandomInBand(depthStart, depthEnd);
            return new TransitEventSpec
            {
                Type = TransitHazardType.Loot,
                Distance = distance,
                Depth = depth,
                SpawnDistance = distance,
                SpawnDepth = depth,
                Radius = lootRadius,
                Moving = true,
                DriftSpeed = route.DriftMinSpeed + (float)rng.NextDouble() * driftSpan,
                DriftSeedA = (float)rng.NextDouble() * Mathf.PI * 2f,
                DriftSeedB = (float)rng.NextDouble() * Mathf.PI * 2f
            };
        }

        private float RandomInBand(float start, float end)
        {
            return start + (float)rng.NextDouble() * Mathf.Max(0f, end - start);
        }

        // Gap from a candidate to the nearest hazard already placed. A large value
        // means the candidate sits in open water.
        private float ClearanceOf(TransitEventSpec candidate, bool terrainOnly)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < events.Count; i++)
            {
                if (!terrainOnly || IsTerrain(events[i].Type))
                    nearest = Mathf.Min(nearest, candidate.DistanceTo(events[i]));
            }
            return nearest;
        }

        private static bool IsTerrain(TransitHazardType type)
        {
            return type == TransitHazardType.Iceberg || type == TransitHazardType.Rock;
        }

        // Spins a zone outline around its centre, so each iceberg gets its own tilt.
        private static Vector2[] RotateZone(Vector2[] vertices, float radians)
        {
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            Vector2[] rotated = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector2 v = vertices[i];
                rotated[i] = new Vector2(v.x * cos - v.y * sin,
                    v.x * sin + v.y * cos);
            }
            return rotated;
        }

        private Vector2[] RandomIceZone()
        {
            int shape = rng.Next(3);
            if (shape == 0)
                return SpikeZone(eventDistanceHalfWidth, eventDepthHalfHeight);
            if (shape == 1)
                return CrystalZone(eventDistanceHalfWidth, eventDepthHalfHeight);
            return SlabZone(eventDistanceHalfWidth, eventDepthHalfHeight);
        }

        private static Vector2[] ScaleZone(Vector2[] vertices, float scaleX, float scaleY)
        {
            Vector2[] scaled = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
                scaled[i] = new Vector2(vertices[i].x * scaleX, vertices[i].y * scaleY);
            return scaled;
        }

        // Convex variants keep the separating-axis collision tests exact.
        private static Vector2[] CrystalZone(float halfWidth, float halfHeight)
        {
            return new[]
            {
                new Vector2(0f, -halfHeight),
                new Vector2(halfWidth * 0.85f, -halfHeight * 0.25f),
                new Vector2(halfWidth * 0.65f, halfHeight * 0.65f),
                new Vector2(0f, halfHeight),
                new Vector2(-halfWidth * 0.8f, halfHeight * 0.35f),
                new Vector2(-halfWidth * 0.6f, -halfHeight * 0.55f)
            };
        }

        private static Vector2[] SlabZone(float halfWidth, float halfHeight)
        {
            return new[]
            {
                new Vector2(-halfWidth * 0.8f, -halfHeight * 0.7f),
                new Vector2(halfWidth * 0.75f, -halfHeight),
                new Vector2(halfWidth, halfHeight * 0.45f),
                new Vector2(halfWidth * 0.2f, halfHeight),
                new Vector2(-halfWidth, halfHeight * 0.25f)
            };
        }

        private static Vector2[] RockZone(float halfWidth, float halfHeight)
        {
            return new[]
            {
                new Vector2(-halfWidth * 0.9f, -halfHeight * 0.8f),
                new Vector2(halfWidth * 0.4f, -halfHeight),
                new Vector2(halfWidth, -halfHeight * 0.25f),
                new Vector2(halfWidth * 0.8f, halfHeight * 0.7f),
                new Vector2(-halfWidth * 0.2f, halfHeight),
                new Vector2(-halfWidth, halfHeight * 0.35f)
            };
        }

        // Irregular spike: asymmetric on every side, so it never reads as a right
        // or equilateral triangle at any rotation.
        private static Vector2[] SpikeZone(float halfWidth, float halfHeight)
        {
            return new[]
            {
                new Vector2(0f, -halfHeight),
                new Vector2(halfWidth * 0.8f, halfHeight * 0.5f),
                new Vector2(-halfWidth * 1.2f, halfHeight)
            };
        }
    }
}
