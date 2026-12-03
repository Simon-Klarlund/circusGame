using System.Collections.Generic;
using CircusGame.Art;
using CircusGame.Decor;
using UnityEngine;

namespace CircusGame.Decor
{
    /// <summary>
    /// The shared meshes and materials of the lot's decor (#502): one cached body mesh (and glow mesh for lit pieces) per kind from
    /// <see cref="DecorMeshes"/>, one vertex-shade material for every body, one emissive material for every glowing part (bright at night)
    /// and a green and a red ghost material. Built once and shared by the placed pieces and the ghost.
    /// </summary>
    static class DecorModels
    {
        static readonly Dictionary<DecorKind, DecorParts> s_Parts = new Dictionary<DecorKind, DecorParts>();
        static readonly int k_EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly Color k_Ok = new Color(0.45f, 1f, 0.5f);
        static readonly Color k_Bad = new Color(1f, 0.35f, 0.3f);

        static Material s_Base;
        static Material s_Body;
        static Material s_Glow;
        static Material s_Ok;
        static Material s_Bad;
        static bool s_Night;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            // Enter Play Mode can skip the domain reload; the meshes themselves are owned (and dropped) by GeneratedMeshes.
            foreach (var material in new[] { s_Glow, s_Ok, s_Bad })
            {
                if (material != null)
                {
                    Object.Destroy(material);
                }
            }

            s_Parts.Clear();
            s_Base = null;
            s_Body = null;
            s_Glow = null;
            s_Ok = null;
            s_Bad = null;
            s_Night = false;
        }

        /// <summary>The grey-box material the vertex-shade materials are made from (null is fine: the material guard repairs empty slots).</summary>
        public static void SetBase(Material baseMaterial)
        {
            if (s_Base == baseMaterial)
            {
                return;
            }

            ResetStatics();
            s_Base = baseMaterial;
        }

        static DecorParts Parts(DecorKind kind)
        {
            if (!s_Parts.TryGetValue(kind, out var parts))
            {
                parts = DecorMeshes.Build(kind);
                s_Parts[kind] = parts;
            }

            return parts;
        }

        public static Mesh BodyMesh(DecorKind kind) => GeneratedMeshes.Get($"decor.{kind}.body", () => Parts(kind).Body);

        /// <summary>The glowing parts of a lit piece, or null for a piece without any.</summary>
        public static Mesh GlowMesh(DecorKind kind) =>
            Parts(kind).Glow.TriangleCount > 0 ? GeneratedMeshes.Get($"decor.{kind}.glow", () => Parts(kind).Glow) : null;

        public static Material Body => s_Body != null ? s_Body : (s_Body = GeneratedMeshes.Shaded(s_Base, Color.white, "Decor body"));

        public static Material Glow
        {
            get
            {
                if (s_Glow == null)
                {
                    s_Glow = Emissive(GeneratedMeshes.Shaded(s_Base, Color.white, "Decor body"), "Decor glow", Color.white, Strength(s_Night));
                }

                return s_Glow;
            }
        }

        /// <summary>The ghost's material: green where the piece may stand, red where it may not.</summary>
        public static Material Ghost(bool valid)
        {
            if (valid)
            {
                return s_Ok != null ? s_Ok : (s_Ok = Emissive(GeneratedMeshes.Shaded(s_Base, k_Ok, "Decor ghost ok"), "Decor ghost green", k_Ok, 0.6f));
            }

            return s_Bad != null ? s_Bad : (s_Bad = Emissive(GeneratedMeshes.Shaded(s_Base, k_Bad, "Decor ghost bad"), "Decor ghost red", k_Bad, 0.6f));
        }

        /// <summary>Lit pieces glow at night (and only faintly by day).</summary>
        public static void SetNight(bool night)
        {
            if (s_Night == night)
            {
                return;
            }

            s_Night = night;
            if (s_Glow != null && s_Glow.HasProperty(k_EmissionId))
            {
                s_Glow.SetColor(k_EmissionId, Color.white * Strength(night));
            }
        }

        static float Strength(bool night) => night ? 2.4f : 0.25f;

        // A private copy of the shared material with its emission on; null stays null.
        static Material Emissive(Material source, string name, Color colour, float strength)
        {
            if (source == null)
            {
                return null;
            }

            var material = new Material(source) { name = name };
            if (material.HasProperty(k_EmissionId))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor(k_EmissionId, colour * strength);
            }

            return material;
        }
    }
}
