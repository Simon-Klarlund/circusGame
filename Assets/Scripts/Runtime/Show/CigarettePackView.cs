using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Shows a small cigarette pack in the hand of every performer who has taken one (playtest 2: "nothing in my
    /// hand"). The local player sees it in the lower right of their view; everyone else sees it at the chest. While a
    /// player inhales the pack is lifted towards the mouth. The pack is tinted by its blend (SC-5). Purely visual and local.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CigarettePackView : MonoBehaviour
    {
        static readonly Vector3 k_ViewOffset = new Vector3(0.22f, -0.2f, 0.42f);
        static readonly Vector3 k_ViewOffsetInhaling = new Vector3(0.08f, -0.1f, 0.3f);
        static readonly Vector3 k_BodyOffset = new Vector3(0.25f, 1.2f, 0.4f);
        static readonly Vector3 k_Size = new Vector3(0.06f, 0.09f, 0.025f);

        readonly Dictionary<ShowParticipant, Transform> m_Packs = new Dictionary<ShowParticipant, Transform>();
        readonly List<ShowParticipant> m_Stale = new List<ShowParticipant>();
        Material[] m_Materials;

        public void Initialize(Material baseMaterial)
        {
            m_Materials = StageBlendColors.Materials(baseMaterial, StageBlendColors.Pack, "Cigarette pack");
        }

        void LateUpdate()
        {
            m_Stale.Clear();
            m_Stale.AddRange(m_Packs.Keys);

            foreach (var participant in ShowParticipant.All)
            {
                if (participant == null || !participant.HasCigarettes || participant.Role != PerformerRole.Performer)
                {
                    continue;
                }

                m_Stale.Remove(participant);
                var pack = GetPack(participant);
                Tint(pack, participant);
                Place(pack, participant);
            }

            foreach (var participant in m_Stale)
            {
                if (m_Packs.TryGetValue(participant, out var pack) && pack != null)
                {
                    Destroy(pack.gameObject);
                }

                m_Packs.Remove(participant);
            }
        }

        void OnDestroy()
        {
            foreach (var pack in m_Packs.Values)
            {
                if (pack != null)
                {
                    Destroy(pack.gameObject);
                }
            }

            m_Packs.Clear();
        }

        Transform GetPack(ShowParticipant participant)
        {
            if (m_Packs.TryGetValue(participant, out var pack) && pack != null)
            {
                return pack;
            }

            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = $"Cigarette pack ({participant.OwnerClientId})";
            Destroy(box.GetComponent<Collider>());

            box.transform.localScale = k_Size;
            pack = box.transform;
            m_Packs[participant] = pack;
            return pack;
        }

        void Tint(Transform pack, ShowParticipant participant)
        {
            var material = m_Materials != null ? m_Materials[StageBlendColors.Index(participant.PackAdditive, participant.PackQuality)] : null;
            var renderer = pack.GetComponent<Renderer>();
            if (material != null && renderer != null && renderer.sharedMaterial != material)
            {
                renderer.sharedMaterial = material;
            }
        }

        static void Place(Transform pack, ShowParticipant participant)
        {
            var player = participant.Player;
            var view = participant.IsOwner && player != null && player.ViewCamera != null ? player.ViewCamera.transform : null;
            if (view != null)
            {
                var offset = participant.InhaleProgress > 0f ? k_ViewOffsetInhaling : k_ViewOffset;
                pack.SetPositionAndRotation(view.TransformPoint(offset), view.rotation);
                return;
            }

            var body = participant.transform;
            pack.SetPositionAndRotation(body.TransformPoint(k_BodyOffset), body.rotation);
        }
    }
}
