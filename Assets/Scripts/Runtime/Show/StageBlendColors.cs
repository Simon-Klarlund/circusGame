using CircusGame.Night;
using UnityEngine;

namespace CircusGame.Show
{
    /// <summary>
    /// Grey-box colours for blends in the show (SC-5): the smoke ring and the pack in your hand are tinted by the blend,
    /// so you can see what someone smokes without new art. A bad batch is a sickly grey-green whatever was in it.
    /// </summary>
    static class StageBlendColors
    {
        static readonly Color k_PlainSmoke = new Color(0.88f, 0.88f, 0.90f);
        static readonly Color k_CherrySmoke = new Color(1f, 0.62f, 0.78f);
        static readonly Color k_ChiliSmoke = new Color(0.95f, 0.36f, 0.24f);
        static readonly Color k_WizardSmoke = new Color(0.70f, 0.48f, 1f);
        static readonly Color k_BadBatchSmoke = new Color(0.55f, 0.66f, 0.38f);

        static readonly Color k_PlainPack = new Color(0.85f, 0.15f, 0.12f);
        static readonly Color k_CherryPack = new Color(0.95f, 0.45f, 0.62f);
        static readonly Color k_ChiliPack = new Color(0.95f, 0.48f, 0.08f);
        static readonly Color k_WizardPack = new Color(0.48f, 0.28f, 0.82f);

        /// <summary>Index for caching one material per look: 0 to 3 by blend, 4 for a bad batch.</summary>
        public const int Count = 5;

        public static int Index(Additive additive, int quality)
        {
            if (ShowDirector.Blends.IsBadBatch(quality))
            {
                return 4;
            }

            var index = (int)additive;
            return index >= 0 && index < 4 ? index : 0;
        }

        public static Color Smoke(int index)
        {
            switch (index)
            {
                case 1: return k_CherrySmoke;
                case 2: return k_ChiliSmoke;
                case 3: return k_WizardSmoke;
                case 4: return k_BadBatchSmoke;
                default: return k_PlainSmoke;
            }
        }

        public static Color Pack(int index)
        {
            switch (index)
            {
                case 1: return k_CherryPack;
                case 2: return k_ChiliPack;
                case 3: return k_WizardPack;
                case 4: return Color.Lerp(k_PlainPack, k_BadBatchSmoke, 0.6f);
                default: return k_PlainPack;
            }
        }

        /// <summary>One tinted copy of <paramref name="baseMaterial"/> per look, made by <paramref name="color"/>.</summary>
        public static Material[] Materials(Material baseMaterial, System.Func<int, Color> color, string name)
        {
            var materials = new Material[Count];
            for (var i = 0; i < Count; i++)
            {
                materials[i] = GreyboxShapes.Tinted(baseMaterial, color(i), $"{name} {i}");
            }

            return materials;
        }
    }
}
