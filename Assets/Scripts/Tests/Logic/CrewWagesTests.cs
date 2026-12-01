using System;
using System.Collections.Generic;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class CrewWagesTests
    {
        const ulong k_Host = 0;

        static NightItem Pack(int quality, int count = PackHolder.CigarettesPerPack) =>
            new NightItem(NightItemKind.Pack, Additive.None, quality, count);

        static void Run(BackRoomFactory factory, float seconds)
        {
            var random = new Random(1);
            for (var t = 0f; t < seconds; t += 1f)
            {
                factory.Tick(1f, random);
            }
        }

        static BackRoomFactory StefanAtTheBowl(IEnumerable<NightItem> workbench = null)
        {
            var factory = new BackRoomFactory(6, 0);
            factory.LoadState(false, 6, 0, workbench ?? new NightItem[0], new KeyValuePair<ulong, NightItem>[0]);
            factory.Interact(k_Host, FactoryTarget.CrewStefan);
            factory.Interact(k_Host, FactoryTarget.BlendBowl);
            return factory;
        }

        [Test]
        public void StefanAsksForTheLeastSoSoloPlayIsEasy()
        {
            Assert.Less(CrewWages.WagePoints(CrewId.Stefan), CrewWages.WagePoints(CrewId.Mouse));
            Assert.Less(CrewWages.WagePoints(CrewId.Stefan), CrewWages.WagePoints(CrewId.BlindMan));
            Assert.Less(CrewWages.WagePoints(CrewId.Stefan), CrewWages.WagePoints(CrewId.SnakeMan));

            // One normal pack pays her for several days.
            var days = PackHolder.CigarettesPerPack / WageTuning.StefanWage;
            Assert.GreaterOrEqual(days, 4);
        }

        [Test]
        public void OnlyHiredCrewAreDue()
        {
            var roster = new CrewRoster();
            var wages = new CrewWages();

            Assert.AreEqual(WageTuning.StefanWage, wages.TotalDue(roster));
            roster.TryHire(CrewId.Mouse);
            Assert.AreEqual(WageTuning.StefanWage + WageTuning.MouseWage, wages.TotalDue(roster));
        }

        [Test]
        public void GoodCigarettesCountExtra()
        {
            Assert.AreEqual(1, CrewWages.CigarettePoints(WageTuning.GoodQualityFrom - 1));
            Assert.AreEqual(2, CrewWages.CigarettePoints(WageTuning.GoodQualityFrom));

            var roster = new CrewRoster();
            var normal = new List<NightItem> { Pack(40) };
            var good = new List<NightItem> { Pack(90) };
            var wages = new CrewWages();
            Assert.AreEqual(2, WagePayment.Pay(wages, roster, normal).CigarettesTaken);

            wages = new CrewWages();
            Assert.AreEqual(1, WagePayment.Pay(wages, roster, good).CigarettesTaken);
        }

        [Test]
        public void PayingMarksPaidAndTakesCigarettesFromTheWorstPackFirst()
        {
            var roster = new CrewRoster();
            var wages = new CrewWages();
            var bench = new List<NightItem> { Pack(90), Pack(30) };

            var result = WagePayment.Pay(wages, roster, bench);

            Assert.AreEqual(1, result.Paid.Count);
            Assert.IsTrue(wages.IsPaid(CrewId.Stefan));
            Assert.AreEqual(0, wages.TotalDue(roster));
            Assert.AreEqual(PackHolder.CigarettesPerPack, bench[0].Count);
            Assert.AreEqual(PackHolder.CigarettesPerPack - WageTuning.StefanWage, bench[1].Count);
        }

        [Test]
        public void AnEmptiedPackLeavesTheBench()
        {
            var roster = new CrewRoster();
            var wages = new CrewWages();
            var bench = new List<NightItem> { Pack(30, 2) };

            WagePayment.Pay(wages, roster, bench);

            Assert.AreEqual(0, bench.Count);
        }

        [Test]
        public void NotEnoughPacksPaysNobodyAndTakesNothing()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.Mouse);
            var wages = new CrewWages();
            var bench = new List<NightItem> { Pack(30, 1) };

            var result = WagePayment.Pay(wages, roster, bench);

            Assert.AreEqual(0, result.Paid.Count);
            Assert.AreEqual(2, result.Unpaid.Count);
            Assert.AreEqual(1, bench[0].Count);
            Assert.AreEqual(WageMood.Content, wages.Mood(CrewId.Stefan));
        }

        [Test]
        public void CrewWithoutPacksForEveryoneArePaidInOrderAsFarAsItGoes()
        {
            var roster = new CrewRoster();
            roster.TryHire(CrewId.Mouse);
            var wages = new CrewWages();
            var bench = new List<NightItem> { Pack(30, WageTuning.StefanWage) };

            var result = WagePayment.Pay(wages, roster, bench);

            Assert.IsTrue(wages.IsPaid(CrewId.Stefan));
            Assert.IsFalse(wages.IsPaid(CrewId.Mouse));
            CollectionAssert.AreEqual(new[] { CrewId.Mouse }, result.Unpaid);
        }

        [Test]
        public void ToolsAndLooseItemsOnTheBenchAreNotWages()
        {
            var bench = new List<NightItem> { new NightItem(NightItemKind.Cigarette, Additive.None, 80) };

            Assert.AreEqual(0, WagePayment.Available(bench));
        }

        [Test]
        public void TheFirstUnpaidMorningsGoGrumpyThenOnStrike()
        {
            var roster = new CrewRoster();
            var wages = new CrewWages();

            Assert.AreEqual(WageMood.Content, wages.Mood(CrewId.Stefan));
            wages.StartNewDay(roster);
            Assert.AreEqual(WageMood.Grumpy, wages.Mood(CrewId.Stefan));
            wages.StartNewDay(roster);
            Assert.AreEqual(WageMood.Grumpy, wages.Mood(CrewId.Stefan));
            wages.StartNewDay(roster);
            Assert.AreEqual(WageMood.OnStrike, wages.Mood(CrewId.Stefan));
            Assert.IsFalse(wages.WillWork(CrewId.Stefan));
        }

        [Test]
        public void PayingEndsTheGrumbleAndTheStrikeAtOnce()
        {
            var roster = new CrewRoster();
            var wages = new CrewWages();
            for (var i = 0; i < WageTuning.StrikeFrom; i++)
            {
                wages.StartNewDay(roster);
            }

            wages.MarkPaid(CrewId.Stefan);

            Assert.AreEqual(WageMood.Content, wages.Mood(CrewId.Stefan));
            Assert.IsTrue(wages.WillWork(CrewId.Stefan));
            wages.StartNewDay(roster);
            Assert.AreEqual(WageMood.Content, wages.Mood(CrewId.Stefan));
            Assert.IsFalse(wages.IsPaid(CrewId.Stefan));
        }

        [Test]
        public void GrumpyCrewAreSlowerSloppierAndMoreTired()
        {
            var roster = new CrewRoster();
            var wages = new CrewWages();
            wages.StartNewDay(roster);

            Assert.Less(wages.Speed(CrewId.Stefan), 1f);
            Assert.Greater(wages.QualityPenalty(CrewId.Stefan), 0);
            Assert.Greater(wages.FatigueFactor(CrewId.Stefan), 1f);
            Assert.AreEqual(1f, new CrewWages().Speed(CrewId.Stefan));
        }

        [Test]
        public void GrumbleTextIsEnglishAndSilentWhenContent()
        {
            Assert.AreEqual(string.Empty, CrewWages.Grumble(CrewId.Mouse, WageMood.Content));
            for (var i = 0; i < CrewDefinition.All.Count; i++)
            {
                Assert.IsNotEmpty(CrewWages.Grumble((CrewId)i, WageMood.Grumpy));
                Assert.IsNotEmpty(CrewWages.Grumble((CrewId)i, WageMood.OnStrike));
            }
        }

        [Test]
        public void LoadMirrorsTheServer()
        {
            var roster = new CrewRoster();
            var server = new CrewWages();
            server.StartNewDay(roster);
            server.StartNewDay(roster);
            var mirror = new CrewWages();

            mirror.Load(server.MissedDays, server.PaidMask);

            Assert.AreEqual(server.Mood(CrewId.Stefan), mirror.Mood(CrewId.Stefan));
            Assert.AreEqual(2, mirror.MissedDays[(int)CrewId.Stefan]);
        }

        [Test]
        public void UnpaidCrewOnStrikeDoNotWorkAndPayBringsThemBack()
        {
            var factory = StefanAtTheBowl(new[] { Pack(50) });
            for (var i = 0; i < WageTuning.StrikeFrom; i++)
            {
                factory.StartNewMorning();
            }

            Run(factory, 60f);
            Assert.AreEqual(6, factory.TobaccoStock);
            Assert.AreEqual("on strike: no wages", factory.CrewWaitReason(factory.Crew[(int)CrewId.Stefan]));

            Assert.AreEqual(1, factory.PayWages().Paid.Count);
            Run(factory, 60f);
            Assert.Less(factory.TobaccoStock, 6);
        }

        [Test]
        public void GrumpyCrewTireFasterAtAPost()
        {
            var calm = StefanAtTheBowl();
            var grumpy = StefanAtTheBowl();
            grumpy.StartNewMorning();

            Run(calm, 5f * 60f);
            Run(grumpy, 5f * 60f);

            Assert.Greater(grumpy.Crew[(int)CrewId.Stefan].FatigueLevel, calm.Crew[(int)CrewId.Stefan].FatigueLevel);
        }

        [Test]
        public void ANewMorningMakesEveryoneDueAgain()
        {
            var factory = StefanAtTheBowl(new[] { Pack(50) });
            factory.PayWages();
            Assert.AreEqual(0, factory.Wages.TotalDue(factory.Roster));

            factory.StartNewMorning();

            Assert.AreEqual(WageTuning.StefanWage, factory.Wages.TotalDue(factory.Roster));
            Assert.AreEqual(WageMood.Content, factory.Wages.Mood(CrewId.Stefan));
        }
    }
}
