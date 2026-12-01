using System;

namespace CircusGame.Character
{
    /// <summary>
    /// The dress-up part of a look: face paint, costume and hat (each with a colour), one accessory and a face tattoo.
    /// Packed into one <see cref="ulong"/>, one byte each: paint, paint colour, costume, costume colour, hat, hat colour,
    /// accessory and face tattoo. It travels beside the older slider and choice bits of <c>CharacterAppearance</c>.
    /// The low four bytes are the original changing-room format (Q29), so a zero value or an old 32-bit value still
    /// means the same look. The face tattoo (#55, FG-4) took the last spare byte; save format 3 already stored all
    /// 64 bits and that byte was always zero, so old saves read as "no tattoo" and the format number did not change.
    /// The ulong is now full: a new field needs a wider value and a new save format. Engine-free so the packing can be
    /// tested with plain dotnet.
    /// </summary>
    public readonly struct AppearanceExtras : IEquatable<AppearanceExtras>
    {
        public const int FacePaintCount = 9;
        public const int CostumeCount = 7;
        public const int HatCount = 8;
        public const int AccessoryCount = 7;
        public const int FaceTattooCount = 6;

        /// <summary>How many accent colours paint, costume and hat can have (colours live in the runtime palette).</summary>
        public const int ColorCount = 8;

        const int k_PaintByte = 0;
        const int k_PaintColorByte = 1;
        const int k_CostumeByte = 2;
        const int k_CostumeColorByte = 3;
        const int k_HatByte = 4;
        const int k_HatColorByte = 5;
        const int k_AccessoryByte = 6;
        const int k_FaceTattooByte = 7;

        /// <summary>Danish names for the wardrobe, in enum order.</summary>
        public static readonly string[] FacePaintNames =
        {
            "Ingen", "Klovnehvid", "Trist pierrot", "Tigerstriber", "Tegnet overskæg", "Stjerne om øjet",
            "Harlekin", "Dødningehoved", "Røde kinder",
        };

        public static readonly string[] CostumeNames =
        {
            "Hverdag", "Direktørfrakke", "Stribet strongman", "Palietvest", "Klovnedragt", "Akrobattrikot", "Tryllekappe",
        };

        public static readonly string[] HatNames =
        {
            "Ingen", "Høj hat", "Bowlerhat", "Fez", "Klovnehat", "Kasket", "Strikhue", "Papirkrone",
        };

        public static readonly string[] AccessoryNames =
        {
            "Intet", "Monokel", "Runde briller", "Øjenklap", "Butterfly", "Halstørklæde", "Guldørering",
        };

        public static readonly string[] ColorNames = { "Rød", "Blå", "Sort", "Guld", "Grøn", "Lilla", "Hvid", "Brun" };

        readonly ulong m_Packed;

        AppearanceExtras(ulong packed)
        {
            m_Packed = packed;
        }

        /// <summary>No face paint, everyday clothes, no hat, no accessory.</summary>
        public static AppearanceExtras None => new AppearanceExtras(0UL);

        /// <summary>The raw bits, for sending over the network and saving.</summary>
        public ulong Packed => m_Packed;

        public FacePaint Paint => (FacePaint)Byte(k_PaintByte);

        /// <summary>Accent colour index of the face paint, 0 to <see cref="ColorCount"/> - 1.</summary>
        public int PaintColor => Byte(k_PaintColorByte);

        public Costume Costume => (Costume)Byte(k_CostumeByte);

        /// <summary>Main colour index of the costume, 0 to <see cref="ColorCount"/> - 1.</summary>
        public int CostumeColor => Byte(k_CostumeColorByte);

        public Hat Hat => (Hat)Byte(k_HatByte);

        /// <summary>Colour index of the hat, 0 to <see cref="ColorCount"/> - 1.</summary>
        public int HatColor => Byte(k_HatColorByte);

        public Accessory Accessory => (Accessory)Byte(k_AccessoryByte);

        /// <summary>
        /// The prison tattoo on the face (#55). Only the host hands one out (the jail's tattoo artist); the wardrobe can
        /// take it off but never put one on, see <see cref="FaceTattooLedger"/>.
        /// </summary>
        public FaceTattoo FaceTattoo => (FaceTattoo)Byte(k_FaceTattooByte);

        /// <summary>
        /// True when the player wears face paint, a costume or a circus hat. Show systems can ask this for a flavour
        /// bonus. Everyday hats (cap, beanie) and accessories don't count.
        /// </summary>
        public bool IsDressedUp => Paint != FacePaint.None || Costume != Costume.Everyday || IsCircusHat(Hat);

        /// <summary>Hats that belong in the ring rather than on the street.</summary>
        public static bool IsCircusHat(Hat hat) => hat == Hat.TopHat || hat == Hat.Fez || hat == Hat.ClownCone || hat == Hat.PaperCrown;

        /// <summary>Rebuilds extras from network or save data. Every byte is clamped, so a bad client can't index outside a palette.</summary>
        public static AppearanceExtras FromPacked(ulong packed)
        {
            ulong clean = 0;
            clean = Set(clean, k_PaintByte, Raw(packed, k_PaintByte), FacePaintCount);
            clean = Set(clean, k_PaintColorByte, Raw(packed, k_PaintColorByte), ColorCount);
            clean = Set(clean, k_CostumeByte, Raw(packed, k_CostumeByte), CostumeCount);
            clean = Set(clean, k_CostumeColorByte, Raw(packed, k_CostumeColorByte), ColorCount);
            clean = Set(clean, k_HatByte, Raw(packed, k_HatByte), HatCount);
            clean = Set(clean, k_HatColorByte, Raw(packed, k_HatColorByte), ColorCount);
            clean = Set(clean, k_AccessoryByte, Raw(packed, k_AccessoryByte), AccessoryCount);
            clean = Set(clean, k_FaceTattooByte, Raw(packed, k_FaceTattooByte), FaceTattooCount);
            return new AppearanceExtras(clean);
        }

        public AppearanceExtras WithPaint(FacePaint paint) => With(k_PaintByte, (int)paint, FacePaintCount);

        public AppearanceExtras WithPaintColor(int color) => With(k_PaintColorByte, color, ColorCount);

        public AppearanceExtras WithCostume(Costume costume) => With(k_CostumeByte, (int)costume, CostumeCount);

        public AppearanceExtras WithCostumeColor(int color) => With(k_CostumeColorByte, color, ColorCount);

        public AppearanceExtras WithHat(Hat hat) => With(k_HatByte, (int)hat, HatCount);

        public AppearanceExtras WithHatColor(int color) => With(k_HatColorByte, color, ColorCount);

        public AppearanceExtras WithAccessory(Accessory accessory) => With(k_AccessoryByte, (int)accessory, AccessoryCount);

        public AppearanceExtras WithFaceTattoo(FaceTattoo tattoo) => With(k_FaceTattooByte, (int)tattoo, FaceTattooCount);

        /// <summary>
        /// A random dress-up look, for the "Tilfældig" button. Half the time no hat and no accessory, so random
        /// characters don't all look like walking costume shops. Never a face tattoo: those only come from the jail.
        /// </summary>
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
                .WithCostumeColor(random.Next(ColorCount))
                .WithHat(random.Next(2) == 0 ? Hat.None : (Hat)random.Next(HatCount))
                .WithHatColor(random.Next(ColorCount))
                .WithAccessory(random.Next(2) == 0 ? Accessory.None : (Accessory)random.Next(AccessoryCount));
        }

        AppearanceExtras With(int index, int value, int count) => new AppearanceExtras(Set(m_Packed, index, value, count));

        int Byte(int index) => Raw(m_Packed, index);

        static int Raw(ulong packed, int index) => (int)((packed >> (index * 8)) & 0xFF);

        static ulong Set(ulong packed, int index, int value, int count)
        {
            var clamped = value < 0 ? 0UL : value >= count ? (ulong)(count - 1) : (ulong)value;
            var shift = index * 8;
            return (packed & ~(0xFFUL << shift)) | (clamped << shift);
        }

        public bool Equals(AppearanceExtras other) => m_Packed == other.m_Packed;

        public override bool Equals(object obj) => obj is AppearanceExtras other && Equals(other);

        public override int GetHashCode() => m_Packed.GetHashCode();

        public static bool operator ==(AppearanceExtras left, AppearanceExtras right) => left.Equals(right);

        public static bool operator !=(AppearanceExtras left, AppearanceExtras right) => !left.Equals(right);
    }
}
