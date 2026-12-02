using System.Linq;
using System.Collections.Generic;
using CircusGame.Economy;
using CircusGame.Progress;
using CircusGame.Vehicles;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The morning board (MB-1 to MB-4) and the next step towards leaving Braila, also over a whole paper Braila.</summary>
    public class MorningReportTests
    {
        const long k_Payment = BrailaEconomy.FirstDebtPaymentLei;
        const long k_Truck = 1200;

        static MorningFacts Facts(long clean = 0, long dirty = 0, int xp = 0, int truck = 1, bool paid = false) => new MorningFacts
        {
            DayNumber = 2,
            HasNight = true,
            CleanLei = clean,
            DirtyLei = dirty,
            CrewXp = xp,
            TruckLevel = truck,
            FirstPaymentMade = paid,
            NextPaymentLei = k_Payment,
            TruckPriceLei = k_Truck,
        };

        [Test]
        public void LeiUsesAThousandsDot()
        {
            Assert.AreEqual("1.200 lei", BrailaNextStep.Lei(1200));
            Assert.AreEqual("800 lei", BrailaNextStep.Lei(800));
            Assert.AreEqual("0 lei", BrailaNextStep.Lei(0));
        }

        [Test]
        public void NoMoneyAtAllPointsAtTheShowAndTheNight()
        {
            var report = MorningReport.Build(Facts());

            StringAssert.Contains("2.000 lei", report.NextStep);
            StringAssert.Contains("sell cigarettes", report.NextStep);
        }

        [Test]
        public void DirtyMoneyPointsAtLaundering()
        {
            var report = MorningReport.Build(Facts(clean: 300, dirty: 500));

            StringAssert.Contains("1.700 lei", report.NextStep);
            StringAssert.Contains("launder", report.NextStep);
        }

        [Test]
        public void TheDebtComesBeforeTheTruckWhenBothAreAffordable()
        {
            Assert.That(MorningReport.Build(Facts(clean: 5000)).NextStep, Does.Contain("instalment"));
            Assert.That(MorningReport.Build(Facts(clean: 5000, paid: true)).NextStep, Does.Contain("Truck level 2"));
        }

        [Test]
        public void TheTruckIsSuggestedWhenOnlyItIsAffordable()
        {
            // 900 is enough for the payment, so that comes first; with the payment made, 1.200 buys the truck.
            Assert.That(MorningReport.Build(Facts(clean: 900)).NextStep, Does.Contain("instalment"));
            Assert.That(MorningReport.Build(Facts(clean: 1200, paid: true)).NextStep, Does.Contain("Truck"));
        }

        [Test]
        public void WithEverythingBoughtTheCrewXpIsWhatIsLeft()
        {
            var report = MorningReport.Build(Facts(xp: 15, truck: 2, paid: true));

            StringAssert.Contains("5 more experience", report.NextStep);
            Assert.IsFalse(report.Requirement.AllMet);
        }

        [Test]
        public void AllMetSaysTheHostCanLeave()
        {
            var report = MorningReport.Build(Facts(xp: CrewLevels.LevelThreeAtXp, truck: 2, paid: true));

            Assert.IsTrue(report.Requirement.AllMet);
            StringAssert.Contains("leave Braila", report.NextStep);
        }

        [Test]
        public void NightLinesShowGainLossAndNothing()
        {
            var facts = Facts(dirty: 240);
            facts.NightDirtyChange = 240;
            facts.NightXpGained = CrewLevels.NightXp;
            var report = MorningReport.Build(facts);
            StringAssert.Contains("240 lei in dirty money", report.NightLines[0]);
            StringAssert.Contains("2 experience", report.NightLines[1]);

            facts.NightDirtyChange = -100;
            StringAssert.Contains("cost 100 lei", MorningReport.Build(facts).NightLines[0]);

            facts.NightDirtyChange = 0;
            facts.NightXpGained = 0;
            var quiet = MorningReport.Build(facts);
            StringAssert.Contains("no dirty money", quiet.NightLines[0]);
            StringAssert.Contains("sold nothing", quiet.NightLines[1]);
        }

        [Test]
        public void AMachineThatMissedTheNightOnlyShowsTheWallet()
        {
            var facts = Facts(clean: 10, dirty: 20);
            facts.HasNight = false;

            var report = MorningReport.Build(facts);

            Assert.AreEqual(1, report.NightLines.Count);
            StringAssert.Contains("10 lei clean, 20 lei dirty", report.NightLines[0]);
        }

        [Test]
        public void WarningsOnlyWhenSomethingIsWrong()
        {
            Assert.AreEqual(0, MorningReport.Build(Facts()).Warnings.Count);

            var facts = Facts();
            facts.TiredCrew = new List<string> { "Stefan", "The Mouse" };
            facts.WagesDue = 3;
            facts.JailedPlayers = 1;
            var warnings = MorningReport.Build(facts).Warnings;

            Assert.AreEqual(3, warnings.Count);
            StringAssert.Contains("Stefan, The Mouse", warnings[0]);
            StringAssert.Contains("3 points", warnings[1]);
            StringAssert.Contains("cell", warnings[2]);
        }

        [Test]
        public void TitleNamesTheDay()
        {
            Assert.AreEqual("Morning · day 2 in Braila", MorningReport.Build(Facts()).Title);
        }

        /// <summary>
        /// A whole paper Braila with the real debt, crew levels and truck levels: every day a successful show (tickets
        /// laundered from the night), every night a sale. The next step moves from money to the debt to the truck to XP
        /// to leaving, and the crew can leave within <see cref="BrailaEconomy.TargetDays"/> days plus a margin.
        /// </summary>
        [Test]
        public void APaperBrailaWalksThroughEveryNextStepToLeaving()
        {
            var wallet = new SharedWallet();
            var debt = new TobaccoDebt();
            var crew = new CrewLevels();
            var truck = new TruckLevels();
            var seen = new List<string>();
            var leftOnDay = 0;

            for (var day = 1; day <= BrailaEconomy.TargetDays + 4 && leftOnDay == 0; day++)
            {
                // Day: the show sells 130 clean, the launder cap (2 × tickets) cleans dirty money, crew XP for the show.
                wallet.AddClean(130);
                wallet.TryLaunder(System.Math.Min(wallet.Dirty, 260));
                crew.AwardShow(true);

                // The crew acts on the board's advice when it can.
                var facts = new MorningFacts
                {
                    DayNumber = day,
                    CleanLei = wallet.Clean,
                    DirtyLei = wallet.Dirty,
                    CrewXp = crew.Xp,
                    TruckLevel = truck.Level,
                    FirstPaymentMade = debt.FirstPaymentMade,
                    NextPaymentLei = debt.NextPaymentLei,
                    TruckPriceLei = k_Truck,
                };
                var step = MorningReport.Build(facts).NextStep;
                seen.Add(step);
                if (step.Contains("instalment"))
                {
                    Assert.AreEqual(DebtPaymentResult.Paid, debt.TryPayInstallment(wallet));
                }
                else if (step.Contains("Truck level 2"))
                {
                    Assert.IsTrue(wallet.TrySpendClean(k_Truck));
                    Assert.IsTrue(truck.TryLevelUp());
                }
                else if (step.Contains("leave Braila"))
                {
                    leftOnDay = day;
                    break;
                }

                // Night: the crew sells packs for dirty money and gets XP for it.
                wallet.AddDirty(400);
                crew.AwardNight();
            }

            Assert.Greater(leftOnDay, 0, "The crew never got to leave Braila. Steps: " + string.Join(" | ", seen));
            Assert.That(seen, Has.Some.Contains("You're short"));
            Assert.That(seen, Has.Some.Contains("instalment"));
            Assert.That(seen, Has.Some.Contains("Truck level 2"));
        }

        [Test]
        public void MissedShowAndCaughtPlayersGetTheirOwnLines()
        {
            var facts = Facts(clean: 10, dirty: 20);
            facts.HasNight = true;
            facts.ShowMissed = true;
            facts.Caught = new List<CaughtPlayer> { new CaughtPlayer("Peter", 30), new CaughtPlayer("Simown", 0) };

            var lines = MorningReport.Build(facts).NightLines;

            CollectionAssert.Contains(lines, "No show yesterday. A day without a show costs reputation.");
            Assert.IsTrue(lines.Any(l => l.Contains("Peter was caught by the police bear") && l.Contains("30 lei fine")));
            Assert.IsTrue(lines.Any(l => l == "Simown was caught by the police bear: goods taken."));
        }

        [Test]
        public void NoMissedShowLineWithoutANight()
        {
            var facts = Facts();
            facts.HasNight = false;
            facts.ShowMissed = true;

            Assert.IsFalse(MorningReport.Build(facts).NightLines.Any(l => l.StartsWith("No show")));
        }
    }
}
