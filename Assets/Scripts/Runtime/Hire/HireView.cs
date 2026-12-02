using CircusGame.Character;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.Hire
{
    /// <summary>
    /// Draws what Stefan carries into town (LOT-1): a cardboard sign on a stick and a battered suitcase that follow her
    /// while she is on the lot. Stefan herself is the crew view's figure, placed by <see cref="HireNetwork.TryGetStefanSpot"/>.
    /// Also draws the landlord (LOT-4): a thin man in a black suit with a ridiculously tall top hat, by the lot's entrance
    /// from Stefan's hiring until the rent is paid. Grey-box primitives with no colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HireView : MonoBehaviour
    {
        Transform m_Root;
        Transform m_Landlord;
        Transform m_RentSign;
        Material m_Material;

        void Update()
        {
            UpdateLandlord();
            UpdateRentSign();
            var network = HireNetwork.Current;
            if (network == null || !network.TryGetStefanSpot(out var position, out var yaw) || !network.Hire.StefanVisible)
            {
                if (m_Root != null)
                {
                    m_Root.gameObject.SetActive(false);
                }

                return;
            }

            if (m_Root == null)
            {
                Build();
            }

            m_Root.gameObject.SetActive(true);
            m_Root.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            // The sign comes down once she is hired.
            m_Root.Find("Sign").gameObject.SetActive(!network.Hire.IsHired);
        }

        void UpdateLandlord()
        {
            var network = HireNetwork.Current;
            var show = network != null && network.IsOnline && network.Rent.CanPay(network.Hire);
            if (!show)
            {
                if (m_Landlord != null)
                {
                    m_Landlord.gameObject.SetActive(false);
                }

                return;
            }

            if (m_Landlord == null)
            {
                BuildLandlord();
            }

            m_Landlord.gameObject.SetActive(true);
            var local = FirstPersonPlayer.Local;
            var look = local != null ? local.transform.position - HireSpots.Landlord : Vector3.forward;
            m_Landlord.SetPositionAndRotation(HireSpots.Landlord, Quaternion.Euler(0f, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0f));
        }

        void BuildLandlord()
        {
            EnsureMaterial();
            m_Landlord = new GameObject("Landlord").transform;
            var suit = new Color(0.08f, 0.07f, 0.08f);
            Piece(m_Landlord, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.95f, 0f), new Vector3(0.42f, 0.95f, 0.36f), suit);
            Piece(m_Landlord, PrimitiveType.Cube, "Shirt", new Vector3(0f, 1.45f, 0.16f), new Vector3(0.14f, 0.3f, 0.05f), new Color(0.85f, 0.82f, 0.7f));
            NpcFace.Build(m_Landlord, new Vector3(0f, 2.05f, 0f), 0.2f, m_Material, new NpcFaceStyle
            {
                Skin = new Color(0.86f, 0.78f, 0.62f),
                Hair = new Color(0.2f, 0.16f, 0.12f),
                HasHair = false,
                Hat = NpcHat.None,
                Moustache = true,
                Mouth = new Color(0.4f, 0.18f, 0.16f),
                BrowTilt = -12f,
            }, true);

            // The point of him: a top hat far too tall for anyone.
            Piece(m_Landlord, PrimitiveType.Cylinder, "Hat brim", new Vector3(0f, 2.24f, 0f), new Vector3(0.62f, 0.02f, 0.62f), suit);
            Piece(m_Landlord, PrimitiveType.Cylinder, "Hat", new Vector3(0f, 2.94f, 0f), new Vector3(0.4f, 0.7f, 0.4f), suit);
            Piece(m_Landlord, PrimitiveType.Cylinder, "Hat band", new Vector3(0f, 2.34f, 0f), new Vector3(0.41f, 0.06f, 0.41f), new Color(0.45f, 0.1f, 0.1f));
        }

        /// <summary>The "LOT FOR RENT" board at the lot's edge (AR-7): up for a new game until the phones unlock.</summary>
        void UpdateRentSign()
        {
            var network = HireNetwork.Current;
            var show = network != null && network.IsOnline && network.Hire.Phase != HirePhase.Off && !network.Hire.PhonesUnlocked;
            if (m_RentSign == null)
            {
                if (!show)
                {
                    return;
                }

                EnsureMaterial();
                m_RentSign = new GameObject("Lot for rent sign").transform;
                m_RentSign.position = HireSpots.Entrance + new Vector3(-3f, 0f, 3f);
                m_RentSign.rotation = Quaternion.Euler(0f, 225f, 0f);
                var wood = new Color(0.35f, 0.25f, 0.15f);
                Piece(m_RentSign, PrimitiveType.Cube, "Post", new Vector3(-0.9f, 1.2f, 0f), new Vector3(0.12f, 2.4f, 0.12f), wood);
                Piece(m_RentSign, PrimitiveType.Cube, "Post", new Vector3(0.9f, 1.2f, 0f), new Vector3(0.12f, 2.4f, 0.12f), wood);
                Piece(m_RentSign, PrimitiveType.Cube, "Board", new Vector3(0f, 2f, 0f), new Vector3(2.4f, 0.9f, 0.08f), new Color(0.85f, 0.8f, 0.6f));
                var label = CircusGame.Show.ShowArena.Label(m_RentSign.gameObject, "LOT FOR RENT", new Vector3(0f, 2f, -0.06f), 0.05f, Quaternion.identity);
                label.color = new Color(0.55f, 0.1f, 0.08f);
            }

            m_RentSign.gameObject.SetActive(show);
        }

        void EnsureMaterial()
        {
            if (m_Material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                m_Material = shader != null ? new Material(shader) : null;
            }
        }

        void OnDestroy()
        {
            if (m_RentSign != null)
            {
                Destroy(m_RentSign.gameObject);
            }

            if (m_Landlord != null)
            {
                Destroy(m_Landlord.gameObject);
            }

            if (m_Root != null)
            {
                Destroy(m_Root.gameObject);
            }
        }

        void Build()
        {
            EnsureMaterial();
            m_Root = new GameObject("Stefan's belongings").transform;

            var sign = new GameObject("Sign").transform;
            sign.SetParent(m_Root, false);
            Piece(sign, PrimitiveType.Cube, "Stick", new Vector3(0.55f, 1.0f, 0.2f), new Vector3(0.05f, 2f, 0.05f), new Color(0.4f, 0.28f, 0.16f));
            Piece(sign, PrimitiveType.Cube, "Board", new Vector3(0.55f, 1.85f, 0.2f), new Vector3(0.9f, 0.5f, 0.04f), new Color(0.82f, 0.7f, 0.45f));
            Piece(sign, PrimitiveType.Cube, "Scribble", new Vector3(0.55f, 1.85f, 0.17f), new Vector3(0.7f, 0.08f, 0.01f), new Color(0.15f, 0.1f, 0.08f));

            Piece(m_Root, PrimitiveType.Cube, "Suitcase", new Vector3(-0.55f, 0.2f, 0.1f), new Vector3(0.5f, 0.38f, 0.18f), new Color(0.45f, 0.18f, 0.14f));
            Piece(m_Root, PrimitiveType.Cube, "Strap", new Vector3(-0.55f, 0.2f, 0.1f), new Vector3(0.52f, 0.06f, 0.2f), new Color(0.2f, 0.1f, 0.08f));
        }

        void Piece(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color)
        {
            var piece = GameObject.CreatePrimitive(type);
            piece.name = name;
            Destroy(piece.GetComponent<Collider>());
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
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
