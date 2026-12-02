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
                    throw new ArgumentException("The catalog contains an empty item.", nameof(items));
                }

                if (m_ById.ContainsKey(item.Id))
                {
                    throw new ArgumentException($"The item '{item.Id}' appears twice in the catalog.", nameof(items));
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
        /// The shop's first 6 items, decided in M4-3 (docs/milestone-4.md, section 6), plus truck level 2 (LB-1, #76), the three crew hires (CR-1), the four later artists (CA-1) and the freakshow artists (FA-1).
        /// Prices are guesses. More items come later; proposals are in docs/phone-shop.md.
        /// </summary>
        public static ShopCatalog CreateBraila() => new ShopCatalog(new[]
        {
            new ShopItem(StableLadderId, "Steady ladder", "Sways 40% less, so it's easier to hold.", 150, ShopItemKind.Tool, 1),
            new ShopItem(TallLadderId, "Tall ladder", "2 more rungs. The jump scores more, but it sways more.", 200, ShopItemKind.Tool, 1),
            new ShopItem(PostersId, "Posters around town", "+1 star of fame for the next show.", 60, ShopItemKind.Consumable, 0),
            new ShopItem(ExtraBenchId, "Extra bench", "+6 seats in the tent: more spectators and more ticket sales. Can be bought twice.", 250, ShopItemKind.Upgrade, 2),
            new ShopItem(BiggerStashId, "Bigger hidden crate", "The truck's hidden crate goes from 6 to 10 packs.", 300, ShopItemKind.Upgrade, 1),
            new ShopItem(CrewCoffeeId, "Coffee for the crew", "The whole crew gets less tired.", 40, ShopItemKind.Consumable, 0),
            // Crew to hire (CR-1, CR-2): clean money, like everything in the shop (M4-2). Stefan is there from the intro.
            new ShopItem(CrewRoster.ShopItemId(CrewId.Mouse), "Hire the Mouse", "Cheap and not very good: rolls fast, but about half fall apart.", CrewRoster.MousePrice, ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.BlindMan), "Hire the Blind Man", "Steady hands and even work at the stations.", CrewRoster.BlindManPrice, ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.SnakeMan), "Hire the Contortionist", "Folds into the corners: fast at the stations, slightly loose hands.", CrewRoster.SnakeManPrice, ShopItemKind.Crew, 1),
            // The later artists (#62 to #65, CA-1, CA-2): dearer than the demo crew, so they come later in a run.
            new ShopItem(CrewRoster.ShopItemId(CrewId.Bear), "Hire the Bear", "Very fast at the stations at night, but sloppy: many of his cigarettes fall apart.", CrewRoster.Price(CrewId.Bear), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.Tiger), "Hire the Tiger", "Works no station. Guards the circus: the police bear sees less far at night.", CrewRoster.Price(CrewId.Tiger), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.Dwarf), "Hire the Dwarf", "An average worker who climbs inside the rolling machine: much faster there.", CrewRoster.Price(CrewId.Dwarf), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.FatMan), "Hire the Very Fat Man", "Slow at the stations and tires fast. Rumour has it the crowd could love him.", CrewRoster.Price(CrewId.FatMan), ShopItemKind.Crew, 1),
            // The approved freakshow artists (#67, FA-1, FA-2): later artists (M6), so dearer still; Crew items are never in the
            // "buy everything" target. The snake person is the Contortionist above.
            new ShopItem(CrewRoster.ShopItemId(CrewId.KnifeThrower), "Hire the Blind Knife Thrower", "Cuts paper by feel: fast at the stations, middling hands. On stage: knives around the stage tricks.", CrewRoster.Price(CrewId.KnifeThrower), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.TwoHeadedMan), "Hire the Two-Headed Man", "The heads take turns napping, so he tires half as fast. Two heads want two wages.", CrewRoster.Price(CrewId.TwoHeadedMan), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.CannonballMan), "Hire the Cannonball Man", "Very fast at the stations, and very sloppy. On stage: a bang for the ladder jumps.", CrewRoster.Price(CrewId.CannonballMan), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.FireEater), "Hire the Fire Eater (with a cold)", "Sneezes while he rolls: his cigarettes are anything from great to ruined. On stage: fire for the smoke tricks.", CrewRoster.Price(CrewId.FireEater), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.Fakir), "Hire the Fakir", "Slow at the stations, but hardly ever tires. On stage: calm on his bed of nails.", CrewRoster.Price(CrewId.Fakir), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.CigaretteWoman), "Hire the Woman with 40 Cigarettes", "The best hand-roller of all, but wants a big wage. On stage: helps the smoke tricks.", CrewRoster.Price(CrewId.CigaretteWoman), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.GlassStrongman), "Hire the Glass-Boned Strongman", "Careful, good hands, but never carries goods to the truck. On stage: the crowd holds its breath.", CrewRoster.Price(CrewId.GlassStrongman), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.FortuneTeller), "Hire the Fortune Teller", "Knows the blend before it is mixed: twice as fast at the blending bowl. On stage: predicts a good show.", CrewRoster.Price(CrewId.FortuneTeller), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.Hypnotist), "Hire the Hypnotist", "The rolling machine's rhythm puts him in a trance: quicker there. On stage: hypnotises the crowd.", CrewRoster.Price(CrewId.Hypnotist), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.SmallestHorse), "Hire the Smallest Horse in the World", "Works no station and carries nothing. The crowd adores it.", CrewRoster.Price(CrewId.SmallestHorse), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.TattooedGrandmother), "Hire the Tattooed Grandmother", "Steady old hands for good cigarettes, but she tires fast.", CrewRoster.Price(CrewId.TattooedGrandmother), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.Mime), "Hire the Mime", "Mimes the blend, then mixes it: quicker at the blending bowl. On stage: an invisible ladder.", CrewRoster.Price(CrewId.Mime), ShopItemKind.Crew, 1),
            new ShopItem(CrewRoster.ShopItemId(CrewId.Clown), "Hire the Clown Who Hates Children", "Quick, sloppy and sulky (tires fast). The grown-ups find him hilarious.", CrewRoster.Price(CrewId.Clown), ShopItemKind.Crew, 1),
            new ShopItem(TruckLevelTwoId, "Truck level 2", "Bigger hidden crate (12 packs, 16 expanded), faster, and fresh paint. Required to leave Braila.", 1200, ShopItemKind.Upgrade, 1),
            // Back room expansions (#38, UD-1 to UD-3): clean money like everything in the shop (UD-4), bought once.
            new ShopItem(BigTopRoomId, "Back room in the big top", "Moves the factory out of the caravan into a real back room: room to grow and dry tobacco and for every expansion below.", ExpansionTuning.BigTopRoomPrice, ShopItemKind.Expansion, 1),
            new ShopItem(RollingMachineId, "Rolling machine", "A new station at the rolling table: rolls fast and evenly (quality 50 to 75), for the crew too.", ExpansionTuning.MachinePrice, ShopItemKind.Expansion, 1),
            new ShopItem(BiggerRackId, "Bigger drying rack", "4 more hooks (10 in total), and leaves dry 25% faster.", ExpansionTuning.BiggerRackPrice, ShopItemKind.Expansion, 1),
            new ShopItem(SecretRoomId, "Secret room", "A hidden shelf in the back room for 4 packs the police bear never takes. The fine gets smaller.", ExpansionTuning.SecretRoomPrice, ShopItemKind.Expansion, 1),
            // The cigar bench (#46, CG-1): the same kind of one-time expansion, so the early Braila economy is unchanged.
            new ShopItem(CigarBenchId, "Cigar bench", "A bench for wrapping home-grown dried leaves into cigars. Slow work, but one cigar sells for about a whole pack.", CigarTuning.BenchPrice, ShopItemKind.Expansion, 1),
            // Truck styling (#79, TR-1 to TR-4): looks and sound only, clean money like everything else.
            new ShopItem(PaintBlueId, "Paint: fairground blue", "Gives the truck a coat of blue paint. The last color on the list wins.", TruckStyleTuning.PaintPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(PaintGreenId, "Paint: bottle green", "Gives the truck a coat of green paint. The last color on the list wins.", TruckStyleTuning.PaintPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(PaintYellowId, "Paint: mustard yellow", "Gives the truck a coat of yellow paint. The last color on the list wins.", TruckStyleTuning.PaintPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(TruckSignId, "Hand-painted circus sign", "A sign on both sides of the truck. Nice and a little crooked.", TruckStyleTuning.SignPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(TruckLightsId, "String lights on the bed", "Little bulbs along the truck bed, so it looks like a party.", TruckStyleTuning.LightsPrice, ShopItemKind.Cosmetic, 1),
            new ShopItem(TruckHornId, "Circus horn", "The horn (V) sounds like an old circus trumpet.", TruckStyleTuning.HornPrice, ShopItemKind.Cosmetic, 1),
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
        public const string BigTopRoomId = "big_top_room";
        public const string CigarBenchId = "cigar_bench";
        public const string PaintBlueId = "truck_paint_blue";
        public const string PaintGreenId = "truck_paint_green";
        public const string PaintYellowId = "truck_paint_yellow";
        public const string TruckSignId = "truck_sign";
        public const string TruckLightsId = "truck_lights";
        public const string TruckHornId = "truck_horn";
    }
}
