using System.Collections.Generic;
using CircusGame.Art;
using CircusGame.Character;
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
        /// <summary>The models are real-size; a little bigger reads better from across the room.</summary>
        const float k_ViewScale = 1.5f;

        sealed class View
        {
            public GameObject Root;
            public NightItem Item;
            public float PickedUpAt;
        }

        readonly Dictionary<ulong, View> m_Views = new Dictionary<ulong, View>();
        readonly List<ulong> m_Stale = new List<ulong>();
        Material m_BaseMaterial;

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
                if (m_Views.TryGetValue(clientId, out var view) && view.Root != null)
                {
                    Destroy(view.Root);
                }

                m_Views.Remove(clientId);
            }
        }

        void OnDestroy()
        {
            foreach (var view in m_Views.Values)
            {
                if (view.Root != null)
                {
                    Destroy(view.Root);
                }
            }

            m_Views.Clear();
        }

        View GetView(ulong clientId)
        {
            if (m_Views.TryGetValue(clientId, out var view) && view.Root != null)
            {
                return view;
            }

            view = new View { Root = new GameObject($"Held item ({clientId})") };
            m_Views[clientId] = view;
            return view;
        }

        void Place(View view, Transform body, NightItem item)
        {
            // Rebuilt only when the item changes. The models have no colliders, so they never block the carrier's raycasts.
            if (!view.Item.Equals(item) || view.Root.transform.childCount == 0)
            {
                for (var i = view.Root.transform.childCount - 1; i >= 0; i--)
                {
                    Destroy(view.Root.transform.GetChild(i).gameObject);
                }

                ItemModels.Build(item, view.Root.transform, m_BaseMaterial);
                view.Item = item;
                view.PickedUpAt = Time.time;
            }

            // A new item rises out of the hand's reach and pops to size (GFX-29); purely visual, on every machine.
            var age = Time.time - view.PickedUpAt;
            var offset = k_HoldOffset - Vector3.up * InteractionMotion.PickupOffset(age);
            view.Root.transform.SetPositionAndRotation(body.TransformPoint(offset), body.rotation);
            view.Root.transform.localScale = Vector3.one * (k_ViewScale * InteractionMotion.PickupScale(age));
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
