using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Police
{
    /// <summary>
    /// The grey-box police bear on a bicycle (#52), built from primitives: a brown bear with a face (muzzle, eyes, cross
    /// brows), a navy jacket with a badge and a dark police hat (GFX-18), on two wheels and a frame. Follows the pose in <see cref="PoliceNetwork"/> on every
    /// machine and is hidden while the bear is off duty. No colliders: it can't push anyone around.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PoliceBearView : MonoBehaviour
    {
        const float k_Smoothing = 12f;

        static readonly Color k_Fur = new Color(0.45f, 0.30f, 0.18f);
        static readonly Color k_Hat = new Color(0.10f, 0.12f, 0.30f);
        static readonly Color k_Frame = new Color(0.55f, 0.12f, 0.10f);
        static readonly Color k_Tyre = new Color(0.08f, 0.08f, 0.08f);
        static readonly Color k_Muzzle = new Color(0.72f, 0.56f, 0.40f);
        static readonly Color k_Dark = new Color(0.08f, 0.06f, 0.05f);
        static readonly Color k_EyeWhite = new Color(0.96f, 0.95f, 0.92f);
        static readonly Color k_Badge = new Color(0.92f, 0.76f, 0.26f);

        GameObject m_Root;
        Transform m_Body;
        bool m_HasPose;

        /// <summary>Builds the bear and its bicycle. Call once after adding the component.</summary>
        public void Initialize(Material baseMaterial)
        {
            m_Root = new GameObject("Police bear");
            m_Root.transform.SetParent(transform, false);

            var fur = GreyboxShapes.Tinted(baseMaterial, k_Fur, "Bear fur");
            var hat = GreyboxShapes.Tinted(baseMaterial, k_Hat, "Bear hat");
            var frame = GreyboxShapes.Tinted(baseMaterial, k_Frame, "Bike frame");
            var tyre = GreyboxShapes.Tinted(baseMaterial, k_Tyre, "Bike tyre");

            // Bicycle along the local z axis: wheels front and back, a frame bar and handlebars.
            Wheel(m_Root.transform, "Wheel front", 0.7f, tyre);
            Wheel(m_Root.transform, "Wheel back", -0.7f, tyre);
            GreyboxShapes.Part(PrimitiveType.Cube, "Frame", m_Root.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.08f, 0.08f, 1.4f), frame);
            GreyboxShapes.Part(PrimitiveType.Cube, "Handlebars", m_Root.transform, new Vector3(0f, 1.0f, 0.65f), new Vector3(0.6f, 0.06f, 0.06f), frame);
            GreyboxShapes.Part(PrimitiveType.Cube, "Saddle", m_Root.transform, new Vector3(0f, 0.85f, -0.35f), new Vector3(0.2f, 0.08f, 0.35f), frame);

            // The bear: an oversized body on the saddle, with a head, ears and a police hat.
            m_Body = new GameObject("Bear").transform;
            m_Body.SetParent(m_Root.transform, false);
            GreyboxShapes.Part(PrimitiveType.Capsule, "Body", m_Body, new Vector3(0f, 1.45f, -0.15f), new Vector3(0.9f, 0.7f, 0.9f), fur);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Head", m_Body, new Vector3(0f, 2.3f, 0.05f), new Vector3(0.6f, 0.55f, 0.6f), fur);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Ear left", m_Body, new Vector3(-0.22f, 2.62f, 0.05f), new Vector3(0.18f, 0.18f, 0.12f), fur);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Ear right", m_Body, new Vector3(0.22f, 2.62f, 0.05f), new Vector3(0.18f, 0.18f, 0.12f), fur);
            GreyboxShapes.Part(PrimitiveType.Cylinder, "Hat", m_Body, new Vector3(0f, 2.65f, 0.05f), new Vector3(0.5f, 0.1f, 0.5f), hat);
            GreyboxShapes.Part(PrimitiveType.Cube, "Hat peak", m_Body, new Vector3(0f, 2.55f, 0.3f), new Vector3(0.4f, 0.04f, 0.2f), hat);

            // A readable face and a uniform (GFX-18), so the bear reads as a stern copper from across the yard and not a
            // brown blob: muzzle, nose, eyes with cross brows, inner ears, a navy jacket with a gold badge and arms on
            // the handlebars.
            var muzzle = GreyboxShapes.Tinted(baseMaterial, k_Muzzle, "Bear muzzle");
            var dark = GreyboxShapes.Tinted(baseMaterial, k_Dark, "Bear dark");
            var white = GreyboxShapes.Tinted(baseMaterial, k_EyeWhite, "Bear eye");
            var badge = GreyboxShapes.Tinted(baseMaterial, k_Badge, "Bear badge");
            GreyboxShapes.Part(PrimitiveType.Sphere, "Muzzle", m_Body, new Vector3(0f, 2.2f, 0.3f), new Vector3(0.32f, 0.22f, 0.24f), muzzle);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Nose", m_Body, new Vector3(0f, 2.26f, 0.42f), new Vector3(0.12f, 0.08f, 0.08f), dark);
            GreyboxShapes.Part(PrimitiveType.Cube, "Mouth", m_Body, new Vector3(0f, 2.13f, 0.41f), new Vector3(0.12f, 0.02f, 0.02f), dark);
            for (var side = -1; side <= 1; side += 2)
            {
                GreyboxShapes.Part(PrimitiveType.Sphere, "Eye", m_Body, new Vector3(side * 0.13f, 2.38f, 0.32f), new Vector3(0.11f, 0.12f, 0.06f), white);
                GreyboxShapes.Part(PrimitiveType.Sphere, "Pupil", m_Body, new Vector3(side * 0.125f, 2.37f, 0.35f), Vector3.one * 0.06f, dark);
                var brow = GreyboxShapes.Part(PrimitiveType.Cube, "Brow", m_Body, new Vector3(side * 0.13f, 2.46f, 0.31f), new Vector3(0.14f, 0.03f, 0.03f), dark);
                brow.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 16f);
                GreyboxShapes.Part(PrimitiveType.Sphere, "Inner ear", m_Body, new Vector3(side * 0.22f, 2.61f, 0.1f), new Vector3(0.1f, 0.1f, 0.04f), muzzle);
                Arm(m_Body, new Vector3(side * 0.42f, 1.78f, -0.05f), new Vector3(side * 0.28f, 1.0f, 0.62f), hat, fur);
            }

            GreyboxShapes.Part(PrimitiveType.Capsule, "Jacket", m_Body, new Vector3(0f, 1.38f, -0.15f), new Vector3(0.95f, 0.56f, 0.95f), hat);
            GreyboxShapes.Part(PrimitiveType.Cube, "Badge", m_Body, new Vector3(-0.2f, 1.62f, 0.32f), new Vector3(0.12f, 0.14f, 0.03f), badge);

            m_Root.SetActive(false);
        }

        void Update()
        {
            var network = PoliceNetwork.Current;
            if (m_Root == null || network == null || !network.BearActive)
            {
                if (m_Root != null && m_Root.activeSelf)
                {
                    m_Root.SetActive(false);
                }

                m_HasPose = false;
                return;
            }

            var target = new Vector3(network.BearPosition.X, 0f, network.BearPosition.Z);
            var rotation = Quaternion.Euler(0f, network.BearYaw, 0f);
            if (!m_HasPose)
            {
                m_HasPose = true;
                m_Root.transform.SetPositionAndRotation(target, rotation);
                m_Root.SetActive(true);
                return;
            }

            var blend = 1f - Mathf.Exp(-k_Smoothing * Time.deltaTime);
            m_Root.transform.position = Vector3.Lerp(m_Root.transform.position, target, blend);
            m_Root.transform.rotation = Quaternion.Slerp(m_Root.transform.rotation, rotation, blend);

            // A little pedalling wobble, faster when chasing.
            var speed = network.BearMode == BearMode.Chasing ? 14f : 7f;
            m_Body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * speed) * 3f);
        }

        void OnDestroy()
        {
            if (m_Root != null)
            {
                Destroy(m_Root);
            }
        }

        /// <summary>A sleeve from the shoulder to the handlebars, ending in a furry paw.</summary>
        static void Arm(Transform parent, Vector3 shoulder, Vector3 hand, Material sleeve, Material paw)
        {
            var pivot = new GameObject("Arm").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = shoulder;
            pivot.localRotation = Quaternion.LookRotation(hand - shoulder);
            var length = Vector3.Distance(shoulder, hand);
            var arm = GreyboxShapes.Part(PrimitiveType.Capsule, "Sleeve", pivot, new Vector3(0f, 0f, length * 0.5f), new Vector3(0.2f, length * 0.5f, 0.2f), sleeve);
            arm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            GreyboxShapes.Part(PrimitiveType.Sphere, "Paw", pivot, new Vector3(0f, 0f, length), Vector3.one * 0.16f, paw);
        }

        static void Wheel(Transform parent, string name, float z, Material material)
        {
            var wheel = GreyboxShapes.Part(PrimitiveType.Cylinder, name, parent, new Vector3(0f, 0.35f, z), new Vector3(0.7f, 0.04f, 0.7f), material);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
    }
}
