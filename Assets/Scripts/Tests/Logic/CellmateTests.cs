using System;
using CircusGame.Character;
using CircusGame.Police;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class CellmateTests
    {
        static readonly PlanePoint s_CellCentre = new PlanePoint(0f, 0f);

        [Test]
        public void EachCellmateGivesOncePerStay()
        {
            var rules = new CellmateRules();
            Assert.AreEqual(CellmateResult.AbilityGranted, rules.TryTalk(1, Cellmate.OldTimer));
            Assert.AreEqual(CellmateResult.AbilityAlreadyGiven, rules.TryTalk(1, Cellmate.OldTimer));
            Assert.AreEqual(CellmateResult.TattooGiven, rules.TryTalk(1, Cellmate.TattooArtist), "the other cellmate still gives hers");
            Assert.AreEqual(CellmateResult.TattooAlreadyGiven, rules.TryTalk(1, Cellmate.TattooArtist));
            Assert.AreEqual(CellmateResult.AbilityGranted, rules.TryTalk(2, Cellmate.OldTimer), "another prisoner gets theirs");
        }

        [Test]
        public void LeavingTheCellStartsANewStay()
        {
            var rules = new CellmateRules();
            rules.TryTalk(1, Cellmate.OldTimer);
            rules.TryTalk(2, Cellmate.OldTimer);

            rules.EndStays(id => id == 2);

            Assert.IsFalse(rules.HasGiven(1, Cellmate.OldTimer), "player 1 was released");
            Assert.IsTrue(rules.HasGiven(2, Cellmate.OldTimer), "player 2 is still inside");
            Assert.AreEqual(CellmateResult.AbilityGranted, rules.TryTalk(1, Cellmate.OldTimer));
        }

        [Test]
        public void UngiveLetsTheHostRetryAFailedGift()
        {
            var rules = new CellmateRules();
            rules.TryTalk(1, Cellmate.OldTimer);
            rules.Ungive(1, Cellmate.OldTimer);
            Assert.AreEqual(CellmateResult.AbilityGranted, rules.TryTalk(1, Cellmate.OldTimer));
        }

        [Test]
        public void TheArtistNeverInksTheSameDesignTwiceInARow()
        {
            var random = new Random(5);
            for (var current = 0; current < AppearanceExtras.FaceTattooCount; current++)
            {
                for (var i = 0; i < 200; i++)
                {
                    var pick = CellmateRules.PickTattoo((FaceTattoo)current, random);
                    Assert.AreNotEqual(FaceTattoo.None, pick);
                    Assert.AreNotEqual((FaceTattoo)current, pick);
                    Assert.Less((int)pick, AppearanceExtras.FaceTattooCount);
                }
            }
        }

        [Test]
        public void TheArtistUsesEveryDesign()
        {
            var random = new Random(9);
            var seen = new bool[AppearanceExtras.FaceTattooCount];
            for (var i = 0; i < 500; i++)
            {
                seen[(int)CellmateRules.PickTattoo(FaceTattoo.None, random)] = true;
            }

            for (var design = 1; design < seen.Length; design++)
            {
                Assert.IsTrue(seen[design], $"design {(FaceTattoo)design} never picked");
            }
        }

        [Test]
        public void BothCellmatesCanBeReachedFromTheMiddleOfTheCell()
        {
            // A jailed player can't walk (PB-3), so both must be in reach from where they are put.
            Assert.IsTrue(CellmateRules.InReach(s_CellCentre, Cellmate.OldTimer));
            Assert.IsTrue(CellmateRules.InReach(s_CellCentre, Cellmate.TattooArtist));
            Assert.IsFalse(CellmateRules.InReach(new PlanePoint(0f, 20f), Cellmate.OldTimer));
        }

        [Test]
        public void ThePlayerTalksToTheCellmateTheyFace()
        {
            var oldTimer = CellmateTuning.OldTimerSpot;
            var artist = CellmateTuning.TattooArtistSpot;
            var toOldTimer = (float)(Math.Atan2(oldTimer.X, oldTimer.Z) * 180.0 / Math.PI);
            var toArtist = (float)(Math.Atan2(artist.X, artist.Z) * 180.0 / Math.PI);

            Assert.IsTrue(CellmateRules.TryFindFacing(s_CellCentre, toOldTimer, out var faced));
            Assert.AreEqual(Cellmate.OldTimer, faced);
            Assert.IsTrue(CellmateRules.TryFindFacing(s_CellCentre, toArtist + 360f, out faced), "yaw wraps around");
            Assert.AreEqual(Cellmate.TattooArtist, faced);
        }

        [Test]
        public void LookingAwayFindsNobody()
        {
            // The cellmates stand in the north-west and south-east corners, so the other two corners are empty.
            Assert.IsFalse(CellmateRules.TryFindFacing(s_CellCentre, 45f, out _), "north-east corner");
            Assert.IsFalse(CellmateRules.TryFindFacing(s_CellCentre, -135f, out _), "south-west corner");
            Assert.IsFalse(CellmateRules.TryFindFacing(new PlanePoint(0f, 30f), 180f, out _), "out of reach");
        }

        [Test]
        public void EveryResultHasALine()
        {
            foreach (CellmateResult result in Enum.GetValues(typeof(CellmateResult)))
            {
                Assert.IsFalse(string.IsNullOrEmpty(CellmateTexts.For(result, FaceTattoo.Anchor)));
            }

            StringAssert.Contains("anchor", CellmateTexts.For(CellmateResult.TattooGiven, FaceTattoo.Anchor));
            Assert.IsFalse(string.IsNullOrEmpty(CellmateTexts.Greeting(new Random(1))));
            foreach (Cellmate cellmate in Enum.GetValues(typeof(Cellmate)))
            {
                StringAssert.StartsWith("E: ", CellmateTexts.Prompt(cellmate));
                Assert.IsFalse(string.IsNullOrEmpty(CellmateTexts.Name(cellmate)));
            }
        }
    }
}
