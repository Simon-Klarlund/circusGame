using CircusGame.Art;
using CircusGame.Decor;
using UnityEngine;

namespace CircusGame.World
{
    /// <summary>
    /// Builds the walkable town around the lot (#405, CH-4): one flat ground slab out to the Danube quay, street
    /// surfaces and kerb strips from <see cref="BrailaTownLayout"/>, the east gate posts, the
    /// truck's night parking and the quay rail. Everything is flat at y = 0 so the truck and the
    /// players never slide or launch. Streets and kerbs have no colliders, so nothing trips a walker; only the ground
    /// and the boundary do. <c>YardDressing</c> textures parts by their name prefix ("Ground", "Street ...").
    /// </summary>
    static class BrailaTown
    {
        const float k_Thickness = 3f;
        const float k_WallHeight = 6f;

        static readonly Color k_Asphalt = new Color(0.30f, 0.30f, 0.31f);

        /// <summary>Metres per repeat of the asphalt texture (YardDressing and the curved strips' UVs must agree).</summary>
        public const float AsphaltMetresPerTile = 4f;
        static readonly Color k_Cobble = new Color(0.55f, 0.52f, 0.48f);
        static readonly Color k_Dirt = new Color(0.50f, 0.42f, 0.32f);
        static readonly Color k_Kerb = new Color(0.72f, 0.70f, 0.66f);
        static readonly Color k_Stone = new Color(0.40f, 0.37f, 0.33f); // darker than the mud: lighter stones glared white in the sun (road tour 2)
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

            // The water (the Danube, the north channel, the salt lake and the south channel) is built by BrailaWaterLevel.

            // Streets, a lighter kerb strip down each long side, and the squares.
            var index = 0;
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (!street.IsAxisAligned)
                {
                    CurvedStreet(root, street, 0.02f + 0.001f * index++, palette); // rings and radials of the old centre (#461)
                    continue;
                }

                var length = Mathf.Abs(street.X1 - street.X0) + Mathf.Abs(street.Z1 - street.Z0); // streets are axis-aligned
                var along = Mathf.Abs(street.X1 - street.X0) > 0f;
                var centre = new Vector3((street.X0 + street.X1) * 0.5f, 0f, (street.Z0 + street.Z1) * 0.5f);
                var dir = new Vector3(street.X1 - street.X0, 0f, street.Z1 - street.Z0).normalized;
                // An end that meets another street runs on to that street's far kerb, so corners and T-crossings have no missing notch.
                var startCap = BrailaTownLayout.EndCap(street, street.X0, street.Z0);
                var endCap = BrailaTownLayout.EndCap(street, street.X1, street.Z1);
                length += startCap + endCap;
                centre += dir * ((endCap - startCap) * 0.5f);
                var lift = 0.02f + 0.001f * index++; // each street a hair higher so crossings don't flicker
                if (street.Kind == StreetKind.Dirt)
                {
                    // A band below every paved street's lift (those start at 0.02), so a dirt lane's end cap doesn't paint over the asphalt it
                    // joins (tour 20, police door); dirt lanes still step a hair apart among themselves.
                    lift = 0.012f + 0.00005f * index;
                }

                // Length always on local x: SurfaceSkin.Tiling puts the longest side on the texture's u, which is the top face's x, so a street
                // scaled along z had its cobbles smeared into stripes.
                var part = Visual(root, $"Street {KindName(street.Kind)} {street.Name}", centre + Vector3.up * lift, new Vector3(length, 0.04f, street.Width),
                    palette.Get(KindColor(street.Kind)));
                if (!along)
                {
                    part.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                }

                if (street.Kind != StreetKind.Dirt)
                {
                    Kerbs(root, street, lift, palette);
                }
            }

            foreach (var street in BrailaTownLayout.AllStreets)
            {
                Stones(root, street, palette);
            }

            CurvedStreet(root, BrailaTownLayout.PortSquare, 0.02f + 0.001f * index, palette); // the old port's square on the quay (#461)

            // The circus lane stops 1.5 m short of the lot (BrailaTownLayout); this patch closes the gap to the lot's edge.
            const float laneLength = 2f;
            Visual(root, "Street asphalt Gate lane", new Vector3(BrailaTownLayout.RoadInX, 0.02f, BrailaTownLayout.LotSouthZ - laneLength * 0.5f),
                new Vector3(laneLength, 0.04f, 8f), palette.Get(k_Asphalt)).transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // length on x, see above

