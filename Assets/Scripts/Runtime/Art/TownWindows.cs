using System.Collections.Generic;
using CircusGame.World;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Lit windows in the town around the yard (GFX-3): at dusk the houses of the backdrop switch on warm windows one by
    /// one, and at dawn they go dark again. The windows are small unlit quads on the yard-facing side of each house, bright
    /// enough to bloom; they are hidden by day so they never float in front of a facade in daylight. A fixed seed gives
    /// every client the same windows. Pure decoration with no lights and no colliders, so it costs almost nothing.
    /// </summary>
    public sealed class TownWindows : MonoBehaviour
    {
        const int k_Seed = 1868;
        const float k_UpdateSeconds = 0.5f;
        const float k_LitShare = 0.65f;
        const float k_WindowWidth = 0.9f;
        const float k_WindowHeight = 1.2f;

        static readonly Color[] k_Warm =
        {
            new Color(1f, 0.78f, 0.45f) * 1.7f,
            new Color(1f, 0.68f, 0.35f) * 1.5f,
            new Color(1f, 0.88f, 0.62f) * 1.6f,
        };

        const float k_FlickerDepth = 0.14f;
        const float k_FlickerSpeed = 1.7f;

        readonly List<(Renderer Renderer, float Threshold)> m_Windows = new List<(Renderer, float)>();
        Material[] m_Materials = new Material[0];
        float m_NextUpdate;
        float m_Night;

        public void Initialize(GameObject backdrop, IReadOnlyList<TownBuilding> town)
        {
            var baseMaterial = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            if ((backdrop == null && (town == null || town.Count == 0)) || baseMaterial == null)
            {
                enabled = false;
                return;
            }

            var materials = new Material[k_Warm.Length];
            for (var i = 0; i < materials.Length; i++)
            {
                materials[i] = new Material(baseMaterial) { name = $"Town window {i}", color = k_Warm[i] };
            }

            m_Materials = materials;
            var root = new GameObject("Town windows").transform;
            root.SetParent(transform, false);
            var random = new System.Random(k_Seed);
            if (backdrop != null)
            {
                foreach (Transform house in backdrop.transform)
                {
                    if (house.name.StartsWith("House"))
                    {
                        AddWindows(house, root, random, materials);
                    }
                }
            }

            if (town != null)
            {
                foreach (var building in town)
                {
                    AddTownWindows(building, root, random, materials);
                }
            }

            Refresh();
        }

        void AddWindows(Transform house, Transform root, System.Random random, Material[] materials)
        {
            if (!TryGetBounds(house, out var bounds))
            {
                return;
            }

            // Houses stand on a square street and face the yard's centre, so the facade is the side of the box nearest it.
            var toYard = -bounds.center;
            toYard.y = 0f;
            var inward = Mathf.Abs(toYard.x) > Mathf.Abs(toYard.z)
                ? new Vector3(Mathf.Sign(toYard.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(toYard.z));
            var across = new Vector3(inward.z, 0f, -inward.x);
            var halfDepth = Vector3.Scale(bounds.extents, inward).magnitude;
            var halfWidth = Vector3.Scale(bounds.extents, across).magnitude;
            var facade = bounds.center + inward * (halfDepth + 0.03f);
            var rotation = Quaternion.LookRotation(-inward, Vector3.up);

            var floors = bounds.size.y > 9f ? 3 : 2;
            var columns = halfWidth > 3.5f ? 3 : 2;
            for (var floor = 0; floor < floors; floor++)
            {
                var y = bounds.min.y + bounds.size.y * (0.22f + 0.5f * floor / floors);
                for (var column = 0; column < columns; column++)
                {
                    if (random.NextDouble() > k_LitShare)
                    {
                        continue;
                    }

                    var t = (column + 0.5f) / columns - 0.5f;
                    var position = facade + across * (t * halfWidth * 1.4f);
                    position.y = y;

                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quad.name = "Window";
                    Destroy(quad.GetComponent<Collider>());
                    quad.transform.SetParent(root, false);
                    quad.transform.SetPositionAndRotation(position, rotation);
                    quad.transform.localScale = new Vector3(k_WindowWidth, k_WindowHeight, 1f);

                    var renderer = quad.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = materials[random.Next(materials.Length)];
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    m_Windows.Add((renderer, 0.05f + 0.75f * (float)random.NextDouble()));
                }
            }
        }

        /// <summary>Windows on the front of a town house (#406), placed from its data because the houses are static-batched.</summary>
        void AddTownWindows(TownBuilding b, Transform root, System.Random random, Material[] materials)
        {
            if (b.Kind != BuildingKind.House && b.Kind != BuildingKind.Row && b.Kind != BuildingKind.Tavern && b.Kind != BuildingKind.Bakery)
            {
                return;
            }

            var (fx, fz) = b.Forward;
            var forward = new Vector3(fx, 0f, fz);
            var right = new Vector3(fz, 0f, -fx);
            var facade = new Vector3(b.X, 0f, b.Z) + forward * (b.Depth * 0.5f + 0.03f);
            var rotation = Quaternion.LookRotation(-forward, Vector3.up);
            var columns = b.Width > 7f ? 3 : 2;
            for (var floor = 0; floor < b.Floors; floor++)
            {
                var y = 1.6f + 3f * floor;
                for (var column = 0; column < columns; column++)
                {
                    if (random.NextDouble() > k_LitShare)
                    {
                        continue;
                    }

                    var t = (column + 0.5f) / columns - 0.5f;
                    var position = facade + right * (t * b.Width * 0.8f);
                    position.y = y;
                    AddQuad(root, position, rotation, random, materials);
                }
            }
        }

        void AddQuad(Transform root, Vector3 position, Quaternion rotation, System.Random random, Material[] materials)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Window";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(root, false);
            quad.transform.SetPositionAndRotation(position, rotation);
            quad.transform.localScale = new Vector3(k_WindowWidth, k_WindowHeight, 1f);

            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = materials[random.Next(materials.Length)];
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            m_Windows.Add((renderer, 0.05f + 0.75f * (float)random.NextDouble()));
        }

        static bool TryGetBounds(Transform house, out Bounds bounds)
        {
            bounds = default;
            var found = false;
            foreach (var renderer in house.GetComponentsInChildren<Renderer>())
            {
                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return found;
        }

        void Update()
        {
            if (Time.unscaledTime >= m_NextUpdate)
            {
                m_NextUpdate = Time.unscaledTime + k_UpdateSeconds;
                Refresh();
            }

            if (m_Night > 0f)
            {
                Flicker(Time.time);
            }
        }

        /// <summary>
        /// Oil lamps and old bulbs: each window colour breathes a little on its own noise curve, so the town looks
        /// lived in rather than switched on. The windows share a few materials, so this is a handful of colour sets.
        /// </summary>
        void Flicker(float time)
        {
            for (var i = 0; i < m_Materials.Length; i++)
            {
                var noise = Mathf.PerlinNoise(time * k_FlickerSpeed, i * 7.3f);
                m_Materials[i].color = k_Warm[i] * (1f - k_FlickerDepth * noise);
            }
        }

        void Refresh()
        {
            var night = ScreenGrade.CurrentLook().Night;
            m_Night = night;
            foreach (var (renderer, threshold) in m_Windows)
            {
                var lit = night > threshold;
                if (renderer != null && renderer.enabled != lit)
                {
                    renderer.enabled = lit;
                }
            }
        }
    }
}
