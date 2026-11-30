using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>Small helpers for the moving grey-box props of the show (no colliders unless asked).</summary>
    static class GreyboxShapes
    {
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        public static Material Tinted(Material baseMaterial, Color color, string name)
        {
            if (baseMaterial == null)
            {
                return null;
            }

            var material = new Material(baseMaterial) { name = name };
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
