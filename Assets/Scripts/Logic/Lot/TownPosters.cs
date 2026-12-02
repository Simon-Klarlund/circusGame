namespace CircusGame.Lot
{
    /// <summary>
    /// The crew's first trip into town (LOT-8, SH-1): a new game hands the crew a few posters, and anyone can hang one at a
    /// free poster spot. Every poster that hangs brings more people to the shows in this town (a fill bonus). Not a start
    /// lock: the show can play with fewer posters, only to a thinner crowd. The posters are the crew's, not one
    /// player's (LOT-8b). Engine-free; the host owns it in <c>LotSetupNetwork</c>.
    /// </summary>
    public sealed class TownPosters
    {
        /// <summary>Number of fixed poster spots around town; the runtime places them.</summary>
        public const int SpotCount = 5;

        readonly LotSetupTuning m_Tuning;

        public TownPosters(LotSetupTuning tuning = null)
        {
            m_Tuning = tuning ?? LotSetupTuning.Default;
        }

        /// <summary>Posters the crew still has to hang.</summary>
        public int Left { get; private set; }

        /// <summary>One bit per spot that has a poster.</summary>
        public byte HungMask { get; private set; }

        public int Hung
        {
            get
            {
                var count = 0;
                for (var i = 0; i < SpotCount; i++)
                {
                    if (IsHung(i))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Extra share of seats filled at every show in this town (0.05 per poster by default).</summary>
        public double FillBonus => Hung * m_Tuning.PosterFillBonus;

        public bool IsHung(int spot) => spot >= 0 && spot < SpotCount && (HungMask & (1 << spot)) != 0;

        /// <summary>True when a poster can go up at this spot now.</summary>
        public bool CanHang(int spot) => Left > 0 && spot >= 0 && spot < SpotCount && !IsHung(spot);

        /// <summary>A new game: the crew gets its posters and the town is bare.</summary>
        public void HandOut()
        {
            Left = m_Tuning.PostersPerGame;
            HungMask = 0;
        }

        /// <summary>No posters at all (sessions that skip the arrival, or a stopped session).</summary>
        public void Reset()
        {
            Left = 0;
            HungMask = 0;
        }

        public bool TryHang(int spot)
        {
            if (!CanHang(spot))
            {
                return false;
            }

            HungMask |= (byte)(1 << spot);
            Left--;
            return true;
        }

        /// <summary>Copies the host's state on a client.</summary>
        public void SetState(int left, byte hungMask)
        {
            Left = left < 0 ? 0 : left;
            HungMask = (byte)(hungMask & ((1 << SpotCount) - 1));
        }
    }
}
