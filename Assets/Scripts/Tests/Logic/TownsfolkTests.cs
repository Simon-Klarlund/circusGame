using System;
using System.Linq;
using CircusGame.Abilities;
using CircusGame.Townsfolk;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TownsfolkTests
    {
        const ulong k_Host = 0;
        const ulong k_Friend = 1;

        static Townsperson Ordinary => Townsperson.Fisherman;

        // ---- Town-unique abilities in the catalog (NA-3) ----

        [Test]
        public void BrailaCharmIsAppendedLastAndTownUnique()
        {
            Assert.AreEqual(AbilityCatalog.All.Count - 1, AbilityCatalog.IndexOf(AbilityCatalog.BrailaCharm), "append only");
            Assert.IsTrue(AbilityCatalog.TryGet(AbilityCatalog.BrailaCharm, out var charm));
            Assert.IsTrue(charm.IsTownUnique);
            Assert.AreEqual(TourRoute.BrailaId, charm.TownId);
            Assert.AreEqual(AbilityEffectKind.SalesPrice, charm.Effect);
            Assert.AreEqual(AbilityTuning.BrailaCharmSalesBonus, charm.Magnitude);
            Assert.Less(charm.Magnitude, AbilityCatalog.All.First(a => a.Id == AbilityCatalog.SweetTalk).Magnitude, "a small bonus");
            Assert.IsFalse(charm.IsPrank);
            Assert.AreSame(charm, AbilityCatalog.TownAbilityFor(TourRoute.BrailaId));
        }

        [Test]
        public void OnlyBrailaHasATownAbilityForNow()
        {
            Assert.AreEqual(1, AbilityCatalog.All.Count(a => a.IsTownUnique));
            Assert.IsNull(AbilityCatalog.TownAbilityFor(null));
            Assert.IsNull(AbilityCatalog.TownAbilityFor(""));
            foreach (var city in TourRoute.CreateTour().Cities.Where(c => c.Id != TourRoute.BrailaId))
            {
                Assert.IsNull(AbilityCatalog.TownAbilityFor(city.Id), city.Id);
            }
        }

        [Test]
        public void TownUniqueAbilitiesAreNeverInTheRandomPools()
        {
            foreach (AbilityRarity rarity in Enum.GetValues(typeof(AbilityRarity)))
            {
                Assert.IsFalse(AbilityCatalog.PoolOf(rarity).Any(a => a.IsTownUnique), rarity.ToString());
            }
        }

        [Test]
        public void RandomRareGrantsNeverGiveTheCharmEvenWhenThePoolRepeats()
        {
            var inventories = new AbilityInventories(new Random(5));
            for (var i = 0; i < AbilityTuning.SlotCount; i++)
            {
                var outcome = inventories.GrantAbility(k_Host, AbilitySource.Delivery);
                Assert.AreNotEqual(AbilityCatalog.BrailaCharm, outcome.Ability.Id);
            }

            var random = new Random(9);
            for (var i = 0; i < 500; i++)
            {
                Assert.IsFalse(AbilityCatalog.Pick(AbilityRarity.Rare, random).IsTownUnique);
            }
        }

        [Test]
        public void GrantSpecificGivesTheNamedAbilityToThatPlayerOnly()
        {
            var inventories = new AbilityInventories(new Random(1));
            var outcome = inventories.GrantSpecific(k_Friend, AbilityCatalog.BrailaCharm);
            Assert.IsTrue(outcome.Granted);
            Assert.AreEqual(AbilityAddResult.Added, outcome.Result);
            Assert.IsTrue(inventories.Get(k_Friend).Owns(AbilityCatalog.BrailaCharm));
            Assert.IsFalse(inventories.Get(k_Host).Owns(AbilityCatalog.BrailaCharm), "K14: one player has it, the other doesn't");
            Assert.IsFalse(inventories.GrantSpecific(k_Friend, "no-such-ability").Granted);
        }

        [Test]
        public void GrantNoticesAreEnglish()
        {
            Assert.IsTrue(AbilityCatalog.TryGet(AbilityCatalog.BrailaCharm, out var charm));
            StringAssert.Contains("town-unique", AbilityTexts.Granted(charm, false));
            StringAssert.Contains("hold X", AbilityTexts.Granted(charm, true));
            Assert.AreEqual("common", AbilityTexts.RarityWord(AbilityRarity.Common));
            Assert.AreEqual("rare", AbilityTexts.RarityWord(AbilityRarity.Rare));
            Assert.AreEqual("legendary", AbilityTexts.RarityWord(AbilityRarity.Legendary));
            Assert.AreEqual(string.Empty, AbilityTexts.Granted(null, false));
        }

        // ---- Who the townsfolk are (NA-1, NA-2) ----

        [Test]
        public void GiftLineNamesTheAbilityWhenGiven()
        {
            StringAssert.Contains("New ability: Jelly legs", TownsfolkTexts.For(Townsperson.Fisherman, TownsfolkResult.CommonGranted, 1, "Jelly legs"));
            StringAssert.DoesNotContain("New ability", TownsfolkTexts.For(Townsperson.Fisherman, TownsfolkResult.CommonGranted, 1));
        }

        [Test]
        public void BrailasTownNpcIsStefanSoTheAccordionistStandsIn()
        {
            var braila = TourRoute.CreateTour().Current;
            Assert.AreEqual(TourRoute.BrailaId, braila.Id);
            StringAssert.Contains("Stefan", braila.Npc, "Braila's NPC is Stefan, who is crew, hence the stand-in");
            Assert.IsTrue(TownsfolkCatalog.TryGetTownNpc(TourRoute.BrailaId, out var npc));
            Assert.AreEqual(Townsperson.Accordionist, npc);
            Assert.IsFalse(TownsfolkCatalog.TryGetTownNpc("aarhus", out _));
        }

        [Test]
        public void ExactlyOneTownNpcAndTheOthersAreOrdinary()
        {
            Assert.AreEqual(3, TownsfolkCatalog.All.Count);
            Assert.AreEqual(1, TownsfolkCatalog.All.Count(TownsfolkCatalog.IsTownNpc));
            Assert.IsTrue(TownsfolkCatalog.IsTownNpc(Townsperson.Accordionist));
            Assert.AreEqual(AbilityCatalog.BrailaCharm, TownsfolkCatalog.TownGiftOf(Townsperson.Accordionist).Id);
            Assert.IsNull(TownsfolkCatalog.TownGiftOf(Townsperson.Fisherman));
            Assert.IsNull(TownsfolkCatalog.TownGiftOf(Townsperson.Baker));
            foreach (var npc in TownsfolkCatalog.All)
            {
                Assert.AreEqual(TourRoute.BrailaId, TownsfolkCatalog.HomeTownId(npc));
            }
        }

        [Test]
        public void TownsfolkStandWhereThePlanPutsThemAndApartFromEachOther()
        {
            var all = TownsfolkCatalog.All;
            var plan = new System.Collections.Generic.Dictionary<Townsperson, string>
            {
                { Townsperson.Fisherman, "Vasile" }, { Townsperson.Baker, "Rodica" }, { Townsperson.Accordionist, "Petru" },
            };
            foreach (var npc in all)
            {
                var spot = BrailaTownLayout.Spots.Single(s => s.Name == plan[npc]);
                Assert.AreEqual(spot.X, TownsfolkCatalog.X(npc), npc.ToString());
                Assert.AreEqual(spot.Z, TownsfolkCatalog.Z(npc), npc.ToString());
                Assert.IsTrue(BrailaTownLayout.IsWalkable(spot.X, spot.Z), npc.ToString());
            }

            for (var i = 0; i < all.Count; i++)
            {
                for (var j = i + 1; j < all.Count; j++)
                {
                    var gap = TownsfolkCatalog.FlatDistance(TownsfolkCatalog.X(all[i]), TownsfolkCatalog.Z(all[i]), TownsfolkCatalog.X(all[j]), TownsfolkCatalog.Z(all[j]));
                    Assert.GreaterOrEqual(gap, TownsfolkTuning.MinGapToOtherInteractions, $"{all[i]} and {all[j]}");
                }
            }
        }

        /// <summary>
        /// Copies of the other E spots in the yard (runtime <c>Vector3</c>s, so they can't be read here): the
        /// easter-egg doors and plate (<c>EasterEggLocations</c>), Stefan by the truck (<c>IntroLocations</c>), the
        /// truck, the spawn, the drop-off points, the tent's start button and the prep room's shelf and mirror.
        /// </summary>
        static readonly (string Name, float X, float Z)[] s_OtherSpots =
        {
            ("Owl house door", -12.5f, 56f),
            ("Creaky house door", 68.5f, -12f),
            ("Hidden plate", 72f, -16.5f),
            ("Fortune teller door", 61.5f, 88f),
            ("Stefan by the truck", -8.5f, -1.5f),
            ("Truck", -12f, -4f),
            ("Spawn", 0f, -6f),
            ("Drop-off bakery", 59f, 103f),
            ("Drop-off church", 46f, 120f),
            ("Drop-off bridge", 150f, 90f),
            ("Start button", 0f, 4.5f),
            ("Show shelf", -12.3f, 9.45f),
            ("Campfire", -19f, -15f),
        };

        [Test]
        public void TownsfolkKeepClearOfTheOtherInteractions()
        {
            foreach (var npc in TownsfolkCatalog.All)
            {
                foreach (var spot in s_OtherSpots)
                {
                    var gap = TownsfolkCatalog.FlatDistance(TownsfolkCatalog.X(npc), TownsfolkCatalog.Z(npc), spot.X, spot.Z);
                    Assert.GreaterOrEqual(gap, TownsfolkTuning.MinGapToOtherInteractions, $"{npc} vs {spot.Name}");
                }
            }
        }

        [Test]
        public void TryFindNearFindsOnlyWithinTheRadius()
        {
            var x = TownsfolkCatalog.X(Townsperson.Baker);
            var z = TownsfolkCatalog.Z(Townsperson.Baker);
            Assert.IsTrue(TownsfolkCatalog.TryFindNear(x + 1f, z, TownsfolkTuning.TalkRadius, out var found));
            Assert.AreEqual(Townsperson.Baker, found);
            Assert.IsFalse(TownsfolkCatalog.TryFindNear(x + TownsfolkTuning.TalkRadius + 0.5f, z, TownsfolkTuning.TalkRadius, out _));
            Assert.IsFalse(TownsfolkCatalog.TryFindNear(0f, 0f, TownsfolkTuning.TalkRadius, out _));
        }

        // ---- The talk rules (NA-3, NA-4) ----

        [Test]
        public void AnOrdinaryTownspersonGivesACommonOncePerDay()
        {
            var rules = new TownsfolkRules();
            Assert.AreEqual(TownsfolkResult.CommonGranted, rules.Check(k_Host, Ordinary, 1, false));
            rules.Record(k_Host, Ordinary, 1, TownsfolkResult.CommonGranted);
            Assert.AreEqual(TownsfolkResult.AlreadyTalkedToday, rules.Check(k_Host, Ordinary, 1, false));
            Assert.AreEqual(TownsfolkResult.CommonGranted, rules.Check(k_Host, Ordinary, 2, false), "a new day");
        }

        [Test]
        public void ChecksClaimNothingUntilRecorded()
        {
            var rules = new TownsfolkRules();
            Assert.AreEqual(TownsfolkResult.CommonGranted, rules.Check(k_Host, Ordinary, 1, false));
            Assert.AreEqual(TownsfolkResult.CommonGranted, rules.Check(k_Host, Ordinary, 1, false), "a failed grant claims nothing");
            Assert.IsFalse(rules.HasTalkedToday(k_Host, Ordinary, 1));
            rules.Record(k_Host, Ordinary, 1, TownsfolkResult.AlreadyTalkedToday);
            Assert.IsFalse(rules.HasTalkedToday(k_Host, Ordinary, 1), "only a grant claims");
        }

        [Test]
        public void ClaimsArePerPlayerAndPerTownsperson()
        {
            var rules = new TownsfolkRules();
            rules.Record(k_Host, Townsperson.Fisherman, 1, TownsfolkResult.CommonGranted);
            Assert.AreEqual(TownsfolkResult.CommonGranted, rules.Check(k_Friend, Townsperson.Fisherman, 1, false), "another player gets their own");
            Assert.AreEqual(TownsfolkResult.CommonGranted, rules.Check(k_Host, Townsperson.Baker, 1, false), "another townsperson gives again");
        }

        [Test]
        public void EverybodyIsHomeAtNight()
        {
            var rules = new TownsfolkRules();
            foreach (var npc in TownsfolkCatalog.All)
            {
                Assert.AreEqual(TownsfolkResult.AwayAtNight, rules.Check(k_Host, npc, 1, true), npc.ToString());
            }
        }

        [Test]
        public void TheTownNpcGivesTheCharmOncePerSessionNotPerDay()
        {
            var rules = new TownsfolkRules();
            var petru = Townsperson.Accordionist;
            Assert.AreEqual(TownsfolkResult.TownGift, rules.Check(k_Host, petru, 1, false));
            rules.Record(k_Host, petru, 1, TownsfolkResult.TownGift);
            Assert.IsTrue(rules.HasTownGift(k_Host, petru));
            Assert.AreEqual(TownsfolkResult.GiftAlreadyGiven, rules.Check(k_Host, petru, 1, false));
            Assert.AreEqual(TownsfolkResult.GiftAlreadyGiven, rules.Check(k_Host, petru, 5, false), "not again on a later day");
            Assert.AreEqual(TownsfolkResult.TownGift, rules.Check(k_Friend, petru, 5, false), "but every player gets one");
        }

        [Test]
        public void ForgetAndResetDropClaims()
        {
            var rules = new TownsfolkRules();
            rules.Record(k_Friend, Ordinary, 1, TownsfolkResult.CommonGranted);
            rules.Record(k_Friend, Townsperson.Accordionist, 1, TownsfolkResult.TownGift);
            rules.Record(k_Host, Ordinary, 1, TownsfolkResult.CommonGranted);
            rules.Forget(k_Friend);
            Assert.IsFalse(rules.HasTalkedToday(k_Friend, Ordinary, 1));
            Assert.IsFalse(rules.HasTownGift(k_Friend, Townsperson.Accordionist));
            Assert.IsTrue(rules.HasTalkedToday(k_Host, Ordinary, 1), "others keep theirs");
            rules.Reset();
            Assert.IsFalse(rules.HasTalkedToday(k_Host, Ordinary, 1));
        }

        // ---- Texts and tuning (CH-1) ----

        [Test]
        public void EveryTownspersonHasANameTwoLinesAndAGiftLineInEnglish()
        {
            foreach (var npc in TownsfolkCatalog.All)
            {
                var texts = new[] { TownsfolkTexts.Name(npc), TownsfolkTexts.GiftLine(npc) }.Concat(TownsfolkTexts.ChatLines(npc)).ToList();
                Assert.GreaterOrEqual(TownsfolkTexts.ChatLines(npc).Length, 2, npc.ToString());
                foreach (var text in texts)
                {
                    Assert.IsNotEmpty(text);
                    Assert.IsFalse(text.IndexOfAny(new[] { 'æ', 'ø', 'å', 'Æ', 'Ø', 'Å' }) >= 0, $"English only: {text}");
                }

                foreach (TownsfolkResult result in Enum.GetValues(typeof(TownsfolkResult)))
                {
                    StringAssert.Contains(TownsfolkTexts.Name(npc), TownsfolkTexts.For(npc, result, 1));
                }
            }
        }

        [Test]
        public void ChatLinesTakeTurnsByDay()
        {
            var npc = Townsperson.Baker;
            Assert.AreNotEqual(TownsfolkTexts.ChatLine(npc, 1), TownsfolkTexts.ChatLine(npc, 2));
            Assert.AreEqual(TownsfolkTexts.ChatLine(npc, 1), TownsfolkTexts.ChatLine(npc, 3));
            Assert.IsNotEmpty(TownsfolkTexts.ChatLine(npc, 0));
            Assert.IsNotEmpty(TownsfolkTexts.ChatLine(npc, -1));
        }

        [Test]
        public void TuningIsSane()
        {
            Assert.Greater(TownsfolkTuning.TalkRadius, 1f);
            Assert.Less(TownsfolkTuning.TalkRadius, 4f);
            Assert.Greater(TownsfolkTuning.ServerTalkSlack, 0f);
            Assert.Greater(TownsfolkTuning.MessageSeconds, 2f);
            Assert.GreaterOrEqual(TownsfolkTuning.FacePlayerRadius, TownsfolkTuning.TalkRadius);
            Assert.Greater(TownsfolkTuning.TurnDegreesPerSecond, 0f);
            Assert.Greater(TownsfolkTuning.MinGapToOtherInteractions, 2f * TownsfolkTuning.TalkRadius);
            Assert.Greater(AbilityTuning.BrailaCharmSalesBonus, 0f);
        }
    }
}
