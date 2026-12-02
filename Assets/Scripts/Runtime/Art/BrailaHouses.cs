using System;
using System.Collections.Generic;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// The solid houses of Braila (#406, CH-4f): draws what <see cref="BrailaTownBlocks"/> lays out as primitives tinted
    /// with the city palette (AD2) and static-batched, so the streets are real corridors between houses with colliders,
    /// fences and walls. Houses are boxes with a roof and a door, old-town shops get awnings, the church, the clock
    /// tower's collider, the bridge over the quay and the warehouses are unique pieces. Nobody can enter a house; the
    /// places that have a job (back room, easter-egg houses, police station) are built elsewhere. A fixed seed gives
    /// every client the same town. Tinted materials come from <see cref="ModelPlacer.Tint"/>, so they are shared.
    /// </summary>
    public static class BrailaHouses
    {
        static readonly Color k_Door = new Color(0.22f, 0.15f, 0.10f);
        static readonly Color k_Wood = new Color(0.55f, 0.42f, 0.30f);
        static readonly Color k_Plaster = new Color(0.78f, 0.74f, 0.66f);
        static readonly Color k_Steel = new Color(0.45f, 0.46f, 0.48f);

        static Material s_Base;
        static Mesh s_Prism;
        static Mesh s_Pyramid;

        /// <summary>The buildings that were built, for night windows and chimney smoke. Empty until <see cref="Build"/> runs.</summary>
        public static IReadOnlyList<TownBuilding> Placed { get; private set; } = Array.Empty<TownBuilding>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Base = null;
            s_Prism = null;
            s_Pyramid = null;
            Placed = Array.Empty<TownBuilding>();
        }

        public static GameObject Build(ArtLibrary art, CityPalette palette)
        {
            var greybox = GameObject.Find("Greybox");
            var renderer = greybox != null ? greybox.GetComponentInChildren<Renderer>() : null;
            s_Base = renderer != null ? renderer.sharedMaterial : null; // a bare primitive material has no URP shader in a player build

            var blocks = BrailaTownBlocks.Generate();
            Placed = blocks.Buildings;
            var root = new GameObject("Braila houses");
            var index = 0;
            foreach (var building in blocks.Buildings)
            {
                BuildHouse(root.transform, building, palette, index++);
            }

            foreach (var wall in blocks.Walls)
            {
                var rect = wall.Rect;
                var colour = wall.Kind == WallKind.Fence ? k_Wood : k_Plaster;
                var part = Part(root.transform, wall.Kind == WallKind.Fence ? "Fence" : "Garden wall",
                    new Vector3((rect.MinX + rect.MaxX) * 0.5f, wall.Height * 0.5f, (rect.MinZ + rect.MaxZ) * 0.5f),
                    new Vector3(rect.MaxX - rect.MinX, wall.Height, rect.MaxZ - rect.MinZ), colour * palette.Dust, true);
                part.isStatic = true;
            }

            BuildBridge(root.transform, palette);

            // One batch per material instead of a draw call per box.
            StaticBatchingUtility.Combine(root);

            // Trees come from the asset pack, whose meshes aren't readable, so they stay out of the batch.
            if (art != null && art.Trees != null && art.Trees.Length > 0)
            {
                var trees = new GameObject("Braila garden trees").transform;
                var random = new System.Random(BrailaTownBlocks.Seed);
                var number = 0;
                foreach (var tree in blocks.Trees)
                {
                    var model = art.Trees[random.Next(art.Trees.Length)];
                    var placed = ModelPlacer.Place(model, trees, $"Tree {number++}", new Vector3(tree.X, 0f, tree.Z), (float)random.NextDouble() * 360f, tree.Height);
                    ModelPlacer.Tint(placed, palette.Dust);
                }
            }

            return root;
        }

        static void BuildHouse(Transform parent, TownBuilding b, CityPalette palette, int index)
        {
            var pivot = new GameObject(b.Kind == BuildingKind.ClockTower ? "Clock tower collider" : $"House {index}").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = new Vector3(b.X, 0f, b.Z);
            pivot.localRotation = Quaternion.Euler(0f, b.Yaw, 0f);

            // The clock tower is drawn by BrailaLandmarks; here it is only solid.
            if (b.Kind == BuildingKind.ClockTower)
            {
                var blocker = pivot.gameObject.AddComponent<BoxCollider>();
                blocker.center = new Vector3(0f, b.Height * 0.5f, 0f);
                blocker.size = new Vector3(b.Width, b.Height, b.Depth);
                return;
            }

            var wall = BodyColour(b, palette);
            var roof = RoofColour(b, palette);
            Part(pivot, "Body", new Vector3(0f, b.Height * 0.5f, 0f), new Vector3(b.Width, b.Height, b.Depth), wall, true);

            if (b.Kind == BuildingKind.Pier)
            {
                return;
            }

            if (b.Roof == RoofKind.Pitched || b.Kind == BuildingKind.Tower)
            {
                var pyramid = b.Kind == BuildingKind.Tower;
                var rise = pyramid ? b.Width * 1.6f : Mathf.Clamp(b.Depth * 0.3f, 1.2f, 3f);
                Shape(pivot, "Roof", pyramid ? PyramidMesh() : PrismMesh(), new Vector3(0f, b.Height, 0f),
                    new Vector3(b.Width + (pyramid ? 0.6f : 0.5f), rise, b.Depth + (pyramid ? 0.6f : 0.5f)), roof);
            }
            else
            {
                Part(pivot, "Roof slab", new Vector3(0f, b.Height + 0.15f, 0f), new Vector3(b.Width + 0.2f, 0.3f, b.Depth + 0.2f), roof, false);
            }

            if (b.Kind == BuildingKind.Shed || b.Kind == BuildingKind.Tower)
            {
                return;
            }

            // A door on the front, a big gate on warehouses.
            var gate = b.Kind == BuildingKind.Warehouse;
            Part(pivot, "Door", new Vector3(gate ? 0f : Mathf.Min(b.Width * 0.25f, 1.5f), gate ? 1.8f : 1f, b.Depth * 0.5f + 0.03f),
                gate ? new Vector3(4f, 3.6f, 0.1f) : new Vector3(1.1f, 2f, 0.1f), k_Door, false);

            if (b.Awning)
            {
                var awning = Part(pivot, "Awning", new Vector3(0f, 2.7f, b.Depth * 0.5f + 0.6f), new Vector3(Mathf.Max(1.5f, b.Width * 0.8f), 0.08f, 1.3f),
                    Face(palette, b.Style + 3) * palette.Dust, false);
                awning.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
            }
        }

        static void BuildBridge(Transform parent, CityPalette palette)
        {
            var width = BrailaTownBlocks.BridgeMaxX - BrailaTownBlocks.BridgeMinX;
            var depth = BrailaTownBlocks.BridgeMaxZ - BrailaTownBlocks.BridgeMinZ;
            Part(parent, "Bridge deck", new Vector3((BrailaTownBlocks.BridgeMinX + BrailaTownBlocks.BridgeMaxX) * 0.5f, BrailaTownBlocks.BridgeDeckBottom + 0.4f,
                (BrailaTownBlocks.BridgeMinZ + BrailaTownBlocks.BridgeMaxZ) * 0.5f), new Vector3(width, 0.8f, depth), k_Steel * palette.Dust, true);
        }

        static Color Face(CityPalette palette, int index) =>
            palette.Facades != null && palette.Facades.Length > 0 ? palette.Facades[Mathf.Abs(index) % palette.Facades.Length] : Color.white;

        static Color BodyColour(TownBuilding b, CityPalette palette)
        {
            switch (b.Kind)
            {
                case BuildingKind.Pier: return k_Steel * palette.Dust;
                case BuildingKind.Shed: return k_Wood * palette.Dust;
                case BuildingKind.Church:
                case BuildingKind.Tower: return Face(palette, 0) * palette.Dust;
                case BuildingKind.Bakery: return Face(palette, 1) * palette.Dust;
                case BuildingKind.Kiosk: return Face(palette, 3) * palette.Dust;
                case BuildingKind.Tavern: return Face(palette, 4) * palette.Dust;
                default: return Color.Lerp(Color.white, Face(palette, b.Style), 0.85f) * palette.Dust;
            }
        }

        static Color RoofColour(TownBuilding b, CityPalette palette)
        {
            switch (b.Kind)
            {
                case BuildingKind.Tower: return Face(palette, 3) * 0.8f * palette.Dust;
                case BuildingKind.Shed: return k_Steel * palette.Dust;
                default: return Face(palette, b.Style + 2) * 0.7f * palette.Dust;
            }
        }

        static GameObject Part(Transform parent, string name, Vector3 localPosition, Vector3 size, Color colour, bool solid)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPosition;
            box.transform.localScale = size;
            if (!solid)
            {
                UnityEngine.Object.Destroy(box.GetComponent<Collider>());
            }

            Skin(box, colour);
            return box;
        }

        static void Shape(Transform parent, string name, Mesh mesh, Vector3 localPosition, Vector3 size, Color colour)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            Skin(go, colour);
        }

        static void Skin(GameObject go, Color colour)
        {
            if (s_Base != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = s_Base;
            }

            ModelPlacer.Tint(go, colour);
        }

        /// <summary>A unit gable roof: ridge along local X at y = 1, base on y = 0, flat-shaded.</summary>
        static Mesh PrismMesh()
        {
            if (s_Prism != null)
            {
                return s_Prism;
            }

            var v = new List<Vector3>();
            var t = new List<int>();
            Quad(v, t, new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 1, 0), new Vector3(.5f, 1, 0), new Vector3(.5f, 0, -.5f));
            Quad(v, t, new Vector3(.5f, 0, .5f), new Vector3(.5f, 1, 0), new Vector3(-.5f, 1, 0), new Vector3(-.5f, 0, .5f));
            Tri(v, t, new Vector3(.5f, 0, -.5f), new Vector3(.5f, 1, 0), new Vector3(.5f, 0, .5f));
            Tri(v, t, new Vector3(-.5f, 0, .5f), new Vector3(-.5f, 1, 0), new Vector3(-.5f, 0, -.5f));
            return s_Prism = Make("Gable roof", v, t);
        }

        /// <summary>A unit four-sided spire: apex at y = 1, square base on y = 0.</summary>
        static Mesh PyramidMesh()
        {
            if (s_Pyramid != null)
            {
                return s_Pyramid;
            }

            var v = new List<Vector3>();
            var t = new List<int>();
            var apex = new Vector3(0, 1, 0);
            Tri(v, t, new Vector3(-.5f, 0, -.5f), apex, new Vector3(.5f, 0, -.5f));
            Tri(v, t, new Vector3(.5f, 0, .5f), apex, new Vector3(-.5f, 0, .5f));
            Tri(v, t, new Vector3(.5f, 0, -.5f), apex, new Vector3(.5f, 0, .5f));
            Tri(v, t, new Vector3(-.5f, 0, .5f), apex, new Vector3(-.5f, 0, -.5f));
            return s_Pyramid = Make("Spire", v, t);
        }

        static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            var first = v.Count;
            v.Add(a);
            v.Add(b);
            v.Add(c);
            t.Add(first);
            t.Add(first + 1);
            t.Add(first + 2);
        }

        static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Tri(v, t, a, b, c);
            Tri(v, t, a, c, d);
        }

        static Mesh Make(string name, List<Vector3> v, List<int> t)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
