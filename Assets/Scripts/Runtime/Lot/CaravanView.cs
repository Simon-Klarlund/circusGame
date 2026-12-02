using CircusGame.Vehicles;
using UnityEngine;

namespace CircusGame.Lot
{
    /// <summary>
    /// The caravan that is the first back room (CH-14, LOT-7). While the lot is being set up it hangs on the back of
    /// the truck; once the lot is done it stands unhitched in the back yard beside the back room, which stays the
    /// working room for now. Local only: every machine reads the synced <see cref="LotSetup"/> and the truck's
    /// transform, so nothing is sent. Grey-box primitives with no colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CaravanView : MonoBehaviour
    {
        /// <summary>Where the caravan stands once it is unhitched (west of the back room, inside the yard).</summary>
        public static readonly Vector3 ParkedSpot = new Vector3(-14f, 0f, 25f);

        const float k_HitchedBehind = 8f;
        const float k_Follow = 8f;

        static readonly Color k_Body = new Color(0.86f, 0.80f, 0.66f);
        static readonly Color k_Stripe = new Color(0.78f, 0.30f, 0.26f);
        static readonly Color k_Window = new Color(0.55f, 0.72f, 0.82f);
        static readonly Color k_Tyre = new Color(0.12f, 0.12f, 0.12f);

        Transform m_Root;
        Material m_Material;

        void Update()
        {
            var network = LotSetupNetwork.Current;
            if (network == null || !network.IsOnline)
            {
                SetVisible(false);
                return;
            }

            if (m_Root == null)
            {
                Build();
            }

            SetVisible(true);
            var truck = TruckController.Current;
            if (network.Setup.IsActive && truck != null)
            {
                var target = truck.transform.TransformPoint(new Vector3(0f, 0f, -k_HitchedBehind));
                target.y = 0f;
                var yaw = truck.transform.eulerAngles.y;
                // Snap when the truck is teleported (the drive into town) instead of gliding across the map.
                var far = (m_Root.position - target).sqrMagnitude > 400f;
                m_Root.SetPositionAndRotation(
                    far ? target : Vector3.Lerp(m_Root.position, target, Mathf.Clamp01(Time.deltaTime * k_Follow)),
                    Quaternion.Euler(0f, yaw, 0f));
            }
            else
            {
                m_Root.SetPositionAndRotation(ParkedSpot, Quaternion.identity);
            }
        }

        void OnDestroy()
        {
            if (m_Root != null)
            {
                Destroy(m_Root.gameObject);
            }
        }

        void SetVisible(bool visible)
        {
            if (m_Root != null && m_Root.gameObject.activeSelf != visible)
            {
                m_Root.gameObject.SetActive(visible);
            }
        }

        void Build()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            m_Material = shader != null ? new Material(shader) : null;
            m_Root = new GameObject("Caravan").transform;
            Piece("Body", PrimitiveType.Cube, new Vector3(0f, 1.5f, 0f), new Vector3(2.4f, 2.2f, 5.2f), k_Body);
            Piece("Stripe", PrimitiveType.Cube, new Vector3(0f, 1.2f, 0f), new Vector3(2.44f, 0.3f, 5.24f), k_Stripe);
            Piece("Roof", PrimitiveType.Cube, new Vector3(0f, 2.7f, 0f), new Vector3(2.2f, 0.25f, 5f), k_Stripe);
            Piece("Window", PrimitiveType.Cube, new Vector3(1.22f, 1.8f, 0.4f), new Vector3(0.05f, 0.7f, 1.2f), k_Window);
            Piece("Window", PrimitiveType.Cube, new Vector3(-1.22f, 1.8f, 0.4f), new Vector3(0.05f, 0.7f, 1.2f), k_Window);
            Piece("Drawbar", PrimitiveType.Cube, new Vector3(0f, 0.55f, 3.2f), new Vector3(0.15f, 0.15f, 1.4f), k_Tyre);
            Piece("Wheel", PrimitiveType.Cylinder, new Vector3(1.25f, 0.5f, -0.5f), new Vector3(1f, 0.12f, 1f), k_Tyre, Quaternion.Euler(0f, 0f, 90f));
            Piece("Wheel", PrimitiveType.Cylinder, new Vector3(-1.25f, 0.5f, -0.5f), new Vector3(1f, 0.12f, 1f), k_Tyre, Quaternion.Euler(0f, 0f, 90f));
        }

        void Piece(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Quaternion? rotation = null)
        {
            var piece = GameObject.CreatePrimitive(type);
            piece.name = name;
            Destroy(piece.GetComponent<Collider>());
            piece.transform.SetParent(m_Root, false);
            piece.transform.localPosition = position;
            piece.transform.localRotation = rotation ?? Quaternion.identity;
            piece.transform.localScale = scale;
            var renderer = piece.GetComponent<Renderer>();
            if (m_Material != null)
            {
                renderer.sharedMaterial = m_Material;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
        }
    }
}
