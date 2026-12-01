using System.Collections.Generic;
using CircusGame.Player;
using UnityEngine;

namespace CircusGame.Night
{
    /// <summary>
    /// Shows what each player carries as a small coloured box in front of their chest, so everyone can see who has
    /// what. Purely visual and local; it reads the factory state that <see cref="BackRoomNetwork"/> keeps in sync.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HeldItemView : MonoBehaviour
    {
        static readonly Vector3 k_HoldOffset = new Vector3(0.25f, 1.15f, 0.55f);
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly Dictionary<ulong, Renderer> m_Views = new Dictionary<ulong, Renderer>();
        readonly List<ulong> m_Stale = new List<ulong>();
        Material m_BaseMaterial;
        MaterialPropertyBlock m_Block;

        public void Initialize(Material baseMaterial)
        {
            m_BaseMaterial = baseMaterial;
        }

        void LateUpdate()
        {
            var network = BackRoomNetwork.Current;
            var factory = network != null ? network.Factory : null;

            m_Stale.Clear();
            m_Stale.AddRange(m_Views.Keys);

            if (factory != null)
            {
                var players = FirstPersonPlayer.Players;
                for (var i = 0; i < players.Count; i++)
                {
                    var player = players[i];
                    if (player == null)
                    {
                        continue;
                    }

                    var held = factory.GetHeld(player.OwnerClientId);
                    if (held.IsEmpty)
                    {
                        continue;
                    }

                    m_Stale.Remove(player.OwnerClientId);
                    Place(GetView(player.OwnerClientId), player.transform, held);
                }
            }

            foreach (var clientId in m_Stale)
            {
                if (m_Views.TryGetValue(clientId, out var view) && view != null)
                {
                    Destroy(view.gameObject);
                }

                m_Views.Remove(clientId);
            }
        }

        void OnDestroy()
        {
            foreach (var view in m_Views.Values)
            {
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            m_Views.Clear();
        }

        Renderer GetView(ulong clientId)
        {
            if (m_Views.TryGetValue(clientId, out var view) && view != null)
            {
                return view;
            }

            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = $"Held item ({clientId})";

            // Visual only: it must not block the carrier's own raycasts or movement.
            Destroy(box.GetComponent<Collider>());

            view = box.GetComponent<Renderer>();
            if (m_BaseMaterial != null)
            {
                view.sharedMaterial = m_BaseMaterial;
            }

            m_Views[clientId] = view;
            return view;
        }

        void Place(Renderer view, Transform body, NightItem item)
        {
            var viewTransform = view.transform;
            viewTransform.SetPositionAndRotation(body.TransformPoint(k_HoldOffset), body.rotation);
            viewTransform.localScale = SizeOf(item.Kind);

            m_Block ??= new MaterialPropertyBlock();
            var color = ColorOf(item);
            m_Block.SetColor(k_BaseColorId, color);
            view.SetPropertyBlock(m_Block);
        }

        static Vector3 SizeOf(NightItemKind kind)
        {
            switch (kind)
            {
                case NightItemKind.Cigarette:
                    return new Vector3(0.02f, 0.02f, 0.18f);
                case NightItemKind.Pack:
                    return new Vector3(0.12f, 0.16f, 0.05f);
                case NightItemKind.Cigar:
                    return new Vector3(0.035f, 0.035f, 0.2f);
                case NightItemKind.RollingPaper:
                    return new Vector3(0.12f, 0.03f, 0.08f);
                default:
                    return new Vector3(0.3f, 0.2f, 0.3f);
            }
        }

        /// <summary>Grey-box colours from the milestone 3 spec: green-brown tobacco, coloured tops by additive.</summary>
        public static Color ColorOf(NightItem item)
        {
            switch (item.Kind)
            {
                case NightItemKind.DriedTobacco:
                    return new Color(0.45f, 0.30f, 0.16f);
                case NightItemKind.Seed:
                    return new Color(0.78f, 0.70f, 0.40f);
                case NightItemKind.FreshLeaves:
                    return new Color(0.30f, 0.62f, 0.22f);
                case NightItemKind.Cigar:
                    return new Color(0.36f, 0.22f, 0.11f);
                case NightItemKind.RollingPaper:
                case NightItemKind.Cigarette when item.Additive == Additive.None:
                    return new Color(0.95f, 0.94f, 0.90f);
                default:
                    return AdditiveColor(item.Additive);
            }
        }

        static Color AdditiveColor(Additive additive)
        {
            switch (additive)
            {
                case Additive.Cherry:
                    return new Color(0.95f, 0.55f, 0.65f);
                case Additive.Chili:
                    return new Color(0.85f, 0.18f, 0.12f);
                case Additive.WizardDust:
                    return new Color(0.62f, 0.38f, 0.90f);
                default:
                    return new Color(0.62f, 0.48f, 0.30f);
            }
        }
    }
}
