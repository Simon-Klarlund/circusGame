using CircusGame.Night;
using CircusGame.Show;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// Small low-poly models for the night items (GFX-22, Peter: "graphics on items too"): a cigarette with filter and
    /// ember, a pack with a coloured lid and a gold star, a banded cigar, a rolling paper booklet, a clump of dried
    /// leaf, a seed packet, a bunch of fresh leaves and a drawstring pouch for a blend. They replace the single coloured
    /// box that carried every item. Each model lies along local +z with its middle at the origin, is built from shared
    /// tinted primitives (no colliders, no shadows) and is sized in real metres, so a caller can scale it for a view.
    /// </summary>
    public static class ItemModels
    {
        static readonly Color k_Paper = new Color(0.95f, 0.94f, 0.90f);
        static readonly Color k_Filter = new Color(0.86f, 0.64f, 0.32f);
        static readonly Color k_Ember = new Color(0.92f, 0.34f, 0.10f);
        static readonly Color k_Gold = new Color(0.95f, 0.72f, 0.22f);
        static readonly Color k_Red = new Color(0.70f, 0.15f, 0.13f);
        static readonly Color k_Leaf = new Color(0.30f, 0.62f, 0.22f);
        static readonly Color k_Stem = new Color(0.45f, 0.40f, 0.20f);

        /// <summary>Builds the model for <paramref name="item"/> under <paramref name="parent"/> and returns its root.</summary>
        public static GameObject Build(NightItem item, Transform parent, Material baseMaterial)
        {
            var root = new GameObject($"Item model {item.Kind}");
            root.transform.SetParent(parent, false);
            var accent = HeldItemView.ColorOf(item);

            switch (item.Kind)
            {
                case NightItemKind.Cigarette:
                    Cigarette(root.transform, baseMaterial, accent);
                    break;
                case NightItemKind.Pack:
                    Pack(root.transform, baseMaterial, accent);
                    break;
                case NightItemKind.Cigar:
                    Cigar(root.transform, baseMaterial);
                    break;
                case NightItemKind.RollingPaper:
                    Booklet(root.transform, baseMaterial);
                    break;
                case NightItemKind.DriedTobacco:
                    Clump(root.transform, baseMaterial, accent, 6, 0.045f);
                    break;
                case NightItemKind.Seed:
                    SeedPacket(root.transform, baseMaterial, accent);
                    break;
                case NightItemKind.FreshLeaves:
                    Leaves(root.transform, baseMaterial);
                    break;
                case NightItemKind.Blend:
                    Pouch(root.transform, baseMaterial, accent);
                    break;
                default:
                    Part(PrimitiveType.Cube, "Box", root.transform, baseMaterial, Vector3.zero, new Vector3(0.2f, 0.14f, 0.2f), Vector3.zero, accent);
                    break;
            }

            return root;
        }

        static void Cigarette(Transform root, Material material, Color band)
        {
            const float length = 0.16f;
            const float radius = 0.0045f;
            Along(root, "Paper", material, -0.02f, length * 0.78f, radius, k_Paper);
            Along(root, "Filter", material, length * 0.5f - 0.02f, length * 0.22f, radius * 1.02f, k_Filter);

            // A thin band of the blend's colour between paper and filter, so the additive can be told apart in the hand.
            Along(root, "Band", material, length * 0.5f - 0.036f, 0.006f, radius * 1.12f, band);
            Part(PrimitiveType.Sphere, "Ember", root, material, new Vector3(0f, 0f, -length * 0.5f - 0.02f + 0.001f),
                new Vector3(radius * 2f, radius * 2f, 0.006f), Vector3.zero, k_Ember);
        }

        static void Pack(Transform root, Material material, Color lid)
        {
            Part(PrimitiveType.Cube, "Pack", root, material, Vector3.zero, new Vector3(0.1f, 0.14f, 0.04f), Vector3.zero, k_Paper);
            Part(PrimitiveType.Cube, "Pack lid", root, material, new Vector3(0f, 0.055f, 0f), new Vector3(0.102f, 0.04f, 0.042f), Vector3.zero, lid);
            Part(PrimitiveType.Cube, "Pack stripe", root, material, new Vector3(0f, -0.012f, -0.0205f), new Vector3(0.1f, 0.03f, 0.002f), Vector3.zero, k_Red);

            // A small gold diamond standing in for the brand star.
            Part(PrimitiveType.Cube, "Pack star", root, material, new Vector3(0f, -0.012f, -0.0225f), new Vector3(0.022f, 0.022f, 0.002f),
                new Vector3(0f, 0f, 45f), k_Gold);
        }

        static void Cigar(Transform root, Material material)
        {
            var leaf = new Color(0.36f, 0.22f, 0.11f);
            Along(root, "Cigar body", material, 0f, 0.2f, 0.016f, leaf);
            Along(root, "Cigar tip", material, 0.095f, 0.03f, 0.011f, new Color(0.26f, 0.15f, 0.07f));
            Along(root, "Cigar band", material, -0.03f, 0.03f, 0.0175f, k_Red);
            Along(root, "Cigar band gold", material, -0.03f, 0.008f, 0.018f, k_Gold);
        }

        static void Booklet(Transform root, Material material)
        {
            Part(PrimitiveType.Cube, "Booklet", root, material, Vector3.zero, new Vector3(0.1f, 0.016f, 0.06f), Vector3.zero, k_Paper);
            Part(PrimitiveType.Cube, "Booklet cover", root, material, new Vector3(0f, 0.0085f, 0f), new Vector3(0.1f, 0.003f, 0.06f), Vector3.zero, new Color(0.35f, 0.50f, 0.70f));
            Part(PrimitiveType.Cube, "Booklet spine", root, material, new Vector3(-0.0505f, 0f, 0f), new Vector3(0.003f, 0.018f, 0.06f), Vector3.zero, k_Red);

            // The top sheet pulled out a little.
            Part(PrimitiveType.Cube, "Loose sheet", root, material, new Vector3(0.012f, 0.0105f, 0.045f), new Vector3(0.08f, 0.0015f, 0.04f), new Vector3(0f, -8f, 0f), k_Paper);
        }

        static void Clump(Transform root, Material material, Color colour, int pieces, float size)
        {
            var random = new System.Random((int)(colour.r * 255f) * 31 + pieces);
            for (var i = 0; i < pieces; i++)
            {
                var offset = new Vector3((float)(random.NextDouble() - 0.5) * size * 1.6f, (float)random.NextDouble() * size * 0.7f,
                    (float)(random.NextDouble() - 0.5) * size * 1.6f);
                var scale = new Vector3(size * (0.8f + (float)random.NextDouble() * 0.5f), size * 0.45f, size * (0.8f + (float)random.NextDouble() * 0.5f));
                var tint = Color.Lerp(colour, new Color(0.25f, 0.16f, 0.08f), (float)random.NextDouble() * 0.4f);
                Part(PrimitiveType.Sphere, "Dried leaf", root, material, offset, scale, new Vector3(0f, (float)random.NextDouble() * 180f, 0f), tint);
            }
        }

        static void SeedPacket(Transform root, Material material, Color colour)
        {
            Part(PrimitiveType.Cube, "Packet", root, material, Vector3.zero, new Vector3(0.07f, 0.1f, 0.012f), Vector3.zero, colour);
            Part(PrimitiveType.Cube, "Packet label", root, material, new Vector3(0f, -0.005f, -0.0068f), new Vector3(0.05f, 0.05f, 0.002f), Vector3.zero, k_Paper);

            // The sprout on the label.
            Part(PrimitiveType.Sphere, "Sprout", root, material, new Vector3(0f, -0.002f, -0.0085f), new Vector3(0.022f, 0.012f, 0.004f), new Vector3(0f, 0f, 20f), k_Leaf);
            Part(PrimitiveType.Cube, "Sprout stem", root, material, new Vector3(0f, -0.016f, -0.0085f), new Vector3(0.004f, 0.026f, 0.003f), Vector3.zero, k_Stem);
        }

        static void Leaves(Transform root, Material material)
        {
            for (var i = 0; i < 3; i++)
            {
                var yaw = (i - 1) * 28f;
                Part(PrimitiveType.Sphere, "Leaf", root, material, new Vector3((i - 1) * 0.03f, 0.01f * i, 0f), new Vector3(0.07f, 0.012f, 0.18f),
                    new Vector3(0f, yaw, 0f), Color.Lerp(k_Leaf, new Color(0.40f, 0.70f, 0.28f), i * 0.3f));
            }

            Along(root, "Leaf stems", material, -0.09f, 0.1f, 0.006f, k_Stem);
        }

        static void Pouch(Transform root, Material material, Color cord)
        {
            Part(PrimitiveType.Sphere, "Pouch", root, material, Vector3.zero, new Vector3(0.11f, 0.12f, 0.08f), Vector3.zero, new Color(0.50f, 0.37f, 0.22f));
            Part(PrimitiveType.Cylinder, "Pouch neck", root, material, new Vector3(0f, 0.055f, 0f), new Vector3(0.05f, 0.012f, 0.04f), Vector3.zero, new Color(0.42f, 0.30f, 0.18f));
            Part(PrimitiveType.Cylinder, "Pouch cord", root, material, new Vector3(0f, 0.05f, 0f), new Vector3(0.056f, 0.004f, 0.046f), Vector3.zero, cord);

            // Tobacco bulging out of the top.
            Clump(Make(root, "Tobacco", new Vector3(0f, 0.068f, 0f)), material, new Color(0.45f, 0.30f, 0.16f), 4, 0.03f);
        }

        static Transform Make(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.localPosition = position;
            return go;
        }

        /// <summary>A cylinder lying along z, centred at <paramref name="z"/>.</summary>
        static void Along(Transform root, string name, Material material, float z, float length, float radius, Color colour) =>
            Part(PrimitiveType.Cylinder, name, root, material, new Vector3(0f, 0f, z), new Vector3(radius * 2f, length * 0.5f, radius * 2f),
                new Vector3(90f, 0f, 0f), colour);

        static void Part(PrimitiveType type, string name, Transform parent, Material baseMaterial, Vector3 position, Vector3 scale, Vector3 euler, Color colour)
        {
            var part = GreyboxShapes.Part(type, name, parent, position, scale, GreyboxShapes.Tinted(baseMaterial, colour, name));
            part.transform.localRotation = Quaternion.Euler(euler);
            var renderer = part.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
