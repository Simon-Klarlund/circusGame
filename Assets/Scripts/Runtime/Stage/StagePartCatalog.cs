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
            new StagePartDefinition(StagePartKind.Platform, "Platform", "2 × 2 m floor. Q/E makes it longer.",
                new Vector3Int(8, 1, 8), 0, 4, StageMount.Stand, true, 40f),
            new StagePartDefinition(StagePartKind.Pole, "Pole", "Scaffold pole for building upward.",
                new Vector3Int(1, 8, 1), 1, 4, StageMount.Stand, true, 10f),
            new StagePartDefinition(StagePartKind.Crate, "Crate", "1 m crate. Stackable.",
                new Vector3Int(4, 4, 4), -1, 1, StageMount.Stand, true, 25f),
            new StagePartDefinition(StagePartKind.Stairs, "Stairs", "Goes up 1 m. The top can hold weight.",
                new Vector3Int(4, 4, 8), -1, 1, StageMount.Stand, true, 30f),
            new StagePartDefinition(StagePartKind.Ladder, "Ladder", "Climbable (W). Stands on the floor or a platform.",
                new Vector3Int(4, 8, 1), 1, 3, StageMount.Stand, false, 8f),
            new StagePartDefinition(StagePartKind.Rope, "Rope", "Climb all the way up (W). Hangs under a platform.",
                new Vector3Int(1, 8, 1), 1, 4, StageMount.Hang, false, 2f),
            new StagePartDefinition(StagePartKind.Swing, "Swing", "Grab the seat, jump forward with Space. Hangs under a platform.",
                new Vector3Int(4, 8, 2), 1, 3, StageMount.Hang, false, 8f),
            new StagePartDefinition(StagePartKind.Ring, "Ring", "Ring on a stand to jump through.",
                new Vector3Int(6, 8, 1), -1, 1, StageMount.Stand, false, 12f),
            new StagePartDefinition(StagePartKind.Trampoline, "Trampoline", "Hop on it. Hold Space to jump higher.",
                new Vector3Int(8, 2, 8), -1, 1, StageMount.Stand, false, 30f),
            new StagePartDefinition(StagePartKind.SmokeVent, "Smoke vent", "Blows smoke upward.",
                new Vector3Int(4, 2, 4), -1, 1, StageMount.Stand, false, 20f),
        };

        public static IReadOnlyList<StagePartDefinition> All => s_All;

        public static int Count => s_All.Length;

        public static bool IsKnown(StagePartKind kind) => (int)kind >= 0 && (int)kind < s_All.Length;

        public static StagePartDefinition Get(StagePartKind kind) => s_All[(int)kind];
    }
}
