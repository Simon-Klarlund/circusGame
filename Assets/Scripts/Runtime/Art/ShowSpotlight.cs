using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// The ring's spotlight (GFX-8): while a show is on (entrance, act and finale) a warm spot light hangs under the tent's
    /// centre crown and shines down on the ring, with a soft beam of dusty light so you can see it from the stands. It fades
    /// in and out over a second. It only reads <see cref="ShowDirector.Phase"/>, which is already synced, so it is local
    /// decoration on every machine.
    /// </summary>
    public sealed class ShowSpotlight : MonoBehaviour
    {
        const float k_Height = 9.3f;
        const float k_FloorRadius = 2.6f;
        const float k_TopRadius = 0.25f;
        const float k_FadeSeconds = 1f;
        const float k_Intensity = 60f;
        const int k_Segments = 24;

        static readonly Color k_Light = new Color(1f, 0.9f, 0.72f);
        static readonly Color k_Beam = new Color(1f, 0.88f, 0.65f, 0.07f);

        Light m_Light;
        Material m_BeamMaterial;
        Renderer m_Beam;
        float m_Level;

        public void Initialize()
        {
            var top = ShowArena.RingCenter + Vector3.up * k_Height;

            var lightObject = new GameObject("Ring spotlight");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.SetPositionAndRotation(top, Quaternion.Euler(90f, 0f, 0f));
            m_Light = lightObject.AddComponent<Light>();
            m_Light.type = LightType.Spot;
            m_Light.color = k_Light;
            m_Light.range = k_Height + 4f;
            m_Light.spotAngle = 2f * Mathf.Atan(k_FloorRadius / k_Height) * Mathf.Rad2Deg + 6f;
            m_Light.innerSpotAngle = m_Light.spotAngle * 0.6f;
            m_Light.shadows = LightShadows.Soft;
            m_Light.enabled = false;

            var baseMaterial = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            if (baseMaterial != null)
            {
                m_BeamMaterial = new Material(baseMaterial) { name = "Spotlight beam", color = k_Beam };
                var beam = new GameObject("Spotlight beam");
                beam.transform.SetParent(transform, false);
                beam.transform.position = ShowArena.RingCenter;
                beam.AddComponent<MeshFilter>().sharedMesh = BuildCone();
                m_Beam = beam.AddComponent<MeshRenderer>();
                m_Beam.sharedMaterial = m_BeamMaterial;
                m_Beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_Beam.receiveShadows = false;
                m_Beam.enabled = false;
            }
        }

        /// <summary>An open cone from the floor circle up to a small circle at the lamp, in the beam object's space.</summary>
        static Mesh BuildCone()
        {
            var vertices = new Vector3[(k_Segments + 1) * 2];
            var triangles = new int[k_Segments * 6];
            for (var i = 0; i <= k_Segments; i++)
            {
                var angle = i * Mathf.PI * 2f / k_Segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i * 2] = direction * k_FloorRadius + Vector3.up * 0.02f;
                vertices[i * 2 + 1] = direction * k_TopRadius + Vector3.up * k_Height;
                if (i == k_Segments)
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

            var mesh = new Mesh { name = "Spotlight cone", vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }

        void OnDisable()
        {
            ScreenGrade.ShowDim = 0f;
        }

        void Update()
        {
            var director = ShowDirector.Instance;
            var phase = director != null ? director.Phase : ShowPhase.Lobby;
            var target = phase == ShowPhase.Entre || phase == ShowPhase.Act || phase == ShowPhase.Finale ? 1f : 0f;
            if (Mathf.Approximately(m_Level, target))
            {
                return;
            }

            m_Level = Mathf.MoveTowards(m_Level, target, Time.deltaTime / k_FadeSeconds);
            ScreenGrade.ShowDim = m_Level;
            var on = m_Level > 0.001f;
            m_Light.enabled = on;
            m_Light.intensity = k_Intensity * m_Level;
            if (m_Beam != null)
            {
                m_Beam.enabled = on;
                var colour = k_Beam;
                colour.a *= m_Level;
                m_BeamMaterial.color = colour;
            }
        }
    }
}
