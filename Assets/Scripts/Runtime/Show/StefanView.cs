using CircusGame.Character;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Stefan Lazar on stage: the same character rig and look as in the back room (<see cref="CrewLooks"/>, #443) with her arms posed
    /// from the show's pose, plus the long beard that she lowers as a rope. Drawn on every machine from the pose and position
    /// <see cref="ShowDirector"/> replicates.
    /// </summary>
    public sealed class StefanView : MonoBehaviour
    {
        Transform m_Root;
        Transform m_Body;
        CharacterAvatar m_Avatar;
        float m_ArmLeft = 10f;
        float m_ArmRight = -10f;
        Transform m_Beard;
        TextMesh m_Label;
        Vector3 m_ShownPosition;
        float m_ShownYaw;
        bool m_Placed;
        float m_BeardLength = 0.35f;
        float m_HopStartedAt = -10f;

        /// <summary>Stefan's drawn root, feet at its origin (inactive while hidden). The show replay records its pose (#20).</summary>
        public Transform Root => m_Root;

        const float k_HopSeconds = 0.8f;
        const float k_HopHeight = 1.1f;
        const float k_HalfHeight = 0.9f;

        void OnEnable() => ShowDirector.StefanHopped += OnStefanHopped;

        void OnDisable() => ShowDirector.StefanHopped -= OnStefanHopped;

        // Stefan jumps through a smoke ring someone blew at her (#43, CT-5).
        void OnStefanHopped() => m_HopStartedAt = Time.time;

        public void Initialize(Material baseMaterial)
        {
            var look = CrewLooks.For(CircusGame.Night.CrewId.Stefan);
            var beard = GreyboxShapes.Tinted(baseMaterial, CharacterPalette.HairColor(look.HairColor), "Stefan beard");

            m_Root = new GameObject("Stefan Lazar").transform;
            m_Root.SetParent(transform, false);
            m_Body = new GameObject("Body").transform;
            m_Body.SetParent(m_Root, false);

            m_Avatar = NpcFigure.Spawn(m_Body, "Stefan", look);

            // The long beard hangs from the chin of the one on her face and stretches to a rope.
            var beardPivot = new GameObject("Beard pivot").transform;
            beardPivot.SetParent(m_Body, false);
            beardPivot.localPosition = new Vector3(0f, 1.46f, 0.1f);
            GreyboxShapes.Part(PrimitiveType.Cube, "Beard", beardPivot, new Vector3(0f, -0.5f, 0f), new Vector3(0.2f, 1f, 0.08f), beard);
            m_Beard = beardPivot;

            m_Label = ShowArena.Label(m_Root.gameObject, "STEFAN LAZAR", new Vector3(0f, 2.15f, 0f), 0.05f, Quaternion.identity);
            m_Label.color = new Color(0.95f, 0.85f, 0.6f);

            m_Root.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            var director = ShowDirector.Instance;
            if (m_Root == null)
            {
                return;
            }

            if (director == null || director.StefanPose == StefanPose.Hidden || director.Phase == ShowPhase.Lobby)
            {
                m_Root.gameObject.SetActive(false);
                m_Placed = false;
                return;
            }

            m_Root.gameObject.SetActive(true);
            var target = director.StefanPosition;
            var yaw = director.StefanYaw;
            if (!m_Placed || Vector3.Distance(m_ShownPosition, target) > 4f)
            {
                m_ShownPosition = target;
                m_ShownYaw = yaw;
                m_Placed = true;
            }

            m_ShownPosition = Vector3.Lerp(m_ShownPosition, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
            m_ShownYaw = Mathf.LerpAngle(m_ShownYaw, yaw, 1f - Mathf.Exp(-8f * Time.deltaTime));
            var hop = Mathf.Clamp01((Time.time - m_HopStartedAt) / k_HopSeconds);
            var hopHeight = hop > 0f && hop < 1f ? 4f * k_HopHeight * hop * (1f - hop) : 0f;
            // SP-7: on a card of her own she acts it out (the ladder climb, the twirl, the tug).
            var acting = ShowPlanNetwork.TryGetMotion(CircusGame.Night.CrewId.Stefan, out var motion, out var pose);
            var facing = Quaternion.Euler(0f, m_ShownYaw, 0f);
            m_Root.SetPositionAndRotation(m_ShownPosition + Vector3.up * hopHeight + facing * new Vector3(pose.Right, pose.Up, pose.Forward),
                facing * Quaternion.Euler(0f, pose.Yaw, 0f));

            // Labels face the local camera.
            var camera = Camera.main;
            if (camera != null)
            {
                m_Label.transform.rotation = Quaternion.LookRotation(m_Label.transform.position - camera.transform.position);
            }

            Animate(director.StefanPose, Time.time, acting ? pose : (MotionPose?)null);
            if (acting)
            {
                ActProps.Draw(CircusGame.Night.CrewId.Stefan, motion, pose, m_ShownPosition, m_ShownYaw, m_Root.position + Vector3.up * k_HalfHeight,
                    m_Body.rotation, k_HalfHeight);
            }
        }

        void Animate(StefanPose pose, float time, MotionPose? motion)
        {
            var bodyTilt = 0f;
            var bodyShake = 0f;
            var armLeft = 10f;
            var armRight = -10f;
            var beardTarget = 0.35f;

            switch (pose)
            {
                case StefanPose.Walk:
                    armLeft = Mathf.Sin(time * 8f) * 30f;
                    armRight = -armLeft;
                    break;
                case StefanPose.Climb:
                    armLeft = 150f + Mathf.Sin(time * 6f) * 25f;
                    armRight = 150f - Mathf.Sin(time * 6f) * 25f;
                    break;
                case StefanPose.OnTop:
                    armLeft = 160f;
                    armRight = 40f + Mathf.Sin(time * 2f) * 20f;
                    break;
                case StefanPose.BeardDown:
                    armLeft = 60f;
                    armRight = 60f;
                    beardTarget = m_Root.position.y + 1.2f;
                    break;
                case StefanPose.ArmsUp:
                    armLeft = 170f;
                    armRight = 170f;
                    break;
                case StefanPose.Bow:
                    bodyTilt = 30f;
                    armLeft = -30f;
                    armRight = -30f;
                    break;
                case StefanPose.HoldLadder:
                    // Both hands forward on the rail, leaning in a little; she shakes with the effort.
                    bodyTilt = 12f;
                    bodyShake = Mathf.Sin(time * 9f) * 1.5f;
                    armLeft = 75f;
                    armRight = 75f;
                    break;
                case StefanPose.Grumpy:
                    bodyShake = Mathf.Sin(time * 20f) * 4f;
                    armLeft = 35f;
                    armRight = 35f;
                    break;
            }

            var roll = 0f;
            if (motion.HasValue)
            {
                bodyTilt = motion.Value.Pitch;
                roll = motion.Value.Roll;
                armLeft = motion.Value.ArmLeft;
                armRight = motion.Value.ArmRight;
            }

            m_Body.localRotation = Quaternion.Euler(bodyTilt, bodyShake, roll);
            // #477: the tilt pivots at the feet, so the boots (about 0.25 m long) would dip under the floor in a deep bow.
            m_Body.localPosition = Vector3.up * (0.25f * Mathf.Sin(bodyTilt * Mathf.Deg2Rad));
            // Positive angles raise the arms forwards and up; the rig bends the elbows.
            var blend = 10f * Time.deltaTime;
            m_ArmLeft = Mathf.Lerp(m_ArmLeft, armLeft, blend);
            m_ArmRight = Mathf.Lerp(m_ArmRight, armRight, blend);
            m_Avatar.SetArms(m_ArmLeft, m_ArmRight);

            m_BeardLength = Mathf.MoveTowards(m_BeardLength, beardTarget, 4f * Time.deltaTime);
            m_Beard.localScale = new Vector3(1f, m_BeardLength, 1f);
        }
    }
}
