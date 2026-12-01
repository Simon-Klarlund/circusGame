using System;

namespace CircusGame.Character
{
    /// <summary>
    /// The changing-room part of a look: face paint and costume, each with a colour. Packed into one <see cref="uint"/>
    /// (one byte each: paint, paint colour, costume, costume colour) that travels beside the older slider and choice
    /// bits of <c>CharacterAppearance</c>. A zero value means no paint and everyday clothes, so looks saved before
    /// the changing room existed load unchanged. Engine-free so the packing can be tested with plain dotnet.
    /// </summary>
    public readonly struct AppearanceExtras : IEquatable<AppearanceExtras>
    {
        public const int FacePaintCount = 6;
        public const int CostumeCount = 4;

        /// <summary>How many accent colours the face paint and costume can have (colours live in the runtime palette).</summary>
        public const int ColorCount = 6;

        /// <summary>Danish names for the changing room.</summary>
        public static readonly string[] FacePaintNames = { "Ingen", "Klovnehvid", "Trist pierrot", "Tigerstriber", "Tegnet overskæg", "Stjerne om øjet" };
        public static readonly string[] CostumeNames = { "Hverdag", "Direktørfrakke", "Stribet strongman", "Palietvest" };
        public static readonly string[] ColorNames = { "Rød", "Blå", "Sort", "Guld", "Grøn", "Lilla" };

        readonly uint m_Packed;

        AppearanceExtras(uint packed)
        {
            m_Packed = packed;
        }

        /// <summary>No face paint, everyday clothes.</summary>
        public static AppearanceExtras None => new AppearanceExtras(0u);

        /// <summary>The raw bits, for sending over the network and saving.</summary>
        public uint Packed => m_Packed;

        public FacePaint Paint => (FacePaint)Byte(0);

        /// <summary>Accent colour index of the face paint, 0 to <see cref="ColorCount"/> - 1.</summary>
        public int PaintColor => Byte(1);

        public Costume Costume => (Costume)Byte(2);

        /// <summary>Main colour index of the costume, 0 to <see cref="ColorCount"/> - 1.</summary>
        public int CostumeColor => Byte(3);

        /// <summary>True when the player wears face paint or a costume. Show systems can ask this for a flavour bonus.</summary>
        public bool IsDressedUp => Paint != FacePaint.None || Costume != Costume.Everyday;

        /// <summary>Rebuilds extras from network or save data. Every byte is clamped, so a bad client can't index outside a palette.</summary>
        public static AppearanceExtras FromPacked(uint packed)
        {
            uint clean = 0;
            clean = Set(clean, 0, (int)(packed & 0xFF), FacePaintCount);
            clean = Set(clean, 1, (int)((packed >> 8) & 0xFF), ColorCount);
            clean = Set(clean, 2, (int)((packed >> 16) & 0xFF), CostumeCount);
            clean = Set(clean, 3, (int)((packed >> 24) & 0xFF), ColorCount);
            return new AppearanceExtras(clean);
        }

        public AppearanceExtras WithPaint(FacePaint paint) => new AppearanceExtras(Set(m_Packed, 0, (int)paint, FacePaintCount));

        public AppearanceExtras WithPaintColor(int color) => new AppearanceExtras(Set(m_Packed, 1, color, ColorCount));

        public AppearanceExtras WithCostume(Costume costume) => new AppearanceExtras(Set(m_Packed, 2, (int)costume, CostumeCount));

        public AppearanceExtras WithCostumeColor(int color) => new AppearanceExtras(Set(m_Packed, 3, color, ColorCount));

        /// <summary>A random changing-room look, for the "Tilfældig" button.</summary>
        public static AppearanceExtras Random(System.Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            return None
                .WithPaint((FacePaint)random.Next(FacePaintCount))
                .WithPaintColor(random.Next(ColorCount))
                .WithCostume((Costume)random.Next(CostumeCount))
                .WithCostumeColor(random.Next(ColorCount));
        }

        int Byte(int index) => (int)((m_Packed >> (index * 8)) & 0xFF);

        static uint Set(uint packed, int index, int value, int count)
        {
            var clamped = value < 0 ? 0u : value >= count ? (uint)(count - 1) : (uint)value;
            var shift = index * 8;
            return (packed & ~(0xFFu << shift)) | (clamped << shift);
        }

        public bool Equals(AppearanceExtras other) => m_Packed == other.m_Packed;

        public override bool Equals(object obj) => obj is AppearanceExtras other && Equals(other);

        public override int GetHashCode() => (int)m_Packed;

        public static bool operator ==(AppearanceExtras left, AppearanceExtras right) => left.Equals(right);

        public static bool operator !=(AppearanceExtras left, AppearanceExtras right) => !left.Equals(right);
    }
}
