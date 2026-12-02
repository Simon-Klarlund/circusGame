using CircusGame.Character;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Stefan Lazar in grey boxes: a capsule in a dress with a head, arms and a long beard that she lowers as a rope.
    /// Drawn on every machine from the pose and position <see cref="ShowDirector"/> replicates.
    /// </summary>
    public sealed class StefanView : MonoBehaviour
    {
        static readonly Color k_Dress = new Color(0.55f, 0.25f, 0.55f);
        static readonly Color k_Skin = new Color(0.90f, 0.75f, 0.62f);
        static readonly Color k_Beard = new Color(0.30f, 0.18f, 0.10f);

        Transform m_Root;
        Transform m_Body;
        Transform m_ArmLeft;
        Transform m_ArmRight;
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

        void OnEnable() => ShowDirector.StefanHopped += OnStefanHopped;

        void OnDisable() => ShowDirector.StefanHopped -= OnStefanHopped;

        // Stefan jumps through a smoke ring someone blew at her (#43, CT-5).
        void OnStefanHopped() => m_HopStartedAt = Time.time;

        public void Initialize(Material baseMaterial)
        {
            var dress = GreyboxShapes.Tinted(baseMaterial, k_Dress, "Stefan dress");
            var skin = GreyboxShapes.Tinted(baseMaterial, k_Skin, "Stefan skin");
            var beard = GreyboxShapes.Tinted(baseMaterial, k_Beard, "Stefan beard");

            m_Root = new GameObject("Stefan Lazar").transform;
            m_Root.SetParent(transform, false);
            m_Body = new GameObject("Body").transform;
            m_Body.SetParent(m_Root, false);

            GreyboxShapes.Part(PrimitiveType.Capsule, "Dress", m_Body, new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 0.85f, 0.75f), dress);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Head", m_Body, new Vector3(0f, 1.85f, 0f), new Vector3(0.42f, 0.45f, 0.42f), skin);

            // A face, red lips and a hair bun, so the bearded lady reads as a person and not a pink ball (GFX-17).
            NpcFace.Build(m_Body, new Vector3(0f, 1.86f, 0f), 0.215f, baseMaterial, new NpcFaceStyle
            {
                Skin = k_Skin,
                Hair = k_Beard,
                HasHair = true,
                Hat = NpcHat.None,
                Mouth = new Color(0.75f, 0.12f, 0.16f),
                BrowTilt = -8f,
            }, false);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Hair bun", m_Body, new Vector3(0f, 2.12f, -0.1f), Vector3.one * 0.2f, beard);

            m_ArmLeft = Arm("Arm L", -0.42f, skin);
            m_ArmRight = Arm("Arm R", 0.42f, skin);

            var beardPivot = new GameObject("Beard pivot").transform;
            beardPivot.SetParent(m_Body, false);
            beardPivot.localPosition = new Vector3(0f, 1.72f, 0.18f);
            GreyboxShapes.Part(PrimitiveType.Cube, "Beard", beardPivot, new Vector3(0f, -0.5f, 0f), new Vector3(0.28f, 1f, 0.1f), beard);
            m_Beard = beardPivot;

            m_Label = ShowArena.Label(m_Root.gameObject, "STEFAN LAZAR", new Vector3(0f, 2.45f, 0f), 0.05f, Quaternion.identity);
            m_Label.color = new Color(0.95f, 0.85f, 0.6f);

            m_Root.gameObject.SetActive(false);
        }

        Transform Arm(string armName, float x, Material material)
        {
            var pivot = new GameObject(armName).transform;
            pivot.SetParent(m_Body, false);
            pivot.localPosition = new Vector3(x, 1.45f, 0f);
            GreyboxShapes.Part(PrimitiveType.Cube, "Arm", pivot, new Vector3(0f, -0.35f, 0f), new Vector3(0.14f, 0.7f, 0.14f), material);
            return pivot;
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
            m_Root.SetPositionAndRotation(m_ShownPosition + Vector3.up * hopHeight, Quaternion.Euler(0f, m_ShownYaw, 0f));

            // Labels face the local camera.
            var camera = Camera.main;
            if (camera != null)
            {
                m_Label.transform.rotation = Quaternion.LookRotation(m_Label.transform.position - camera.transform.position);
            }

            Animate(director.StefanPose, Time.time);
        }

        void Animate(StefanPose pose, float time)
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
                    bodyTilt = 45f;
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

            m_Body.localRotation = Quaternion.Euler(bodyTilt, bodyShake, 0f);
            // Arms rotate around their local X; positive raises them forwards and up.
            m_ArmLeft.localRotation = Quaternion.Slerp(m_ArmLeft.localRotation, Quaternion.Euler(-armLeft, 0f, -8f), 10f * Time.deltaTime);
            m_ArmRight.localRotation = Quaternion.Slerp(m_ArmRight.localRotation, Quaternion.Euler(-armRight, 0f, 8f), 10f * Time.deltaTime);

            m_BeardLength = Mathf.MoveTowards(m_BeardLength, beardTarget, 4f * Time.deltaTime);
            m_Beard.localScale = new Vector3(1f, m_BeardLength, 1f);
        }
    }
}
