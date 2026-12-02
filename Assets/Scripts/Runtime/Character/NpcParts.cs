using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// Cheap building blocks for the people and animals that are not full <see cref="CharacterRig"/>s (#443): one vertex-shaded material
    /// per colour shared by everything, parts without colliders that use the shared soft meshes of <see cref="CharacterMeshCache"/>.
    /// </summary>
    static class NpcParts
    {
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Dictionary<uint, Material> s_Materials = new Dictionary<uint, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            foreach (var material in s_Materials.Values)
            {
                if (material != null)
                {
                    Object.Destroy(material);
                }
            }

            s_Materials.Clear();
        }

        /// <summary>The shared material for a colour: the characters' vertex-shaded shader (plain Lit when it is missing).</summary>
        public static Material Shaded(Color color)
        {
            Color32 packed = color;
            var key = ((uint)packed.r << 24) | ((uint)packed.g << 16) | ((uint)packed.b << 8) | packed.a;
            if (s_Materials.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var shader = CharacterRig.VertexShadeShader != null ? CharacterRig.VertexShadeShader : Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                return null;
            }

            var material = new Material(shader) { name = $"NPC {packed.r:X2}{packed.g:X2}{packed.b:X2}", hideFlags = HideFlags.DontSave };
            if (material.HasProperty(k_BaseColorId))
            {
                material.SetColor(k_BaseColorId, color);
            }
            else
            {
                material.color = color;
            }

            s_Materials[key] = material;
            return material;
        }

        public static Color Rgb(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        /// <summary>A mesh part with no collider.</summary>
        public static Transform Add(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent, false);
            part.localPosition = position;
            part.localScale = scale;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        /// <summary>A soft low-poly primitive (same size as Unity's) in a flat colour.</summary>
        public static Transform Prop(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color) =>
            Add(parent, name, CharacterMeshCache.Primitive(type), Shaded(color), position, scale);

        /// <summary>
        /// Swaps every Unity primitive under <paramref name="root"/> for the soft shared mesh and its colour for the shared vertex-shaded
        /// material, so grey-box animals and props match the characters. Parts that are not primitives are left alone.
        /// </summary>
        public static void Soften(Transform root)
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (mesh == null || renderer == null || renderer.sharedMaterial == null)
                {
                    continue;
                }

                var soft = mesh.name == "Cube" ? CharacterMeshCache.Primitive(PrimitiveType.Cube)
                    : mesh.name == "Sphere" ? CharacterMeshCache.Primitive(PrimitiveType.Sphere)
                    : mesh.name == "Capsule" ? CharacterMeshCache.Primitive(PrimitiveType.Capsule)
                    : mesh.name == "Cylinder" ? CharacterMeshCache.Primitive(PrimitiveType.Cylinder)
                    : null;
                if (soft == null)
                {
                    continue;
                }

                var source = renderer.sharedMaterial;
                var color = source.HasProperty(k_BaseColorId) ? source.GetColor(k_BaseColorId) : source.color;
                var shaded = Shaded(color);
                if (shaded != null)
                {
                    filter.sharedMesh = soft;
                    renderer.sharedMaterial = shaded;
                }
            }
        }
    }
}
