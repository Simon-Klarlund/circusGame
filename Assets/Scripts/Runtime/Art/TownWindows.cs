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
        const float k_NeoLitShare = 0.5f; // the old centre has far more panes per front
        const float k_LampPoolSize = 8f;
        const float k_LampPoolHeight = 0.15f;
        const float k_WindowWidth = 0.9f;
        const float k_WindowHeight = 1.2f;

        static readonly Color[] k_Warm =
        {
            // Deep orange and only a little over 1: brighter ones bleached to blue-white up close under the night grade (night photo tour).
            new Color(1f, 0.62f, 0.28f) * 1.25f,
            new Color(1f, 0.55f, 0.22f) * 1.15f,
            new Color(1f, 0.72f, 0.40f) * 1.2f,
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

            AddLamps(root, materials);
            Refresh();
        }

        // Cast-iron street lamps (#449): a warm glow at the lantern and a soft pool of light on the ground, both on from dusk to dawn.
        static readonly (Vector3 Local, float Size)[] k_Lanterns =
        {
            (new Vector3(0f, 4.4f, 0f), 0.6f),
            (new Vector3(-0.78f, 3.95f, 0f), 0.3f),
            (new Vector3(0.78f, 3.95f, 0f), 0.3f),
        };

        void AddLamps(Transform root, Material[] materials)
        {
            var glow = GlowTexture();
            var baseMaterial = ParticleFx.MaterialFor(glow);
            Material pool = null;
            if (baseMaterial != null)
            {
                pool = new Material(baseMaterial) { name = "Lamp pool", color = new Color(1f, 0.74f, 0.4f, 0.55f) };
            }

            foreach (var prop in BrailaHouses.PlacedProps)
            {
                if (prop.Kind != PortPropKind.Lamp)
                {
                    continue;
                }

                // One globe per lantern of PortMeshes.Lamp (the big one on top, two on the arms), a little bigger than the lantern box so the
                // glow shows through its sides; a single small sphere at the centre sat inside the box and the lamps stayed dark (night tour 12).
                var lamp = Matrix4x4.TRS(new Vector3(prop.X, 0f, prop.Z), Quaternion.Euler(0f, prop.Yaw, 0f), Vector3.one * prop.Scale);
                foreach (var (local, size) in k_Lanterns)
                {
                    var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    bulb.name = "Lamp glow";
                    Destroy(bulb.GetComponent<Collider>());
                    bulb.transform.SetParent(root, false);
                    bulb.transform.position = lamp.MultiplyPoint3x4(local);
                    bulb.transform.localScale = Vector3.one * (size * prop.Scale);
                    var bulbRenderer = bulb.GetComponent<MeshRenderer>();
                    bulbRenderer.sharedMaterial = materials[0];
                    bulbRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    bulbRenderer.receiveShadows = false;
                    m_Windows.Add((bulbRenderer, 0.05f));
                }

                if (pool == null)
                {
                    continue;
                }

                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Lamp pool";
                Destroy(quad.GetComponent<Collider>());
                quad.transform.SetParent(root, false);
                quad.transform.SetPositionAndRotation(new Vector3(prop.X, k_LampPoolHeight, prop.Z), Quaternion.Euler(90f, 0f, 0f));
                quad.transform.localScale = new Vector3(k_LampPoolSize, k_LampPoolSize, 1f);
                var poolRenderer = quad.GetComponent<MeshRenderer>();
                poolRenderer.sharedMaterial = pool;
                poolRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                poolRenderer.receiveShadows = false;
                m_Windows.Add((poolRenderer, 0.1f));
            }
        }

        /// <summary>A white disc that fades to nothing at the rim: the soft pool of a lamp.</summary>
        static Texture2D GlowTexture()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Lamp glow", wrapMode = TextureWrapMode.Clamp };
            var centre = new Vector2(size * 0.5f, size * 0.5f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centre) / (size * 0.5f);
                    var a = Mathf.Clamp01(1f - d);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }

            texture.Apply();
            return texture;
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
            if (b.Kind != BuildingKind.Neoclassical && !BuildingFacade.HasWindows(b.Kind))
            {
                return;
            }

            var (fx, fz) = b.Forward;
            var forward = new Vector3(fx, 0f, fz);
            var right = new Vector3(fz, 0f, -fx);
            var facade = new Vector3(b.X, 0f, b.Z) + forward * (b.Depth * 0.5f + 0.03f);
            var rotation = Quaternion.LookRotation(-forward, Vector3.up);
            // The same slots the house meshes frame (BuildingFacade), so a lit window never sits on a door.
            var share = b.Kind == BuildingKind.Neoclassical ? k_NeoLitShare : k_LitShare;
            foreach (var (x, y, width, height) in BuildingFacade.LitWindows(b))
            {
                if (random.NextDouble() > share)
                {
                    continue;
                }

                var position = facade + right * x;
                position.y = y;
                AddQuad(root, position, rotation, random, materials, width, height);
            }

            // The back windows too: parks and lanes look at the backs (#596).
            var back = new Vector3(b.X, 0f, b.Z) - forward * (b.Depth * 0.5f + 0.03f);
            var backRotation = Quaternion.LookRotation(forward, Vector3.up);
            foreach (var (x, y, width, height) in BuildingFacade.LitBackWindows(b))
            {
                if (random.NextDouble() > share)
                {
                    continue;
                }

                var position = back - right * x;
                position.y = y;
                AddQuad(root, position, backRotation, random, materials, width, height);
            }
        }

        void AddQuad(Transform root, Vector3 position, Quaternion rotation, System.Random random, Material[] materials, float width, float height)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Window";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(root, false);
            quad.transform.SetPositionAndRotation(position, rotation);
            quad.transform.localScale = new Vector3(width, height, 1f);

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
