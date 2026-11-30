using CircusGame.Show;
using UnityEngine;

namespace CircusGame.Police
{
    /// <summary>
    /// The grey-box police bear on a bicycle (#52), built from primitives: a brown capsule body with a round head,
    /// ears and a dark police hat, on two wheels and a frame. Follows the pose in <see cref="PoliceNetwork"/> on every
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

        static void Wheel(Transform parent, string name, float z, Material material)
        {
            var wheel = GreyboxShapes.Part(PrimitiveType.Cylinder, name, parent, new Vector3(0f, 0.35f, z), new Vector3(0.7f, 0.04f, 0.7f), material);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
    }
}
