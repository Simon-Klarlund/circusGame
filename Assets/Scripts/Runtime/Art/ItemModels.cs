using CircusGame.Night;
using CircusGame.Show;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Art
{
    /// <summary>
    /// Small low-poly models for the night items (GFX-22, Peter: "graphics on items too"): a cigarette with filter and
    /// ember, a flip-top pack in its blend's brand, a banded cigar, a "Foiță Dunărea" rolling paper booklet, a clump of dried
    /// leaf, a seed packet, a bunch of fresh leaves and a drawstring pouch for a blend. They replace the single coloured
    /// box that carried every item. All of them are generated meshes with brand logos
    /// (<see cref="ItemMeshes"/>, #450, #468); only the fallback box is a tinted primitive. Each model lies along local +z with its middle at the
    /// origin, has no colliders and no shadows, and is sized in real metres, so a caller can scale it for a view.
    /// </summary>
    public static class ItemModels
    {
        static readonly Color         static readonly Color k_Leaf = new Color(0.30f, 0.62f, 0.22f);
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
                    GeneratedPart(root.transform, baseMaterial, $"Cigarette {item.Additive}", () => ItemMeshes.Cigarette(item.Additive));
                    break;
                case NightItemKind.Pack:
                    GeneratedPart(root.transform, baseMaterial, $"Pack {item.Additive}", () => ItemMeshes.Pack(item.Additive));
                    break;
                case NightItemKind.Cigar:
                    GeneratedPart(root.transform, baseMaterial, "Cigar", ItemMeshes.Cigar);
                    break;
                case NightItemKind.RollingPaper:
                    GeneratedPart(root.transform, baseMaterial, "Rolling papers", ItemMeshes.RollingPapers);
                    break;
                case NightItemKind.DriedTobacco:
                    GeneratedPart(root.transform, baseMaterial, $"Dried clump {ColorUtility.ToHtmlStringRGB(accent)}",
                        () => ItemMeshes.DriedClump(new Rgb(accent.r, accent.g, accent.b)));
                    break;
                case NightItemKind.Seed:
                    GeneratedPart(root.transform, baseMaterial, "Seed packet", ItemMeshes.SeedPacket);
                    break;
                case NightItemKind.FreshLeaves:
                    Leaves(root.transform, baseMaterial);
                    break;
                case NightItemKind.Blend:
                    GeneratedPart(root.transform, baseMaterial, $"Pouch {ColorUtility.ToHtmlStringRGB(accent)}",
                        () => ItemMeshes.Pouch(new Rgb(accent.r, accent.g, accent.b)));
                    break;
                default:
                    Part(PrimitiveType.Cube, "Box", root.transform, baseMaterial, Vector3.zero, new Vector3(0.2f, 0.14f, 0.2f), Vector3.zero, accent);
                    break;
            }

            return root;
        }

        static void Leaves(Transform root, Material material)
        {
            for (var i = 0; i < 3; i++)
            {
                var yaw = (i - 1) * 28f;
                var shade = Color.Lerp(k_Leaf, new Color(0.40f, 0.70f, 0.28f), i * 0.3f);
                var leaf = GeneratedPart(root, material, $"Leaf {i}", () => ItemMeshes.Leaf(new Rgb(shade.r, shade.g, shade.b)));
                leaf.localPosition = new Vector3((i - 1) * 0.03f, 0.01f * i, 0.02f);
                leaf.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }

            Along(root, "Leaf stems", material, -0.09f, 0.1f, 0.006f, k_Stem);
        }

        /// <summary>A generated mesh (cached by <paramref name="key"/>) as a part of the model: vertex-shade material, no shadows.</summary>
        static Transform GeneratedPart(Transform root, Material baseMaterial, string key, System.Func<CircusGame.Character.MeshData> build)
        {
            var mesh = GeneratedMeshes.Get("item " + key, build);
            var part = GeneratedMeshes.Part(key, root, mesh, GeneratedMeshes.Shaded(baseMaterial, Color.white, "Vehicle vertex shade"), false);
            return part.transform;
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
