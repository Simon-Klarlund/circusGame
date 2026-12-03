using CircusGame.Character;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.Hire
{
    /// <summary>
    /// Draws what Stefan carries into town (LOT-1): a cardboard sign on a stick and a battered suitcase that follow her
    /// while she is on the lot. Stefan herself is the crew view's figure, placed by <see cref="HireNetwork.TryGetStefanSpot"/>.
    /// Also draws the landlord (LOT-4): a thin man in a black coat with a ridiculously tall top hat (the players' own rig), by the lot's entrance
    /// from Stefan's hiring until the rent is paid. Grey-box primitives with no colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HireView : MonoBehaviour
    {
        Transform m_Root;
        Transform m_Landlord;
        Transform m_RentSign;
        Transform m_ParkField;
        readonly System.Collections.Generic.List<(Renderer renderer, Color color)> m_ParkPaint = new System.Collections.Generic.List<(Renderer, Color)>();
        float m_LeftPendingAt = -100f;
        bool m_WasPending;
        Material m_Material;

        void Update()
        {
            UpdateLandlord();
            UpdateRentSign();
            UpdateParkField();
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

        float m_LandlordLeftAt = -1f;

        /// <summary>Once the rent is paid the landlord strolls back down the lane for a few seconds instead of vanishing (#473).</summary>
        void UpdateLandlord()
        {
            const float walkSeconds = 5f;
            var network = HireNetwork.Current;
            var show = network != null && network.IsOnline && network.Rent.CanPay(network.Hire);
            if (!show)
            {
                if (m_Landlord == null || !m_Landlord.gameObject.activeSelf)
                {
                    return;
                }

                if (m_LandlordLeftAt < 0f)
                {
                    m_LandlordLeftAt = Time.time;
                }

                var t = (Time.time - m_LandlordLeftAt) / walkSeconds;
                if (t >= 1f || network == null || !network.IsOnline)
                {
                    m_Landlord.gameObject.SetActive(false);
                    m_LandlordLeftAt = -1f;
                    return;
                }

                var away = new Vector3(0f, 0f, -14f);
                m_Landlord.SetPositionAndRotation(HireSpots.Landlord + away * t, Quaternion.Euler(0f, 180f, 0f));
                return;
            }

            m_LandlordLeftAt = -1f;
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
            // The same rig as the players and cellmates (POL-28): thin, black ringmaster's coat, moustache, scowl.
            var figure = new GameObject("Figure");
            figure.transform.SetParent(m_Landlord, false);
            var avatar = figure.AddComponent<CharacterAvatar>();
            avatar.Show(CharacterAppearance.Default
                .With(AppearanceSlider.Weight, 0.1f)
                .With(AppearanceSlider.HeadWidth, 0.3f)
                .With(AppearanceSlider.NoseSize, 0.75f)
                .With(AppearanceSlider.BrowAngle, 0.85f)
                .With(AppearanceChoice.HairStyle, (int)HairStyle.Short)
                .With(AppearanceChoice.FacialHair, (int)FacialHair.Moustache)
                .With(AppearanceExtras.None.WithCostume(Costume.RingmasterCoat).WithCostumeColor(2)), SicknessState.Healthy);

            // The point of him: a top hat far too tall for anyone.
            var head = m_Landlord.InverseTransformPoint(avatar.HeadPosition).y;
            var suit = new Color(0.08f, 0.07f, 0.08f);
            Piece(m_Landlord, PrimitiveType.Cylinder, "Hat brim", new Vector3(0f, head + 0.17f, 0f), new Vector3(0.5f, 0.02f, 0.5f), suit);
            Piece(m_Landlord, PrimitiveType.Cylinder, "Hat", new Vector3(0f, head + 0.87f, 0f), new Vector3(0.32f, 0.7f, 0.32f), suit);
            Piece(m_Landlord, PrimitiveType.Cylinder, "Hat band", new Vector3(0f, head + 0.27f, 0f), new Vector3(0.33f, 0.06f, 0.33f), new Color(0.45f, 0.1f, 0.1f));
        }

        /// <summary>The "LOT FOR RENT" board at the lot's edge (AR-7): up for a new game until the phones unlock.</summary>
        /// <summary>The painted parking field on the ground, shown while the crew still has to park (AR-7).</summary>
        void UpdateParkField()
        {
            var network = HireNetwork.Current;
            var pending = network != null && network.IsOnline && network.Hire.Phase == HirePhase.Pending;
            if (m_WasPending && !pending)
            {
                m_LeftPendingAt = Time.time;
            }

            m_WasPending = pending;
            var visible = pending ? 1f : HireFx.ParkVisible(HirePhase.Walking, Time.time - m_LeftPendingAt);
            var show = visible > 0f;
            if (m_ParkField == null)
            {
                if (!show)
                {
                    return;
                }

                EnsureMaterial();
                m_ParkField = new GameObject("Parking field").transform;
                m_ParkField.SetPositionAndRotation(HireSpots.ParkZone, Quaternion.Euler(0f, HireSpots.ParkZoneYaw, 0f));
                var paint = new Color(0.95f, 0.85f, 0.25f);
                var length = ParkingZone.HalfLength * 2f;
                var width = ParkingZone.HalfWidth * 2f;
                const float line = 0.18f;
                const float lift = 0.03f;
                Piece(m_ParkField, PrimitiveType.Cube, "Fill", new Vector3(0f, lift * 0.5f, 0f), new Vector3(width, 0.01f, length), new Color(0.3f, 0.3f, 0.3f));
                Piece(m_ParkField, PrimitiveType.Cube, "Left", new Vector3(-width * 0.5f, lift, 0f), new Vector3(line, 0.02f, length), paint);
                Piece(m_ParkField, PrimitiveType.Cube, "Right", new Vector3(width * 0.5f, lift, 0f), new Vector3(line, 0.02f, length), paint);
                Piece(m_ParkField, PrimitiveType.Cube, "Back", new Vector3(0f, lift, -length * 0.5f), new Vector3(width, 0.02f, line), paint);
                Piece(m_ParkField, PrimitiveType.Cube, "Front", new Vector3(0f, lift, length * 0.5f), new Vector3(width, 0.02f, line), paint);
                var label = CircusGame.Show.ShowArena.Label(m_ParkField.gameObject, "PARK HERE", new Vector3(0f, 0.08f, 0f), 0.12f, Quaternion.Euler(90f, 0f, 0f));
                label.color = paint;
                foreach (var name in new[] { "Left", "Right", "Back", "Front" })
                {
                    var r = m_ParkField.Find(name).GetComponent<Renderer>();
                    m_ParkPaint.Add((r, paint));
                }
            }

            m_ParkField.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }

            // POL-26: the painted lines pulse while pending; once parked they shrink away.
            var glow = pending ? HireFx.ParkGlow(Time.time) : 1f;
            foreach (var (renderer, color) in m_ParkPaint)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", color * glow);
                renderer.SetPropertyBlock(block);
            }

            m_ParkField.localScale = new Vector3(visible, 1f, visible);
        }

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
            // Held beside her at chest height, not in front of her face, with the words on it (#353).
            Piece(sign, PrimitiveType.Cube, "Stick", new Vector3(0.85f, 0.75f, 0.2f), new Vector3(0.05f, 1.5f, 0.05f), new Color(0.4f, 0.28f, 0.16f));
            Piece(sign, PrimitiveType.Cube, "Board", new Vector3(0.85f, 1.35f, 0.2f), new Vector3(0.9f, 0.5f, 0.04f), new Color(0.82f, 0.7f, 0.45f));
            var words = CircusGame.Show.ShowArena.Label(sign.gameObject, "WILL WORK FOR\nCIGARETTES", new Vector3(0.85f, 1.35f, 0.23f), 0.018f, Quaternion.Euler(0f, 180f, 0f));
            words.color = new Color(0.45f, 0.08f, 0.06f);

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
