using CircusGame.Show;
using UnityEngine;
using UnityEngine.Rendering;

namespace CircusGame.Character
{
    /// <summary>
    /// A simple readable face for the grey-box NPCs (GFX-17): eyes with pupils, brows, a nose, a mouth and optionally
    /// hair, a moustache and a hat, built from primitives with shared tinted materials. Players get the full
    /// <see cref="CharacterRig"/>; the audience, the crew and the customers only need to read as people with faces and
    /// different silhouettes, so this stays at about ten small parts per head. No colliders, nothing networked.
    /// </summary>
    public static class NpcFace
    {
        static readonly Color k_EyeWhite = new Color(0.96f, 0.95f, 0.92f);
        static readonly Color k_Dark = new Color(0.10f, 0.08f, 0.08f);
        static readonly Color k_Lips = new Color(0.45f, 0.16f, 0.14f);

        static readonly Color[] k_HatColors =
        {
            new Color(0.12f, 0.10f, 0.09f), // black
            new Color(0.32f, 0.22f, 0.14f), // brown
            new Color(0.42f, 0.14f, 0.13f), // maroon
            new Color(0.30f, 0.34f, 0.20f), // olive
            new Color(0.17f, 0.22f, 0.36f), // navy
            new Color(0.62f, 0.55f, 0.42f), // tweed
        };

        static readonly Color[] k_ScarfColors =
        {
            new Color(0.75f, 0.22f, 0.18f),
            new Color(0.85f, 0.65f, 0.22f),
            new Color(0.22f, 0.45f, 0.48f),
            new Color(0.55f, 0.30f, 0.50f),
        };

        /// <summary>A random but plausible townsperson; the same seed always gives the same face.</summary>
        public static NpcFaceStyle RandomStyle(System.Random random)
        {
            var hatRoll = random.NextDouble();
            var hat = hatRoll < 0.3 ? NpcHat.None
                : hatRoll < 0.5 ? NpcHat.FlatCap
                : hatRoll < 0.68 ? NpcHat.Bowler
                : hatRoll < 0.9 ? NpcHat.Headscarf
                : NpcHat.Fez;
            return new NpcFaceStyle
            {
                Skin = CharacterPalette.SkinTone(random.Next(CharacterPalette.SkinToneCount)),
                Hair = CharacterPalette.HairColor(random.Next(6)),
                HasHair = random.NextDouble() < 0.85,
                Hat = hat,
                HatColor = hat == NpcHat.Headscarf ? k_ScarfColors[random.Next(k_ScarfColors.Length)]
                    : hat == NpcHat.Fez ? new Color(0.70f, 0.14f, 0.12f)
                    : k_HatColors[random.Next(k_HatColors.Length)],
                Moustache = hat != NpcHat.Headscarf && random.NextDouble() < 0.3,
                Mouth = random.NextDouble() < 0.5 ? k_Dark : k_Lips,
                BrowTilt = (float)(random.NextDouble() * 26.0 - 12.0),
            };
        }

