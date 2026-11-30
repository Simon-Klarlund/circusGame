using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>A grey-box smoke ring: a circle of small puffs that grows, drifts forward and fades away.</summary>
    public sealed class SmokeRingEffect : MonoBehaviour
    {
        const int k_Puffs = 14;
        const float k_Lifetime = 3f;

        Transform[] m_Puffs;
        Vector3 m_Direction;
        float m_Age;

        public static void Spawn(Material material, Vector3 origin, Vector3 direction)
        {
            var go = new GameObject("Smoke ring");
            go.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            var effect = go.AddComponent<SmokeRingEffect>();
            effect.m_Direction = direction.normalized;
            effect.m_Puffs = new Transform[k_Puffs];
            for (var i = 0; i < k_Puffs; i++)
            {
                effect.m_Puffs[i] = GreyboxShapes.Part(PrimitiveType.Sphere, "Puff", go.transform, Vector3.zero, Vector3.one * 0.08f, material).transform;
            }
        }

        void Update()
        {
            m_Age += Time.deltaTime;
            if (m_Age > k_Lifetime)
            {
                Destroy(gameObject);
                return;
            }

            var t = m_Age / k_Lifetime;
            transform.position += m_Direction * (2.2f * (1f - t) * Time.deltaTime) + Vector3.up * (0.15f * Time.deltaTime);
            var radius = Mathf.Lerp(0.12f, 0.7f, Mathf.Sqrt(t));
            var size = Mathf.Lerp(0.1f, 0.02f, t);
            for (var i = 0; i < m_Puffs.Length; i++)
            {
                var angle = i * Mathf.PI * 2f / m_Puffs.Length + m_Age * 0.6f;
                m_Puffs[i].localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                m_Puffs[i].localScale = Vector3.one * size;
            }
        }
    }
}
