using System.Collections.Generic;
using UnityEngine;

namespace CircusGame.Stage
{
    /// <summary>
    /// Every scrap part in the first stage builder (issue #26). Sizes are in 0.25 m units; sizes and masses are
    /// guesses to be tuned after playtests.
    /// </summary>
    public static class StagePartCatalog
    {
        static readonly StagePartDefinition[] s_All =
        {
            new StagePartDefinition(StagePartKind.Platform, "Platform", "2 × 2 m gulv. Q/E gør den længere.",
                new Vector3Int(8, 1, 8), 0, 4, StageMount.Stand, true, 40f),
            new StagePartDefinition(StagePartKind.Pole, "Stang", "Stillads-stang at bygge i højden med.",
                new Vector3Int(1, 8, 1), 1, 4, StageMount.Stand, true, 10f),
            new StagePartDefinition(StagePartKind.Crate, "Kasse", "1 m kasse. Kan stables.",
                new Vector3Int(4, 4, 4), -1, 1, StageMount.Stand, true, 25f),
            new StagePartDefinition(StagePartKind.Stairs, "Trappe", "Går 1 m op. Toppen kan bære.",
                new Vector3Int(4, 4, 8), -1, 1, StageMount.Stand, true, 30f),
            new StagePartDefinition(StagePartKind.Ladder, "Stige", "Kan klatres (W). Står på gulvet eller en platform.",
                new Vector3Int(4, 8, 1), 1, 3, StageMount.Stand, false, 8f),
            new StagePartDefinition(StagePartKind.Rope, "Reb", "Klatres helt op (W). Hænger under en platform.",
                new Vector3Int(1, 8, 1), 1, 4, StageMount.Hang, false, 2f),
            new StagePartDefinition(StagePartKind.Swing, "Gynge", "Grib sædet, spring fremad med mellemrum. Hænger under en platform.",
                new Vector3Int(4, 8, 2), 1, 3, StageMount.Hang, false, 8f),
            new StagePartDefinition(StagePartKind.Ring, "Ring", "Ring på fod at hoppe igennem.",
                new Vector3Int(6, 8, 1), -1, 1, StageMount.Stand, false, 12f),
            new StagePartDefinition(StagePartKind.Trampoline, "Trampolin", "Hop op på den. Hold mellemrum for at hoppe højere.",
                new Vector3Int(8, 2, 8), -1, 1, StageMount.Stand, false, 30f),
            new StagePartDefinition(StagePartKind.SmokeVent, "Røgventil", "Puster røg op.",
                new Vector3Int(4, 2, 4), -1, 1, StageMount.Stand, false, 20f),
        };

        public static IReadOnlyList<StagePartDefinition> All => s_All;

        public static int Count => s_All.Length;

        public static bool IsKnown(StagePartKind kind) => (int)kind >= 0 && (int)kind < s_All.Length;

        public static StagePartDefinition Get(StagePartKind kind) => s_All[(int)kind];
    }
}
