using System;
using CircusGame.Economy;
using CircusGame.Night;
using CircusGame.Police;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The later crew artists (#62 to #66, CA-1 to CA-6) and the hidden talents of the weak ones (#61, CA-7, CA-8).</summary>
    public class CrewArtistTests
    {
        const ulong k_Host = 0;
        const ulong k_Client = 1;

        static readonly CrewId[] k_DemoHires = { CrewId.Mouse, CrewId.BlindMan, CrewId.SnakeMan };
        static readonly CrewId[] k_LaterArtists = { CrewId.Bear, CrewId.Tiger, CrewId.Dwarf, CrewId.FatMan };

        static FactoryTarget TargetOf(CrewId id) => CrewDefinition.Get(id).Target;

        /// <summary>A factory with <paramref name="id"/> hired and a plain blend of 10 portions on the rolling table.</summary>
        static BackRoomFactory WithBlendOnRollingTable(CrewId id, int papers = 20)
        {
            var factory = new BackRoomFactory(1, papers);
            if (id != CrewId.Stefan)
            {
                Assert.AreEqual(HireResult.Hired, factory.HireCrew(id));
            }

            factory.Interact(k_Client, FactoryTarget.TobaccoShelf);
            factory.Interact(k_Client, FactoryTarget.BlendBowl);
            factory.Interact(k_Client, FactoryTarget.BlendBowl);
            factory.Interact(k_Client, FactoryTarget.RollingTable);
            Assert.IsFalse(factory.RollingBlend.IsEmpty);
            return factory;
        }

        static void PutOn(BackRoomFactory factory, CrewId id, FactoryTarget post)
        {
            Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Host, TargetOf(id)));
            Assert.AreEqual(FactoryAction.AssignCrew, factory.Interact(k_Host, post));
        }

        // ---------------------------------------------------------------- Roster, shop and wages

        [Test]
        public void TheLaterArtistsAreAppendedAfterTheDemoCrew()
        {
            Assert.AreEqual(4, (int)CrewId.Bear);
            Assert.AreEqual(7, (int)CrewId.FatMan);
            Assert.AreEqual(21, CrewDefinition.All.Count, "8 + the 13 freakshow artists (#67)");
            for (var i = 0; i < CrewDefinition.All.Count; i++)
            {
                Assert.AreEqual((CrewId)i, CrewDefinition.All[i].Id);
                Assert.AreSame(CrewDefinition.All[i], CrewDefinition.ForTarget(CrewDefinition.All[i].Target));
            }

            // Masks travel as a low byte plus a high ushort appended to the state message (FA-7): 24 bits.
            Assert.LessOrEqual(CrewDefinition.All.Count, 24);
        }

        [Test]
        public void EveryLaterArtistCostsMoreThanEveryDemoHire()
        {
            foreach (var later in k_LaterArtists)
            {
                foreach (var demo in k_DemoHires)
                {
                    Assert.Greater(CrewRoster.Price(later), CrewRoster.Price(demo), $"{later} vs {demo}");
                }
            }
        }

        [Test]
        public void TheLaterArtistsAreHiredThroughThePhoneShop()
        {
            var catalog = ShopCatalog.CreateBraila();
            foreach (var id in k_LaterArtists)
            {
                Assert.IsTrue(catalog.TryGet(CrewRoster.ShopItemId(id), out var item), id.ToString());
                Assert.AreEqual(ShopItemKind.Crew, item.Kind);
                Assert.AreEqual(CrewRoster.Price(id), item.Price);
                Assert.IsTrue(CrewRoster.TryFromShopItem(item.Id, out var back));
                Assert.AreEqual(id, back);
            }
        }

        [Test]
        public void TheLaterArtistsAskForWagesAndGrumble()
        {
            foreach (var id in k_LaterArtists)
            {
                Assert.Greater(CrewWages.WagePoints(id), CrewWages.WagePoints(CrewId.Stefan), id.ToString());
                Assert.IsNotEmpty(CrewWages.Grumble(id, WageMood.Grumpy));
                Assert.AreNotEqual(CrewWages.Grumble(CrewId.Stefan, WageMood.OnStrike), CrewWages.Grumble(id, WageMood.OnStrike));
            }
        }

        [Test]
        public void TheCrewNamesAreShownForEveryCrewTarget()
        {
            foreach (var definition in CrewDefinition.All)
            {
                Assert.AreEqual(definition.Name, BackRoomFactory.TargetName(definition.Target));
            }
        }

        // ---------------------------------------------------------------- The bear (#62)

        [Test]
        public void TheBearIsTheFastestAndTheSloppiest()
        {
            var bear = CrewDefinition.Get(CrewId.Bear);
            var random = new Random(3);
            double bearSum = 0;
            double stefanSum = 0;
            for (var i = 0; i < 500; i++)
            {
                bearSum += bear.RollCigarette(60, random);
                stefanSum += CrewDefinition.Get(CrewId.Stefan).RollCigarette(60, random);
            }

            foreach (var other in CrewDefinition.All)
            {
                if (other.Id != CrewId.Bear)
                {
                    Assert.Less(bear.JobSeconds, other.JobSeconds, other.Name);
                }
            }

            Assert.Less(bearSum, stefanSum);
            Assert.Less(bear.RollQualityMax, CrewDefinition.Get(CrewId.SnakeMan).RollQualityMax);
        }

        [Test]
        public void TheBearRollsTheWholeBlendBeforeStefanIsHalfway()
        {
            var bearFactory = WithBlendOnRollingTable(CrewId.Bear);
            PutOn(bearFactory, CrewId.Bear, FactoryTarget.RollingTable);
            var stefanFactory = WithBlendOnRollingTable(CrewId.Stefan);
            PutOn(stefanFactory, CrewId.Stefan, FactoryTarget.RollingTable);

            var random = new Random(1);
            for (var t = 0f; t < ArtistTuning.BearJobSeconds * BlendCalculator.PortionsPerBlend + 0.5f; t += 0.5f)
            {
                bearFactory.Tick(0.5f, random);
                stefanFactory.Tick(0.5f, random);
            }

            Assert.IsTrue(bearFactory.RollingBlend.IsEmpty);
            Assert.Less(stefanFactory.CigarettesRolled, BlendCalculator.PortionsPerBlend / 2);
        }

        // ---------------------------------------------------------------- The tiger (#63)

        [Test]
        public void TheTigerFollowsButNeverWorksAStation()
        {
            var factory = new BackRoomFactory();
            factory.HireCrew(CrewId.Tiger);

            Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Host, FactoryTarget.CrewTiger));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.BlendBowl));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.RollingTable));
            StringAssert.Contains("guards", factory.ExplainNoAction(k_Host, FactoryTarget.RollingTable));
            Assert.IsFalse(CrewDefinition.Get(CrewId.Tiger).CanStaffPosts);

            // The shelf still works as usual with the tiger in tow.
            Assert.AreEqual(FactoryAction.TakeTobacco, factory.Plan(k_Host, FactoryTarget.TobaccoShelf));
        }

        [Test]
        public void TheTigerGuardsWhileHiredAndPaid()
        {
            var factory = new BackRoomFactory();
            Assert.IsFalse(factory.TigerOnGuard);
            factory.HireCrew(CrewId.Tiger);
            Assert.IsTrue(factory.TigerOnGuard);

            // Three unpaid mornings: the tiger strikes and lets the bear walk past.
            for (var i = 0; i < WageTuning.StrikeFrom; i++)
            {
                factory.StartNewMorning();
            }

            Assert.IsFalse(factory.TigerOnGuard);
        }

        [Test]
        public void TheGuardingTigerShortensTheBearsSight()
        {
            Assert.AreEqual(PoliceTuning.SightRange, PoliceRules.SightRange(false));
            Assert.Less(PoliceRules.SightRange(true), PoliceRules.SightRange(false));

            // A player with goods 12 m from the bear in the street: seen without the tiger, missed with it.
            var bearSpot = new PlanePoint(0f, -40f);
            var target = new PoliceTarget(7, new PlanePoint(12f, -40f), true, false, false);
            Assert.IsTrue(PoliceRules.CanNotice(bearSpot, target, PoliceRules.SightRange(false)));
            Assert.IsFalse(PoliceRules.CanNotice(bearSpot, target, PoliceRules.SightRange(true)));
        }

        [Test]
        public void ABearWithShorterSightDoesNotNoticeAPlayerFurtherAway()
        {
            var route = new[] { new PlanePoint(0f, -40f) };
            var targets = new[] { new PoliceTarget(7, new PlanePoint(12f, -40f), true, false, false) };

            var alert = new PoliceBear(route);
            alert.Tick(0.1f, targets, out _);
            Assert.AreEqual(BearMode.Chasing, alert.Mode);

            var guarded = new PoliceBear(route) { SightRange = PoliceRules.SightRange(true) };
            guarded.Tick(0.1f, targets, out _);
            Assert.AreNotEqual(BearMode.Chasing, guarded.Mode);
        }

        // ---------------------------------------------------------------- The dwarf (#64)

        [Test]
        public void TheDwarfIsAverageButQuickInTheRollingMachine()
        {
            var dwarf = CrewDefinition.Get(CrewId.Dwarf);
            Assert.Less(dwarf.MachineJobFactor, 1f);
            Assert.AreEqual(1f, CrewDefinition.Get(CrewId.Stefan).MachineJobFactor);

            var factory = WithBlendOnRollingTable(CrewId.Dwarf);
            ExpansionTestHelper.Extra(factory, Expansion.RollingMachine);
            PutOn(factory, CrewId.Dwarf, FactoryTarget.RollingMachine);

            var machineSeconds = dwarf.JobSeconds * ExpansionTuning.MachineCrewJobFactor * ArtistTuning.DwarfMachineJobFactor;
            factory.Tick(machineSeconds + 0.01f, new Random(2));
            Assert.AreEqual(1, factory.CigarettesRolled, "One job in the dwarf's short machine time");
        }

        // ---------------------------------------------------------------- The very fat man (#65)

        [Test]
        public void TheFatManIsSlowAndTiresTwiceAsFast()
        {
            var fat = CrewDefinition.Get(CrewId.FatMan);
            foreach (var other in CrewDefinition.All)
            {
                if (other.Id != CrewId.FatMan && other.CanStaffPosts)
                {
                    Assert.Greater(fat.JobSeconds, other.JobSeconds, other.Name);
                }
            }

            var factory = WithBlendOnRollingTable(CrewId.FatMan);
            PutOn(factory, CrewId.FatMan, FactoryTarget.RollingTable);
            factory.HireCrew(CrewId.Mouse);
            Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Client, FactoryTarget.CrewMouse));
            Assert.AreEqual(FactoryAction.AssignCrew, factory.Interact(k_Client, FactoryTarget.BlendBowl));

            factory.Tick(60f, new Random(4));
            var fatMan = factory.Crew[(int)CrewId.FatMan].FatigueLevel;
            var mouse = factory.Crew[(int)CrewId.Mouse].FatigueLevel;
            Assert.AreEqual(mouse * ArtistTuning.FatManFatigueFactor, fatMan, 0.01f);
        }

        // ---------------------------------------------------------------- The blind man (#66, Q38)

        [Test]
        public void TheBlindManNeverCarriesGoodsToTheTruck()
        {
            Assert.IsFalse(CrewDefinition.Get(CrewId.BlindMan).CanCarryToTruck);
            foreach (var definition in CrewDefinition.All)
            {
                // The glass-boned strongman and the smallest horse don't either (#67, FA-3).
                if (definition.Id != CrewId.BlindMan && definition.Id != CrewId.GlassStrongman
                    && definition.Id != CrewId.SmallestHorse)
                {
                    Assert.IsTrue(definition.CanCarryToTruck, definition.Name);
                }
            }
        }

        // ---------------------------------------------------------------- Hidden talents (#61)

        [Test]
        public void OnlyTheWeakArtistsHaveAHiddenTalent()
        {
            Assert.AreEqual(CrewTalent.AudienceFavourite, CrewTalents.TalentOf(CrewId.FatMan));
            Assert.AreEqual(CrewTalent.GoldenNose, CrewTalents.TalentOf(CrewId.BlindMan));
            Assert.AreEqual(CrewTalent.Tireless, CrewTalents.TalentOf(CrewId.Dwarf));

            var talents = new CrewTalents();
            foreach (var definition in CrewDefinition.All)
            {
                var weak = CrewTalents.TalentOf(definition.Id) != CrewTalent.None;
                Assert.AreEqual(weak, talents.Line(definition.Id).Length > 0, definition.Name);
                Assert.AreEqual(weak, CrewTalents.UnlockedLine(definition.Id).Length > 0, definition.Name);
            }
        }

        [Test]
        public void TheFatManBecomesTheAudienceFavouriteAfterATopBlendOnStage()
        {
            var factory = new BackRoomFactory();
            var unlocked = CrewId.Stefan;
            factory.TalentUnlocked += id => unlocked = id;

            Assert.IsFalse(factory.ReportTopBlendSmokedOnStage(), "Not on the crew yet");
            Assert.AreEqual(0f, factory.Talents.ShowStartHype(factory.Roster));

            factory.HireCrew(CrewId.FatMan);
            StringAssert.StartsWith("Hidden talent", factory.Talents.Line(CrewId.FatMan));
            Assert.IsTrue(factory.ReportTopBlendSmokedOnStage());
            Assert.AreEqual(CrewId.FatMan, unlocked);
            Assert.IsFalse(factory.ReportTopBlendSmokedOnStage(), "Only once");
            Assert.AreEqual(ArtistTuning.AudienceFavouriteHype, factory.Talents.ShowStartHype(factory.Roster));
            StringAssert.StartsWith("Talent: Audience favourite", factory.Talents.Line(CrewId.FatMan));
        }

        [Test]
        public void TheBlindManFindsHisGoldenNoseAfterRollingEnough()
        {
            var roster = new CrewRoster();
            var talents = new CrewTalents();
            Assert.IsFalse(talents.ReportHandRolled(CrewId.BlindMan, roster), "Not hired");

            roster.TryHire(CrewId.BlindMan);
            roster.TryHire(CrewId.Mouse);
            for (var i = 0; i < ArtistTuning.GoldenNoseAfterRolls * 2; i++)
            {
                Assert.IsFalse(talents.ReportHandRolled(CrewId.Mouse, roster), "Others don't count");
            }

            for (var i = 1; i < ArtistTuning.GoldenNoseAfterRolls; i++)
            {
                Assert.IsFalse(talents.ReportHandRolled(CrewId.BlindMan, roster));
            }

            Assert.AreEqual(0, talents.QualityBonus(CrewId.BlindMan));
            Assert.IsTrue(talents.ReportHandRolled(CrewId.BlindMan, roster));
            Assert.AreEqual(ArtistTuning.GoldenNoseQualityBonus, talents.QualityBonus(CrewId.BlindMan));
            Assert.AreEqual(0, talents.QualityBonus(CrewId.Mouse));
        }

        [Test]
        public void TheBlindManCountsHisRollsAtTheTable()
        {
            var factory = WithBlendOnRollingTable(CrewId.BlindMan, 40);
            PutOn(factory, CrewId.BlindMan, FactoryTarget.RollingTable);
            var random = new Random(9);
            for (var i = 0; i < BlendCalculator.PortionsPerBlend; i++)
            {
                factory.Tick(CrewDefinition.Get(CrewId.BlindMan).JobSeconds, random);
            }

            var held = factory.CigarettesRolled - factory.CigarettesFellApart;
            Assert.Greater(held, 0);
            Assert.IsFalse(factory.Talents.IsUnlocked(CrewId.BlindMan), "One blend is not enough");
        }

        [Test]
        public void TheDwarfTurnsTirelessAfterManyJobs()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.Dwarf);
            var talents = new CrewTalents();
            for (var i = 1; i < ArtistTuning.TirelessAfterJobs; i++)
            {
                Assert.IsFalse(talents.ReportJobDone(CrewId.Dwarf, roster));
            }

            Assert.AreEqual(1f, talents.FatigueFactor(CrewId.Dwarf));
            Assert.IsTrue(talents.ReportJobDone(CrewId.Dwarf, roster));
            Assert.AreEqual(ArtistTuning.TirelessFatigueFactor, talents.FatigueFactor(CrewId.Dwarf));
            Assert.AreEqual(1f, talents.FatigueFactor(CrewId.Stefan));
        }

        [Test]
        public void TheTalentMaskLoadsIntoAMirrorAndDropsUnknownBits()
        {
            var server = new BackRoomFactory();
            server.HireCrew(CrewId.FatMan);
            server.ReportTopBlendSmokedOnStage();

            var mirror = new BackRoomFactory(0, 0);
            mirror.LoadTalents(server.Talents.Mask | (1 << (int)CrewId.Bear));
            Assert.IsTrue(mirror.Talents.IsUnlocked(CrewId.FatMan));
            Assert.IsFalse(mirror.Talents.IsUnlocked(CrewId.Bear), "The bear has no hidden talent");
            Assert.AreEqual(server.Talents.Mask, mirror.Talents.Mask);
            Assert.LessOrEqual(server.Talents.Mask, byte.MaxValue);
        }

        // ---------------------------------------------------------------- Tuning sanity

        [Test]
        public void TheTuningNumbersMakeSense()
        {
            Assert.Greater(ArtistTuning.MaxCrew, 4);
            Assert.Less(ArtistTuning.MaxCrew, CrewDefinition.All.Count);
            Assert.Less(ArtistTuning.TigerGuardSightRange, PoliceTuning.SightRange);
            Assert.Greater(ArtistTuning.TigerGuardSightRange, PoliceTuning.CatchDistance);
            Assert.Less(ArtistTuning.BearRollQualityMin, ArtistTuning.BearRollQualityMax);
            Assert.Less(ArtistTuning.DwarfRollQualityMin, ArtistTuning.DwarfRollQualityMax);
            Assert.Less(ArtistTuning.FatManRollQualityMin, ArtistTuning.FatManRollQualityMax);
            Assert.Greater(ArtistTuning.FatManFatigueFactor, 1f);
            Assert.Less(ArtistTuning.TirelessFatigueFactor, 1f);
            Assert.Greater(ArtistTuning.AudienceFavouriteHype, 0f);
            Assert.LessOrEqual(ArtistTuning.AudienceFavouriteHype, 10f, "A nudge, not a free show");
        }
    }
}
