using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CircusGame.Player
{
    /// <summary>
    /// Grey-box body for a player: a coloured capsule with a dark visor that shows which way they face.
    /// Built in code so there are no art assets yet. The local player only sees their own shadow.
    /// </summary>
    sealed class PlayerAppearance : IDisposable
    {
        static readonly Color[] k_SlotColors =
        {
            new Color(0.85f, 0.33f, 0.25f), // red
            new Color(0.20f, 0.60f, 0.65f), // teal
            new Color(0.92f, 0.72f, 0.22f), // mustard
            new Color(0.56f, 0.40f, 0.76f), // violet
        };

        static readonly Color k_UnassignedColor = new Color(0.6f, 0.6f, 0.6f);
        static readonly Color k_VisorColor = new Color(0.12f, 0.12f, 0.14f);
        static readonly int k_BaseColorId = Shader.PropertyToID("_BaseColor");

        static readonly Dictionary<Transform, PlayerAppearance> s_ByRoot = new Dictionary<Transform, PlayerAppearance>();

        readonly Transform m_Root;
        readonly Material m_BaseMaterial;
        readonly Material m_BodyMaterial;
        readonly Material m_VisorMaterial;
        readonly Renderer[] m_Renderers;

        public PlayerAppearance(Transform root, Material baseMaterial, float height, float radius, float eyeHeight)
        {
            m_Root = root;
            m_BaseMaterial = baseMaterial;
            if (baseMaterial != null)
            {
                m_BodyMaterial = new Material(baseMaterial) { name = "PlayerBody (instance)" };
                m_VisorMaterial = new Material(baseMaterial) { name = "PlayerVisor (instance)" };
                SetMaterialColor(m_VisorMaterial, k_VisorColor);
            }

            // Unity's capsule primitive is 2 m tall with a 0.5 m radius.
            var body = CreatePart(PrimitiveType.Capsule, "Body", root,
                new Vector3(0f, height * 0.5f, 0f),
                new Vector3(radius * 2f, height * 0.5f, radius * 2f),
                m_BodyMaterial);

            var visor = CreatePart(PrimitiveType.Cube, "Visor", root,
                new Vector3(0f, eyeHeight, radius * 0.85f),
                new Vector3(radius * 1.4f, 0.14f, 0.12f),
                m_VisorMaterial);

            m_Renderers = new[] { body, visor };
            s_ByRoot[root] = this;
        }

        /// <summary>The material the body was tinted from, so other visuals (the customizable character) can match it.</summary>
        public Material BaseMaterial => m_BaseMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_ByRoot.Clear();

        /// <summary>
        /// Finds the capsule body on a player object. Lets the customizable character
        /// (<see cref="CircusGame.Character.CharacterAvatar"/>) hide it without changing <see cref="FirstPersonPlayer"/>.
        /// </summary>
        public static bool TryGet(Transform root, out PlayerAppearance appearance)
        {
            appearance = null;
            return root != null && s_ByRoot.TryGetValue(root, out appearance) && appearance != null;
        }

        /// <summary>Shows or hides the capsule and visor.</summary>
        public void SetVisible(bool visible)
        {
            foreach (var renderer in m_Renderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = visible;
                }
            }
        }

        public static Color ColorForSlot(int slot)
        {
            return slot < 0 ? k_UnassignedColor : k_SlotColors[slot % k_SlotColors.Length];
        }

        public void SetColor(Color color)
        {
            if (m_BodyMaterial != null)
            {
                SetMaterialColor(m_BodyMaterial, color);
            }
        }

        /// <summary>The local player's own body would block the camera, so it only casts a shadow.</summary>
        public void SetFirstPerson(bool isLocalPlayer)
        {
            var mode = isLocalPlayer ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            foreach (var renderer in m_Renderers)
            {
                if (renderer != null)
                {
                    renderer.shadowCastingMode = mode;
                }
            }
        }

        public void Dispose()
        {
            if (m_Root != null && s_ByRoot.TryGetValue(m_Root, out var registered) && registered == this)
            {
                s_ByRoot.Remove(m_Root);
            }

            if (m_BodyMaterial != null)
            {
                Object.Destroy(m_BodyMaterial);
            }

            if (m_VisorMaterial != null)
            {
                Object.Destroy(m_VisorMaterial);
            }
        }

        static Renderer CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;

            // The CharacterController is the player's collider; the visual parts must not collide.
            var collider = part.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = localScale;

            var renderer = part.GetComponent<Renderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            return renderer;
        }

        static void SetMaterialColor(Material material, Color color)
        {
            if (material.HasProperty(k_BaseColorId))
            {
                material.SetColor(k_BaseColorId, color);
            }
            else
            {
                material.color = color;
            }
        }
    }
}
