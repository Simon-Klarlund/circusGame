using System;
using System.Collections.Generic;
using CircusGame.Night;
using CircusGame.Vehicles;

namespace CircusGame.Economy
{
    /// <summary>
    /// The items the phone shop sells. What each item does in the show or at night is hooked up by those systems
    /// (they look the item up by id in <see cref="CrewItems"/>), so for now buying one only records that the crew
    /// owns it.
    /// </summary>
    public sealed class ShopCatalog
    {
        readonly List<ShopItem> m_Items;
        readonly Dictionary<string, ShopItem> m_ById;

        public ShopCatalog(IEnumerable<ShopItem> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            m_Items = new List<ShopItem>();
            m_ById = new Dictionary<string, ShopItem>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (item == null)
                {
                    throw new ArgumentException("Kataloget indeholder en tom vare.", nameof(items));
                }

                if (m_ById.ContainsKey(item.Id))
                {
                    throw new ArgumentException($"Varen '{item.Id}' står to gange i kataloget.", nameof(items));
                }

                m_Items.Add(item);
                m_ById.Add(item.Id, item);
            }
        }

        public IReadOnlyList<ShopItem> Items => m_Items;

        public bool TryGet(string id, out ShopItem item)
        {
            if (id == null)
            {
                item = null;
                return false;
            }

            return m_ById.TryGetValue(id, out item);
        }

        /// <summary>
        /// The shop's first 6 items, decided in M4-3 (docs/milestone-4.md, section 6), plus truck level 2 (LB-1, #76) and the three crew hires (CR-1).
        /// Prices are guesses. More items come later; proposals are in docs/phone-shop.md.
        /// </summary>
        public static ShopCatalog CreateBraila() => new ShopCatalog(new[]
        {
            new ShopItem(StableLadderId, "Stabil stige", "Svajer 40 % mindre, så den er lettere at holde.", 150, ShopItemKind.Tool, 1),
            new ShopItem(TallLadderId, "Høj stige", "2 trin mere. Springet giver mere, men den svajer mere.", 200, ShopItemKind.Tool, 1),
            new ShopItem(PostersId, "Plakater i byen", "+1 stjerne ry til næste show.", 60, ShopItemKind.Consumable, 0),
            new ShopItem(ExtraBenchId, "Ekstra bænk", "+6 pladser i teltet: flere tilskuere og mere billetsalg. Kan købes 2 gange.", 250, ShopItemKind.Upgrade, 2),
            new ShopItem(BiggerStashId, "Større gemt kasse", "Lastbilens gemte kasse går fra 6 til 10 pakker.", 300, ShopItemKind.Upgrade, 1),
            new ShopItem(CrewCoffeeId, "Kaffe til crewet", "Hele crewet bliver mindre trætte.", 40, ShopItemKind.Consumable, 0),
            // Crew to hire (CR-1, CR-2): clean money, like everything in the shop (M4-2). Stefan is there from the intro.
            new ShopItem(CrewRoster.ShopItemId(CrewId.Mouse), "Ansæt Musen", "Billig og ikke særlig god: ruller hurtigt, men cirka halvdelen falder fra hinanden.", CrewRoster.MousePrice, ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.BlindMan), "Ansæt Den blinde mand", "Stabile hænder og jævnt arbejde ved stationerne.", CrewRoster.BlindManPrice, ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.SnakeMan), "Ansæt Slangemennesket", "Folder sig ind i hjørnerne: hurtig ved stationerne, lidt løse hænder.", CrewRoster.SnakeManPrice, ShopItemKind.Crew, 1),
            new ShopItem(TruckLevelTwoId, "Lastbil niveau 2", "Større gemt kasse (12 pakker, 16 udvidet), hurtigere og ny maling. Skal til for at forlade Braila.", 1200, ShopItemKind.Upgrade, 1),
            // Back room expansions (#38, UD-1 to UD-3): clean money like everything in the shop (UD-4), bought once.
            new ShopItem(RollingMachineId, "Rullemaskine", "Ny station ved rullebordet: ruller hurtigt og jævnt (kvalitet 50 til 75), også for crewet.", ExpansionTuning.MachinePrice, ShopItemKind.Expansion, 1),
            new ShopItem(BiggerRackId, "Større tørrestativ", "4 kroge mere (10 i alt), og bladene tørrer 25 % hurtigere.", ExpansionTuning.BiggerRackPrice, ShopItemKind.Expansion, 1),
            new ShopItem(SecretRoomId, "Hemmeligt rum", "En skjult hylde i bagrummet til 4 pakker, som politibjørnen aldrig tager. Bøden bliver mindre.", ExpansionTuning.SecretRoomPrice, ShopItemKind.Expansion, 1),
            // The cigar bench (#46, CG-1): the same kind of one-time expansion, so the early Braila economy is unchanged.
            new ShopItem(CigarBenchId, "Cigar bench", "A bench for wrapping home-grown dried leaves into cigars. Slow work, but one cigar sells for about a whole pack.", CigarTuning.BenchPrice, ShopItemKind.Expansion, 1),
            // Truck styling (#79, TR-1 to TR-4): looks and sound only, clean money like everything else.
            new ShopItem(PaintBlueId, "Maling: tivoliblå", "Lastbilen får et lag blå maling. Den sidste farve på listen vinder.", TruckStyleTuning.PaintPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(PaintGreenId, "Maling: flaskegrøn", "Lastbilen får et lag grøn maling. Den sidste farve på listen vinder.", TruckStyleTuning.PaintPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(PaintYellowId, "Maling: sennepsgul", "Lastbilen får et lag gul maling. Den sidste farve på listen vinder.", TruckStyleTuning.PaintPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(TruckSignId, "Håndmalet cirkusskilt", "Et skilt på begge sider af lastbilen. Pænt og lidt skævt.", TruckStyleTuning.SignPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(TruckLightsId, "Lyskæde på ladet", "Små pærer langs ladet, så lastbilen ligner en fest.", TruckStyleTuning.LightsPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(TruckHornId, "Cirkushorn", "Hornet (V) lyder som en gammel cirkustrompet.", TruckStyleTuning.HornPrice, ShopItemKind.Cosmetic, 1),
        });

        // Ids other systems look up to apply an item's effect.
        public const string StableLadderId = "stable_ladder";
        public const string TallLadderId = "tall_ladder";
        public const string PostersId = "posters";
        public const string ExtraBenchId = "extra_bench";
        public const string BiggerStashId = "bigger_stash";
        public const string CrewCoffeeId = "crew_coffee";
        public const string TruckLevelTwoId = "truck_level_2";
        public const string RollingMachineId = "rolling_machine";
        public const string BiggerRackId = "bigger_rack";
        public const string SecretRoomId = "secret_room";
        public const string CigarBenchId = "cigar_bench";
        public const string PaintBlueId = "truck_paint_blue";
        public const string PaintGreenId = "truck_paint_green";
        public const string PaintYellowId = "truck_paint_yellow";
        public const string TruckSignId = "truck_sign";
        public const string TruckLightsId = "truck_lights";
        public const string TruckHornId = "truck_horn";
    }
}