        /// <summary>
        /// Builds a head looking along the parent's +Z. <paramref name="centre"/> is the head's centre in the parent's
        /// local space and <paramref name="radius"/> its size in metres; the parent's scale is cancelled out, so it works
        /// on scaled capsules too. With <paramref name="withSkull"/> false only the features are added, for an existing
        /// head sphere.
        /// </summary>
        public static Transform Build(Transform parent, Vector3 centre, float radius, Material baseMaterial, NpcFaceStyle style, bool withSkull)
        {
            var pivot = new GameObject("Face").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = centre;
            var scale = parent.lossyScale;
            pivot.localScale = new Vector3(SafeInverse(scale.x), SafeInverse(scale.y), SafeInverse(scale.z));

            var r = radius;
            var skin = GreyboxShapes.Tinted(baseMaterial, style.Skin, "NPC skin");
            var nose = GreyboxShapes.Tinted(baseMaterial, style.Skin * 0.86f, "NPC nose");
            var white = GreyboxShapes.Tinted(baseMaterial, k_EyeWhite, "NPC eye");
            var dark = GreyboxShapes.Tinted(baseMaterial, k_Dark, "NPC dark");
            var mouth = GreyboxShapes.Tinted(baseMaterial, style.Mouth, "NPC mouth");
            var hair = GreyboxShapes.Tinted(baseMaterial, style.Hair, "NPC hair");
            var hat = GreyboxShapes.Tinted(baseMaterial, style.HatColor, "NPC hat");

            if (withSkull)
            {
                Piece(PrimitiveType.Sphere, "Skull", pivot, Vector3.zero, Vector3.one * (2f * r), skin, true);
            }

            for (var side = -1; side <= 1; side += 2)
            {
                Piece(PrimitiveType.Sphere, "Eye", pivot, new Vector3(side * 0.34f * r, 0.12f * r, 0.86f * r),
                    new Vector3(0.36f * r, 0.4f * r, 0.22f * r), white, false);
                Piece(PrimitiveType.Sphere, "Pupil", pivot, new Vector3(side * 0.33f * r, 0.1f * r, 0.97f * r),
                    Vector3.one * (0.18f * r), dark, false);
                var brow = Piece(PrimitiveType.Cube, "Brow", pivot, new Vector3(side * 0.34f * r, 0.42f * r, 0.86f * r),
                    new Vector3(0.38f * r, 0.09f * r, 0.08f * r), style.HasHair ? hair : dark, false);
                brow.localRotation = Quaternion.Euler(0f, 0f, -side * style.BrowTilt);
            }

            Piece(PrimitiveType.Sphere, "Nose", pivot, new Vector3(0f, -0.1f * r, 1.0f * r), new Vector3(0.26f * r, 0.32f * r, 0.28f * r), nose, false);
            Piece(PrimitiveType.Cube, "Mouth", pivot, new Vector3(0f, -0.46f * r, 0.84f * r), new Vector3(0.44f * r, 0.08f * r, 0.06f * r), mouth, false);
            if (style.Moustache)
            {
                Piece(PrimitiveType.Cube, "Moustache", pivot, new Vector3(0f, -0.3f * r, 0.94f * r), new Vector3(0.6f * r, 0.13f * r, 0.1f * r), hair, false);
            }

            if (style.Beard)
            {
                // Around the mouth and well below the chin, so it reads as a beard from across the lot.
                Piece(PrimitiveType.Sphere, "Beard", pivot, new Vector3(0f, -0.95f * r, 0.6f * r), new Vector3(1.55f * r, 1.9f * r, 0.85f * r), hair, false);
            }

            if (style.HasHair && style.Hat != NpcHat.Headscarf)
            {
                Piece(PrimitiveType.Sphere, "Hair", pivot, new Vector3(0f, 0.36f * r, -0.14f * r), new Vector3(2.1f * r, 1.5f * r, 2.05f * r), hair, true);
            }

            switch (style.Hat)
            {
                case NpcHat.Bowler:
                    Piece(PrimitiveType.Sphere, "Bowler crown", pivot, new Vector3(0f, 0.68f * r, 0f), new Vector3(1.9f * r, 1.5f * r, 1.9f * r), hat, true);
                    Piece(PrimitiveType.Cylinder, "Bowler brim", pivot, new Vector3(0f, 0.58f * r, 0f), new Vector3(2.7f * r, 0.04f * r, 2.7f * r), hat, true);
                    break;
                case NpcHat.FlatCap:
                    Piece(PrimitiveType.Sphere, "Cap", pivot, new Vector3(0f, 0.62f * r, -0.04f * r), new Vector3(2.12f * r, 0.95f * r, 2.2f * r), hat, true);
                    var visor = Piece(PrimitiveType.Cube, "Visor", pivot, new Vector3(0f, 0.56f * r, 0.98f * r), new Vector3(1.3f * r, 0.07f * r, 0.6f * r), hat, false);
                    visor.localRotation = Quaternion.Euler(12f, 0f, 0f);
                    break;
                case NpcHat.Headscarf:
                    Piece(PrimitiveType.Sphere, "Headscarf", pivot, new Vector3(0f, 0.3f * r, -0.22f * r), new Vector3(2.16f * r, 1.85f * r, 1.92f * r), hat, true);
                    Piece(PrimitiveType.Sphere, "Scarf knot", pivot, new Vector3(0f, -0.65f * r, -0.7f * r), Vector3.one * (0.5f * r), hat, false);
                    break;
                case NpcHat.Fez:
                    var fez = Piece(PrimitiveType.Cylinder, "Fez", pivot, new Vector3(0.1f * r, 1.02f * r, 0f), new Vector3(1.05f * r, 0.4f * r, 1.05f * r), hat, true);
                    fez.localRotation = Quaternion.Euler(0f, 0f, -8f);
                    break;
            }

            return pivot;
        }

        static float SafeInverse(float value) => Mathf.Abs(value) > 1e-4f ? 1f / value : 1f;

        static Transform Piece(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool castsShadow)
        {
            var part = GreyboxShapes.Part(type, name, parent, position, scale, material);
            var renderer = part.GetComponent<Renderer>();
            renderer.shadowCastingMode = castsShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return part.transform;
        }
    }
}
