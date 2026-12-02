using UnityEngine;

namespace CircusGame.World
{
    /// <summary>
    /// Builds the walkable town around the lot (#405, CH-4): one flat ground slab out to the Danube quay, street
    /// surfaces and kerb strips from <see cref="BrailaTownLayout"/>, the water beyond the quay, the east gate posts, the
    /// truck's night parking and invisible walls at the town's edge. Everything is flat at y = 0 so the truck and the
    /// players never slide or launch. Streets and kerbs have no colliders, so nothing trips a walker; only the ground
    /// and the boundary do. <c>YardDressing</c> textures parts by their name prefix ("Ground", "Street ...").
    /// </summary>
    static class BrailaTown
    {
        const float k_Thickness = 3f;
        const float k_WallHeight = 6f;
        const float k_WaterDepth = 1.2f;
        const float k_WaterLengthZ = 2400f; // runs on north and south to the horizon (#407)

        static readonly Color k_Asphalt = new Color(0.30f, 0.30f, 0.31f);
        static readonly Color k_Cobble = new Color(0.55f, 0.52f, 0.48f);
        static readonly Color k_Dirt = new Color(0.50f, 0.42f, 0.32f);
        static readonly Color k_Kerb = new Color(0.72f, 0.70f, 0.66f);
        static readonly Color k_Water = new Color(0.22f, 0.36f, 0.44f);
        static readonly Color k_Marking = new Color(0.85f, 0.80f, 0.55f);

        public static void Build(GameObject root, GreyboxLevel.Palette palette)
        {
            // Ground: the lot's old 60 m slab grows to the whole town. Its east face is the quay wall.
            var minX = BrailaTownLayout.MinX;
            var maxX = BrailaTownLayout.QuayEdgeX;
            var minZ = BrailaTownLayout.MinZ;
            var maxZ = BrailaTownLayout.MaxZ;
            GreyboxLevel.Box(root, "Ground", new Vector3((minX + maxX) * 0.5f, -k_Thickness * 0.5f, (minZ + maxZ) * 0.5f),
                new Vector3(maxX - minX, k_Thickness, maxZ - minZ), palette.Get(GreyboxLevel.k_Ground));

            // The Danube: a plane below the quay edge out to the far bank, no collider (the wall below keeps people dry).
            // It runs far beyond the town in z; the far bank and the fields are in BrailaBackdrop (#407).
            var riverWidth = BrailaFarBackdrop.FarBankX - maxX;
            Visual(root, "Danube water", new Vector3(maxX + riverWidth * 0.5f, -k_WaterDepth, (minZ + maxZ) * 0.5f),
                new Vector3(riverWidth, 0.1f, k_WaterLengthZ), palette.Get(k_Water));

            // Streets, a lighter kerb strip down each long side, and the squares.
            var index = 0;
            foreach (var street in BrailaTownLayout.Streets)
            {
                var length = Mathf.Abs(street.X1 - street.X0) + Mathf.Abs(street.Z1 - street.Z0); // streets are axis-aligned
                var along = Mathf.Abs(street.X1 - street.X0) > 0f;
                var centre = new Vector3((street.X0 + street.X1) * 0.5f, 0f, (street.Z0 + street.Z1) * 0.5f);
                var lift = 0.02f + 0.001f * index++; // each street a hair higher so crossings don't flicker
                var size = along ? new Vector3(length, 0.04f, street.Width) : new Vector3(street.Width, 0.04f, length);
                Visual(root, $"Street {KindName(street.Kind)} {street.Name}", centre + Vector3.up * lift, size, palette.Get(KindColor(street.Kind)));

                if (street.Kind != StreetKind.Dirt)
                {
                    var side = street.Width * 0.5f - 0.15f;
                    var kerbSize = along ? new Vector3(length, 0.05f, 0.3f) : new Vector3(0.3f, 0.05f, length);
                    foreach (var sign in new[] { -1f, 1f })
                    {
                        var offset = along ? new Vector3(0f, 0f, sign * side) : new Vector3(sign * side, 0f, 0f);
                        Visual(root, $"Kerb {street.Name}", centre + offset + Vector3.up * (lift + 0.03f), kerbSize, palette.Get(k_Kerb));
                    }
                }
            }

            foreach (var square in BrailaTownLayout.Squares)
            {
                Visual(root, "Street cobble square", new Vector3((square[0] + square[2]) * 0.5f, 0.015f, (square[1] + square[3]) * 0.5f),
                    new Vector3(square[2] - square[0], 0.03f, square[3] - square[1]), palette.Get(k_Cobble));
            }

            // The truck's night parking in the back yard (CH-4h): a painted field, flat and walkable.
            Visual(root, "Street dirt Truck night parking", new Vector3(BrailaTownLayout.TruckNightX, 0.03f, BrailaTownLayout.TruckNightZ),
                new Vector3(6f, 0.02f, 9f), palette.Get(k_Marking));

            BuildEastGate(root, palette);
            BuildBoundary(root);
        }

