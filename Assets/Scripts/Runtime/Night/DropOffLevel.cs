using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Art;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Builds the three drop-off points (#32, #49) as grey-box customers: a character rig with a fixed look beside a small sign
    /// post. They stand where the town plan puts them (#408): the bakery on the bakery street on the bear's beat, the church in between, the bridge
    /// far off the beat. Every machine builds them locally; sales go through the host.
    /// </summary>
    public static class DropOffLevel
    {
        static readonly Color k_Post = new Color(0.55f, 0.42f, 0.28f);
        static readonly Color k_Lamp = new Color(1f, 0.72f, 0.45f);
        static readonly Color k_Crate = new Color(0.58f, 0.42f, 0.24f);
        static readonly Color k_Barrel = new Color(0.25f, 0.33f, 0.40f);
        static readonly Color k_Rope = new Color(0.70f, 0.62f, 0.42f);

        /// <summary>Where each customer stands, in the order of <see cref="CustomerDefinition.All"/>.</summary>
        static readonly Vector3[] k_Spots =
        {
            new Vector3(59f, 0f, 103f), // on the bakery street, by the bakery's front
            new Vector3(46f, 0f, 120f), // by the church
            new Vector3(150f, 0f, 90f), // under the bridge
        };

        /// <summary>Where each customer stands, in the order of <see cref="CustomerDefinition.All"/>, for the phone map (#85).</summary>
        public static IReadOnlyList<Vector3> Spots => k_Spots;

        public static GameObject Build(Material baseMaterial)
        {
            var root = new GameObject("Drop-off points");
            var materials = new Dictionary<Color, Material>();
            Material Get(Color color) => BackRoomLevel.GetMaterial(baseMaterial, materials, color);

            var bulbBase = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            var bulb = bulbBase != null ? new Material(bulbBase) { name = "Drop-off bulb", color = k_Lamp * 1.3f } : null;
            for (var i = 0; i < CustomerDefinition.All.Count && i < k_Spots.Length; i++)
            {
                var customer = CustomerDefinition.All[i];
                var spot = new GameObject(customer.Name);
                spot.transform.SetParent(root.transform, false);
                spot.transform.localPosition = k_Spots[i];

                // Face back towards the lot, where the player comes from.
                var toYard = -k_Spots[i];
                toYard.y = 0f;
                spot.transform.localRotation = Quaternion.LookRotation(toYard);

                // The customer is a character rig with a fixed look (#443), so every client sees the same person; the invisible
                // capsule keeps the old size and carries the marker that players interact with.
                var look = CustomerLooks.For(i);
                NpcFigure.Spawn(spot.transform, "Customer figure", look);
                var body = new GameObject("Customer");
                body.transform.SetParent(spot.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                var capsule = body.AddComponent<CapsuleCollider>();
                capsule.radius = 0.4f;
                capsule.height = 1.6f;
                body.AddComponent<FactoryTargetMarker>().Initialize(customer.Target);

                BackRoomLevel.Box(spot, "Sign post", new Vector3(1.2f, 1f, 0f), new Vector3(0.15f, 2f, 0.15f), Get(k_Post));

                // A small warm light so the customer can be found at night.
                var lamp = new GameObject("Lamp");
                lamp.transform.SetParent(spot.transform, false);
                lamp.transform.localPosition = new Vector3(1.2f, 2.2f, 0f);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = k_Lamp;
                light.range = 9f;
                light.intensity = 3f;

                // A glowing bulb on the post: the light alone left the dock worker a dark shape under the bridge at night (night tour 21).
                if (bulb != null)
                {
                    var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    glow.name = "Lamp bulb";
                    Object.Destroy(glow.GetComponent<Collider>());
                    glow.transform.SetParent(spot.transform, false);
                    glow.transform.localPosition = new Vector3(1.2f, 2.1f, 0f);
                    glow.transform.localScale = Vector3.one * 0.25f;
                    var glowRenderer = glow.GetComponent<Renderer>();
                    glowRenderer.sharedMaterial = bulb;
                    glowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            if (CustomerDefinition.All.Count > 2)
            {
                BuildBridge(root, k_Spots[2], Get, baseMaterial);
            }

            return root;
        }

        /// <summary>
        /// Dresses the dock worker's spot (#390): crates, a barrel and bollards with a rope. The bridge itself and the water are
        /// the town's (BrailaHouses, BrailaTown). Pure dressing, no colliders, so it never blocks the E spot.
        /// </summary>
        static void BuildBridge(GameObject root, Vector3 spot, System.Func<Color, Material> get, Material baseMaterial)
        {
            var bridge = new GameObject("Dock bridge");
            bridge.transform.SetParent(root.transform, false);

            void Part(PrimitiveType type, string name, float dx, float y, float dz, Vector3 scale, Color color)
            {
                var part = GameObject.CreatePrimitive(type);
                part.name = name;
                Object.Destroy(part.GetComponent<Collider>());
                part.transform.SetParent(bridge.transform, false);
                part.transform.localPosition = new Vector3(spot.x + dx, y, spot.z + dz);
                part.transform.localScale = scale;
                var material = get(color);
                if (material != null)
                {
                    part.GetComponent<Renderer>().sharedMaterial = material;
                }
            }

            // The generated slatted crate (ItemMeshes.Crate, 60 x 40 x 60 cm, centred) stretched to each box; a flat cube read as a plain block up close.
            var shaded = GeneratedMeshes.Shaded(baseMaterial, Color.white, "Vehicle vertex shade");
            void Crate(string name, float dx, float y, float dz, Vector3 size)
            {
                if (shaded == null)
                {
                    Part(PrimitiveType.Cube, name, dx, y, dz, size, k_Crate);
                    return;
                }

                var crate = GeneratedMeshes.Part(name, bridge.transform, GeneratedMeshes.Get("item dock crate", () => ItemMeshes.Crate("MARFA")), shaded);
                crate.transform.localPosition = new Vector3(spot.x + dx, y, spot.z + dz);
                crate.transform.localScale = new Vector3(size.x / 0.6f, size.y / 0.4f, size.z / 0.6f);
            }

            // Crates, a barrel, bollards and a rope between them.
            Crate("Crate 1", 0.5f, 0.4f, -3.2f, new Vector3(0.8f, 0.8f, 0.8f));
            Crate("Crate 2", 0.5f, 1.15f, -3.2f, new Vector3(0.6f, 0.7f, 0.6f));
            Crate("Crate 3", 0.4f, 0.35f, 3.6f, new Vector3(0.7f, 0.7f, 0.7f));
            Part(PrimitiveType.Cylinder, "Barrel", 0.6f, 0.45f, 4.6f, new Vector3(0.6f, 0.45f, 0.6f), k_Barrel);
            Part(PrimitiveType.Cylinder, "Bollard 1", 0.8f, 0.3f, -1.5f, new Vector3(0.25f, 0.3f, 0.25f), k_Barrel);
            Part(PrimitiveType.Cylinder, "Bollard 2", 0.8f, 0.3f, 1.5f, new Vector3(0.25f, 0.3f, 0.25f), k_Barrel);
            Part(PrimitiveType.Cube, "Rope", 0.8f, 0.25f, 0f, new Vector3(0.05f, 0.05f, 3f), k_Rope);
        }
    }
}
