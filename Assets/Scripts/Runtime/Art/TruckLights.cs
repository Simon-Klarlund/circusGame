using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// Headlights and tail lights for the truck (GFX-6). At dusk they switch on: two warm spot lights throw a beam ahead
    /// of the cab, and small glowing lenses at the front and red ones at the back make the truck readable across the yard
    /// in the dark. Local decoration on every machine; it reads only the time of day, so it needs no sync.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckLights : MonoBehaviour
    {
        const float k_OnAtNight = 0.15f;
        const float k_UpdateSeconds = 0.5f;
        const float k_FrontZ = TruckSkin.FrontZ + 0.03f;
        const float k_RearZ = -4.02f;

        static readonly Color k_Beam = new Color(1f, 0.88f, 0.66f);
        static readonly Color k_Lens = new Color(1f, 0.9f, 0.7f) * 2.4f;
        static readonly Color k_Tail = new Color(1f, 0.12f, 0.08f) * 1.8f;
        static readonly Color k_BeamHaze = new Color(1f, 0.9f, 0.7f, 0.045f);

        const int k_ConeSegments = 14;
        const float k_ConeLength = 11f;
        const float k_ConeEndRadius = 2.6f;

        Light[] m_Beams;
        Renderer[] m_Lenses;
        float m_NextUpdate;
        bool? m_On;

        void Start()
        {
            var body = transform.Find("Body");
            var baseMaterial = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            if (body == null || baseMaterial == null)
            {
                enabled = false;
                return;
            }

            var lens = new Material(baseMaterial) { name = "Headlight lens", color = k_Lens };
            var tail = new Material(baseMaterial) { name = "Tail light lens", color = k_Tail };
            m_Beams = new Light[2];
            m_Lenses = new Renderer[6];
            // Transparent like the ring spotlight's beam: a copy of the opaque grey-box material drew a solid grey cone at night.
            var hazeBase = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            var haze = hazeBase != null ? new Material(hazeBase) { name = "Headlight haze", color = k_BeamHaze } : null;
            var cone = BuildCone();
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1f : 1f;
                m_Lenses[i] = Lens(body, "Headlight", new Vector3(side * 0.85f, 0.85f, k_FrontZ), 0f, 0.28f, lens);
                m_Lenses[i + 2] = Lens(body, "Tail light", new Vector3(side * 1.0f, 0.75f, k_RearZ), 180f, 0.16f, tail);

                var beam = new GameObject("Headlight beam");
                beam.transform.SetParent(body, false);
                beam.transform.localPosition = new Vector3(side * 0.85f, 0.9f, k_FrontZ + 0.1f);
                beam.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                var light = beam.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = k_Beam;
                light.range = 22f;
                light.spotAngle = 55f;
                light.innerSpotAngle = 25f;
                light.intensity = 6f;
                light.shadows = LightShadows.None;
                m_Beams[i] = light;

                // A faint visible cone in the dusty night air, like the ring spotlight's beam.
                if (haze == null)
                {
                    continue;
                }

                var hazeCone = new GameObject("Headlight haze");
                hazeCone.transform.SetParent(beam.transform, false);
                hazeCone.AddComponent<MeshFilter>().sharedMesh = cone;
                var hazeRenderer = hazeCone.AddComponent<MeshRenderer>();
                hazeRenderer.sharedMaterial = haze;
                hazeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                hazeRenderer.receiveShadows = false;
                m_Lenses[i + 4] = hazeRenderer;
            }

            Refresh();
        }

        /// <summary>An open cone from a small circle at the lamp out along +Z, in the beam object's space.</summary>
        static Mesh BuildCone()
        {
            var vertices = new Vector3[(k_ConeSegments + 1) * 2];
            var triangles = new int[k_ConeSegments * 6];
            for (var i = 0; i <= k_ConeSegments; i++)
            {
                var angle = i * Mathf.PI * 2f / k_ConeSegments;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                vertices[i * 2] = direction * 0.12f;
                vertices[i * 2 + 1] = direction * k_ConeEndRadius + Vector3.forward * k_ConeLength;
                if (i == k_ConeSegments)
                {
                    continue;
                }

                var t = i * 6;
                triangles[t] = i * 2;
                triangles[t + 1] = i * 2 + 1;
                triangles[t + 2] = i * 2 + 2;
                triangles[t + 3] = i * 2 + 1;
                triangles[t + 4] = i * 2 + 3;
                triangles[t + 5] = i * 2 + 2;
            }

            var mesh = new Mesh { name = "Headlight cone", vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        static Renderer Lens(Transform parent, string name, Vector3 position, float yaw, float size, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = position;
            // A quad faces -Z, so turn it to face outwards along the truck's own axis.
            quad.transform.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
            quad.transform.localScale = new Vector3(size, size, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        void Update()
        {
            if (Time.unscaledTime >= m_NextUpdate)
            {
                m_NextUpdate = Time.unscaledTime + k_UpdateSeconds;
                Refresh();
            }
        }

        void Refresh()
        {
            // Only while someone drives: a truck parked by the tent lit the lot with two hard white pools all night (night photo tour).
            var truck = GetComponent<CircusGame.Vehicles.TruckController>();
            var on = ScreenGrade.CurrentLook().Night > k_OnAtNight && (truck == null || truck.HasDriver);
            if (m_On == on)
            {
                return;
            }

            m_On = on;
            foreach (var beam in m_Beams)
            {
                beam.enabled = on;
            }

            foreach (var lens in m_Lenses)
            {
                if (lens != null)
                {
                    lens.enabled = on;
                }
            }
        }
    }
}
