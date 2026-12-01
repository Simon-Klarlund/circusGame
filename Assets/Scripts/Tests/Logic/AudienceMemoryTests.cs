using System;
using System.Linq;
using CircusGame.Show;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>Town tastes and bored audiences (#105, TA-1 to TA-5).</summary>
    public class AudienceMemoryTests
    {
        const string Braila = TourRoute.BrailaId;

        static AudienceMemory OneShowWith(params TrickType[] tricks)
        {
            var memory = new AudienceMemory();
            memory.BeginShow(Braila);
            foreach (var trick in tricks)
            {
                memory.Record(trick);
            }

            memory.EndShow();
            return memory;
        }

        [Test]
        public void EveryTrickHasAFamilyAndEveryTourTownATaste()
        {
            foreach (TrickType trick in Enum.GetValues(typeof(TrickType)))
            {
                Assert.IsTrue(Enum.IsDefined(typeof(TrickFamily), TrickFamilies.Of(trick)));
            }

            foreach (var city in TourRoute.CreateTour().Cities)
            {
                var taste = TownTaste.For(city.Id);
                Assert.IsFalse(taste.IsNeutral, city.Id);
                Assert.AreNotEqual(taste.Loves, taste.Dull);
                StringAssert.StartsWith(city.Name, taste.Line);
            }

            Assert.IsTrue(TownTaste.For("atlantis").IsNeutral);
        }

        [Test]
        public void BrailaLovesSmokeAndFindsTheRoutineDull()
        {
            var tuning = new AudienceTuning();
            var braila = TownTaste.For(Braila);
            Assert.AreEqual(tuning.LovedMultiplier, braila.Multiplier(TrickType.SmokeRing, tuning));
            Assert.AreEqual(tuning.DullMultiplier, braila.Multiplier(TrickType.GrabBeard, tuning));
            Assert.AreEqual(1f, braila.Multiplier(TrickType.Flip, tuning));
            Assert.AreEqual(1f, TownTaste.For("atlantis").Multiplier(TrickType.SmokeRing, tuning));
        }

        [Test]
        public void ANewTrickGetsTheNoveltyBonusOncePerShow()
        {
            var memory = new AudienceMemory();
            memory.BeginShow(Braila);
            Assert.AreEqual(memory.Tuning.NoveltyMultiplier, memory.Multiplier(TrickType.Flip), 1e-5);
            memory.Record(TrickType.Flip);
            Assert.AreEqual(1f, memory.Multiplier(TrickType.Flip), 1e-5, "second flip in the same show is not new any more");
        }

        [Test]
        public void TheTownGetsBoredOfTricksFromItsLastShows()
        {
            var memory = OneShowWith(TrickType.Flip, TrickType.Flip, TrickType.Flip);
            Assert.AreEqual(3, memory.TimesSeen(Braila, TrickType.Flip));
            Assert.AreEqual(Math.Pow(0.9, 3), memory.BoredMultiplier(Braila, TrickType.Flip), 1e-5);
            memory.BeginShow(Braila);
            Assert.AreEqual(Math.Pow(0.9, 3), memory.Multiplier(TrickType.Flip), 1e-5, "no novelty for a trick the town has seen");
            Assert.AreEqual(0, memory.TimesSeen("bukarest", TrickType.Flip), "another town hasn't seen it");
        }

        [Test]
        public void BoredomHasAFloor()
        {
            var memory = OneShowWith(Enumerable.Repeat(TrickType.JumpFromLadder, 30).ToArray());
            Assert.AreEqual(memory.Tuning.MinBoredMultiplier, memory.BoredMultiplier(Braila, TrickType.JumpFromLadder), 1e-5);
        }

        [Test]
        public void TheFixedStepsOfTheActNeverBoreOrCountAsNew()
        {
            var memory = OneShowWith(TrickType.LadderPlaced, TrickType.HoldSteady, TrickType.Bow, TrickType.Bow);
            memory.BeginShow(Braila);
            Assert.AreEqual(1f, memory.BoredMultiplier(Braila, TrickType.Bow));
            // The bow is dull in Braila (routine) but neither bored nor new.
            Assert.AreEqual(memory.Tuning.DullMultiplier, memory.Multiplier(TrickType.Bow), 1e-5);
            Assert.AreEqual(1f, memory.Multiplier(TrickType.LadderPlaced) / memory.Tuning.DullMultiplier, 1e-5);
        }

        [Test]
        public void OnlyTheLastTwoShowsAreRemembered()
        {
            var memory = OneShowWith(TrickType.Flip);
            memory.BeginShow(Braila);
            memory.EndShow();
            Assert.AreEqual(1, memory.TimesSeen(Braila, TrickType.Flip));
            memory.BeginShow(Braila);
            memory.EndShow();
            Assert.AreEqual(0, memory.TimesSeen(Braila, TrickType.Flip), "a town forgets after two shows without it");
        }

        [Test]
        public void OutsideAShowEverythingCountsTheSameAndNothingIsRecorded()
        {
            var memory = new AudienceMemory();
            Assert.IsFalse(memory.InShow);
            Assert.AreEqual(1f, memory.Multiplier(TrickType.SmokeRing));
            memory.Record(TrickType.SmokeRing);
            Assert.AreEqual(string.Empty, memory.EndShow());
            Assert.AreEqual(0, memory.TimesSeen(Braila, TrickType.SmokeRing));
        }

        [Test]
        public void ACancelledShowIsForgotten()
        {
            var memory = new AudienceMemory();
            memory.BeginShow(Braila);
            memory.Record(TrickType.Flip);
            memory.CancelShow();
            Assert.IsFalse(memory.InShow);
            Assert.AreEqual(0, memory.TimesSeen(Braila, TrickType.Flip));
        }

        [Test]
        public void TheResultNoteNamesTheTasteTheTiredTrickAndNewTricks()
        {
            var memory = OneShowWith(TrickType.Flip, TrickType.Flip, TrickType.Flip);
            memory.BeginShow(Braila);
            memory.Record(TrickType.Flip);
            memory.Record(TrickType.SmokeRing);
            var note = memory.EndShow();
            StringAssert.Contains("Braila loves smoke", note);
            StringAssert.Contains("Flip", note);
            StringAssert.Contains("One trick new", note);
        }

        [Test]
        public void AFirstShowNoteHasNoTiredTrick()
        {
            var memory = new AudienceMemory();
            memory.BeginShow(Braila);
            memory.Record(TrickType.Flip);
            memory.Record(TrickType.SmokeRing);
            var note = memory.EndShow();
            StringAssert.DoesNotContain("yawns", note);
            StringAssert.Contains("2 tricks new", note);
        }

        [Test]
        public void TheMultiplierFeedsTheHypeModel()
        {
            var tuning = new ShowTuning();
            var plain = new HypeModel(tuning);
            var tasted = new HypeModel(tuning);
            var memory = new AudienceMemory();
            memory.BeginShow(Braila);
            var a = plain.ApplyTrick(TrickType.SmokeRing, 1f);
            var b = tasted.ApplyTrick(TrickType.SmokeRing, 1f, memory.Multiplier(TrickType.SmokeRing));
            Assert.Greater(b, a, "Braila loves smoke and has never seen it");
        }
    }
}
