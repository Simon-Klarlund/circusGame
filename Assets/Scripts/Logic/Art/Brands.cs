using CircusGame.Night;

namespace CircusGame.Art
{
    /// <summary>
    /// A fictional brand for the grubby 1990s Eastern Europe of the game (#450): its name, the lines printed on a pack, its colours and
    /// logo shape. No real brands. Plain data; the meshes draw it.
    /// </summary>
    public sealed class Brand
    {
        public Brand(string id, string name, string[] lines, Rgb primary, Rgb secondary, Rgb accent, LogoShape logo)
        {
            Id = id;
            Name = name;
            Lines = lines;
            Primary = primary;
            Secondary = secondary;
            Accent = accent;
            Logo = logo;
        }

        public string Id { get; }

        /// <summary>The name as written, with Romanian letters.</summary>
        public string Name { get; }

        /// <summary>The name split over one or two lines for a small face such as a pack.</summary>
        public string[] Lines { get; }

        /// <summary>The main colour of the pack, can or sign.</summary>
        public Rgb Primary { get; }

        /// <summary>The lettering and trim colour, readable on <see cref="Primary"/>.</summary>
        public Rgb Secondary { get; }

        public Rgb Accent { get; }

        public LogoShape Logo { get; }
    }

    /// <summary>
    /// The brands in the game (#450): a cigarette brand per blend (plain, cherry, chili, wizard dust), a beer, the make of the truck, the
    /// make of the cars on the road and the crew's own circus name for the sign on the truck.
    /// </summary>
    public static class Brands
    {
        /// <summary>The plain blend: named after the river Braila sits on.</summary>
        public static readonly Brand Dunarea = new Brand("dunarea", "Dunărea", new[] { "DUNĂREA" },
            new Rgb(0.18f, 0.33f, 0.60f), Rgb.Cream, Rgb.Gold, LogoShape.Wave);

        /// <summary>The cherry blend: the crew's own light cigarette.</summary>
        public static readonly Brand LazarLights = new Brand("lazar-lights", "Lazar Lights", new[] { "LAZAR", "LIGHTS" },
            new Rgb(0.86f, 0.38f, 0.52f), Rgb.Cream, Rgb.Red, LogoShape.Star);

        /// <summary>The chili blend: named after the Bărăgan plain, hot and golden.</summary>
        public static readonly Brand BaraganGold = new Brand("baragan-gold", "Bărăgan Gold", new[] { "BĂRĂGAN", "GOLD" },
            new Rgb(0.74f, 0.17f, 0.12f), Rgb.Gold, Rgb.Black, LogoShape.Diamond);

        /// <summary>The wizard dust blend: sold as a "sorcerer's" cigarette.</summary>
        public static readonly Brand Vrajitor = new Brand("vrajitor", "Vrăjitor", new[] { "VRĂJITOR" },
            new Rgb(0.42f, 0.26f, 0.70f), Rgb.Gold, Rgb.Cream, LogoShape.Ring);

        /// <summary>The beer: a brown bear on a brown can.</summary>
        public static readonly Brand UrsulBrun = new Brand("ursul-brun", "Ursul Brun", new[] { "URSUL", "BRUN" },
            new Rgb(0.46f, 0.26f, 0.12f), Rgb.Cream, Rgb.Gold, LogoShape.Bear);

        /// <summary>The make of the truck, named after the mountains. The badge goes on the grille.</summary>
        public static readonly Brand Carpatica = new Brand("carpatica", "Carpatica", new[] { "CARPATICA" },
            Rgb.Chrome, Rgb.Black, Rgb.Red, LogoShape.Mountains);

        /// <summary>The make of the cars and vans on the road.</summary>
        public static readonly Brand Cerbul = new Brand("cerbul", "Cerbul", new[] { "CERBUL" },
            Rgb.Chrome, Rgb.Black, Rgb.Red, LogoShape.Diamond);

        /// <summary>The crew's circus, as painted on the truck's sign.</summary>
        public static readonly Brand CircusLazar = new Brand("circul-lazar", "Circul Lazar", new[] { "CIRCUL", "LAZAR" },
            Rgb.Red, Rgb.Cream, Rgb.Gold, LogoShape.Star);

        /// <summary>The rolling-paper booklet (#468): "Foiță Dunărea", the papers of the river brand.</summary>
        public static readonly Brand RollingPapers = new Brand("foita-dunarea", "Foiță Dunărea", new[] { "FOIȚĂ", "DUNĂREA" },
            new Rgb(0.35f, 0.50f, 0.70f), Rgb.Cream, Rgb.Gold, LogoShape.Wave);

        /// <summary>The police car's door lettering.</summary>
        public const string PoliceText = "POLITIA";

        /// <summary>The stencil on a crate of rolling paper ("paper").</summary>
        public const string PaperStencil = "HÂRTIE";

        /// <summary>The label on a seed packet ("seeds").</summary>
        public const string SeedText = "SEMINȚE";

        /// <summary>Braila's plate, the first number and the crew's letters.</summary>
        public const string PlateText = "BR 07 LAZ";

        public static readonly Brand[] Cigarettes = { Dunarea, LazarLights, BaraganGold, Vrajitor };

        /// <summary>The cigarette brand that goes with a blend.</summary>
        public static Brand ForAdditive(Additive additive)
        {
            switch (additive)
            {
                case Additive.Cherry:
                    return LazarLights;
                case Additive.Chili:
                    return BaraganGold;
                case Additive.WizardDust:
                    return Vrajitor;
                default:
                    return Dunarea;
            }
        }
    }
}
