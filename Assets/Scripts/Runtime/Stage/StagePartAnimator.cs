using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>Local, cosmetic animation for parts that move: the swing swings and the smoke vent puffs.</summary>
    [DisallowMultipleComponent]
    public sealed class StagePartAnimator : MonoBehaviour
    {
        const float k_SwingDegrees = 22f;
        const float k_PuffSeconds = 2.2f;
        const float k_PuffRise = 2.5f;

        Transform m_SwingPivot;
        float m_SwingPeriod = 2f;
        Transform[] m_Puffs;
        float m_PuffBaseY;
        float m_Phase;

        public void SetupSwing(Transform pivot, float lengthMeters)
        {
            m_SwingPivot = pivot;
            // A pendulum's period; the phase is random so neighbouring swings don't move in lockstep.
            m_SwingPeriod = 2f * Mathf.PI * Mathf.Sqrt(Mathf.Max(0.5f, lengthMeters) / 9.81f);
            m_Phase = Random.value * 10f;
        }

        public void SetupVent(Transform[] puffs, float baseY)
        {
            m_Puffs = puffs;
            m_PuffBaseY = baseY;
            m_Phase = Random.value * 10f;
        }

        void Update()
        {
            var t = Time.time + m_Phase;
            if (m_SwingPivot != null)
            {
                var angle = k_SwingDegrees * Mathf.Sin(t * 2f * Mathf.PI / m_SwingPeriod);
                m_SwingPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
            }

            if (m_Puffs != null)
            {
                for (var i = 0; i < m_Puffs.Length; i++)
                {
                    var p = Mathf.Repeat(t / k_PuffSeconds + (float)i / m_Puffs.Length, 1f);
                    var puff = m_Puffs[i];
                    puff.localPosition = new Vector3(0f, m_PuffBaseY + p * k_PuffRise, 0f);
                    puff.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.1f, p) * (p > 0.9f ? (1f - p) * 10f : 1f);
                }
            }
        }
    }
}
