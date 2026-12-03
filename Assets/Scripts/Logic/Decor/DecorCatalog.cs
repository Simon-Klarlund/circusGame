using System.Collections.Generic;

namespace CircusGame.Decor
{
    /// <summary>The pieces the crew can build (#502). Every piece costs at least one of each material.</summary>
    public static class DecorCatalog
    {
        /// <summary>The circus name painted on the entrance gate.</summary>
        public const string CircusName = "Circul Lazar";

        static readonly DecorDefinition[] s_All =
        {
            new DecorDefinition(DecorKind.StringLights, DecorCategory.LightsAndFlags, "String lights", "Warm bulbs between two posts. They glow at night.",
                new DecorCost(2, 1, 1), 2.6f, 0.3f, 3f, true, false, false, 0),
            new DecorDefinition(DecorKind.Bunting, DecorCategory.LightsAndFlags, "Bunting", "A line of painted flags between two posts.",
                new DecorCost(1, 3, 2), 2.2f, 0.3f, 2f, false, false, false, 0),
            new DecorDefinition(DecorKind.Torch, DecorCategory.LightsAndFlags, "Torch", "A flame on a pole for the paths. It glows at night.",
                new DecorCost(2, 1, 1), 0.35f, 0.35f, 1.5f, true, false, false, 0),
            new DecorDefinition(DecorKind.EntranceGate, DecorCategory.SignsAndGate, "Entrance gate", "The portal with the circus name. One per lot.",
                new DecorCost(8, 6, 6), 2.6f, 0.4f, 12f, true, false, true, 1),
            new DecorDefinition(DecorKind.ArrowSign, DecorCategory.SignsAndGate, "Arrow sign", "Points the crowd to the tent.",
                new DecorCost(2, 1, 2), 0.9f, 0.2f, 1.5f, false, false, false, 0),
            new DecorDefinition(DecorKind.PosterColumn, DecorCategory.SignsAndGate, "Poster column", "A round column covered in show posters.",
                new DecorCost(2, 3, 3), 0.7f, 0.7f, 3f, false, true, false, 0),
            new DecorDefinition(DecorKind.Cage, DecorCategory.Freakshow, "Cage", "An iron cage for the curious. Nobody is inside.",
                new DecorCost(5, 1, 2), 1.2f, 1.0f, 5f, false, true, false, 0),
            new DecorDefinition(DecorKind.GlassCabinet, DecorCategory.Freakshow, "Glass cabinet", "Curiosities in jars behind glass.",
                new DecorCost(6, 2, 3), 0.8f, 0.5f, 5f, false, true, false, 0),
            new DecorDefinition(DecorKind.ArtistBanner, DecorCategory.Freakshow, "Artist banner", "A painted banner of one of the artists.",
                new DecorCost(2, 4, 4), 1.3f, 0.2f, 3f, false, false, false, 0),
            new DecorDefinition(DecorKind.HayBale, DecorCategory.Freakshow, "Hay bale", "Somewhere to sit, and it smells like a farm.",
                new DecorCost(1, 2, 1), 0.7f, 0.5f, 1f, false, true, false, 0),
        };

        public static IReadOnlyList<DecorDefinition> All => s_All;

        /// <summary>The definition of <paramref name="kind"/>, or null for a number no piece has.</summary>
        public static DecorDefinition Get(DecorKind kind)
        {
            var index = (int)kind;
            return index >= 0 && index < s_All.Length && s_All[index].Kind == kind ? s_All[index] : null;
        }

        /// <summary>The definition for a byte from the network, or null.</summary>
        public static DecorDefinition Get(byte kind) => Get((DecorKind)kind);
    }
}
