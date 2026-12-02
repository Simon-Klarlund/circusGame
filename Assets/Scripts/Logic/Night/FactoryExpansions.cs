namespace CircusGame.Night
{
    /// <summary>Which one-time back room expansions the crew has bought (#38). Server owns it; clients load the mask.</summary>
    public sealed class FactoryExpansions
    {
        public Expansion Owned { get; private set; }

        public int Mask => (int)Owned;

        public bool Has(Expansion expansion) => expansion != Expansion.None && (Owned & expansion) == expansion;

        /// <summary>Marks an expansion as bought. Returns false if the crew already had it.</summary>
        public bool Unlock(Expansion expansion)
        {
            if (expansion == Expansion.None || Has(expansion))
            {
                return false;
            }

            Owned |= expansion;
            return true;
        }

        /// <summary>Replaces the owned set with a mask received from the server. Unknown bits are dropped.</summary>
        public void Load(int mask) =>
            Owned = (Expansion)(mask & (int)(Expansion.RollingMachine | Expansion.BiggerRack | Expansion.SecretRoom | Expansion.CigarBench | Expansion.BigTopRoom));
    }
}
