using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>
    /// One freakshow artist's small part in the show while they are on the crew (#67, FA-4): some opening hype, a crowd
    /// reaction at the start, a line for the announcer and, for most, a favourite <see cref="TrickFamily"/> whose tricks
    /// get a little more hype. Plain data; every number is in <see cref="FreakshowTuning"/>. The list is
    /// <see cref="FreakshowActs.All"/>.
    /// </summary>
    public sealed class FreakshowAct
    {
        public FreakshowAct(CrewId artist, float openingHype, CrowdReaction reaction, string line)
        {
            Artist = artist;
            OpeningHype = openingHype;
            Reaction = reaction;
            Line = line ?? string.Empty;
        }

        public FreakshowAct(CrewId artist, float openingHype, CrowdReaction reaction, string line, TrickFamily favourite)
            : this(artist, openingHype, reaction, line)
        {
            HasFavourite = true;
            Favourite = favourite;
        }

        public CrewId Artist { get; }

        /// <summary>Hype the crowd gives at the start of a show while this artist is on the crew.</summary>
        public float OpeningHype { get; }

        /// <summary>The sound the crowd makes when this artist warms it up.</summary>
        public CrowdReaction Reaction { get; }

        /// <summary>Player-facing (English, CH-1) line for the announcer when this artist opens the show.</summary>
        public string Line { get; }

        /// <summary>False for the acts that only help at the start (the fortune teller, the hypnotist, the horse, the clown).</summary>
        public bool HasFavourite { get; }

        /// <summary>The trick family this artist's act adds to; only meaningful when <see cref="HasFavourite"/>.</summary>
        public TrickFamily Favourite { get; }
    }
}
