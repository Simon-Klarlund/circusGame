using System.Collections.Generic;

namespace CircusGame.Show
{
    /// <summary>
    /// What the freakshow artists on the crew give one show at its start (#67, FA-4): the hype (already capped), one line
    /// for the announcer and the crowd reactions to play. Made by <see cref="FreakshowActs.Opening"/>.
    /// </summary>
    public sealed class FreakshowOpening
    {
        public static readonly FreakshowOpening None = new FreakshowOpening(0f, string.Empty, new CrowdReaction[0]);

        public FreakshowOpening(float hype, string line, IReadOnlyList<CrowdReaction> reactions)
        {
            Hype = hype;
            Line = line ?? string.Empty;
            Reactions = reactions ?? new CrowdReaction[0];
        }

        public float Hype { get; }

        /// <summary>English line for the announcer, empty when no artist is on the crew.</summary>
        public string Line { get; }

        public IReadOnlyList<CrowdReaction> Reactions { get; }

        public bool IsEmpty => Hype <= 0f && Line.Length == 0;
    }
}
