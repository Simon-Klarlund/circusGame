using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Places imported models (Kenney, Quaternius) as decoration. The packs come in very different units, so every
    /// model is scaled to a wanted height in metres from its own mesh bounds instead of trusting the import scale.
    /// Decoration never collides: the grey-box geometry keeps doing that.
    /// </summary>
    public static class ModelPlacer
    {
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int k_SmoothnessId = Shader.PropertyToID("_Smoothness");

        static readonly Dictionary<(Material, Color), Material> s_Tinted = new Dictionary<(Material, Color), Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Tinted.Clear();
        }

        /// <summary>
        /// Instantiates <paramref name="model"/> under <paramref name="parent"/>, scaled uniformly to
        /// <paramref name="height"/> metres, standing with its lowest point on the parent's local
        /// <paramref name="localPosition"/> (x and z are the centre of its footprint). Returns null if the model is missing.
        /// </summary>
        public static GameObject Place(GameObject model, Transform parent, string name, Vector3 localPosition, float yaw, float height) =>
            Place(model, parent, name, localPosition, yaw, height, out _);

        /// <summary>Like the other overload, and also returns the placed model's size in metres (before yaw).</summary>
        public static GameObject Place(GameObject model, Transform parent, string name, Vector3 localPosition, float yaw, float height,
            out Vector3 size)
        {
            size = Vector3.zero;
            if (model == null)
            {
                return null;
            }

            // pivot: placement (position, yaw). fit: scale and offset. The model keeps its own import rotation and
            // scale under fit, so packs exported Z-up or in centimetres still stand upright.
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var fit = new GameObject("Fit").transform;
            fit.SetParent(pivot, false);

            var instance = Object.Instantiate(model, fit, false);
            instance.name = model.name;
            instance.transform.localPosition = Vector3.zero;
            StripColliders(instance);

            var bounds = LocalBounds(fit);
            var scale = bounds.size.y > 0.0001f ? height / bounds.size.y : 1f;
            fit.localScale = Vector3.one * scale;
            fit.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale;
            size = bounds.size * scale;
            return pivot.gameObject;
        }

        /// <summary>
        /// Bounds of every mesh below <paramref name="root"/>, in <paramref name="root"/>'s own space (so they don't grow
        /// when the object is rotated, unlike <see cref="Renderer.bounds"/>). Empty bounds at the origin if there are no meshes.
        /// </summary>
        public static Bounds LocalBounds(Transform root)
        {
            var toRoot = root.worldToLocalMatrix;
            var found = false;
            var bounds = new Bounds();

            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh != null)
                {
                    Encapsulate(ref bounds, ref found, filter.sharedMesh.bounds, toRoot * filter.transform.localToWorldMatrix);
                }
            }

            foreach (var skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skinned.sharedMesh != null)
                {
                    Encapsulate(ref bounds, ref found, skinned.sharedMesh.bounds, toRoot * skinned.transform.localToWorldMatrix);
                }
            }

            return bounds;
        }

        static void Encapsulate(ref Bounds bounds, ref bool found, Bounds mesh, Matrix4x4 matrix)
        {
            var min = mesh.min;
            var max = mesh.max;
            for (var i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                var point = matrix.MultiplyPoint3x4(corner);
                if (!found)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
        }

        /// <summary>Removes every collider so decoration can't block players or the truck.</summary>
        public static void StripColliders(GameObject go)
        {
            foreach (var collider in go.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(collider);
                }
                else
                {
                    Object.DestroyImmediate(collider);
                }
            }
        }

        /// <summary>
        /// Multiplies <paramref name="tint"/> into every material below <paramref name="root"/> and makes it matt, so bright
        /// asset-pack colours fall into the city's palette. Tinted copies are shared per source material and tint.
        /// </summary>
        public static void Tint(GameObject root, Color tint, float smoothness = 0.1f)
        {
            if (root == null)
            {
                return;
            }

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    var source = materials[i];
                    if (source == null)
                    {
                        continue;
                    }

                    if (!s_Tinted.TryGetValue((source, tint), out var tinted) || tinted == null)
                    {
                        tinted = new Material(source) { name = $"{source.name} (tinted)" };
                        if (tinted.HasProperty(k_BaseColorId))
                        {
                            tinted.SetColor(k_BaseColorId, source.GetColor(k_BaseColorId) * tint);
                        }
                        else
                        {
                            tinted.color = source.color * tint;
                        }

                        if (tinted.HasProperty(k_SmoothnessId))
                        {
                            tinted.SetFloat(k_SmoothnessId, Mathf.Min(smoothness, tinted.GetFloat(k_SmoothnessId)));
                        }

                        s_Tinted[(source, tint)] = tinted;
                    }

                    materials[i] = tinted;
                }

                renderer.sharedMaterials = materials;
            }
        }
    }
}
