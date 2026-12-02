using UnityEngine;

namespace CircusGame.Character
{
    // A body that lives (GFX-30, GFX-31): a neck, shoulder caps, breathing and a head that bobs and leans with the stride.
    // The face (eyes, lids, brows, mouth, expressions) is in CharacterRig.Face.cs. Split out of CharacterRig.cs like the limbs;
    // looks only, nothing is networked.
    sealed partial class CharacterRig
    {
        const float k_BreathSeconds = 3.4f;

        Transform m_Neck;
        readonly Transform[] m_Shoulders = new Transform[2];
        float m_Run;

        void BuildLife(Transform root)
        {
            m_Neck = Part(PrimitiveType.Cube, "Neck", root, m_Skin);
            for (var side = 0; side < 2; side++)
            {
                m_Shoulders[side] = MeshPart(CharacterMeshCache.DotSphere, side == 0 ? "Shoulder L" : "Shoulder R", root, m_Shirt);
            }

            BuildEyelids();
        }

        void ApplyLife(CharacterLook look, float head, float eye, float eyeX, float eyeY)
        {
            var d = BodyBuilds.Dims(m_Build);
            var width = m_BodyScale;
            m_Neck.localPosition = new Vector3(0f, 1.40f, 0f);
            m_Neck.localScale = new Vector3(width, 1f, width);
            for (var side = 0; side < 2; side++)
            {
                var sign = side == 0 ? -1f : 1f;
                m_Shoulders[side].localPosition = new Vector3(sign * d.ShoulderX * width, BodyMeshes.ShoulderHeight, 0f);
                m_Shoulders[side].localScale = Vector3.one * (d.UpperArmR * 2.6f * width);
            }
        }

        /// <summary>Breathes and bobs the head with the stride. Call after <see cref="TickLimbs"/>, which sets the phase.</summary>
        void TickLife(float time)
        {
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
