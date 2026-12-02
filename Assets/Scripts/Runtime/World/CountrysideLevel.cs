using System.Collections.Generic;
using CircusGame.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.World
{
    /// <summary>
    /// Builds the open world round the town (the countryside): ground you can walk on out to the edges, farm yards, fields with
    /// furrows, groves and the Danube bank's willows, the ring of steep wooded ridges that closes the area (MeshColliders no
    /// player can climb), the reed bank along the river, the road block where the road in leaves the area, and a safety net far
    /// below and behind it all. Placement is decided in <see cref="BrailaCountryside"/> (engine-free, tested). Every piece of
    /// scenery is static; trees are combined into one mesh per grove or ridge chunk, so the whole forest costs a handful of
    /// draw calls, and a grove drops out of view past <see cref="k_CullDistance"/> through a one-level LODGroup.
    /// </summary>
    static class CountrysideLevel
    {
        const float k_Thickness = 3f;
        const float k_CullDistance = 700f; // past the fog's end, so culling never shows
        const int k_RidgesPerChunk = 14;
        const int k_TreesPerRidge = 14;

        static readonly Color k_Meadow = new Color(0.42f, 0.52f, 0.28f);
        static readonly Color[] k_FieldColours =
        {
            new Color(0.74f, 0.62f, 0.30f), // wheat
            new Color(0.45f, 0.34f, 0.24f), // ploughed
            new Color(0.78f, 0.68f, 0.22f), // sunflowers
            new Color(0.42f, 0.52f, 0.28f), // meadow
        };

        static readonly Color k_Furrow = new Color(0.34f, 0.26f, 0.18f);
        static readonly Color k_RidgeGreen = new Color(0.34f, 0.44f, 0.26f);
        static readonly Color k_RidgeDry = new Color(0.52f, 0.47f, 0.30f);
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
            BuildRidges(root, palette);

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
            var bank = BrailaCountryside.BankTrees();
            for (var i = 0; i < bank.Count; i++)
            {
                BuildPatch(groves, bank[i], $"Bank willows {i}", willows, false);
            }

            BuildBank(root);
            RoadBlockGate.Build(root, palette);
            BuildSafetyNet(root);
        }

        // Ground you can walk on in the whole area outside the old town's slab (that one is built by BrailaTown). The pieces tile
        // exactly, so no two top faces overlap. "Ground" in the name lets YardDressing give them the mud texture.
        static void BuildGround(GameObject root, GreyboxLevel.Palette palette)
        {
            var material = palette.Get(GreyboxLevel.k_Ground);
            Slab(root, "Ground west", BrailaTownLayout.AreaMinX, BrailaTownLayout.MinX, BrailaTownLayout.AreaMinZ, BrailaTownLayout.AreaMaxZ, material);
            Slab(root, "Ground south", BrailaTownLayout.MinX, BrailaTownLayout.QuayEdgeX, BrailaTownLayout.AreaMinZ, BrailaTownLayout.MinZ, material);
            Slab(root, "Ground north", BrailaTownLayout.MinX, BrailaTownLayout.QuayEdgeX, BrailaTownLayout.MaxZ, BrailaTownLayout.AreaMaxZ, material);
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
            }
        }

        // Flat coloured slabs, no colliders. Wheat and ploughed fields get furrow stripes every 5 m for a little detail.
        static void BuildFields(GameObject root, GreyboxLevel.Palette palette, CountrysideContent content)
        {
            var furrow = palette.Get(k_Furrow);
            for (var i = 0; i < content.Fields.Count; i++)
            {
                var field = content.Fields[i];
                var r = field.Rect;
                var w = r.MaxX - r.MinX;
                var d = r.MaxZ - r.MinZ;
                var cx = (r.MinX + r.MaxX) * 0.5f;
                var cz = (r.MinZ + r.MaxZ) * 0.5f;
                Flat(root, $"Field {i}", new Vector3(cx, 0.025f, cz), new Vector3(w, 0.05f, d), palette.Get(k_FieldColours[field.Kind % k_FieldColours.Length]));
                if (field.Kind > 1)
                {
                    continue;
                }

                for (var z = r.MinZ + 2.5f; z < r.MaxZ - 1f; z += 5f)
                {
                    Flat(root, "Furrow", new Vector3(cx, 0.055f, z), new Vector3(w - 2f, 0.02f, 0.7f), furrow);
                }
            }
        }

        // Ridges: a MeshCollider each (the steep foot stops the 50 degree controller), and the visible mounds and their trees
        // combined per chunk of 14 ridges, so frustum culling works along the long edges.
        static void BuildRidges(GameObject root, GreyboxLevel.Palette palette)
        {
            var ridges = BrailaCountryside.Ridges();
            var parent = new GameObject("Edge ridges").transform;
            parent.SetParent(root.transform, false);
            var mesh = FarBackdropMeshes.Ridge;
            var random = new System.Random(BrailaCountryside.Seed + 9);
            var green = palette.Get(k_RidgeGreen);
            var dry = palette.Get(k_RidgeDry);
            var leaves = palette.Get(k_Leaves[0]);
            var greenMounds = new List<CombineInstance>();
            var dryMounds = new List<CombineInstance>();
            var trees = new List<CombineInstance>();

            for (var i = 0; i < ridges.Count; i++)
            {
                var ridge = ridges[i];
                var matrix = Matrix4x4.TRS(new Vector3(ridge.X, 0f, ridge.Z), Quaternion.Euler(0f, ridge.Yaw, 0f), new Vector3(ridge.Radius, ridge.Height, ridge.Radius));
                var collider = new GameObject("Ridge collider");
                collider.isStatic = true;
                collider.transform.SetParent(parent, false);
                collider.transform.SetPositionAndRotation(new Vector3(ridge.X, 0f, ridge.Z), Quaternion.Euler(0f, ridge.Yaw, 0f));
                collider.transform.localScale = new Vector3(ridge.Radius, ridge.Height, ridge.Radius);
                collider.AddComponent<MeshCollider>().sharedMesh = mesh;

                (i % 2 == 0 ? greenMounds : dryMounds).Add(new CombineInstance { mesh = mesh, transform = matrix });
                for (var t = 0; t < k_TreesPerRidge; t++)
                {
                    var angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    var share = 0.1f + 0.85f * (float)random.NextDouble();
                    var distance = ridge.Radius * share;
                    var height = 8f + 6f * (float)random.NextDouble();
                    var x = ridge.X + Mathf.Cos(angle) * distance;
                    var z = ridge.Z + Mathf.Sin(angle) * distance;
                    var y = BrailaCountryside.RidgeHeightAt(ridge, distance) - 0.4f;
                    trees.Add(new CombineInstance
                    {
                        mesh = TreeMesh(x, z),
                        transform = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), new Vector3(height * 0.3f, height, height * 0.3f)),
                    });
                }

                if ((i + 1) % k_RidgesPerChunk == 0 || i == ridges.Count - 1)
                {
                    var chunk = i / k_RidgesPerChunk;
                    Combined(parent, $"Ridge mounds green {chunk}", greenMounds, green, false);
                    Combined(parent, $"Ridge mounds dry {chunk}", dryMounds, dry, false);
                    Combined(parent, $"Ridge trees {chunk}", trees, leaves, false);
                    greenMounds.Clear();
                    dryMounds.Clear();
                    trees.Clear();
                }
            }
        }

        // One mesh and one renderer per grove; trunks collide as capsules on one shared object (a compound static collider).
        static void BuildPatch(Transform parent, ForestPatch patch, string name, Material material, bool trunks)
        {
            if (patch.Trees.Count == 0)
            {
                return;
            }

            var instances = new List<CombineInstance>(patch.Trees.Count);
            foreach (var tree in patch.Trees)
            {
                instances.Add(new CombineInstance
                {
                    mesh = TreeMesh(tree.X, tree.Z),
                    transform = Matrix4x4.TRS(new Vector3(tree.X, 0f, tree.Z), Quaternion.Euler(0f, (tree.X * 37f + tree.Z * 11f) % 360f, 0f),
                        new Vector3(tree.Height * 0.3f, tree.Height, tree.Height * 0.3f)),
                });
            }

            Combined(parent, name, instances, material, true);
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
        static Mesh TreeMesh(float x, float z) => ((int)Mathf.Abs(x * 13f + z * 7f) & 1) == 0 ? FarBackdropMeshes.Pine : FarBackdropMeshes.Round;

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

        // The Danube's bank outside the town: a thick strip of willows (BankTrees) hides this collider, which keeps walkers out of
        // the water. The quay inside the town has its own rail (BrailaTown).
        static void BuildBank(GameObject root)
        {
            var centreZ = (BrailaTownLayout.AreaMinZ + BrailaTownLayout.AreaMaxZ) * 0.5f;
            var length = BrailaTownLayout.AreaMaxZ - BrailaTownLayout.AreaMinZ + 20f;
            var bank = new GameObject("Reed bank (blocker)", typeof(BoxCollider)).transform;
            bank.SetParent(root.transform, false);
            bank.localPosition = new Vector3(BrailaCountryside.BankBlockMinX + BrailaCountryside.BankBlockWidth * 0.5f, 3f, centreZ);
            bank.GetComponent<BoxCollider>().size = new Vector3(BrailaCountryside.BankBlockWidth, 6f, length);
        }

        // Far below the ground and well behind every ridge: catches anything that falls out of the world. No wall on the south,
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
