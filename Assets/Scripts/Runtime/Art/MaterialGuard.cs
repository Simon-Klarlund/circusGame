using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Last line of defence against magenta: a runtime-made material whose shader is missing from the build (or has no usable
    /// variant) renders as the error shader. <see cref="Repair"/> swaps every such material, and every empty slot, for a copy of
    /// the grey-box material (whose URP Lit shader is always in the build) with the same colour.
    /// </summary>
    public static class MaterialGuard
    {
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>True when the material has a shader that this build can really draw.</summary>
        public static bool IsUsable(Material material) =>
            material != null && material.shader != null && material.shader.isSupported && material.shader.name != "Hidden/InternalErrorShader";

        /// <summary>The shader of <paramref name="shader"/> when it is usable, otherwise null (never an error shader).</summary>
        public static Shader UsableOrNull(Shader shader) =>
            shader != null && shader.isSupported && shader.name != "Hidden/InternalErrorShader" ? shader : null;

        /// <summary>Fixes every renderer in the scene. Returns how many material slots were replaced.</summary>
        public static int Repair(Material fallback)
        {
            if (!IsUsable(fallback))
            {
                return 0;
            }

            var fixedCopies = new Dictionary<Material, Material>();
            var count = 0;
            var examples = new List<string>();
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer || renderer is SpriteRenderer)
                {
                    continue;
                }

                var materials = renderer.sharedMaterials;
                var changed = false;
                for (var i = 0; i < materials.Length; i++)
                {
                    if (IsUsable(materials[i]))
                    {
                        continue;
                    }

                    if (examples.Count < 8)
                    {
                        examples.Add($"{renderer.name}: {(materials[i] != null ? materials[i].name + " / " + (materials[i].shader != null ? materials[i].shader.name : "no shader") : "empty slot")}");
                    }

                    materials[i] = Replacement(materials[i], fallback, fixedCopies);
                    changed = true;
                    count++;
                }

                if (changed)
                {
                    renderer.sharedMaterials = materials;
                }
            }

            if (count > 0)
            {
                Debug.LogWarning($"MaterialGuard replaced {count} material slot(s) with an unusable shader, e.g. {string.Join("; ", examples)}");
            }

            return count;
        }

        static Material Replacement(Material broken, Material fallback, Dictionary<Material, Material> copies)
        {
            if (broken != null && copies.TryGetValue(broken, out var done))
            {
                return done;
            }

            var copy = new Material(fallback) { name = broken != null ? broken.name + " (fallback)" : "Fallback" };
            if (broken != null)
            {
                var colour = broken.HasProperty(k_BaseColorId) ? broken.GetColor(k_BaseColorId) : broken.HasProperty("_Color") ? broken.GetColor("_Color") : Color.white;
                if (copy.HasProperty(k_BaseColorId))
                {
                    copy.SetColor(k_BaseColorId, colour);
                }

                copies[broken] = copy;
            }

            return copy;
        }
    }
}
