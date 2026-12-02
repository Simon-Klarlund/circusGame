using CircusGame.Night;
using CircusGame.Player;
using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Character
{
    // Legs, shoes and sleeved arms (GFX-23, Peter: "grafik på mennesker"). Until now a character was a torso, a belly,
    // two floating hands and a head. Split out of CharacterRig.cs like the extras; looks only, nothing is networked.
    sealed partial class CharacterRig
    {
        const float k_HipHeight = 0.74f;
        const float k_ShoulderHeight = 1.27f;
        const float k_StrideRadians = 0.6f;
        const float k_ArmSwing = 0.16f;
        const float k_StridePerMetre = 2.4f;

        static readonly Color k_Pants = new Color(0.22f, 0.21f, 0.27f);
        static readonly Color k_Shoe = new Color(0.20f, 0.13f, 0.09f);

        readonly Transform[] m_LegPivots = new Transform[2];
        readonly Transform[] m_Arms = new Transform[2];
        Material m_Pants;
        Material m_Shoe;
        Vector3 m_LastOwnerPosition;
        float m_Phase;
        float m_Speed;
        float m_Swing;
        bool m_HasLastPosition;

        void BuildLimbs(Transform root)
        {
            m_Pants = CreateMaterial("Pants", k_Pants);
            m_Shoe = CreateMaterial("Shoes", k_Shoe);
            for (var side = 0; side < 2; side++)
            {
                var pivot = new GameObject(side == 0 ? "Leg L" : "Leg R").transform;
                pivot.SetParent(root, false);
                m_LegPivots[side] = pivot;
                Part(PrimitiveType.Capsule, "Leg", pivot, m_Pants);
                Part(PrimitiveType.Sphere, "Shoe", pivot, m_Shoe);
                m_Arms[side] = Part(PrimitiveType.Capsule, side == 0 ? "Arm L" : "Arm R", root, m_Shirt);
            }
        }

        void ApplyLimbs(CharacterLook look)
        {
            var width = look.BodyWidth;
            for (var side = 0; side < 2; side++)
            {
                var sign = side == 0 ? -1f : 1f;
                var pivot = m_LegPivots[side];
                pivot.localPosition = new Vector3(sign * 0.14f * width, k_HipHeight, 0f);

                // Unity's capsule is 2 m tall, so half the length is the Y scale.
                var leg = pivot.GetChild(0);
                leg.localPosition = new Vector3(0f, -k_HipHeight * 0.5f, 0f);
                leg.localScale = new Vector3(0.2f * Mathf.Sqrt(width), k_HipHeight * 0.5f, 0.2f * Mathf.Sqrt(width));
                var shoe = pivot.GetChild(1);
                shoe.localPosition = new Vector3(0f, -k_HipHeight + 0.04f, 0.05f);
                shoe.localScale = new Vector3(0.17f, 0.1f, 0.3f);
            }
        }

        /// <summary>Walks the legs and swings the hands from how fast the owner moves. Call before the hands are shaken.</summary>
        void TickLimbs(float deltaTime)
        {
            var position = m_Owner.position;
            if (m_HasLastPosition && deltaTime > 0f)
            {
                var flat = position - m_LastOwnerPosition;
                flat.y = 0f;
                var speed = flat.magnitude / deltaTime;

                // A teleport (truck, jail, arrival) is not a sprint.
                m_Speed = speed > 15f ? 0f : Mathf.Lerp(m_Speed, speed, 1f - Mathf.Exp(-12f * deltaTime));
            }

            m_LastOwnerPosition = position;
            m_HasLastPosition = true;

            m_Phase += m_Speed * deltaTime * k_StridePerMetre;
            m_Swing = Mathf.Clamp01(m_Speed / 2.5f);

            // Sprinting (6.5 m/s against a 4 m/s walk) takes longer steps and swings the arms wider.
            m_Run = Mathf.Clamp01((m_Speed - 4.2f) / 2f);
            var angle = Mathf.Sin(m_Phase) * k_StrideRadians * (1f + 0.5f * m_Run) * m_Swing * Mathf.Rad2Deg;
            m_LegPivots[0].localRotation = Quaternion.Euler(angle, 0f, 0f);
            m_LegPivots[1].localRotation = Quaternion.Euler(-angle, 0f, 0f);

            var hand = Mathf.Sin(m_Phase) * k_ArmSwing * (1f + 0.7f * m_Run) * m_Swing;
            var left = m_HandLeftHome + new Vector3(0f, 0f, hand);
            var right = m_HandRightHome + new Vector3(0f, 0f, -hand);
            PoseHands(deltaTime, ref left, ref right);
            m_HandLeft.localPosition = left;
            m_HandRight.localPosition = right;
        }

        /// <summary>
        /// What other players do with their hands (GFX-28): carry an item in front of the chest, lift a cigarette to the
        /// mouth while inhaling and hold the wheel when seated. Each pose fades in and out so it never snaps.
        /// </summary>
        void PoseHands(float deltaTime, ref Vector3 left, ref Vector3 right)
        {
            if (m_OwnerPlayer == null)
            {
                m_OwnerPlayer = m_Owner.GetComponentInParent<FirstPersonPlayer>();
            }

            var player = m_OwnerPlayer;
            if (player == null)
            {
                return;
            }

            var network = BackRoomNetwork.Current;
            var carrying = network != null && network.Factory != null && !network.Factory.GetHeld(player.OwnerClientId).IsEmpty;
            var participant = ShowParticipant.ForClient(player.OwnerClientId);
            var smoking = participant != null && participant.InhaleProgress > 0f;
            var blend = 1f - Mathf.Exp(-10f * deltaTime);
            m_CarryPose = Mathf.Lerp(m_CarryPose, carrying ? 1f : 0f, blend);
            m_SmokePose = Mathf.Lerp(m_SmokePose, smoking ? 1f : 0f, blend);
            m_WheelPose = Mathf.Lerp(m_WheelPose, player.IsSeated ? 1f : 0f, blend);

            left = Vector3.Lerp(left, new Vector3(-0.15f, 1.0f, 0.45f), m_CarryPose);
            right = Vector3.Lerp(right, new Vector3(0.15f, 1.0f, 0.45f), m_CarryPose);
            right = Vector3.Lerp(right, new Vector3(0.05f, 1.62f, 0.22f), m_SmokePose);
            left = Vector3.Lerp(left, new Vector3(-0.2f, 1.1f, 0.4f), m_WheelPose);
            right = Vector3.Lerp(right, new Vector3(0.2f, 1.1f, 0.4f), m_WheelPose);
        }

        /// <summary>Stretches each sleeve from its shoulder to its hand, after the hands have moved this frame.</summary>
        void UpdateArms()
        {
            var width = m_Look.BodyWidth;
            for (var side = 0; side < 2; side++)
            {
                var sign = side == 0 ? -1f : 1f;
                var shoulder = new Vector3(sign * 0.27f * width, k_ShoulderHeight, 0f);
                var hand = side == 0 ? m_HandLeft.localPosition : m_HandRight.localPosition;
                var along = hand - shoulder;
                var arm = m_Arms[side];
                arm.localPosition = (shoulder + hand) * 0.5f;
                arm.localRotation = Quaternion.FromToRotation(Vector3.up, along);
                arm.localScale = new Vector3(0.11f, along.magnitude * 0.5f + 0.04f, 0.11f);
            }
        }
    }
}
