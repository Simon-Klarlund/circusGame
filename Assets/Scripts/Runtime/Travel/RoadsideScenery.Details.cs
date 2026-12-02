using UnityEngine;
using Random = System.Random;

namespace CircusGame.Travel
{
    /// <summary>
    /// More Romanian roadside on the drive into Braila (GFX-23): sagging power lines, wooden fences, a church, a water
    /// tower, a windmill, a silo, scarecrows, tractors, a fruit stall, kilometre stones and road signs. Same rules as the
    /// rest of <see cref="RoadsideScenery"/>: flat low-poly, no colliders, fixed seeds so every machine sees the same road.
    /// </summary>
    static partial class RoadsideScenery
    {
        static readonly Color k_Steel = new Color(0.45f, 0.48f, 0.52f);
        static readonly Color k_Stone = new Color(0.78f, 0.76f, 0.70f);
        static readonly Color k_Green = new Color(0.22f, 0.45f, 0.30f);

        static void Details(Parts parts, Random random, float length, float townStart, bool withTown)
        {
            // Wooden fences along the field edges and kilometre stones every 250 m.
            for (var z = 60f; z < length - 60f; z += 130f)
            {
                var side = ((int)(z / 130f) & 1) == 0 ? -1f : 1f;
                Fence(parts, side * (k_NearEdge + 2.5f), z, 40f);
            }

            for (var z = 250f; z < length - 50f; z += 250f)
            {
                KilometreStone(parts, 13.5f, z, (int)(z / 250f));
            }

            // Open country: windmill, silo, water tower, scarecrows, tractors and a fruit stall.
            var landmarkSide = 1f;
            for (var z = 140f; z < townStart; z += 200f)
            {
                switch ((int)(z / 200f) % 4)
                {
                    case 0:
                        Windmill(parts, landmarkSide * (k_NearEdge + 34f), z);
                        break;
                    case 1:
                        Silo(parts, landmarkSide * (k_NearEdge + 20f), z);
                        break;
                    case 2:
                        WaterTower(parts, landmarkSide * (k_NearEdge + 26f), z);
                        break;
                    default:
                        FruitStall(parts, random, landmarkSide * (k_NearEdge - 4f), z);
                        break;
                }

                Scarecrow(parts, -landmarkSide * (k_NearEdge + 16f), z + 35f);
                Tractor(parts, random, -landmarkSide * (k_NearEdge + 9f), z + 70f);
                landmarkSide = -landmarkSide;
            }

            if (withTown)
            {
                Church(parts, -1f, townStart + 210f);
                RoadSign(parts, 1f, townStart + 20f, "BRAILA", k_Green);
                RoadSign(parts, -1f, townStart + 300f, "CENTRU", k_Blue);
                Tractor(parts, random, 24f, townStart + 120f);
            }
        }

        /// <summary>A power line to the next pole as a few straight pieces, hanging lower in the middle.</summary>
        static void SaggingWire(Parts parts, Transform pole, float x, float span)
        {
            const int pieces = 6;
            const float sag = 1.1f;
            var step = span / pieces;
            for (var i = 0; i < pieces; i++)
            {
                var t0 = i / (float)pieces;
                var t1 = (i + 1) / (float)pieces;
                var y0 = 7.45f - sag * 4f * t0 * (1f - t0);
                var y1 = 7.45f - sag * 4f * t1 * (1f - t1);
                var wire = parts.Box(pole, "Wire", new Vector3(x, (y0 + y1) * 0.5f, (i + 0.5f) * step), new Vector3(0.03f, 0.03f, step * 1.02f), k_Metal);
                wire.localRotation = Quaternion.Euler(-Mathf.Atan2(y1 - y0, step) * Mathf.Rad2Deg, 0f, 0f);
            }
        }

        static void Fence(Parts parts, float x, float z, float span)
        {
            var fence = parts.Group("Fence");
            fence.localPosition = new Vector3(x, 0f, z);
            parts.Box(fence, "Rail", new Vector3(0f, 0.95f, span * 0.5f), new Vector3(0.08f, 0.1f, span), k_Fence);
            parts.Box(fence, "Rail", new Vector3(0f, 0.55f, span * 0.5f), new Vector3(0.08f, 0.1f, span), k_Fence);
            for (var d = 0f; d <= span; d += 4f)
            {
                parts.Box(fence, "Post", new Vector3(0f, 0.6f, d), new Vector3(0.16f, 1.2f, 0.16f), k_Trunk);
            }
        }

        static void KilometreStone(Parts parts, float x, float z, int km)
        {
            var stone = parts.Group("Kilometre stone");
            stone.localPosition = new Vector3(x, 0f, z);
            parts.Box(stone, "Stone", new Vector3(0f, 0.4f, 0f), new Vector3(0.4f, 0.8f, 0.2f), k_Stone);
            parts.Box(stone, "Cap", new Vector3(0f, 0.85f, 0f), new Vector3(0.4f, 0.1f, 0.2f), k_Red);
            parts.Label(stone, km.ToString(), new Vector3(0f, 0.45f, -0.11f), k_Metal, 0.04f);
        }

