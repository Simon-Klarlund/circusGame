using UnityEngine;

namespace CircusGame.Character
{
    // Softer faces and a body that lives (GFX-30, Peter: "gør spillerfigurerne flotte"): a neck, rounded jaw and cheeks so the
    // head stops being one bare ball, shoulder caps, blinking eyelids, breathing and a head that bobs and leans with the stride.
    // Split out of CharacterRig.cs like the limbs; looks only, nothing is networked.
    sealed partial class CharacterRig
    {
        const float k_BlinkDuration = 0.14f;
        const float k_BreathSeconds = 3.4f;

        Transform m_Neck;
        Transform m_Jaw;
        readonly Transform[] m_Cheeks = new Transform[2];
        readonly Transform[] m_Shoulders = new Transform[2];
        readonly Transform[] m_Lids = new Transform[2];
        float m_LidSize;
        float m_NextBlink = 2f;
        float m_BlinkStart = -10f;
        float m_Run;

        void BuildLife(Transform root)
        {
            m_Neck = Part(PrimitiveType.Cylinder, "Neck", root, m_Skin);
            m_Jaw = Part(PrimitiveType.Sphere, "Jaw", m_Head, m_Skin);
            for (var side = 0; side < 2; side++)
            {
                m_Cheeks[side] = Part(PrimitiveType.Sphere, side == 0 ? "Cheek L" : "Cheek R", m_Head, m_Skin);
                m_Shoulders[side] = Part(PrimitiveType.Sphere, side == 0 ? "Shoulder L" : "Shoulder R", root, m_Shirt);
                m_Lids[side] = Part(PrimitiveType.Sphere, side == 0 ? "Lid L" : "Lid R", m_Face, m_Skin);
                m_Lids[side].gameObject.SetActive(false);
            }
        }

        void ApplyLife(CharacterLook look, float head, float eye, float eyeX, float eyeY)
        {
            var width = look.BodyWidth;
            Place(m_Neck, new Vector3(0f, 1.48f, 0f), new Vector3(0.12f * Mathf.Sqrt(width), 0.08f, 0.12f * Mathf.Sqrt(width)));
            Place(m_Jaw, new Vector3(0f, -0.1f, 0.04f), new Vector3(0.19f * head, 0.12f, 0.17f));
            for (var side = 0; side < 2; side++)
            {
                var sign = side == 0 ? -1f : 1f;
                Place(m_Cheeks[side], new Vector3(sign * 0.085f * head, -0.035f, 0.095f), Vector3.one * 0.08f);
                Place(m_Shoulders[side], new Vector3(sign * 0.27f * width, k_ShoulderHeight, 0f), Vector3.one * 0.13f);
                m_Lids[side].localPosition = new Vector3(sign * eyeX, eyeY, 0.125f);
            }

            m_LidSize = 0.078f * eye;
        }

        /// <summary>Blinks, breathes and bobs the head with the stride. Call after <see cref="TickLimbs"/>, which sets the phase.</summary>
        void TickLife(float time)
        {
            if (time >= m_NextBlink)
            {
                m_BlinkStart = time;
                // Now and then a double blink, otherwise every 2 to 6 seconds.
                m_NextBlink = time + (Random.value < 0.15f ? 0.35f : Random.Range(2f, 6f));
            }

            var blink = Mathf.Clamp01((time - m_BlinkStart) / k_BlinkDuration);
            var closed = blink >= 1f ? 0f : 1f - Mathf.Abs(blink * 2f - 1f);
            for (var side = 0; side < 2; side++)
            {
                var lid = m_Lids[side];
                var show = closed > 0.02f;
                if (lid.gameObject.activeSelf != show)
                {
                    lid.gameObject.SetActive(show);
                }

                if (show)
                {
                    lid.localScale = new Vector3(m_LidSize, m_LidSize * closed, m_LidSize);
                }
            }

            // Breathing is strongest standing still; walking and running take over with a step bob.
            var idle = 1f - m_Swing;
            var breath = Mathf.Sin(time * Mathf.PI * 2f / k_BreathSeconds);
            var step = Mathf.Abs(Mathf.Sin(m_Phase)) * m_Swing;
            var bob = breath * 0.004f * idle + step * (0.014f + 0.012f * m_Run);
            m_Head.localPosition = new Vector3(0f, k_HeadHeight + bob, 0f);

            // Slow look-around when idle, a forward lean when running.
            var sway = Mathf.Sin(time * 0.37f) * 4f * idle;
            var nod = breath * 0.8f * idle + Mathf.Sin(m_Phase * 2f) * 1.5f * m_Swing;
            m_Head.localRotation = Quaternion.Euler(nod + 9f * m_Run, sway, 0f);
        }
    }
}
