using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>Danish lines for town tastes and bored audiences (#105).</summary>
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
                parts.Add($"Publikum har set \"{ShowTexts.Trick(tired.Value)}\" før og gaber.");
            }

            if (fresh > 0)
            {
                parts.Add(fresh == 1 ? "Ét nyt trick for byen gav ekstra jubel." : $"{fresh} nye tricks for byen gav ekstra jubel.");
            }

            return string.Join(" ", parts);
        }

        /// <summary>Said once in a show the first time the audience shows it has seen a trick before (TA-4).</summary>
        public static string BoredCallout(TrickType trick) => $"Publikum gaber: \"{ShowTexts.Trick(trick)}\" har de set før.";
    }
}
