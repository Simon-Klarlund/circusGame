using System.Collections.Generic;
using CircusGame.Art;
using CircusGame.Character;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.World
{
    /// <summary>
    /// Builds the open world round the town (the countryside): ground you can walk on across the whole island, farm yards, fields with
    /// furrows (one combined mesh per material and 400 m cell), groves and the willows along every shore, the reed bank along the
    /// Danube, the safety net far below, and calls the water (<see cref="BrailaWaterLevel"/>), the new centre's boulevard and avenue
    /// trees (<see cref="BrailaExpansionLevel"/>) and the road block on the causeway. Placement is decided in <see cref="BrailaCountryside"/>
    /// (engine-free, tested). Every piece of scenery is static; trees are combined into one mesh per grove or shore strip, so the forest
    /// costs a handful of draw calls, and a grove or field chunk drops out of view past <see cref="k_CullDistance"/> through a one-level LODGroup.
    /// </summary>
    static class CountrysideLevel
    {
        const float k_Thickness = 3f;
        const float k_CullDistance = 1000f; // past the fog's end (900 m), so culling never shows
        const float k_FieldCell = 400f;

        static readonly Color k_Meadow = new Color(0.42f, 0.52f, 0.28f);
        static readonly Color[] k_FieldColours =
        {
            new Color(0.74f, 0.62f, 0.30f), // wheat
            new Color(0.45f, 0.34f, 0.24f), // ploughed
            new Color(0.78f, 0.68f, 0.22f), // sunflowers
            new Color(0.42f, 0.52f, 0.28f), // meadow
        };

        static readonly Color k_Furrow = new Color(0.34f, 0.26f, 0.18f);

        // Crop rows standing on the fields (#533): the slabs alone read as flat sheets of dirt. Indices after the furrow in BuildFields' groups.
        const int k_WheatRow = 5, k_Stalk = 6, k_Bloom = 7;
        static readonly Color k_WheatCrop = new Color(0.86f, 0.72f, 0.36f);
        static readonly Color k_StalkGreen = new Color(0.36f, 0.48f, 0.22f);
        static readonly Color k_BloomYellow = new Color(0.96f, 0.78f, 0.18f);
        static readonly Color k_MeadowHill = new Color(0.46f, 0.58f, 0.30f);
        static readonly Color[] k_Leaves =
        {
            new Color(0.26f, 0.38f, 0.22f),
            new Color(0.32f, 0.42f, 0.24f),
            new Color(0.22f, 0.33f, 0.20f),
        };

        static readonly Color k_Willow = new Color(0.46f, 0.52f, 0.28f);
        static readonly Color k_Yard = new Color(0.50f, 0.42f, 0.32f);

        public static void Build(GameObject root, GreyboxLevel.Palette palette)
        {
            BuildGround(root, palette);
            var content = BrailaCountryside.Generate();
            BuildFarmYards(root, palette);
            BuildFields(root, palette, content);

            var leaves = new Material[k_Leaves.Length];
            for (var i = 0; i < leaves.Length; i++)
            {
                leaves[i] = palette.Get(k_Leaves[i]);
            }

            var groves = new GameObject("Groves").transform;
            groves.SetParent(root.transform, false);
            for (var i = 0; i < content.Forests.Count; i++)
            {
                BuildPatch(groves, content.Forests[i], $"Grove {i}", leaves[i % leaves.Length], true);
            }

            var willows = palette.Get(k_Willow);
            var bank = BrailaCountryside.ShoreTrees();
            for (var i = 0; i < bank.Count; i++)
            {
                BuildPatch(groves, bank[i], $"Shore willows {i}", willows, false);
            }

            BuildPatch(groves, BrailaCountryside.RoadsideTrees(), "South road trees", leaves[0], true);
            var tracks = BrailaCountryside.TrackTrees();
            for (var i = 0; i < tracks.Count; i++)
            {
                BuildPatch(groves, tracks[i], $"Track trees {i}", leaves[(i + 1) % leaves.Length], true);
            }
            BuildBank(root);
            BrailaWaterLevel.Build(root, palette);
            BrailaExpansionLevel.Build(root, palette);
            RoadBlockGate.Build(root, palette);
            BuildSafetyNet(root);
        }

        // Ground you can walk on in the whole area outside the old town's slab (that one is built by BrailaTown). The pieces tile
        // exactly, so no two top faces overlap. "Ground" in the name lets YardDressing give them the mud texture.
        static void BuildGround(GameObject root, GreyboxLevel.Palette palette)
        {
            var material = palette.Get(GreyboxLevel.k_Ground);
            Slab(root, "Ground west", BrailaWater.LandMinX, BrailaTownLayout.MinX, BrailaWater.LandMinZ, BrailaWater.LandMaxZ, material);
            Slab(root, "Ground south", BrailaTownLayout.MinX, BrailaTownLayout.QuayEdgeX, BrailaWater.LandMinZ, BrailaTownLayout.MinZ, material);
            Slab(root, "Ground north", BrailaTownLayout.MinX, BrailaTownLayout.QuayEdgeX, BrailaTownLayout.MaxZ, BrailaWater.LandMaxZ, material);
        }

        static void Slab(GameObject root, string name, float minX, float maxX, float minZ, float maxZ, Material material) =>
            GreyboxLevel.Box(root, name, new Vector3((minX + maxX) * 0.5f, -k_Thickness * 0.5f, (minZ + maxZ) * 0.5f),
                new Vector3(maxX - minX, k_Thickness, maxZ - minZ), material);

        static void BuildFarmYards(GameObject root, GreyboxLevel.Palette palette)
        {
            var material = palette.Get(k_Yard);
            var yards = BrailaCountryside.FarmYards();
            for (var i = 0; i < yards.Count; i++)
            {
                var r = yards[i];
                Flat(root, $"Street dirt Farm yard {i}", new Vector3((r.MinX + r.MaxX) * 0.5f, 0.03f, (r.MinZ + r.MaxZ) * 0.5f),
                    new Vector3(r.MaxX - r.MinX, 0.02f, r.MaxZ - r.MinZ), material);
                FarmYardLife(root.transform, palette, r, i);
            }
        }

        static readonly Color k_FarmFence = new Color(0.52f, 0.40f, 0.28f);

        // #533: a farm was a house on a bare dirt square. A rail fence round the yard with a 5 m gap in every side (the road can be on any of
        // them), and a few hay bales in one corner. The fence has no collider, so it can never shut the truck in or out.
        static void FarmYardLife(Transform root, GreyboxLevel.Palette palette, TownRect r, int index)
        {
            const float gap = 5f;
            var fence = palette.Get(k_FarmFence);
            var group = new GameObject($"Farm yard life {index}").transform;
            group.SetParent(root, false);
            var w = r.MaxX - r.MinX;
            var d = r.MaxZ - r.MinZ;
            foreach (var (along, length, x0, z0, yaw) in new[]
            {
                (true, w, r.MinX, r.MinZ, 0f), (true, w, r.MinX, r.MaxZ, 0f), (false, d, r.MinX, r.MinZ, 90f), (false, d, r.MaxX, r.MinZ, 90f),
            })
            {
                var piece = (length - gap) * 0.5f;
                if (piece < 1f)
                {
                    continue;
                }

                foreach (var start in new[] { 0f, piece + gap })
                {
                    var mid = start + piece * 0.5f;
                    var go = new GameObject("Farm fence", typeof(MeshFilter), typeof(MeshRenderer));
                    go.isStatic = true;
                    go.transform.SetParent(group, false);
                    go.transform.localPosition = along ? new Vector3(x0 + mid, 0f, z0) : new Vector3(x0, 0f, z0 + mid);
                    go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    var length10 = Mathf.Round(piece * 2f) * 0.5f;
                    go.transform.localScale = new Vector3(piece / Mathf.Max(0.5f, length10), 1f, 1f);
                    go.GetComponent<MeshFilter>().sharedMesh = CharacterMeshCache.Get($"farm.fence.{length10:0.0}", () => StreetMeshes.Fence(length10, 1.1f, 0.1f));
                    go.GetComponent<MeshRenderer>().sharedMaterial = fence;
                    DistanceCull.Apply(go, new[] { go.GetComponent<MeshRenderer>() }, 350f);
                }
            }

            var baleMesh = GeneratedMeshes.Get("decor.HayBale.body", () => DecorMeshes.Build(CircusGame.Decor.DecorKind.HayBale).Body);
            var baleMaterial = GeneratedMeshes.Shaded(palette.Get(Color.white), Color.white, "Meadow hay");
            var corner = new Vector3(index % 2 == 0 ? r.MinX + 2.2f : r.MaxX - 2.2f, 0f, index % 3 == 0 ? r.MinZ + 2.2f : r.MaxZ - 2.2f);
            for (var b = 0; b < 4; b++)
            {
                var bale = new GameObject("Hay bale", typeof(MeshFilter), typeof(MeshRenderer));
                bale.isStatic = true;
                bale.transform.SetParent(group, false);
                bale.transform.localPosition = corner + new Vector3((b % 2) * 1.3f * (index % 2 == 0 ? 1f : -1f), b < 2 ? 0f : 0.8f, (b / 2) * 0.4f);
                bale.transform.localRotation = Quaternion.Euler(0f, index * 23f + b * 9f, 0f);
                bale.GetComponent<MeshFilter>().sharedMesh = baleMesh;
                bale.GetComponent<MeshRenderer>().sharedMaterial = baleMaterial;
                DistanceCull.Apply(bale, new[] { bale.GetComponent<MeshRenderer>() }, 300f);
            }
        }

        static Mesh s_Cube;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Cube = null;

        // A readable unit cube (centred, side 1) to combine; Unity's built-in one may not be readable in a player.
        static Mesh UnitCube()
        {
            if (s_Cube != null)
            {
                return s_Cube;
            }

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            foreach (var sign in new[] { -1f, 1f })
            {
                for (var a = 0; a < 3; a++)
                {
                    var n = axes[a] * sign;
                    var u = axes[(a + 1) % 3];
                    var v = axes[(a + 2) % 3];
                    var start = vertices.Count;
                    vertices.Add((n + -u + -v) * 0.5f);
                    vertices.Add((n + u + -v) * 0.5f);
                    vertices.Add((n + u + v) * 0.5f);
                    vertices.Add((n + -u + v) * 0.5f);
                    // Outward winding: u x v = axis a, so the side with sign +1 is counter-clockwise seen from outside as listed.
                    if (sign > 0f)
                    {
                        triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
                    }
                    else
                    {
                        triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                    }
                }
            }

            s_Cube = new Mesh { name = "Unit cube" };
            s_Cube.SetVertices(vertices);
            s_Cube.SetTriangles(triangles, 0);
            s_Cube.RecalculateNormals();
            s_Cube.RecalculateBounds();
            return s_Cube;
        }

        // Flat coloured slabs, no colliders, combined into one mesh per material and 400 m cell (a few hundred fields would otherwise be
        // thousands of objects). Wheat and ploughed fields get furrow stripes every 5 m for a little detail.
        static void BuildFields(GameObject root, GreyboxLevel.Palette palette, CountrysideContent content)
        {
            var parent = new GameObject("Fields").transform;
            parent.SetParent(root.transform, false);
            var groups = new Dictionary<(int, int, int), List<CombineInstance>>();
            var cube = UnitCube();

            void Add(float cx, float y, float cz, float w, float h, float d, int material)
            {
                var key = (Mathf.FloorToInt(cx / k_FieldCell), Mathf.FloorToInt(cz / k_FieldCell), material);
                if (!groups.TryGetValue(key, out var list))
                {
                    list = new List<CombineInstance>();
                    groups[key] = list;
                }

                list.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(new Vector3(cx, y, cz), Quaternion.identity, new Vector3(w, h, d)) });
            }

            for (var i = 0; i < content.Fields.Count; i++)
            {
                var field = content.Fields[i];
                var r = field.Rect;
                var w = r.MaxX - r.MinX;
                var d = r.MaxZ - r.MinZ;
                var cx = (r.MinX + r.MaxX) * 0.5f;
                var cz = (r.MinZ + r.MaxZ) * 0.5f;
                Add(cx, 0.025f, cz, w, 0.05f, d, field.Kind % k_FieldColours.Length);
                switch (field.Kind % k_FieldColours.Length)
                {
                    case 0: // wheat: knee-high golden rows
                        for (var z = r.MinZ + 1.5f; z < r.MaxZ - 1f; z += 2.5f)
                        {
                            Add(cx, 0.45f, z, w - 2f, 0.9f, 1.3f, k_WheatRow);
                        }

                        break;
                    case 1: // ploughed: furrows
                        for (var z = r.MinZ + 2.5f; z < r.MaxZ - 1f; z += 5f)
                        {
                            Add(cx, 0.055f, z, w - 2f, 0.02f, 0.7f, k_FieldColours.Length);
                        }

                        break;
                    case 2: // sunflowers: green rows with a yellow band of heads on top
                        for (var z = r.MinZ + 1.5f; z < r.MaxZ - 1f; z += 2.5f)
                        {
                            Add(cx, 0.75f, z, w - 2f, 1.5f, 0.5f, k_Stalk);
                            Add(cx, 1.6f, z, w - 2f, 0.35f, 0.9f, k_Bloom);
                        }

                        break;
                    default: // meadow: a gentle hill and a few hay bales
                        MeadowExtras(parent, palette, r, i);
                        break;
                }
            }

            foreach (var pair in groups)
            {
                var kind = pair.Key.Item3;
                var material = palette.Get(kind < k_FieldColours.Length ? k_FieldColours[kind]
                    : kind == k_WheatRow ? k_WheatCrop : kind == k_Stalk ? k_StalkGreen : kind == k_Bloom ? k_BloomYellow : k_Furrow);
                Combined(parent, $"Fields {pair.Key.Item1},{pair.Key.Item2},{pair.Key.Item3}", pair.Value, material, true);
            }
        }

        // A walkable mound in the middle of a meadow (the ground round the town was one flat plain) and three hay bales by its foot.
        static void MeadowExtras(Transform parent, GreyboxLevel.Palette palette, TownRect r, int index)
        {
            var cx = (r.MinX + r.MaxX) * 0.5f;
            var cz = (r.MinZ + r.MaxZ) * 0.5f;
            var radius = Mathf.Min(r.MaxX - r.MinX, r.MaxZ - r.MinZ) * 0.4f;
            var hill = new GameObject("Meadow hill", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            hill.isStatic = true;
            hill.transform.SetParent(parent, false);
            hill.transform.localPosition = new Vector3(cx, 0f, cz);
            hill.transform.localScale = new Vector3(radius, radius * 0.12f, radius);
            hill.GetComponent<MeshFilter>().sharedMesh = FarBackdropMeshes.Mound;
            hill.GetComponent<MeshCollider>().sharedMesh = FarBackdropMeshes.Mound;
            hill.GetComponent<MeshRenderer>().sharedMaterial = palette.Get(k_MeadowHill);

            var baleMesh = GeneratedMeshes.Get("decor.HayBale.body", () => DecorMeshes.Build(CircusGame.Decor.DecorKind.HayBale).Body);
            var baleMaterial = GeneratedMeshes.Shaded(palette.Get(Color.white), Color.white, "Meadow hay");
            for (var b = 0; b < 3; b++)
            {
                var angle = (index * 47 + b * 120) * Mathf.Deg2Rad;
                var bale = new GameObject("Hay bale", typeof(MeshFilter), typeof(MeshRenderer));
                bale.isStatic = true;
                bale.transform.SetParent(parent, false);
                bale.transform.localPosition = new Vector3(cx + Mathf.Cos(angle) * (radius + 3f), 0f, cz + Mathf.Sin(angle) * (radius + 3f));
                bale.transform.localRotation = Quaternion.Euler(0f, index * 31f + b * 70f, 0f);
                bale.GetComponent<MeshFilter>().sharedMesh = baleMesh;
                bale.GetComponent<MeshRenderer>().sharedMaterial = baleMaterial;
                DistanceCull.Apply(bale, new[] { bale.GetComponent<MeshRenderer>() }, 400f);
            }
        }

        // One mesh and one renderer per grove; trunks collide as capsules on one shared object (a compound static collider).
        internal static void BuildPatch(Transform parent, ForestPatch patch, string name, Material material, bool trunks)
        {
            if (patch.Trees.Count == 0)
            {
                return;
            }

            var instances = new List<CombineInstance>(patch.Trees.Count);
            foreach (var tree in patch.Trees)
            {
                var pine = IsPine(tree.X, tree.Z);
                var width = tree.Height * (pine ? TreeMeshes.PineWidthFactor : TreeMeshes.RoundWidthFactor);
                instances.Add(new CombineInstance
                {
                    mesh = pine ? GeneratedMeshes.Get("Tree pine", TreeMeshes.Pine) : GeneratedMeshes.Get("Tree round", TreeMeshes.Round),
                    transform = Matrix4x4.TRS(new Vector3(tree.X, 0f, tree.Z), Quaternion.Euler(0f, (tree.X * 37f + tree.Z * 11f) % 360f, 0f),
                        new Vector3(width, tree.Height, width)),
                });
            }

            Combined(parent, name, instances, Leafy(material), true);
            if (!trunks)
            {
                return;
            }

            var colliders = new GameObject(name + " trunks");
            colliders.isStatic = true;
            colliders.transform.SetParent(parent, false);
            foreach (var tree in patch.Trees)
            {
                var capsule = colliders.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(tree.X, 1.6f, tree.Z);
                capsule.radius = 0.35f;
                capsule.height = 3.2f;
                capsule.direction = 1;
            }
        }

        // Pine or round tree, picked from the position so every client agrees.
        static bool IsPine(float x, float z) => ((int)Mathf.Abs(x * 13f + z * 7f) & 1) == 0;

        // The faceted trees carry a brown trunk and shaded leaves in their vertex colours (#479), which only the vertex-shade
        // material draws; the patch's colour becomes the leaf colour.
        static Material Leafy(Material material)
        {
            if (material == null)
            {
                return null;
            }

            var color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
            return GeneratedMeshes.Shaded(material, color, material.name + " (faceted)");
        }

        // Combines the instances into one mesh on a new object with a shared material, no shadows. A one-level LODGroup drops it
        // from view far away when cull is set.
        static GameObject Combined(Transform parent, string name, List<CombineInstance> instances, Material material, bool cull)
        {
            var go = new GameObject(name);
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            if (instances.Count == 0)
            {
                return go;
            }

            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(instances.ToArray(), true, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            if (cull)
            {
                var group = go.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(0.01f, new Renderer[] { renderer }) });
                group.RecalculateBounds();
                var threshold = Mathf.Clamp(group.size / (2f * k_CullDistance * 0.58f), 0.002f, 0.5f);
                group.SetLODs(new[] { new LOD(threshold, new Renderer[] { renderer }) });
            }

            return go;
        }

        // The Danube's bank outside the town: a thick strip of willows (ShoreTrees) hides this collider, which keeps walkers out of
        // the water. The quay inside the town has its own rail (BrailaTown).
        static void BuildBank(GameObject root)
        {
            var centreZ = (BrailaWater.LandMinZ + BrailaWater.LandMaxZ) * 0.5f;
            var length = BrailaWater.LandMaxZ - BrailaWater.LandMinZ + 20f;
            var bank = new GameObject("Reed bank (blocker)", typeof(BoxCollider)).transform;
            bank.SetParent(root.transform, false);
            bank.localPosition = new Vector3(BrailaCountryside.BankBlockMinX + BrailaCountryside.BankBlockWidth * 0.5f, 3f, centreZ);
            bank.GetComponent<BoxCollider>().size = new Vector3(BrailaCountryside.BankBlockWidth, 6f, length);
        }

        // Far below the ground and well beyond the water: catches anything that falls out of the world. No wall on the south,
        // where the road in runs on to its start far outside the area.
        static void BuildSafetyNet(GameObject root)
        {
            var net = new GameObject("Safety net").transform;
            net.SetParent(root.transform, false);
            var centreX = (BrailaTownLayout.AreaMinX + BrailaTownLayout.AreaMaxX) * 0.5f;
            var centreZ = (BrailaTownLayout.AreaMinZ + BrailaTownLayout.AreaMaxZ) * 0.5f;
            var width = BrailaTownLayout.AreaMaxX - BrailaTownLayout.AreaMinX + 800f;
            var depth = BrailaTownLayout.AreaMaxZ - BrailaTownLayout.AreaMinZ + 800f;
            SafetyBox(net, "Floor", new Vector3(centreX, -30.5f, centreZ), new Vector3(width, 1f, depth));
            SafetyBox(net, "West", new Vector3(BrailaTownLayout.AreaMinX - 180f, 100f, centreZ), new Vector3(2f, 200f, depth));
            SafetyBox(net, "East", new Vector3(BrailaTownLayout.AreaMaxX + 180f, 100f, centreZ), new Vector3(2f, 200f, depth));
            SafetyBox(net, "North", new Vector3(centreX, 100f, BrailaTownLayout.AreaMaxZ + 180f), new Vector3(width, 200f, 2f));
        }

        static void SafetyBox(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var go = new GameObject(name, typeof(BoxCollider)).transform;
            go.SetParent(parent, false);
            go.localPosition = position;
            go.GetComponent<BoxCollider>().size = size;
        }

        static void Flat(GameObject root, string name, Vector3 position, Vector3 size, Material material)
        {
            var part = GreyboxLevel.Box(root, name, position, size, material);
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }
    }
}