            foreach (var square in BrailaTownLayout.Squares)
            {
                Visual(root, "Street cobble square", new Vector3((square[0] + square[2]) * 0.5f, 0.015f, (square[1] + square[3]) * 0.5f),
                    new Vector3(square[2] - square[0], 0.03f, square[3] - square[1]), palette.Get(k_Cobble));
            }

            // The truck's night parking in the back yard (CH-4h): a painted field, flat and walkable.
            Visual(root, "Street dirt Truck night parking", new Vector3(BrailaTownLayout.TruckNightX, 0.03f, BrailaTownLayout.TruckNightZ),
                new Vector3(6f, 0.02f, 9f), palette.Get(k_Marking));

            BuildEastGate(root, palette);
            BuildBoundary(root, palette);
        }

        /// <summary>A dirt lane's pebbles and edge stones (PathStones) as one combined mesh, no colliders, culled far away.</summary>
        static void Stones(GameObject root, StreetSegment street, GreyboxLevel.Palette palette)
        {
            var stones = PathStones.Along(street);
            if (stones.Count == 0)
            {
                return;
            }

            var rock = GeneratedMeshes.Get("Path stone", PathStones.Rock);
            var instances = new CombineInstance[stones.Count];
            for (var i = 0; i < stones.Count; i++)
            {
                var stone = stones[i];
                // Sunk a little and flattened, so it lies in the dirt instead of sitting on it.
                instances[i] = new CombineInstance
                {
                    mesh = rock,
                    transform = Matrix4x4.TRS(new Vector3(stone.X, -stone.Size * 0.15f, stone.Z), Quaternion.Euler(0f, stone.Yaw, 0f),
                        new Vector3(stone.Size, stone.Size * 0.55f, stone.Size * 0.8f)),
                };
            }

            var go = new GameObject("Path stones " + street.Name);
            go.isStatic = true;
            go.transform.SetParent(root.transform, false);
            var mesh = new Mesh { name = go.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(instances, true, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GeneratedMeshes.Shaded(palette.Get(k_Kerb), k_Stone, "Path stone");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            DistanceCull.Apply(go, new Renderer[] { renderer }, 160f);
        }

        /// <summary>
        /// A street that is not along x or z (a ring or a radial of the old centre, #461): a generated flat strip along its centre line, and a lighter
        /// kerb strip down each side. Same heights as the boxes of the old grid, no colliders. The name keeps the "Street cobble" prefix so the cobble gets its texture.
        /// </summary>
        static void CurvedStreet(GameObject root, StreetSegment street, float lift, GreyboxLevel.Palette palette)
        {
            var half = street.Width * 0.5f;
            var tile = street.Kind == StreetKind.Dirt ? 4f : street.Kind == StreetKind.Asphalt ? AsphaltMetresPerTile : 2f; // the tiles YardDressing uses
            Strip(root, $"Street {KindName(street.Kind)} {street.Name}", StreetStrip.Build(street, 0f, half, tile), lift + 0.02f, palette.Get(KindColor(street.Kind)));
            if (street.Kind == StreetKind.Dirt || half < 1f)
            {
                return;
            }

            Kerbs(root, street, lift, palette);
        }

        // A light strip down each side that stops where it would cross another street or the port square (#531).
        static void Kerbs(GameObject root, StreetSegment street, float lift, GreyboxLevel.Palette palette)
        {
            var half = street.Width * 0.5f;
            foreach (var sign in new[] { -1f, 1f })
            {
                if (street.IsArc && sign > 0f && half >= street.Radius)
                {
                    continue; // the old port's square reaches the fan's centre: no kerb round a point
                }

                Strip(root, $"Kerb {street.Name}", StreetStrip.Build(street, sign * (half - 0.15f), 0.15f, 2f, (x, z) => InsideAnother(street, x, z)),
                    lift + 0.055f, palette.Get(k_Kerb));
            }
        }

        static bool InsideAnother(StreetSegment street, float x, float z)
        {
            if (street.Name != BrailaTownLayout.PortSquare.Name && BrailaTownLayout.IsInPortSquare(x, z, 0f))
            {
                return true;
            }

            foreach (var other in BrailaTownLayout.AllStreets)
            {
                if (other.Name != street.Name && other.DistanceTo(x, z) < other.Width * 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        static void Strip(GameObject root, string name, StripGeometry geometry, float y, Material material)
        {
            var vertices = new Vector3[geometry.VertexCount];
            var uv = new Vector2[geometry.VertexCount];
            for (var i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(geometry.X[i], y, geometry.Z[i]);
                uv[i] = new Vector2(geometry.U[i], geometry.V[i]);
            }

            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = geometry.Triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.isStatic = true;
            part.transform.SetParent(root.transform, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>
        /// The town's way into the lot (#534): the painted "Circul Lazar" arch the crew can also build (<see cref="DecorMeshes"/>), 1.8 times its size so it
        /// spans the 8 m gap, turned to face along x. Only its two posts are solid.
        /// </summary>
        static void BuildEastGate(GameObject root, GreyboxLevel.Palette palette)
        {
            const float scale = 1.8f;
            var x = BrailaTownLayout.EastGateX;
            var z = BrailaTownLayout.EastGateZ;
            var half = BrailaTownLayout.EastGateHalfWidth;
            var gate = new GameObject("Gate east", typeof(MeshFilter), typeof(MeshRenderer));
            gate.isStatic = true;
            gate.transform.SetParent(root.transform, false);
            gate.transform.localPosition = new Vector3(x, 0f, z);
            gate.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            gate.transform.localScale = Vector3.one * scale;
            gate.GetComponent<MeshFilter>().sharedMesh = GeneratedMeshes.Get("decor.EntranceGate.body", () => DecorMeshes.Build(DecorKind.EntranceGate).Body);
            gate.GetComponent<MeshRenderer>().sharedMaterial = GeneratedMeshes.Shaded(palette.Get(Color.white), Color.white, "East gate");

            foreach (var side in new[] { -1f, 1f })
            {
                var post = new GameObject("Gate post east", typeof(BoxCollider));
                post.transform.SetParent(root.transform, false);
                post.transform.localPosition = new Vector3(x, 3.2f, z + side * half);
                post.GetComponent<BoxCollider>().size = new Vector3(0.9f, 6.4f, 0.9f);
            }
        }

        /// <summary>
        /// The quay's edge: a low rail you can see (posts and a top rail) with a collider that keeps people dry. The other three
        /// edges of the old town are open now; the play area's edges are the ridges and the bank (<c>CountrysideLevel</c>).
        /// </summary>
        static void BuildBoundary(GameObject root, GreyboxLevel.Palette palette)
        {
            var maxX = BrailaTownLayout.QuayEdgeX;
            var minZ = BrailaTownLayout.MinZ;
            var maxZ = BrailaTownLayout.MaxZ;
            Blocker(root, "Edge east (quay)", new Vector3(maxX + 0.5f, k_WallHeight * 0.5f, (minZ + maxZ) * 0.5f), new Vector3(1f, k_WallHeight, maxZ - minZ + 2f));

            var rail = palette.Get(new Color(0.40f, 0.40f, 0.42f));
            for (var z = minZ + 3f; z < maxZ; z += 6f)
            {
                Visual(root, "Quay post", new Vector3(maxX - 0.2f, 0.5f, z), new Vector3(0.15f, 1f, 0.15f), rail);
            }

            Visual(root, "Quay rail", new Vector3(maxX - 0.2f, 1f, (minZ + maxZ) * 0.5f), new Vector3(0.1f, 0.1f, maxZ - minZ), rail);

            // The promenade and the port carry the rail on north to the end of the quay (#442); the reed bank collider already stops walkers.
            var railEnd = BrailaExpansion.PromenadeMaxZ + 15f;
            for (var z = maxZ + 4f; z < railEnd; z += 8f)
            {
                Visual(root, "Quay post", new Vector3(maxX - 0.2f, 0.5f, z), new Vector3(0.15f, 1f, 0.15f), rail);
            }

            Visual(root, "Quay rail", new Vector3(maxX - 0.2f, 1f, (maxZ + railEnd) * 0.5f), new Vector3(0.1f, 0.1f, railEnd - maxZ), rail);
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
            StreetKind.Boulevard => "cobble",
            _ => "dirt",
        };

        static Color KindColor(StreetKind kind) => kind switch
        {
            StreetKind.Asphalt => k_Asphalt,
            StreetKind.Cobble => k_Cobble,
            StreetKind.Boulevard => k_Cobble,
            _ => k_Dirt,
        };
    }
}
