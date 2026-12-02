using System;
using System.Collections.Generic;
using CircusGame.Economy;
using CircusGame.Night;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The 14 approved freakshow artists (#67, FA-1 to FA-7): crew rows, night traits, shop, wages and stage acts.</summary>
    public class FreakshowArtistTests
    {
        const ulong k_Host = 0;

        /// <summary>The 13 new ones; the snake person is the existing <see cref="CrewId.SnakeMan"/>.</summary>
        static readonly CrewId[] k_NewArtists =
        {
            CrewId.KnifeThrower, CrewId.TwoHeadedMan, CrewId.CannonballMan, CrewId.FireEater, CrewId.Fakir,
            CrewId.CigaretteWoman, CrewId.GlassStrongman, CrewId.FortuneTeller, CrewId.Hypnotist, CrewId.SmallestHorse,
            CrewId.TattooedGrandmother, CrewId.Mime, CrewId.Clown,
        };

        static readonly CrewId[] k_DemoHires = { CrewId.Mouse, CrewId.BlindMan, CrewId.SnakeMan };

        static IEnumerable<CrewId> AllFourteen()
        {
            yield return CrewId.SnakeMan;
            foreach (var id in k_NewArtists)
            {
                yield return id;
            }
        }

        // ---------------------------------------------------------------- Roster and data

        [Test]
        public void TheNewArtistsAreAppendedAfterTheLaterArtists()
        {
            Assert.AreEqual(8, (int)CrewId.KnifeThrower);
            Assert.AreEqual(20, (int)CrewId.Clown);
            Assert.AreEqual(21, CrewDefinition.All.Count);
            for (var i = 0; i < k_NewArtists.Length; i++)
            {
                Assert.AreEqual(8 + i, (int)k_NewArtists[i]);
                var definition = CrewDefinition.Get(k_NewArtists[i]);
                Assert.AreEqual(k_NewArtists[i], definition.Id);
                Assert.AreEqual((int)FactoryTarget.CrewKnifeThrower + i, (int)definition.Target);
                Assert.AreSame(definition, CrewDefinition.ForTarget(definition.Target));
                Assert.AreEqual(definition.Name, BackRoomFactory.TargetName(definition.Target));
                StringAssert.StartsWith("The ", definition.Name);
            }
        }

        [Test]
        public void EveryArtistHasADistinctName()
        {
            var names = new HashSet<string>();
            foreach (var definition in CrewDefinition.All)
            {
                Assert.IsTrue(names.Add(definition.Name), definition.Name);
            }
        }

        [Test]
        public void MaxCrewStaysAtSix()
        {
            // FA-6: the crew limit is unchanged, so a crew picks five of the 20 hireable artists to go with Stefan.
            Assert.AreEqual(6, CrewRoster.MaxCrew);
            var roster = new CrewRoster();
            foreach (var id in k_NewArtists)
            {
                roster.TryHire(id);
            }

            Assert.AreEqual(CrewRoster.MaxCrew, roster.Count);
            Assert.AreEqual(HireResult.CrewFull, roster.Check(CrewId.Clown));
        }

        [Test]
        public void TheMaskCarriesEveryArtistBeyondTheFirstByte()
        {
            var server = new CrewRoster();
            server.TryHire(CrewId.Clown);
            server.TryHire(CrewId.Mime);
            server.TryHire(CrewId.KnifeThrower);
            Assert.Greater(server.Mask, byte.MaxValue);
            Assert.Less(server.Mask, 1 << 24, "Fits the low byte plus the appended ushort (FA-7)");

            // The state message sends the low byte and the high ushort separately.
            var low = (byte)server.Mask;
            var high = (ushort)(server.Mask >> 8);
            var client = new CrewRoster();
            client.Load(low | (high << 8));
            Assert.AreEqual(server.Mask, client.Mask);
            Assert.IsTrue(client.IsHired(CrewId.Clown));
        }

        [Test]
        public void ThePaidMaskCarriesTheNewArtistsToo()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.Clown);
            var wages = new CrewWages();
            wages.MarkPaid(CrewId.Clown);
            var mirror = new CrewWages();
            mirror.Load(new int[CrewDefinition.All.Count], wages.PaidMask);
            Assert.IsTrue(mirror.IsPaid(CrewId.Clown));
            Assert.AreEqual(0, mirror.Due(roster, CrewId.Clown));
        }

        // ---------------------------------------------------------------- Shop, prices and wages

        [Test]
        public void EveryNewArtistIsAPhoneShopHire()
        {
            var catalog = ShopCatalog.CreateBraila();
            foreach (var id in k_NewArtists)
            {
                Assert.IsTrue(catalog.TryGet(CrewRoster.ShopItemId(id), out var item), id.ToString());
                Assert.AreEqual(ShopItemKind.Crew, item.Kind);
                Assert.AreEqual(1, item.MaxCount);
                Assert.AreEqual(CrewRoster.Price(id), item.Price);
                Assert.IsTrue(CrewRoster.TryFromShopItem(item.Id, out var back));
                Assert.AreEqual(id, back);
            }
        }

        [Test]
        public void TheNewArtistsAreLaterArtistsAndCostMoreThanTheDemoCrew()
        {
            foreach (var id in k_NewArtists)
            {
                foreach (var demo in k_DemoHires)
                {
                    Assert.Greater(CrewRoster.Price(id), CrewRoster.Price(demo), $"{id} vs {demo}");
                }
            }
        }

        [Test]
        public void TheNewArtistsAreNotInBrailasBuyEverythingTarget()
        {
            // Hiring is never part of the target (FA-2): adding 13 crew items must not change it.
            var catalog = ShopCatalog.CreateBraila();
            var target = EconomyProjection.CleanForAllUpgradesAndLeaving(catalog);
            Assert.AreEqual(target, EconomyProjection.CleanForAllUpgradesAndLeaving(WithoutNewArtists(catalog)));
        }

        static ShopCatalog WithoutNewArtists(ShopCatalog catalog)
        {
            var items = new List<ShopItem>();
            foreach (var item in catalog.Items)
            {
                if (!CrewRoster.TryFromShopItem(item.Id, out var id) || (int)id < (int)CrewId.KnifeThrower)
                {
                    items.Add(item);
                }
            }

            return new ShopCatalog(items);
        }

        [Test]
        public void EveryNewArtistAsksForAWageAndGrumblesInTheirOwnWords()
        {
            var lines = new HashSet<string>();
            foreach (var id in k_NewArtists)
            {
                Assert.Greater(CrewWages.WagePoints(id), CrewWages.WagePoints(CrewId.Stefan), id.ToString());
                var grumpy = CrewWages.Grumble(id, WageMood.Grumpy);
                var strike = CrewWages.Grumble(id, WageMood.OnStrike);
                StringAssert.Contains(CrewDefinition.Get(id).Name, grumpy + strike, id.ToString());
                Assert.IsTrue(lines.Add(grumpy), id.ToString());
                Assert.IsTrue(lines.Add(strike), id.ToString());
            }
        }

        // ---------------------------------------------------------------- Night traits (FA-3)

        [Test]
        public void EveryNewArtistHasOneNightTrait()
        {
            var stefan = CrewDefinition.Get(CrewId.Stefan);
            foreach (var id in k_NewArtists)
            {
                var d = CrewDefinition.Get(id);
                var traits = 0;
                traits += d.FatigueFactor != 1f ? 1 : 0;
                traits += d.MachineJobFactor != 1f ? 1 : 0;
                traits += d.BowlJobFactor != 1f ? 1 : 0;
                traits += !d.CanStaffPosts ? 1 : 0;
                traits += !d.CanCarryToTruck && d.CanStaffPosts ? 1 : 0;
                // Or simply their hands: faster, or better or wider than Stefan's.
                traits += traits == 0 && (d.JobSeconds < stefan.JobSeconds || d.RollQualityMax > stefan.RollQualityMax
                    || d.RollQualityMax - d.RollQualityMin >= 40) ? 1 : 0;
                Assert.AreEqual(1, traits, d.Name);
                if (d.CanStaffPosts)
                {
                    Assert.Less(d.RollQualityMin, d.RollQualityMax, d.Name);
                }
            }
        }

        [Test]
        public void TheWomanWith40CigarettesRollsTheBestByHand()
        {
            var woman = CrewDefinition.Get(CrewId.CigaretteWoman);
            foreach (var other in CrewDefinition.All)
            {
                if (other.Id != CrewId.CigaretteWoman && other.CanStaffPosts)
                {
                    Assert.Greater(woman.RollQualityMax, other.RollQualityMax, other.Name);
                }
            }
        }

        [Test]
        public void TheFortuneTellerBlendsFasterThanStefan()
        {
            var teller = FactoryWithBowlCrew(CrewId.FortuneTeller);
            var stefan = FactoryWithBowlCrew(CrewId.Stefan);
            var random = new Random(1);

            // Long enough for her first blend (half her job time), too short for Stefan's.
            var seconds = FreakshowTuning.FortuneTellerJobSeconds * FreakshowTuning.FortuneTellerBowlJobFactor + 0.5f;
            Assert.Less(seconds, CrewDefinition.Get(CrewId.Stefan).JobSeconds);
            for (var t = 0f; t < seconds; t += 0.5f)
            {
                teller.Tick(0.5f, random);
                stefan.Tick(0.5f, random);
            }

            Assert.IsFalse(teller.RollingBlend.IsEmpty, "The fortune teller has mixed a blend");
            Assert.IsTrue(stefan.RollingBlend.IsEmpty, "Stefan is still mixing");
        }

        static BackRoomFactory FactoryWithBowlCrew(CrewId id)
        {
            var factory = new BackRoomFactory();
            if (id != CrewId.Stefan)
            {
                Assert.AreEqual(HireResult.Hired, factory.HireCrew(id));
            }

            factory.SetForcedOpen(true);
            Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Host, CrewDefinition.Get(id).Target));
            Assert.AreEqual(FactoryAction.AssignCrew, factory.Interact(k_Host, FactoryTarget.BlendBowl));
            Assert.IsTrue(factory.RollingBlend.IsEmpty);
            return factory;
        }

        [Test]
        public void TheSmallestHorseFollowsButNeverWorksOrCarries()
        {
            var factory = new BackRoomFactory();
            factory.HireCrew(CrewId.SmallestHorse);
            Assert.AreEqual(FactoryAction.CallCrew, factory.Interact(k_Host, FactoryTarget.CrewSmallestHorse));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.BlendBowl));
            Assert.AreEqual(FactoryAction.None, factory.Plan(k_Host, FactoryTarget.RollingTable));
            Assert.IsFalse(CrewDefinition.Get(CrewId.SmallestHorse).CanCarryToTruck);
        }

        [Test]
        public void TheFakirAndTheTwoHeadedManTireSlowerAndTheGrandmotherFaster()
        {
            Assert.Less(CrewDefinition.Get(CrewId.Fakir).FatigueFactor, CrewDefinition.Get(CrewId.TwoHeadedMan).FatigueFactor);
            Assert.Less(CrewDefinition.Get(CrewId.TwoHeadedMan).FatigueFactor, 1f);
            Assert.Greater(CrewDefinition.Get(CrewId.TattooedGrandmother).FatigueFactor, 1f);
            Assert.Greater(CrewDefinition.Get(CrewId.Clown).FatigueFactor, 1f);
            Assert.Less(CrewDefinition.Get(CrewId.Hypnotist).MachineJobFactor, 1f);
            Assert.IsFalse(CrewDefinition.Get(CrewId.GlassStrongman).CanCarryToTruck);
            Assert.IsTrue(CrewDefinition.Get(CrewId.GlassStrongman).CanStaffPosts);
        }

        [Test]
        public void TheNewArtistsHaveNoHiddenTalent()
        {
            foreach (var id in k_NewArtists)
            {
                Assert.AreEqual(CrewTalent.None, CrewTalents.TalentOf(id), id.ToString());
            }
        }

        // ---------------------------------------------------------------- Stage acts (FA-4, FA-5)

        [Test]
        public void AllFourteenArtistsHaveAStageActAndNoOneElseDoes()
        {
            var acts = new HashSet<CrewId>();
            foreach (var act in FreakshowActs.All)
            {
                Assert.IsTrue(acts.Add(act.Artist), act.Artist.ToString());
                Assert.Greater(act.OpeningHype, 0f);
                Assert.IsNotEmpty(act.Line);
            }

            Assert.AreEqual(14, acts.Count);
            foreach (var id in AllFourteen())
            {
                Assert.IsNotNull(FreakshowActs.For(id), id.ToString());
            }

            Assert.IsNull(FreakshowActs.For(CrewId.Stefan));
            Assert.IsNull(FreakshowActs.For(CrewId.FatMan), "The fat man has his own talent (CA-7)");
        }

        [Test]
        public void NoArtistsMeansNoOpeningAndNoBoost()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.Mouse);
            roster.TryHire(CrewId.Bear);
            Assert.IsTrue(FreakshowActs.Opening(roster, 0).IsEmpty);
            Assert.AreEqual(0f, FreakshowActs.Opening(roster, 0).Hype);
            Assert.AreEqual(1f, FreakshowActs.FamilyFactor(roster, TrickType.SmokeRing));
            Assert.IsTrue(FreakshowActs.Opening(null, 0).IsEmpty);
        }

        [Test]
        public void OneArtistGivesTheirHypeLineAndReaction()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.SmallestHorse);
            var opening = FreakshowActs.Opening(roster, 3);
            Assert.AreEqual(FreakshowTuning.SmallestHorseOpeningHype, opening.Hype);
            StringAssert.StartsWith(FreakshowActs.For(CrewId.SmallestHorse).Line, opening.Line);
            StringAssert.Contains("+5 hype", opening.Line);
            CollectionAssert.AreEqual(new[] { CrowdReaction.Cheer }, opening.Reactions);
        }

        [Test]
        public void AFullCrewWarmsUpButIsCapped()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.Hypnotist);
            roster.TryHire(CrewId.SmallestHorse);
            roster.TryHire(CrewId.FortuneTeller);
            roster.TryHire(CrewId.Clown);
            roster.TryHire(CrewId.CannonballMan);
            var opening = FreakshowActs.Opening(roster, 0);
            Assert.AreEqual(FreakshowTuning.MaxOpeningHype, opening.Hype);
            Assert.LessOrEqual(opening.Reactions.Count, FreakshowTuning.MaxOpeningReactions);
            Assert.AreEqual(opening.Reactions.Count, new HashSet<CrowdReaction>(opening.Reactions).Count);
            StringAssert.Contains("Also on the bill", opening.Line);
            foreach (var id in new[] { CrewId.Hypnotist, CrewId.SmallestHorse, CrewId.FortuneTeller, CrewId.Clown, CrewId.CannonballMan })
            {
                StringAssert.Contains(CrewDefinition.Get(id).Name, opening.Line);
            }

            // The fat man's audience favourite hype (CA-7) on top still keeps the start a warm-up.
            Assert.LessOrEqual(FreakshowTuning.MaxOpeningHype + ArtistTuning.AudienceFavouriteHype, 20f);
        }

        [Test]
        public void TheFeaturedArtistRotatesWithTheShowNumber()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.Mime);
            roster.TryHire(CrewId.Fakir);
            var first = FreakshowActs.Opening(roster, 0).Line;
            var second = FreakshowActs.Opening(roster, 1).Line;
            Assert.AreNotEqual(first, second);
            Assert.AreEqual(first, FreakshowActs.Opening(roster, 2).Line);
            Assert.AreEqual(first, FreakshowActs.Opening(roster, -2).Line);
        }

        [Test]
        public void AnArtistBoostsTheirFavouriteFamilyOnly()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.CigaretteWoman);
            Assert.AreEqual(FreakshowTuning.FamilyBoost, FreakshowActs.FamilyFactor(roster, TrickType.SmokeRing), 1e-5f);
            Assert.AreEqual(FreakshowTuning.FamilyBoost, FreakshowActs.FamilyFactor(roster, TrickType.DoubleRing), 1e-5f);
            Assert.AreEqual(1f, FreakshowActs.FamilyFactor(roster, TrickType.Flip));
            Assert.AreEqual(1f, FreakshowActs.FamilyFactor(roster, TrickType.TrampolineBounce));
        }

        [Test]
        public void TheFixedStepsAreNeverBoosted()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.TwoHeadedMan);
            roster.TryHire(CrewId.Fakir);
            Assert.AreEqual(1f, FreakshowActs.FamilyFactor(roster, TrickType.LadderPlaced));
            Assert.AreEqual(1f, FreakshowActs.FamilyFactor(roster, TrickType.Bow));
            Assert.Greater(FreakshowActs.FamilyFactor(roster, TrickType.GrabBeard), 1f);
        }

        [Test]
        public void StackedFavouritesAreCapped()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.SnakeMan);
            roster.TryHire(CrewId.KnifeThrower);
            Assert.AreEqual(FreakshowTuning.FamilyBoost * FreakshowTuning.FamilyBoost,
                FreakshowActs.FamilyFactor(roster, TrickType.TrampolineBounce), 1e-5f);

            roster.TryHire(CrewId.CannonballMan);
            roster.TryHire(CrewId.GlassStrongman);
            roster.TryHire(CrewId.Mime);
            Assert.AreEqual(FreakshowTuning.MaxFamilyFactor, FreakshowActs.FamilyFactor(roster, TrickType.Flip), 1e-5f);
        }

        [Test]
        public void TheTuningNumbersMakeSense()
        {
            Assert.Greater(FreakshowTuning.FamilyBoost, 1f);
            Assert.GreaterOrEqual(FreakshowTuning.MaxFamilyFactor, FreakshowTuning.FamilyBoost);
            Assert.LessOrEqual(FreakshowTuning.MaxFamilyFactor, 1.5f, "A nudge, not a new act");
            Assert.Greater(FreakshowTuning.MaxOpeningHype, 0f);
            Assert.Greater(FreakshowTuning.MaxOpeningReactions, 0);
            Assert.Greater(ArtistTuning.BearJobSeconds, 0f);
            Assert.Less(ArtistTuning.BearJobSeconds, FreakshowTuning.CannonballManJobSeconds, "The bear stays the fastest (CA-2)");
        }
    }
}