        static void Windmill(Parts parts, float x, float z)
        {
            var mill = parts.Group("Windmill");
            mill.localPosition = new Vector3(x, 0f, z);
            parts.Shape(PrimitiveType.Cylinder, mill, "Tower", new Vector3(0f, 3f, 0f), new Vector3(3f, 3f, 3f), k_Cream);
            parts.Shape(PrimitiveType.Cylinder, mill, "Cap", new Vector3(0f, 6.4f, 0f), new Vector3(3.4f, 0.4f, 3.4f), k_Red);
            parts.Box(mill, "Door", new Vector3(0f, 0.9f, -1.5f), new Vector3(0.9f, 1.8f, 0.1f), k_Door);
            var hub = new Vector3(0f, 5.6f, -1.8f);
            for (var i = 0; i < 4; i++)
            {
                var sail = parts.Box(mill, "Sail", hub, new Vector3(0.7f, 4.6f, 0.08f), k_Cream);
                sail.localPosition = hub + Quaternion.Euler(0f, 0f, 20f + i * 90f) * new Vector3(0f, 2.4f, 0f);
                sail.localRotation = Quaternion.Euler(0f, 0f, 20f + i * 90f);
            }
        }

        static void Silo(Parts parts, float x, float z)
        {
            var silo = parts.Group("Grain silo");
            silo.localPosition = new Vector3(x, 0f, z);
            parts.Shape(PrimitiveType.Cylinder, silo, "Body", new Vector3(0f, 4.5f, 0f), new Vector3(3.6f, 4.5f, 3.6f), k_Steel);
            parts.Shape(PrimitiveType.Sphere, silo, "Dome", new Vector3(0f, 9f, 0f), new Vector3(3.6f, 1.6f, 3.6f), k_Steel * 0.9f);
            parts.Box(silo, "Ladder", new Vector3(1.85f, 4.5f, 0f), new Vector3(0.1f, 9f, 0.5f), k_Metal);
            parts.Shape(PrimitiveType.Cylinder, silo, "Base", new Vector3(0f, 0.2f, 0f), new Vector3(4f, 0.2f, 4f), k_Stone);
        }

        static void WaterTower(Parts parts, float x, float z)
        {
            var tower = parts.Group("Water tower");
            tower.localPosition = new Vector3(x, 0f, z);
            for (var i = 0; i < 4; i++)
            {
                parts.Box(tower, "Leg", new Vector3(i % 2 == 0 ? -1.2f : 1.2f, 4f, i < 2 ? -1.2f : 1.2f), new Vector3(0.25f, 8f, 0.25f), k_Metal);
            }

            parts.Box(tower, "Brace", new Vector3(0f, 3f, 0f), new Vector3(2.6f, 0.15f, 2.6f), k_Metal);
            parts.Shape(PrimitiveType.Cylinder, tower, "Tank", new Vector3(0f, 9f, 0f), new Vector3(4f, 1.6f, 4f), k_Blue);
            parts.Shape(PrimitiveType.Sphere, tower, "Lid", new Vector3(0f, 10.6f, 0f), new Vector3(4f, 1.2f, 4f), k_Blue * 0.9f);
        }

        static void Scarecrow(Parts parts, float x, float z)
        {
            var crow = parts.Group("Scarecrow");
            crow.localPosition = new Vector3(x, 0f, z);
            parts.Box(crow, "Pole", new Vector3(0f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 0.1f), k_Trunk);
            parts.Box(crow, "Arms", new Vector3(0f, 1.7f, 0f), new Vector3(1.6f, 0.1f, 0.1f), k_Trunk);
            parts.Box(crow, "Coat", new Vector3(0f, 1.45f, 0f), new Vector3(0.7f, 0.9f, 0.25f), k_Blue);
            parts.Shape(PrimitiveType.Sphere, crow, "Head", new Vector3(0f, 2.1f, 0f), Vector3.one * 0.4f, k_Hay);
            parts.Shape(PrimitiveType.Cylinder, crow, "Hat", new Vector3(0f, 2.35f, 0f), new Vector3(0.7f, 0.04f, 0.7f), k_Door);
            parts.Shape(PrimitiveType.Cylinder, crow, "Hat top", new Vector3(0f, 2.5f, 0f), new Vector3(0.35f, 0.15f, 0.35f), k_Door);
        }