        /// <summary>Two posts and a banner beam over the gap that <c>GreyboxLevel</c> leaves in the lot's east fence.</summary>
        static void BuildEastGate(GameObject root, GreyboxLevel.Palette palette)
        {
            var post = palette.Get(new Color(0.40f, 0.40f, 0.42f));
            var x = BrailaTownLayout.EastGateX;
            var z = BrailaTownLayout.EastGateZ;
            var half = BrailaTownLayout.EastGateHalfWidth;
            GreyboxLevel.Box(root, "Gate post east (south)", new Vector3(x, 2f, z - half), new Vector3(1.2f, 4f, 1.2f), post);
            GreyboxLevel.Box(root, "Gate post east (north)", new Vector3(x, 2f, z + half), new Vector3(1.2f, 4f, 1.2f), post);
            Visual(root, "Gate beam east", new Vector3(x, 4.3f, z), new Vector3(0.6f, 0.6f, half * 2f + 1.2f), post);
        }

        /// <summary>Invisible walls just outside the walkable ground, so nobody walks off the world or into the river.</summary>
        static void BuildBoundary(GameObject root)
        {
            var minX = BrailaTownLayout.MinX;
            var maxX = BrailaTownLayout.QuayEdgeX;
            var minZ = BrailaTownLayout.MinZ;
            var maxZ = BrailaTownLayout.MaxZ;
            var width = maxX - minX;
            var depth = maxZ - minZ;
            Blocker(root, "Edge north", new Vector3((minX + maxX) * 0.5f, k_WallHeight * 0.5f, maxZ + 0.5f), new Vector3(width + 2f, k_WallHeight, 1f));
            Blocker(root, "Edge east (quay)", new Vector3(maxX + 0.5f, k_WallHeight * 0.5f, (minZ + maxZ) * 0.5f), new Vector3(1f, k_WallHeight, depth + 2f));
            Blocker(root, "Edge west", new Vector3(minX - 0.5f, k_WallHeight * 0.5f, (minZ + maxZ) * 0.5f), new Vector3(1f, k_WallHeight, depth + 2f));

            // South edge east of the lot; the lot's own fence and the gate lane cover x -30..30.
            var southStart = GreyboxLevel.YardHalf;
            Blocker(root, "Edge south", new Vector3((southStart + maxX) * 0.5f, k_WallHeight * 0.5f, minZ - 0.5f),
                new Vector3(maxX - southStart, k_WallHeight, 1f));
        }

        static void Blocker(GameObject root, string name, Vector3 position, Vector3 size)
        {
            var wall = new GameObject(name, typeof(BoxCollider)).transform;
            wall.SetParent(root.transform, false);
            wall.localPosition = position;
            wall.GetComponent<BoxCollider>().size = size;
        }

        static GameObject Visual(GameObject root, string name, Vector3 position, Vector3 size, Material material)
        {
            var part = GreyboxLevel.Box(root, name, position, size, material);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        static string KindName(StreetKind kind) => kind switch
        {
            StreetKind.Asphalt => "asphalt",
            StreetKind.Cobble => "cobble",
            _ => "dirt",
        };

        static Color KindColor(StreetKind kind) => kind switch
        {
            StreetKind.Asphalt => k_Asphalt,
            StreetKind.Cobble => k_Cobble,
            _ => k_Dirt,
        };
    }
}
