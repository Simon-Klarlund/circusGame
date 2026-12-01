using CircusGame.Settings;
using CircusGame.UI;
using UnityEngine;

namespace CircusGame.Art
{
    /// <summary>
    /// A few crows circling high over the yard by day (GFX-14), so the sky over Braila has some life in it. Each crow is
    /// two dark wing quads that flap and glide while it loops a wide, slowly wandering circle; they fly off (hide) at
    /// night and on the Lav preset. Every machine runs the same deterministic paths, so nothing is networked.
    /// </summary>
    public sealed class CrowFlock : MonoBehaviour
    {
        const int k_Count = 7;
        const int k_Seed = 1877;
        const float k_UpdateSeconds = 0.5f;
        const float k_HideAtNight = 0.4f;

        static readonly Color k_Feathers = new Color(0.08f, 0.07f, 0.07f, 1f);

        struct Crow
        {
            public Transform Body;
            public Transform LeftWing;
            public Transform RightWing;
            public float Radius;
            public float Height;
            public float Speed;
            public float Phase;
            public float FlapRate;
            public Vector2 Centre;
        }

        Crow[] m_Crows;
        float m_NextUpdate;
        bool? m_Visible;

        void Start()
        {
            var baseMaterial = ParticleFx.MaterialFor(Texture2D.whiteTexture);
            if (baseMaterial == null)
            {
                enabled = false;
                return;
            }

            var material = new Material(baseMaterial) { name = "Crow", color = k_Feathers };
            var random = new System.Random(k_Seed);
            m_Crows = new Crow[k_Count];
            for (var i = 0; i < k_Count; i++)
            {
                var body = new GameObject("Crow");
                body.transform.SetParent(transform, false);
                m_Crows[i] = new Crow
                {
                    Body = body.transform,
                    LeftWing = Wing(body.transform, -1f, material),
                    RightWing = Wing(body.transform, 1f, material),
                    Radius = 18f + (float)random.NextDouble() * 22f,
                    Height = 22f + (float)random.NextDouble() * 14f,
                    Speed = (6f + (float)random.NextDouble() * 3f) * (random.Next(2) == 0 ? 1f : -1f),
                    Phase = (float)random.NextDouble() * Mathf.PI * 2f,
                    FlapRate = 5f + (float)random.NextDouble() * 2f,
                    Centre = new Vector2((float)random.NextDouble() * 16f - 8f, (float)random.NextDouble() * 16f - 8f),
                };
            }

            Refresh();
        }

        static Transform Wing(Transform body, float side, Material material)
        {
            var wing = GameObject.CreatePrimitive(PrimitiveType.Quad);
            wing.name = side < 0f ? "Left wing" : "Right wing";
            Object.Destroy(wing.GetComponent<Collider>());

            // A pivot at the body, so the wing flaps from the shoulder.
            var pivot = new GameObject(wing.name + " pivot").transform;
            pivot.SetParent(body, false);
            wing.transform.SetParent(pivot, false);
            wing.transform.localPosition = new Vector3(side * 0.35f, 0f, 0f);
            wing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            wing.transform.localScale = new Vector3(0.7f, 0.28f, 1f);

            var renderer = wing.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return pivot;
        }

        void Update()
        {
            if (m_Crows == null)
            {
                return;
            }

            if (Time.unscaledTime >= m_NextUpdate)
            {
                m_NextUpdate = Time.unscaledTime + k_UpdateSeconds;
                Refresh();
            }

            if (m_Visible != true)
            {
                return;
            }

            var time = Time.time;
            for (var i = 0; i < m_Crows.Length; i++)
            {
                var crow = m_Crows[i];
                var angle = crow.Phase + time * crow.Speed / crow.Radius;

                // The circle wanders a little, so the loops don't look drawn with a compass.
                var radius = crow.Radius + Mathf.Sin(time * 0.13f + crow.Phase) * 4f;
                var position = new Vector3(
                    crow.Centre.x + Mathf.Cos(angle) * radius,
                    crow.Height + Mathf.Sin(time * 0.4f + crow.Phase) * 1.5f,
                    crow.Centre.y + Mathf.Sin(angle) * radius);
                var tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * Mathf.Sign(crow.Speed);
                crow.Body.SetPositionAndRotation(position, Quaternion.LookRotation(tangent) * Quaternion.Euler(0f, 0f, -12f * Mathf.Sign(crow.Speed)));

                // Flap for a few seconds, then glide with the wings held up a little.
                var flapping = Mathf.Sin(time * 0.5f + crow.Phase * 3f) > -0.2f;
                var wingAngle = flapping ? Mathf.Sin(time * crow.FlapRate + crow.Phase) * 35f : 8f;
                crow.LeftWing.localRotation = Quaternion.Euler(0f, 0f, -wingAngle);
                crow.RightWing.localRotation = Quaternion.Euler(0f, 0f, wingAngle);
            }
        }

        void Refresh()
        {
            var visible = GraphicsOptions.Quality != GraphicsQuality.Low && ScreenGrade.CurrentLook().Night < k_HideAtNight;
            if (m_Visible == visible)
            {
                return;
            }

            m_Visible = visible;
            foreach (var crow in m_Crows)
            {
                crow.Body.gameObject.SetActive(visible);
            }
        }
    }
}
