using CircusGame.Player;
using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// Puts the customizable grey-box character on a player in place of the milestone 1 capsule.
    /// Added at runtime by <see cref="CharacterAppearanceNetwork"/> to every spawned <see cref="FirstPersonPlayer"/>,
    /// so the player prefab doesn't change. Only draws; the look comes from the network component.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterAvatar : MonoBehaviour
    {
        FirstPersonPlayer m_Player;
        CharacterRig m_Rig;
        bool m_CapsuleHidden;
        bool m_HasLook;
        CharacterAppearance m_Appearance;
        SicknessState m_Sickness;
        int m_ShirtSlot = int.MinValue;
        bool m_ShadowsOnly;
        float m_Melt;
        bool m_BodyHidden;

        /// <summary>True while the local player looks at themselves in the wardrobe, so their own body is drawn.</summary>
        public bool Preview { get; set; }

        /// <summary>Head position in world space, for the wardrobe camera.</summary>
        public Vector3 HeadPosition => transform.TransformPoint(new Vector3(0f, 1.6f, 0f));

        void Awake()
        {
            m_Player = GetComponent<FirstPersonPlayer>();
        }

        /// <summary>
        /// Wizard dust (#41): how far the face has melted (0 to 1) and whether the human body is replaced by the bear body.
        /// Applied every frame, so it survives the rig being rebuilt.
        /// </summary>
        public void SetWizardLook(float melt, bool bodyHidden)
        {
            m_Melt = melt;
            m_BodyHidden = bodyHidden;
        }

        /// <summary>Shows a look. Does nothing when it hasn't changed.</summary>
        public void Show(CharacterAppearance appearance, SicknessState sickness)
        {
            if (m_HasLook && appearance == m_Appearance && sickness == m_Sickness)
            {
                return;
            }

            m_HasLook = true;
            m_Appearance = appearance;
            m_Sickness = sickness;
            EnsureRig();
            m_Rig.Apply(CharacterLook.Resolve(appearance, sickness));
        }

        void Update()
        {
            EnsureRig();

            if (!m_CapsuleHidden && PlayerAppearance.TryGet(transform, out var capsule))
            {
                capsule.SetVisible(false);
                m_CapsuleHidden = true;
            }

            var slot = m_Player != null ? m_Player.Slot : -1;
            if (slot != m_ShirtSlot)
            {
                m_ShirtSlot = slot;
                m_Rig.SetShirtColor(PlayerAppearance.ColorForSlot(slot));
            }

            var shadowsOnly = m_Player != null && m_Player.IsOwner && !Preview;
            if (shadowsOnly != m_ShadowsOnly)
            {
                m_ShadowsOnly = shadowsOnly;
                m_Rig.SetShadowsOnly(shadowsOnly);
            }

            m_Rig.SetMelt(m_Melt);
            m_Rig.SetBodyHidden(m_BodyHidden);
            m_Rig.Tick(Time.time);
        }

        void OnDestroy()
        {
            m_Rig?.Dispose();
            m_Rig = null;
        }

        void EnsureRig()
        {
            if (m_Rig != null)
            {
                return;
            }

            Material baseMaterial = null;
            if (PlayerAppearance.TryGet(transform, out var capsule))
            {
                baseMaterial = capsule.BaseMaterial;
            }

            m_Rig = new CharacterRig(transform, baseMaterial);
            m_ShadowsOnly = false;
            m_ShirtSlot = int.MinValue;
            if (m_HasLook)
            {
                m_Rig.Apply(CharacterLook.Resolve(m_Appearance, m_Sickness));
            }
        }
    }
}
