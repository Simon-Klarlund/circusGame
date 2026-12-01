using System.Collections.Generic;
using System.Linq;
using CircusGame.Abilities;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>Pranks (#73, PK-1 to PK-5): which abilities are pranks, the lobby setting and whom a prank hits.</summary>
    public class PrankTests
    {
        static readonly ulong User = 1;

        [Test]
        public void ThreePranksAreAppendedAfterTheFirstNineSoOldIndexesKeep()
        {
            var pranks = AbilityCatalog.All.Where(a => a.IsPrank).ToList();
            Assert.AreEqual(3, pranks.Count);
            Assert.AreEqual(AbilityCatalog.GrandFinale, AbilityCatalog.ByIndex(8).Id);
            foreach (var prank in pranks)
            {
                Assert.GreaterOrEqual(AbilityCatalog.IndexOf(prank.Id), 9);
                Assert.Greater(prank.DurationSeconds, 0f);
                Assert.Greater(prank.Magnitude, 0f);
            }

            Assert.IsTrue(AbilityCatalog.TryGet(AbilityCatalog.UpsideDown, out var flip));
            Assert.AreEqual(5f, flip.DurationSeconds, "The issue's example: upside down for 5 seconds.");
            Assert.AreEqual(AbilityRarity.Rare, flip.Rarity);
        }

        [Test]
        public void OnlyThePrankKindsArePranks()
        {
            Assert.IsTrue(PrankRules.IsPrank(AbilityEffectKind.PrankUpsideDown));
            Assert.IsTrue(PrankRules.IsPrank(AbilityEffectKind.PrankSmokeEyes));
            Assert.IsTrue(PrankRules.IsPrank(AbilityEffectKind.PrankJellyLegs));
            Assert.IsFalse(PrankRules.IsPrank(AbilityEffectKind.ShowBonus));
            Assert.IsFalse(PrankRules.IsPrank(AbilityEffectKind.None));
            Assert.AreEqual(9, AbilityCatalog.All.Count(a => !a.IsPrank && !a.IsTownUnique));
        }

        [TestCase(PrankMode.Off, false, PrankBlock.TurnedOff)]
        [TestCase(PrankMode.Off, true, PrankBlock.TurnedOff)]
        [TestCase(PrankMode.OutsideShows, false, PrankBlock.None)]
        [TestCase(PrankMode.OutsideShows, true, PrankBlock.ShowRunning)]
        [TestCase(PrankMode.Always, false, PrankBlock.None)]
        [TestCase(PrankMode.Always, true, PrankBlock.None)]
        [TestCase((PrankMode)42, false, PrankBlock.TurnedOff)]
        public void TheLobbySettingDecidesWhenPranksWork(PrankMode mode, bool showRunning, PrankBlock expected)
        {
            Assert.AreEqual(expected, PrankRules.CheckSetting(mode, showRunning));
        }

        [Test]
        public void KnownModesAreTheThreeSettings()
        {
            Assert.IsTrue(PrankRules.IsKnownMode(0));
            Assert.IsTrue(PrankRules.IsKnownMode(2));
            Assert.IsFalse(PrankRules.IsKnownMode(3));
            Assert.IsFalse(PrankRules.IsKnownMode(-1));
        }

        [Test]
        public void EveryBlockButNoneHasALine()
        {
            Assert.IsEmpty(PrankTexts.BlockedLine(PrankBlock.None));
            Assert.IsNotEmpty(PrankTexts.BlockedLine(PrankBlock.TurnedOff));
            Assert.IsNotEmpty(PrankTexts.BlockedLine(PrankBlock.ShowRunning));
            StringAssert.Contains("8 m", PrankTexts.BlockedLine(PrankBlock.NoTarget));
            Assert.AreEqual("You pranked Player 2: Jelly legs!", PrankTexts.LandedLine("You", "Jelly legs", "Player 2"));
            Assert.AreEqual("Player 1 pranked you: Upside down!", PrankTexts.LandedLine("Player 1", "Upside down", "you"));
        }

        static bool Pick(IReadOnlyList<PrankCandidate> candidates, out ulong target) =>
            PrankRules.TryPickTarget(User, 0f, 0f, 0f, 1f, candidates, out target);

        [Test]
        public void HitsThePlayerInFrontWithinReach()
        {
            Assert.IsTrue(Pick(new[] { new PrankCandidate(2, 0.5f, 4f) }, out var target));
            Assert.AreEqual(2UL, target);
        }

        [Test]
        public void MissesPlayersBehindToTheSideOrTooFar()
        {
            Assert.IsFalse(Pick(new[] { new PrankCandidate(2, 0f, -3f) }, out _), "behind");
            Assert.IsFalse(Pick(new[] { new PrankCandidate(2, 4f, 1f) }, out _), "to the side, outside the cone");
            Assert.IsFalse(Pick(new[] { new PrankCandidate(2, 0f, PrankTuning.Range + 0.5f) }, out _), "too far");
            Assert.IsTrue(Pick(new[] { new PrankCandidate(2, 0f, PrankTuning.Range - 0.1f) }, out _), "just in reach");
        }

        [Test]
        public void NeverHitsTheUserOrSomeoneWhoCantBePranked()
        {
            Assert.IsFalse(Pick(new[] { new PrankCandidate(User, 0f, 2f) }, out _));
            Assert.IsFalse(Pick(new[] { new PrankCandidate(2, 0f, 2f, canBePranked: false) }, out _));
            Assert.IsTrue(Pick(new[] { new PrankCandidate(2, 0f, 2f, false), new PrankCandidate(3, 0f, 6f) }, out var target));
            Assert.AreEqual(3UL, target);
        }

        [Test]
        public void PicksTheNearestAndBreaksNearTiesByAim()
        {
            Assert.IsTrue(Pick(new[] { new PrankCandidate(2, 0f, 7f), new PrankCandidate(3, 0f, 3f), new PrankCandidate(4, 0f, 5f) },
                out var nearest));
            Assert.AreEqual(3UL, nearest);

            // Two players about as far away: the one in the middle of the aim wins.
            Assert.IsTrue(Pick(new[] { new PrankCandidate(2, 1.5f, 4f), new PrankCandidate(3, 0f, 4.2f) }, out var aimed));
            Assert.AreEqual(3UL, aimed);
        }

        [Test]
        public void SomeoneRightOnTopOfTheUserCountsAsInFront()
        {
            Assert.IsTrue(Pick(new[] { new PrankCandidate(2, 0.01f, -0.01f) }, out var target));
            Assert.AreEqual(2UL, target);
        }

        [Test]
        public void ABrokenAimOrNoCandidatesHitNobody()
        {
            Assert.IsFalse(PrankRules.TryPickTarget(User, 0f, 0f, 0f, 0f, new[] { new PrankCandidate(2, 0f, 2f) }, out _));
            Assert.IsFalse(PrankRules.TryPickTarget(User, 0f, 0f, float.NaN, 1f, new[] { new PrankCandidate(2, 0f, 2f) }, out _));
            Assert.IsFalse(PrankRules.TryPickTarget(User, 0f, 0f, 0f, 1f, null, out _));
            Assert.IsFalse(Pick(new PrankCandidate[0], out _));
        }

        [Test]
        public void APrankRunsOnTheTargetAndRefreshesInsteadOfStacking()
        {
            Assert.IsTrue(AbilityCatalog.TryGet(AbilityCatalog.JellyLegs, out var jelly));
            var effects = new AbilityEffects();
            effects.Activate(2, jelly, 10.0);
            Assert.AreEqual(PrankTuning.JellyLegsSpeedFactor, effects.Magnitude(2, AbilityEffectKind.PrankJellyLegs, 11.0));
            Assert.AreEqual(0f, effects.Magnitude(User, AbilityEffectKind.PrankJellyLegs, 11.0));
            effects.Activate(2, jelly, 15.0);
            Assert.IsTrue(effects.IsActive(2, AbilityEffectKind.PrankJellyLegs, 15.0 + jelly.DurationSeconds - 0.1));
            Assert.IsFalse(effects.IsActive(2, AbilityEffectKind.PrankJellyLegs, 15.0 + jelly.DurationSeconds + 0.1));
        }

        [Test]
        public void ALateJoinerCanLoadARunningPrank()
        {
            var effects = new AbilityEffects();
            Assert.IsTrue(effects.Load(3, AbilityEffectKind.PrankUpsideDown, 2f, 1f, 0.0));
            Assert.IsTrue(effects.IsActive(3, AbilityEffectKind.PrankUpsideDown, 1.0));
        }
    }
}