        static void Tractor(Parts parts, Random random, float x, float z)
        {
            var tractor = parts.Group("Tractor");
            tractor.localPosition = new Vector3(x, 0f, z);
            tractor.localRotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            parts.Box(tractor, "Body", new Vector3(0f, 1.2f, 0.4f), new Vector3(1.4f, 1f, 2.6f), k_Red);
            parts.Box(tractor, "Bonnet", new Vector3(0f, 1.0f, 1.6f), new Vector3(1f, 0.8f, 1.3f), k_Red * 0.9f);
            parts.Box(tractor, "Cab", new Vector3(0f, 2.2f, -0.2f), new Vector3(1.3f, 1.2f, 1.3f), k_Window * 0.6f);
            parts.Box(tractor, "Cab roof", new Vector3(0f, 2.85f, -0.2f), new Vector3(1.5f, 0.12f, 1.5f), k_Metal);
            parts.Shape(PrimitiveType.Cylinder, tractor, "Exhaust", new Vector3(0.35f, 2f, 1.6f), new Vector3(0.12f, 0.6f, 0.12f), k_Metal);
            foreach (var sx in new[] { -0.85f, 0.85f })
            {
                Wheel(parts, tractor, new Vector3(sx, 0.9f, -0.3f), 1.8f);
                Wheel(parts, tractor, new Vector3(sx, 0.55f, 1.5f), 1.1f);
            }
        }

        static void Wheel(Parts parts, Transform parent, Vector3 position, float diameter)
        {
            var wheel = parts.Shape(PrimitiveType.Cylinder, parent, "Wheel", position, new Vector3(diameter, 0.2f, diameter), k_Metal);
            wheel.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        static void FruitStall(Parts parts, Random random, float x, float z)
        {
            var stall = parts.Group("Fruit stall");
            stall.localPosition = new Vector3(x, 0f, z);
            parts.Box(stall, "Counter", new Vector3(0f, 0.5f, 0f), new Vector3(3f, 1f, 1f), k_Fence);
            parts.Box(stall, "Awning", new Vector3(0f, 2.4f, 0f), new Vector3(3.4f, 0.12f, 1.8f), k_Red);
            parts.Box(stall, "Post", new Vector3(-1.6f, 1.2f, -0.8f), new Vector3(0.1f, 2.4f, 0.1f), k_Trunk);
            parts.Box(stall, "Post", new Vector3(1.6f, 1.2f, -0.8f), new Vector3(0.1f, 2.4f, 0.1f), k_Trunk);
            var fruit = new[] { k_Red, k_Gold, k_Leaves[0], new Color(0.55f, 0.20f, 0.35f) };
            for (var i = 0; i < 8; i++)
            {
                parts.Shape(PrimitiveType.Sphere, stall, "Fruit", new Vector3(-1.2f + i * 0.34f, 1.08f, (float)(random.NextDouble() - 0.5) * 0.4f), Vector3.one * 0.26f, fruit[i % fruit.Length]);
            }
        }

        static void Church(Parts parts, float side, float z)
        {
            var church = parts.Group("Church");
            church.localPosition = new Vector3(side * (k_NearEdge + 14f), 0f, z);
            parts.Box(church, "Nave", new Vector3(0f, 3f, 0f), new Vector3(7f, 6f, 12f), k_Cream);
            parts.Box(church, "Nave roof", new Vector3(0f, 6.4f, 0f), new Vector3(7.6f, 0.8f, 12.6f), k_Roofs[2]);
            parts.Box(church, "Tower", new Vector3(0f, 6f, -5f), new Vector3(3.2f, 12f, 3.2f), k_Cream);
            parts.Shape(PrimitiveType.Cylinder, church, "Spire", new Vector3(0f, 14f, -5f), new Vector3(2.2f, 2f, 2.2f), k_Roofs[2]);
            parts.Shape(PrimitiveType.Sphere, church, "Onion", new Vector3(0f, 16.2f, -5f), new Vector3(2.4f, 2.8f, 2.4f), k_Gold);
            parts.Box(church, "Cross", new Vector3(0f, 18.4f, -5f), new Vector3(0.12f, 1.4f, 0.12f), k_Gold);
            parts.Box(church, "Cross arm", new Vector3(0f, 18.7f, -5f), new Vector3(0.7f, 0.12f, 0.12f), k_Gold);
            parts.Box(church, "Door", new Vector3(-side * 3.55f, 1.3f, 0f), new Vector3(0.1f, 2.6f, 1.6f), k_Door);
            for (var i = -1; i <= 1; i += 2)
            {
                parts.Box(church, "Window", new Vector3(-side * 3.55f, 3.6f, i * 3f), new Vector3(0.1f, 1.8f, 0.9f), k_Window);
            }
        }

        static void RoadSign(Parts parts, float side, float z, string text, Color board)
        {
            var sign = parts.Group("Road sign");
            sign.localPosition = new Vector3(side * 13f, 0f, z);
            parts.Box(sign, "Post", new Vector3(0f, 1.3f, 0f), new Vector3(0.1f, 2.6f, 0.1f), k_Metal);
            parts.Box(sign, "Board", new Vector3(0f, 2.7f, 0f), new Vector3(1.9f, 0.7f, 0.06f), board);
            parts.Label(sign, text, new Vector3(0f, 2.7f, -0.05f), k_Cream, 0.05f);
        }
    }
}
