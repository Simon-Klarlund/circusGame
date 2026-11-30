using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Puts a tiling texture on grey-box geometry without touching its colliders. Primitive cubes and cylinders map
    /// 0..1 UVs onto each face, so the tiling is worked out from the object's size to keep a texture at the same size
    /// in world metres everywhere. Materials are shared between objects with the same texture, tint and tiling.
    /// </summary>
    public static class SurfaceSkin
    {
        static readonly int k_BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int k_SmoothnessId = Shader.PropertyToID("_Smoothness");

        static readonly Dictionary<(Texture, Color, Vector2), Material> s_Materials = new Dictionary<(Texture, Color, Vector2), Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Materials.Clear();
        }

        /// <summary>
        /// Tiling for a box or cylinder of <paramref name="size"/> so one texture repeat covers
        /// <paramref name="metresPerTile"/>: the two largest sides set it, which fits the faces you see most. Rounded to
        /// quarter steps so similar objects share a material, and never below one repeat.
        /// </summary>
        public static Vector2 Tiling(Vector3 size, float metresPerTile)
        {
            var a = Mathf.Abs(size.x);
            var b = Mathf.Abs(size.y);
            var c = Mathf.Abs(size.z);

            // Sort descending without allocating.
            if (a < b) (a, b) = (b, a);
            if (b < c) (b, c) = (c, b);
            if (a < b) (a, b) = (b, a);

            var tile = Mathf.Max(0.01f, metresPerTile);
            return new Vector2(Round(a / tile), Round(b / tile));
        }

        static float Round(float value) => Mathf.Max(1f, Mathf.Round(value * 4f) / 4f);

        /// <summary>Textures one renderer. Does nothing if the texture or the renderer's material is missing.</summary>
        public static void Apply(Renderer renderer, Texture2D texture, Color tint, float metresPerTile, float smoothness = 0.12f)
        {
            if (renderer == null || texture == null || renderer.sharedMaterial == null)
            {
                return;
            }

            var tiling = Tiling(renderer.transform.lossyScale, metresPerTile);
            var key = (texture as Texture, tint, tiling);
            if (!s_Materials.TryGetValue(key, out var material) || material == null)
            {
                material = new Material(renderer.sharedMaterial) { name = $"{texture.name} {tiling.x}x{tiling.y}" };
                if (material.HasProperty(k_BaseMapId))
                {
                    material.SetTexture(k_BaseMapId, texture);
                    material.SetTextureScale(k_BaseMapId, tiling);
                }

                material.mainTexture = texture;
                material.mainTextureScale = tiling;
                if (material.HasProperty(k_BaseColorId))
                {
                    material.SetColor(k_BaseColorId, tint);
                }

                if (material.HasProperty(k_SmoothnessId))
                {
                    material.SetFloat(k_SmoothnessId, smoothness);
                }

                s_Materials[key] = material;
            }

            renderer.sharedMaterial = material;
        }

        /// <summary>Textures every renderer below <paramref name="root"/> whose object name starts with <paramref name="prefix"/>.</summary>
        public static int ApplyByName(Transform root, string prefix, Texture2D texture, Color tint, float metresPerTile, float smoothness = 0.12f)
        {
            if (root == null || texture == null)
            {
                return 0;
            }

            var count = 0;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name.StartsWith(prefix, System.StringComparison.Ordinal) && renderer.GetComponent<TextMesh>() == null)
                {
                    Apply(renderer, texture, tint, metresPerTile, smoothness);
                    count++;
                }
            }

            return count;
        }
    }
}
