using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>Player-facing lines (English, CH-1) for town tastes and bored audiences (#105).</summary>
    public static class AudienceTexts
    {
        /// <summary>The note on the result board after a show (TA-5). Empty when there is nothing worth saying.</summary>
        public static string ResultNote(string townId, IReadOnlyDictionary<TrickType, int> shown, AudienceMemory memory)
        {
            var taste = TownTaste.For(townId);
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(taste.Line))
            {
                parts.Add(taste.Line);
            }

            TrickType? tired = null;
            var tiredValue = memory.Tuning.BoredNoteBelow;
            var fresh = 0;
            foreach (var pair in shown)
            {
                if (TrickFamilies.IsFixedStep(pair.Key))
                {
                    continue;
                }

                var bored = memory.BoredMultiplier(townId, pair.Key);
                if (bored < tiredValue)
                {
                    tiredValue = bored;
                    tired = pair.Key;
                }

                if (memory.TimesSeen(townId, pair.Key) == 0)
                {
                    fresh++;
                }
            }

            if (tired.HasValue)
            {
                parts.Add($"The audience has seen \"{ShowTexts.Trick(tired.Value)}\" before and yawns.");
            }

            if (fresh > 0)
            {
                parts.Add(fresh == 1 ? "One trick new to the town got extra cheers." : $"{fresh} tricks new to the town got extra cheers.");
            }

            return string.Join(" ", parts);
        }

        /// <summary>Said once in a show the first time the audience shows it has seen a trick before (TA-4).</summary>
        public static string BoredCallout(TrickType trick) => $"The audience yawns: they have seen \"{ShowTexts.Trick(trick)}\" before.";
    }
}
