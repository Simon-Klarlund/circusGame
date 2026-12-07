using System;
using CircusGame.Night;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class ShowPlanTests
    {
        static ShowPlan Plan(params CrewId[] freaks) =>
            new ShowPlan(Array.ConvertAll(freaks, f => (f, ShowPlanTuning.MaxEnergy)));

        [Test]
        public void ACardMustFitTheShowTheLaneAndTheEnergy()
        {
            var plan = Plan(CrewId.Stefan, CrewId.SnakeMan);
            Assert.IsTrue(plan.TryPlace(CrewId.Stefan, "tug", 0, out _));
            Assert.IsFalse(plan.TryPlace(CrewId.Stefan, "comb", 5, out var busy), "overlaps her own tug-of-war");
            Assert.AreEqual("They're already busy then.", busy);
            Assert.IsTrue(plan.TryPlace(CrewId.SnakeMan, "signature", 2, out _), "another freak may perform at the same time");
            Assert.IsFalse(plan.TryPlace(CrewId.Stefan, "ladder", ShowPlanTuning.ShowSeconds - 4, out _), "runs past the end");
            Assert.IsFalse(plan.TryPlace(CrewId.Stefan, "signature", 10, out _), "Stefan has her beard act, no signature");
            Assert.IsFalse(plan.TryPlace(CrewId.Mouse, "bow", 10, out _), "not in this show");

            Assert.IsTrue(plan.TryPlace(CrewId.Stefan, "ladder", 8, out _));
            Assert.AreEqual(85, plan.EnergyUsed(CrewId.Stefan));
            Assert.IsFalse(plan.TryPlace(CrewId.Stefan, "braid", 16, out var tired));
            Assert.AreEqual("Not enough energy left.", tired);
            Assert.IsTrue(plan.TryPlace(CrewId.Stefan, "bow", 16, out _), "a bow is free");

            Assert.IsTrue(plan.RemoveAt(CrewId.Stefan, 10));
            Assert.AreEqual(45 + ShowMoves.Bow.Energy, plan.EnergyUsed(CrewId.Stefan));
        }

        [Test]
        public void TiredFreaksBringLessEnergy()
        {
            Assert.AreEqual(ShowPlanTuning.MaxEnergy, ShowPlanTuning.EnergyFor(0f));
            Assert.AreEqual(50, ShowPlanTuning.EnergyFor(CrewFatigue.Max));
            Assert.Less(ShowPlanTuning.EnergyFor(CrewFatigue.ExhaustedFrom), ShowPlanTuning.EnergyFor(CrewFatigue.TiredFrom));
        }

        [Test]
        public void NoFreakCanFillTheShowWithTheirBiggestMoveAlone()
        {
            foreach (CrewId freak in Enum.GetValues(typeof(CrewId)))
            {
                var hand = ShowMoves.For(freak);
                ShowMove best = null;
                foreach (var move in hand)
                {
                    Assert.That(move.Seconds, Is.InRange(1, ShowPlanTuning.ShowSeconds), freak + " " + move.Name);
                    if (best == null || move.Hype / move.Seconds > best.Hype / best.Seconds)
                    {
                        best = move;
                    }
                }

                Assert.Greater(best.Energy, 0, freak + ": the best move must cost energy");
                Assert.Less(ShowPlanTuning.MaxEnergy / best.Energy * best.Seconds, ShowPlanTuning.ShowSeconds, freak + " can fill the show with " + best.Name);
            }
        }

        [Test]
        public void FillingTheGapsWithCheapMovesBeatsOnlyTheBigOnes()
        {
            var bigOnly = Plan(CrewId.Stefan);
            bigOnly.TryPlace(CrewId.Stefan, "tug", 0, out _);
            bigOnly.TryPlace(CrewId.Stefan, "ladder", 8, out _);

            var mixed = Plan(CrewId.Stefan);
            mixed.TryPlace(CrewId.Stefan, "tug", 0, out _);
            mixed.TryPlace(CrewId.Stefan, "ladder", 8, out _);
            for (var start = 16; start + 2 <= ShowPlanTuning.ShowSeconds; start += 2)
            {
                Assert.IsTrue(mixed.TryPlace(CrewId.Stefan, "bow", start, out var why), why);
            }

            var a = ShowPlanScore.Run(bigOnly);
            var b = ShowPlanScore.Run(mixed);
            Assert.AreEqual(14, a.IdleSeconds);
            Assert.AreEqual(0, b.IdleSeconds);
            Assert.Greater(b.Hype, a.Hype);
        }

        [Test]
        public void RepeatsBoreDuosLiftAndThePackMatters()
        {
            var plan = Plan(CrewId.Stefan, CrewId.SnakeMan);
            plan.TryPlace(CrewId.Stefan, "comb", 0, out _);
            plan.TryPlace(CrewId.Stefan, "comb", 3, out _);
            plan.TryPlace(CrewId.SnakeMan, "smoke", 0, out _, packQuality: 5);
            var result = ShowPlanScore.Run(plan);
            var combs = result.Moves.Where(m => m.Move.Move.Id == "comb");
            Assert.AreEqual(3.5f * ShowPlanTuning.DuoFactor, combs[0].Hype, 0.001f, "the first comb runs beside the snake man");
            Assert.AreEqual(3.5f * ShowPlanTuning.RepeatFactor * ShowPlanTuning.DuoFactor, combs[1].Hype, 0.001f, "the second is a repeat (still beside him)");
            var smoke = result.Moves.Where(m => m.Move.Move.IsSmoke)[0];
            Assert.AreEqual(5f * ShowPlanTuning.DuoFactor * ShowPlanTuning.BadBatchFactor, smoke.Hype, 0.001f, "a bad batch");
        }
    }

    static class PlanResultExtensions
    {
        public static System.Collections.Generic.List<(PlannedMove Move, float Hype)> Where(this System.Collections.Generic.IReadOnlyList<(PlannedMove Move, float Hype)> moves,
            Func<(PlannedMove Move, float Hype), bool> match)
        {
            var list = new System.Collections.Generic.List<(PlannedMove Move, float Hype)>();
            foreach (var m in moves)
            {
                if (match(m))
                {
                    list.Add(m);
                }
            }

            return list;
        }
    }
}
