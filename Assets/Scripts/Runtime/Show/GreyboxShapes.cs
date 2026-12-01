using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>Small helpers for the moving grey-box props of the show (no colliders unless asked).</summary>
    static class GreyboxShapes
    {
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        // PERF-4: one material per base and colour instead of a new one per call. The wizard bear, police bear and
        // audience were built again and again and leaked a material each time; shared materials also batch better.
        static readonly System.Collections.Generic.Dictionary<(Material, Color), Material> s_Cache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_Cache.Clear();

        /// <summary>A shared tinted copy of the base material. Callers must not change it, since others use it too.</summary>
        public static Material Tinted(Material baseMaterial, Color color, string name)
        {
            if (baseMaterial == null)
            {
                return null;
            }

            if (s_Cache.TryGetValue((baseMaterial, color), out var cached) && cached != null)
            {
                return cached;
            }

            var material = new Material(baseMaterial) { name = name };
            s_Cache[(baseMaterial, color)] = material;
            if (material.HasProperty(k_BaseColorId))
            {
                material.SetColor(k_BaseColorId, color);
            }
            else
            {
                material.color = color;
            }

            return material;
        }

        public static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale,
            Material material, bool keepCollider = false)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            if (!keepCollider)
            {
                var collider = part.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
            }

            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            if (material != null)
            {
                part.GetComponent<Renderer>().sharedMaterial = material;
            }

            return part;
        }
    }
}
