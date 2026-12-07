using System;
using System.Collections.Generic;
using System.Globalization;
using CircusGame.Character;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// The solid houses of Braila (#406, CH-4f): draws what <see cref="BrailaTownBlocks"/> lays out, tinted with the city
    /// palette (AD2) and static-batched, so the streets are real corridors between houses with colliders, fences and walls.
    /// Since #437 the buildings are generated low-poly meshes (<see cref="BuildingMeshes"/>: bevelled walls, overhanging and
    /// sagging roofs, plinth, door and window frames, chimneys, awnings, landmark details) with the same vertex-shade material
    /// as the characters, one cached mesh per quantised size stretched to the exact one; fences and garden walls come from
    /// <see cref="StreetMeshes"/>. The colliders are still plain boxes. Nobody can enter a house; the
    /// places that have a job (back room, easter-egg houses, police station) are built elsewhere. A fixed seed gives
    /// every client the same town. Tinted materials come from <see cref="ModelPlacer.Tint"/>, so they are shared.
    /// </summary>
    public static partial class BrailaHouses
    {
        static readonly Color k_Wood = new Color(0.55f, 0.42f, 0.30f);
        static readonly Color k_Plaster = new Color(0.78f, 0.74f, 0.66f);
        static readonly Color k_Steel = new Color(0.45f, 0.46f, 0.48f);

        static Material s_Base;
        static Material s_Shaded;
        static readonly Dictionary<string, BuildingParts> s_Parts = new Dictionary<string, BuildingParts>();
        static readonly Dictionary<string, BuildingParts> s_FarParts = new Dictionary<string, BuildingParts>();
        static readonly int k_BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color k_Brick = new Color(0.60f, 0.34f, 0.26f);
        static readonly Color k_Concrete = new Color(0.74f, 0.72f, 0.68f);
        static readonly Color k_Rust = new Color(0.55f, 0.30f, 0.20f);
        static readonly Color k_MetalRoof = new Color(0.46f, 0.49f, 0.52f);
        static readonly Color k_Tile = new Color(0.62f, 0.30f, 0.22f);
        static readonly Color[] k_Pastels =
        {
            new Color(0.93f, 0.88f, 0.74f), new Color(0.93f, 0.85f, 0.58f), new Color(0.90f, 0.74f, 0.68f),
            new Color(0.74f, 0.82f, 0.70f), new Color(0.72f, 0.80f, 0.86f), new Color(0.86f, 0.74f, 0.55f),
        };

        /// <summary>Houses with relief (#449) draw their detailed meshes inside this distance and the simple ones beyond it, up to the cull distance.</summary>
        const float k_DetailDistance = 130f;

        const float k_ShedCullDistance = 350f;
        const float k_HouseCullDistance = 950f; // past the fog's end (900 m)

        static readonly Color[] k_Trims =
        {
            new Color(0.86f, 0.80f, 0.68f), new Color(0.34f, 0.45f, 0.36f), new Color(0.50f, 0.36f, 0.25f), new Color(0.42f, 0.50f, 0.58f),
        };

        /// <summary>The buildings that were built, for night windows and chimney smoke. Empty until <see cref="Build"/> runs.</summary>
        public static IReadOnlyList<TownBuilding> Placed { get; private set; } = Array.Empty<TownBuilding>();

        /// <summary>Every street and port prop that was built (the expansion's and <see cref="TownGreens"/>'), for the lamps' night glow.</summary>
        public static IReadOnlyList<PortProp> PlacedProps { get; private set; } = Array.Empty<PortProp>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Base = null;
            s_Shaded = null;
            s_Parts.Clear();
            s_FarParts.Clear();
            Placed = Array.Empty<TownBuilding>();
            PlacedProps = Array.Empty<PortProp>();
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
                BuildWall(root.transform, wall, palette);
            }

            BuildBridge(root.transform, palette);
            var greens = TownGreens.Generate(blocks);
            var props = BrailaExpansion.Props();
            props.AddRange(greens.Props);
            PlacedProps = props;
            BuildGreens(root.transform, greens, art, palette);
            BuildProps(root.transform, props, palette);

            s_Parts.Clear(); // the Unity meshes stay in the cache; the engine-free data is not needed any more
            s_FarParts.Clear();

            // One batch per material instead of a draw call per box.
            StaticBatchingUtility.Combine(root);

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

            // The meshes are built for the size rounded to 0.5 m (0.1 m high) and stretched to the exact one, so one mesh serves
            // every house of a bucket; the collider on the same object is the exact box.
            var q = BuildingFacade.Quantized(b);
            pivot.localScale = new Vector3(b.Width / q.Width, b.Height / q.Height, b.Depth / q.Depth);
            var box = pivot.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, q.Height * 0.5f, 0f);
            box.size = new Vector3(q.Width, q.Height, q.Depth);

            var key = BuildingMeshes.Key(b);
            if (!s_Parts.TryGetValue(key, out var parts))
            {
                parts = BuildingMeshes.Build(b);
                s_Parts[key] = parts;
            }

            var trim = k_Trims[b.Kind == BuildingKind.Neoclassical ? 0 : b.Style % k_Trims.Length] * palette.Dust;
            var roofColour = RoofColour(b, palette);

            // Walls and awning are the same at every distance; roof and trim come in a detailed and a simple version (#449).
            var shared = new List<Renderer>();
            var nearOnly = new List<Renderer>();
            AddRenderer(shared, MeshPart(pivot, "Walls", $"{key}|walls", parts.Walls, BodyColour(b, palette)));
            AddRenderer(nearOnly, MeshPart(pivot, "Roof", $"{key}|roof", parts.Roof, roofColour));
            AddRenderer(nearOnly, MeshPart(pivot, "Trim", $"{key}|trim", parts.Trim, trim));
            AddRenderer(shared, MeshPart(pivot, "Awning", $"{key}|awning", parts.Awning, Face(palette, b.Style + 3) * palette.Dust));
            if (!BuildingMeshes.HasDetail(b.Kind))
            {
                shared.AddRange(nearOnly);
                DistanceCull.Apply(pivot.gameObject, shared.ToArray(), b.Kind == BuildingKind.Shed ? k_ShedCullDistance : k_HouseCullDistance);
                return;
            }

            if (!s_FarParts.TryGetValue(key, out var far))
            {
                far = BuildingMeshes.BuildFar(b);
                s_FarParts[key] = far;
            }

            var farOnly = new List<Renderer>();
            AddRenderer(farOnly, MeshPart(pivot, "Far roof", $"{key}|far|roof", far.Roof, roofColour));
            AddRenderer(farOnly, MeshPart(pivot, "Far trim", $"{key}|far|trim", far.Trim, trim));
            var nearAll = new List<Renderer>(shared);
            nearAll.AddRange(nearOnly);
            shared.AddRange(farOnly);
            DistanceCull.ApplyLod(pivot.gameObject, nearAll.ToArray(), shared.ToArray(), k_DetailDistance, k_HouseCullDistance);
        }

        static void AddRenderer(List<Renderer> list, MeshRenderer renderer)
        {
            if (renderer != null)
            {
                list.Add(renderer);
            }
        }

        // Cranes, pontoons, boats, street lamps and the far suspension bridge (#442): one cached mesh per kind and part, tinted, with the cranes' legs solid.
        static void BuildProps(Transform parent, List<PortProp> props, CityPalette palette)
        {
            var group = new GameObject("Port and street props").transform;
            group.SetParent(parent, false);
            var built = new Dictionary<(PortPropKind, int), PortPropParts>();
            for (var i = 0; i < props.Count; i++)
            {
                var prop = props[i];
                if (!built.TryGetValue((prop.Kind, prop.Variant), out var parts))
                {
                    parts = PortMeshes.Build(prop.Kind, prop.Variant);
                    built[(prop.Kind, prop.Variant)] = parts;
                }

                var go = new GameObject($"{prop.Kind} {i}");
                go.transform.SetParent(group, false);
                var y = prop.Kind == PortPropKind.Boat || prop.Kind == PortPropKind.Pontoon ? -1.1f : 0f; // water level is -1.15
                go.transform.localPosition = new Vector3(prop.X, y, prop.Z);
                go.transform.localRotation = Quaternion.Euler(0f, prop.Yaw, 0f);
                go.transform.localScale = Vector3.one * prop.Scale;
                MeshPart(go.transform, "Main", $"prop|{prop.Kind}|{prop.Variant}|main", parts.Main, PropColour(prop.Kind, false) * palette.Dust, true);
                MeshPart(go.transform, "Accent", $"prop|{prop.Kind}|{prop.Variant}|accent", parts.Accent, PropColour(prop.Kind, true) * palette.Dust, true);
                var solid = TownLifeMeshes.ColliderSize(prop.Kind);
                if (solid.Y > 0f)
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, solid.Y * 0.5f, 0f);
                    box.size = new Vector3(solid.X, solid.Y, solid.Z);
                }

                if (prop.Kind == PortPropKind.Crane)
                {
                    foreach (var leg in PortMeshes.CraneLegs)
                    {
                        var box = go.AddComponent<BoxCollider>();
                        box.center = new Vector3(leg[0], PortMeshes.CraneLegHeight * 0.5f, leg[1]);
                        box.size = new Vector3(PortMeshes.CraneLegSize, PortMeshes.CraneLegHeight, PortMeshes.CraneLegSize);
                    }
                }

                // The roundabout's obelisk has no collider: it stands on the boulevard's centre line, which the drive in follows (#509).

                DistanceCull.Apply(go, go.GetComponentsInChildren<MeshRenderer>(), prop.Kind == PortPropKind.SuspensionBridge ? 2000f : prop.Kind == PortPropKind.Lamp ? 400f
                    : prop.Kind == PortPropKind.FlowerPot || prop.Kind == PortPropKind.Bench || prop.Kind == PortPropKind.Cat || prop.Kind == PortPropKind.Pigeons ? 150f
                    : prop.Kind >= PortPropKind.Campfire && prop.Kind != PortPropKind.Billboard && prop.Kind != PortPropKind.StreetBunting ? 250f
                    : prop.Kind == PortPropKind.FlowerBed || prop.Kind == PortPropKind.Roundabout ? 450f : k_HouseCullDistance);
            }
        }

        static Color PropColour(PortPropKind kind, bool accent)
        {
            switch (kind)
            {
                case PortPropKind.Crane: return accent ? new Color(0.45f, 0.5f, 0.55f) : new Color(0.80f, 0.62f, 0.18f);
                case PortPropKind.Boat: return accent ? new Color(0.9f, 0.86f, 0.74f) : new Color(0.45f, 0.18f, 0.15f);
                case PortPropKind.Pontoon: return accent ? new Color(0.25f, 0.24f, 0.24f) : new Color(0.50f, 0.42f, 0.33f);
                case PortPropKind.Lamp: return accent ? new Color(0.95f, 0.85f, 0.60f) : new Color(0.20f, 0.24f, 0.22f);
                case PortPropKind.Roundabout:
                case PortPropKind.FlowerBed: return accent ? new Color(0.86f, 0.34f, 0.42f) : new Color(0.80f, 0.76f, 0.68f);
                case PortPropKind.FlowerPot: return accent ? Color.white : new Color(0.68f, 0.36f, 0.24f); // leaves and flowers carry their own vertex tint
                case PortPropKind.Bench: return accent ? new Color(0.18f, 0.20f, 0.19f) : new Color(0.55f, 0.38f, 0.24f);
                case PortPropKind.SuspensionBridge: return accent ? new Color(0.45f, 0.50f, 0.55f) : new Color(0.62f, 0.66f, 0.70f);
                default: return Color.white; // town-life props carry their colours in the vertex tint (TownLifeMeshes)
            }
        }

        static void BuildWall(Transform parent, TownWall wall, CityPalette palette)
        {
            var rect = wall.Rect;
            var fence = wall.Kind == WallKind.Fence;
            float sizeX = rect.MaxX - rect.MinX, sizeZ = rect.MaxZ - rect.MinZ;
            var alongX = sizeX >= sizeZ;
            float length = alongX ? sizeX : sizeZ, thickness = alongX ? sizeZ : sizeX;
            var go = new GameObject(fence ? "Fence" : "Garden wall");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((rect.MinX + rect.MaxX) * 0.5f, 0f, (rect.MinZ + rect.MaxZ) * 0.5f);
            go.transform.localRotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
            go.isStatic = true;
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, wall.Height * 0.5f, 0f);
            box.size = new Vector3(length, wall.Height, thickness);

            var cached = Mathf.Max(0.5f, Mathf.Round(length * 2f) * 0.5f);
            var key = string.Format(CultureInfo.InvariantCulture, "{0}|{1:0.0}|{2:0.0}|{3:0.00}", fence ? "fence" : "wall", cached, wall.Height, thickness);
            var mesh = CharacterMeshCache.Get(key, () => fence
                ? StreetMeshes.Fence(cached, wall.Height, thickness)
                : StreetMeshes.GardenWall(cached, wall.Height, thickness));
            var visual = new GameObject("Mesh", typeof(MeshFilter), typeof(MeshRenderer));
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(length / cached, 1f, 1f);
            visual.isStatic = true;
            visual.GetComponent<MeshFilter>().sharedMesh = mesh;
            Skin(visual, (fence ? k_Wood : k_Plaster) * palette.Dust);
        }

        static MeshRenderer MeshPart(Transform parent, string name, string cacheKey, MeshData data, Color colour, bool tinted = false)
        {
            if (data.TriangleCount == 0)
            {
                return null;
            }

            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.isStatic = true;
            // CharacterMeshCache keeps only the shade; props that paint parts in the vertex tint (flower pots) need GeneratedMeshes.
            go.GetComponent<MeshFilter>().sharedMesh = tinted ? GeneratedMeshes.Get(cacheKey, () => data) : CharacterMeshCache.Get(cacheKey, () => data);
            Skin(go, colour);
            return go.GetComponent<MeshRenderer>();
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
                case BuildingKind.Neoclassical: return k_Pastels[Mathf.Abs(b.Style) % k_Pastels.Length] * palette.Dust;
                case BuildingKind.Mill: return k_Brick * palette.Dust;
                case BuildingKind.MillChimney: return k_Brick * 0.9f * palette.Dust;
                case BuildingKind.Silo: return k_Concrete * palette.Dust;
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
                case BuildingKind.Neoclassical: return (!BuildingFacade.HasTurret(b) && Mathf.Abs(b.Style) % 3 == 1 ? k_Tile : k_MetalRoof) * palette.Dust;
                case BuildingKind.Mill: return k_Rust * palette.Dust;
                case BuildingKind.MillChimney: return k_Steel * 0.7f * palette.Dust;
                case BuildingKind.Silo: return k_Steel * palette.Dust;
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

        static void Skin(GameObject go, Color colour)
        {
            var material = ShadedBase();
            if (material != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = material;
            }

            ModelPlacer.Tint(go, colour);
        }

        /// <summary>
        /// The grey-box URP material switched to the characters' vertex-shade shader (<see cref="CharacterRig.VertexShadeShader"/>), so the
        /// generated creases and highlights show; plain grey-box material when that shader is missing (flat look, same meshes).
        /// </summary>
        static Material ShadedBase()
        {
            if (s_Base == null)
            {
                return null;
            }

            if (s_Shaded == null)
            {
                var shader = CharacterRig.VertexShadeShader;
                if (shader == null)
                {
                    return s_Base;
                }

                s_Shaded = new Material(s_Base) { name = "Town vertex shade" };
                s_Shaded.shader = shader;
                if (s_Shaded.HasProperty(k_BaseColor))
                {
                    s_Shaded.SetColor(k_BaseColor, Color.white);
                }
            }

            return s_Shaded;
        }
    }
}
