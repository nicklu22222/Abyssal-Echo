using System.Collections.Generic;
using UnityEngine;

namespace AbyssalEcho.Transit
{
    // Authored story routes. Positions and activation times are explicit; nothing in
    // story mode depends on the procedural placement seed used by endless mode.
    public static class TransitStoryEvents
    {
        public static TransitRouteSettings Route(int run)
        {
            if (run == 1)
                return new TransitRouteSettings {
                    TargetDistanceMin = 600f, TargetDistanceMax = 680f,
                    TargetDepthMin = 120f, TargetDepthMax = 170f,
                    BoundaryDistanceMin = -800f, BoundaryDistanceMax = 900f,
                    DriftMinSpeed = 0.2f, DriftMaxSpeed = 0.5f };
            if (run == 2)
                return new TransitRouteSettings {
                    TargetDistanceMin = 700f, TargetDistanceMax = 780f,
                    TargetDepthMin = 200f, TargetDepthMax = 250f,
                    BoundaryDistanceMin = -900f, BoundaryDistanceMax = 1000f,
                    DriftMinSpeed = 0.25f, DriftMaxSpeed = 0.6f };
            if (run == 3)
                return new TransitRouteSettings {
                    TargetDistanceMin = 800f, TargetDistanceMax = 900f,
                    TargetDepthMin = 335f, TargetDepthMax = 365f,
                    TargetRadius = 45f,
                    BoundaryDistanceMin = -1000f, BoundaryDistanceMax = 1100f,
                    DriftMinSpeed = 0.3f, DriftMaxSpeed = 0.7f };
            return new TransitRouteSettings {
                TargetDistanceMin = 900f, TargetDistanceMax = 1000f,
                TargetDepthMin = 260f, TargetDepthMax = 300f,
                TargetRadius = 80f,
                BoundaryDistanceMin = -1100f, BoundaryDistanceMax = 1200f,
                DriftMinSpeed = 0.35f, DriftMaxSpeed = 0.8f };
        }

        public static void Populate(int run, List<TransitEventSpec> events)
        {
            if (run == 1) RunOne(events);
            else if (run == 2) RunTwo(events);
            else if (run == 3) RunThree(events);
            else RunFour(events);
            ProtectLoot(events);
        }

        private static void RunOne(List<TransitEventSpec> events)
        {
            Ice(events,
                100,70,0,0, 145,230,0,0, 185,90,0,0, 225,280,0,0,
                265,65,0,0, 300,245,0,0, 335,100,40,0, 365,300,40,0,
                400,70,80,0, 430,235,80,0, 465,115,120,0, 495,285,120,0,
                525,55,160,0, 550,225,160,0, 575,105,200,0, 610,300,200,0,
                650,65,240,0, 685,215,240,0, 720,100,280,0, 755,275,280,0,
                55,320,0,0, 350,120,40,0, 520,170,160,0, 705,155,240,0);
            Rock(events,
                250,185,60,0, 455,165,120,0, 590,185,200,0, 735,185,280,0);
            Add(events, TransitHazardType.FriendlyCreature, 210,145,0,0);
            Add(events, TransitHazardType.FriendlyCreature, 455,135,80,0);
            Add(events, TransitHazardType.Loot, 360,215,40,0);
        }

        private static void RunTwo(List<TransitEventSpec> events)
        {
            Ice(events,
                80,150,0,0, 120,300,0,0, 160,175,0,0, 200,340,0,0,
                240,145,0,0, 280,290,0,0, 320,160,40,0, 355,370,40,0,
                390,145,80,0, 425,295,80,0, 460,165,120,0, 495,345,120,0,
                530,140,160,0, 565,300,160,0, 600,175,200,0, 635,335,200,0,
                670,145,240,0, 705,290,240,0, 760,120,280,0, 775,330,280,0,
                810,150,320,0, 845,285,320,0, 880,180,360,0, 915,340,360,0,
                105,235,0,0, 260,225,0,0, 445,235,80,0, 620,225,200,0,
                790,230,280,0, 960,220,400,0, 40,360,0,0, 350,160,40,0,
                510,215,120,0, 680,260,240,0, 850,215,320,0, 980,300,400,0);
            Rock(events,
                215,235,40,0, 375,220,80,0, 520,240,120,0,
                655,215,200,0, 800,240,280,0, 930,220,360,0);
            Add(events, TransitHazardType.FriendlyCreature, 185,220,0,0);
            Add(events, TransitHazardType.FriendlyCreature, 390,205,80,0);
            Add(events, TransitHazardType.FriendlyCreature, 680,235,240,0);
            Add(events, TransitHazardType.AggressiveCreature, 510,230,300,25);
            Add(events, TransitHazardType.Loot, 340,285,40,0);
            Add(events, TransitHazardType.Loot, 720,195,240,0);
        }

