using System;

namespace CircusGame.Economy
{
    /// <summary>
    /// What is in the crew's shared wallet, in lei: dirty money from the night (selling cigarettes) and clean money
    /// that has been laundered or earned legally. Immutable; <see cref="SharedWallet"/> hands out a new one on every change.
    /// </summary>
    public readonly struct WalletBalance : IEquatable<WalletBalance>
    {
        public WalletBalance(long dirty, long clean)
        {
            if (dirty < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(dirty), dirty, "Beløbet kan ikke være negativt.");
            }

            if (clean < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(clean), clean, "Beløbet kan ikke være negativt.");
            }

            Dirty = dirty;
            Clean = clean;
        }

        /// <summary>Black money (sorte penge) from the night shift. Has to be laundered before it is clean.</summary>
        public long Dirty { get; }

        /// <summary>Clean money (rene penge).</summary>
        public long Clean { get; }

        /// <summary>Dirty plus clean; stops at <see cref="long.MaxValue"/> instead of wrapping around.</summary>
        public long Total => Dirty > long.MaxValue - Clean ? long.MaxValue : Dirty + Clean;

        public static WalletBalance Empty => default;

        public bool Equals(WalletBalance other) => Dirty == other.Dirty && Clean == other.Clean;

        public override bool Equals(object obj) => obj is WalletBalance other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Dirty, Clean);

        public static bool operator ==(WalletBalance left, WalletBalance right) => left.Equals(right);

        public static bool operator !=(WalletBalance left, WalletBalance right) => !left.Equals(right);

        public override string ToString() => $"dirty {Dirty} lei, clean {Clean} lei";
    }
}
