using System;

namespace CircusGame.Night
{
    /// <summary>
    /// One thing a player can carry or a station can hold: a bundle of tobacco, a bowl of blend, a cigarette, a pack.
    /// Plain data so the factory rules can be tested without Unity. <see cref="Count"/> is how many portions a blend has
    /// left or how many cigarettes are in a pack; it is 1 for everything else.
    /// </summary>
    public readonly struct NightItem : IEquatable<NightItem>
    {
        public const int MaxQuality = 100;
        public const int MaxCount = byte.MaxValue;

        public static readonly NightItem Empty = default;

        public NightItem(NightItemKind kind, Additive additive = Additive.None, int quality = 0, int count = 1)
        {
            if (kind == NightItemKind.None || count <= 0)
            {
                this = default;
                return;
            }

            Kind = kind;
            Additive = additive;
            Quality = Math.Max(0, Math.Min(MaxQuality, quality));
            Count = Math.Min(MaxCount, count);
        }

        public NightItemKind Kind { get; }

        public Additive Additive { get; }

        /// <summary>0 to 100. Decides price and how well a cigarette holds together.</summary>
        public int Quality { get; }

        public int Count { get; }

        public bool IsEmpty => Kind == NightItemKind.None;

        /// <summary>The same item with a different count. A count of 0 or less gives <see cref="Empty"/>.</summary>
        public NightItem WithCount(int count) => new NightItem(Kind, Additive, Quality, count);

        /// <summary>Name shown to players (older kinds are still Danish, CH-1 moves them to English).</summary>
        public string DisplayName
        {
            get
            {
                switch (Kind)
                {
                    case NightItemKind.DriedTobacco:
                        return "Tørret tobak";
                    case NightItemKind.Blend:
                        return $"Blanding ({AdditiveName(Additive)}, {Count} portioner)";
                    case NightItemKind.RollingPaper:
                        return "Rullepapir";
                    case NightItemKind.Cigarette:
                        return $"Cigaret ({AdditiveName(Additive)}, kvalitet {Quality})";
                    case NightItemKind.Pack:
                        return $"Pakke med {Count} cigaretter ({AdditiveName(Additive)}, kvalitet {Quality})";
                    case NightItemKind.Seed:
                        return "Tobaksfrø";
                    case NightItemKind.FreshLeaves:
                        return $"Friske blade ({Count} bundter, kvalitet {Quality})";
                    case NightItemKind.Cigar:
                        return $"Cigar (quality {Quality})";
                    default:
                        return "Ingenting";
                }
            }
        }

        /// <summary>Danish name of an additive, lower case, for use inside sentences.</summary>
        public static string AdditiveName(Additive additive)
        {
            switch (additive)
            {
                case Additive.Cherry:
                    return "kirsebær";
                case Additive.Chili:
                    return "chili";
                case Additive.WizardDust:
                    return "troldmandsstøv";
                default:
                    return "ren tobak";
            }
        }

        public bool Equals(NightItem other) =>
            Kind == other.Kind && Additive == other.Additive && Quality == other.Quality && Count == other.Count;

        public override bool Equals(object obj) => obj is NightItem other && Equals(other);

        public override int GetHashCode() => ((int)Kind << 24) ^ ((int)Additive << 16) ^ (Quality << 8) ^ Count;

        public static bool operator ==(NightItem left, NightItem right) => left.Equals(right);

        public static bool operator !=(NightItem left, NightItem right) => !left.Equals(right);

        public override string ToString() => IsEmpty ? "Empty" : $"{Kind} {Additive} q{Quality} x{Count}";
    }
}