        private static void RunThree(List<TransitEventSpec> events)
        {
            Ice(events,
                70,260,0,0, 110,410,0,0, 150,285,0,0, 190,455,0,0,
                230,250,0,0, 270,420,0,0, 310,275,40,0, 350,510,40,0,
                390,255,80,0, 430,425,80,0, 470,280,120,0, 510,460,120,0,
                550,245,160,0, 590,415,160,0, 600,230,200,0, 670,450,200,0,
                710,250,240,0, 750,425,240,0, 790,280,280,0, 815,500,280,0,
                870,250,320,0, 910,420,320,0, 950,275,360,0, 990,455,360,0,
                95,345,0,0, 175,365,0,0, 255,335,0,0, 320,340,40,0,
                415,340,80,0, 495,370,120,0, 575,330,160,0, 655,380,200,0,
                735,335,240,0, 815,375,280,0, 895,340,320,0, 975,380,360,0,
                135,510,0,0, 295,520,40,0, 455,505,80,0, 615,520,160,0,
                775,510,240,0, 935,515,320,0, 215,190,0,0, 535,200,120,0,
                855,195,280,0, 1040,350,400,0, 1060,470,400,0, 1020,220,400,0);
            Rock(events,
                205,345,40,0, 325,350,40,0, 445,345,80,0, 565,350,120,0,
                685,345,200,0, 805,350,240,0, 925,345,320,0,
                385,300,80,0, 705,395,200,0, 985,300,360,0);
            Add(events, TransitHazardType.FriendlyCreature, 180,320,0,0);
            Add(events, TransitHazardType.FriendlyCreature, 620,330,160,0);
            Add(events, TransitHazardType.AggressiveCreature, 460,355,260,30);
            Add(events, TransitHazardType.AggressiveCreature, 780,350,480,45);
            Add(events, TransitHazardType.Loot, 360,405,40,0);
            Add(events, TransitHazardType.Loot, 640,300,160,0);
            Add(events, TransitHazardType.Loot, 860,405,280,0);
        }

        private static void RunFour(List<TransitEventSpec> events)
        {
            Ice(events,
                60,190,0,0, 100,360,0,0, 140,215,0,0, 180,400,0,0,
                220,180,0,0, 260,350,0,0, 300,205,40,0, 340,395,40,0,
                380,175,80,0, 420,355,80,0, 460,200,120,0, 500,410,120,0,
                540,180,160,0, 580,350,160,0, 620,205,200,0, 630,450,200,0,
                700,140,240,0, 735,320,240,0, 780,200,280,0, 820,410,280,0,
                860,180,320,0, 900,350,320,0, 940,205,360,0, 990,445,360,0,
                1020,180,400,0, 1060,360,400,0, 1100,210,440,0, 1140,405,440,0,
                85,275,0,0, 165,295,0,0, 245,265,0,0, 325,305,40,0,
                405,270,80,0, 485,300,120,0, 565,260,160,0, 645,310,200,0,
                725,265,240,0, 805,305,280,0, 885,270,320,0, 950,260,360,0,
                125,450,0,0, 285,465,40,0, 445,450,80,0, 605,470,160,0,
                765,455,240,0, 925,465,320,0, 1085,450,400,0, 195,120,0,0,
                515,125,120,0, 835,130,280,0, 1150,280,440,0, 1045,265,400,0,
                355,250,40,0, 675,250,200,0, 995,250,360,0, 1120,340,440,0);
            Rock(events,
                205,275,40,0, 325,280,40,0, 445,275,80,0, 565,280,120,0,
                650,270,200,0, 805,280,240,0, 925,275,320,0, 1045,280,360,0,
                385,325,80,0, 625,235,160,0, 865,325,280,0, 1105,235,400,0,
                505,330,120,0, 770,170,240,0);
            Add(events, TransitHazardType.FriendlyCreature, 230,255,0,0);
            Add(events, TransitHazardType.AggressiveCreature, 480,285,260,25);
            Add(events, TransitHazardType.AggressiveCreature, 760,275,480,40);
            Add(events, TransitHazardType.AggressiveCreature, 1010,285,650,55);
            Add(events, TransitHazardType.Loot, 700,420,240,0);
            Add(events, TransitHazardType.Loot, 710,230,240,0);
            Add(events, TransitHazardType.Loot, 980,335,360,0);
        }

        private static void Ice(List<TransitEventSpec> events, params float[] rows)
        {
            for (int i = 0; i + 3 < rows.Length; i += 4)
            {
                float distance = rows[i];
                float depth = rows[i + 1];
                TransitEventSpec hazard = Polygon(TransitHazardType.Iceberg,
                    distance, depth, rows[i + 2], rows[i + 3], false);
                hazard.Moving = true;
                hazard.DriftSpeed = 0.2f + (i % 3) * 0.1f;
                hazard.DriftSeedA = distance * 0.017f;
                hazard.DriftSeedB = depth * 0.013f;
                events.Add(hazard);
            }
        }

        private static void Rock(List<TransitEventSpec> events, params float[] rows)
        {
            for (int i = 0; i + 3 < rows.Length; i += 4)
                events.Add(Polygon(TransitHazardType.Rock, rows[i], rows[i + 1],
                    rows[i + 2], rows[i + 3], true));
        }

        private static TransitEventSpec Polygon(TransitHazardType type, float distance,
            float depth, float spawnDistance, float spawnSeconds, bool rock)
        {
            float angle = (distance * 0.013f + depth * 0.019f) % (Mathf.PI * 2f);
            float variant = Mathf.Abs(Mathf.Sin(distance * 0.031f + depth * 0.017f));
            float scaleX = rock ? 0.75f + variant * 0.6f : 0.7f + variant * 0.65f;
            float scaleY = rock ? 0.8f + (1f - variant) * 0.45f : 0.75f + (1f - variant) * 0.55f;
            depth = Mathf.Max(0f, depth);
            return new TransitEventSpec {
                Type = type,
                Distance = distance,
                Depth = depth,
                SpawnDistance = distance,
                SpawnDepth = depth,
                Spawned = true,
                ScheduledSpawn = false,
                ZoneVertices = Scale(Rotate(rock ? RockZone() : IceZone(), angle), scaleX, scaleY)
            };
        }

        private static void Add(List<TransitEventSpec> events, TransitHazardType type,
            float distance, float depth, float spawnDistance, float spawnSeconds)
        {
            bool scheduled = spawnDistance > 0f || spawnSeconds > 0f;
            events.Add(new TransitEventSpec {
                Type = type,
                Distance = distance,
                Depth = Mathf.Max(0f, depth),
                SpawnDistance = distance,
                SpawnDepth = Mathf.Max(0f, depth),
                SpawnAtDistance = spawnDistance,
                SpawnAtSeconds = spawnSeconds,
                Spawned = !scheduled,
                ScheduledSpawn = scheduled,
                Radius = type == TransitHazardType.Loot ? 20f : 10f,
                Moving = type == TransitHazardType.Loot,
                DriftSpeed = type == TransitHazardType.Loot ? 0.25f : 0f,
                DriftSeedA = distance * 0.017f,
                DriftSeedB = depth * 0.013f,
                WanderSeedA = distance * 0.021f,
                WanderSeedB = depth * 0.011f
            });
        }

        private static Vector2[] IceZone()
        {
            return new[] {
                new Vector2(-4f,-48f), new Vector2(12f,-10f), new Vector2(17f,28f),
                new Vector2(2f,47f), new Vector2(-18f,18f), new Vector2(-13f,-20f)
            };
        }

        private static Vector2[] RockZone()
        {
            return new[] {
                new Vector2(-20f,-28f), new Vector2(9f,-34f), new Vector2(24f,-9f),
                new Vector2(19f,25f), new Vector2(-5f,36f), new Vector2(-25f,12f)
            };
        }

        private static Vector2[] Scale(Vector2[] source, float scaleX, float scaleY)
        {
            Vector2[] result = new Vector2[source.Length];
            for (int i = 0; i < source.Length; i++)
                result[i] = new Vector2(source[i].x * scaleX, source[i].y * scaleY);
            return result;
        }

        // Size variation must not make a salvage ring physically unreachable.
        private static void ProtectLoot(List<TransitEventSpec> events)
        {
            foreach (TransitEventSpec loot in events)
            {
                if (loot.Type != TransitHazardType.Loot)
                    continue;
                foreach (TransitEventSpec terrain in events)
                {
                    if (terrain.Type != TransitHazardType.Iceberg && terrain.Type != TransitHazardType.Rock)
                        continue;
                    int attempts = 0;
                    while (terrain.DistanceTo(loot) < 6f && attempts < 5)
                    {
                        terrain.ZoneVertices = Scale(terrain.ZoneVertices, 0.85f, 0.85f);
                        attempts++;
                    }
                }
            }
        }

        private static Vector2[] Rotate(Vector2[] source, float angle)
        {
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            Vector2[] result = new Vector2[source.Length];
            for (int i = 0; i < source.Length; i++)
                result[i] = new Vector2(source[i].x * cos - source[i].y * sin,
                    source[i].x * sin + source[i].y * cos);
            return result;
        }
    }
}
