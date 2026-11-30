using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class ScoreCalculatorTests
    {
        readonly ShowTuning m_Tuning = new ShowTuning();

        [Test]
        public void SoloHasNoJudgeShift()
        {
            Assert.AreEqual(0f, ScoreCalculator.JudgeShift(new int[0], m_Tuning), 0.001f);
            Assert.AreEqual(60, ScoreCalculator.FinalScore(60f, new int[0], m_Tuning));
        }

        [TestCase(1, -5f)]
        [TestCase(10, 5f)]
        public void JudgesMoveTheScoreAtMostFive(int card, float expected)
        {
            Assert.AreEqual(expected, ScoreCalculator.JudgeShift(new[] { card, card }, m_Tuning), 0.001f);
        }

        [Test]
        public void MiddleCardsAreNeutral()
        {
            Assert.AreEqual(0f, ScoreCalculator.JudgeShift(new[] { 5, 6 }, m_Tuning), 0.001f);
        }

        [Test]
        public void JudgeCardsAreClamped()
        {
            Assert.AreEqual(5f, ScoreCalculator.JudgeShift(new[] { 99 }, m_Tuning), 0.001f);
        }

        [Test]
        public void GoodJudgesCanLiftAShowOverTheLine()
        {
            Assert.IsFalse(ScoreCalculator.IsSuccess(ScoreCalculator.FinalScore(63f, new int[0], m_Tuning), m_Tuning));
            Assert.IsTrue(ScoreCalculator.IsSuccess(ScoreCalculator.FinalScore(63f, new[] { 10 }, m_Tuning), m_Tuning));
        }

        [Test]
        public void SuccessAtSixtySeven()
        {
            Assert.IsFalse(ScoreCalculator.IsSuccess(66, m_Tuning));
            Assert.IsTrue(ScoreCalculator.IsSuccess(67, m_Tuning));
        }

        [TestCase(0, 1)]
        [TestCase(19, 1)]
        [TestCase(20, 2)]
        [TestCase(40, 3)]
        [TestCase(66, 3)]
        [TestCase(67, 4)]
        [TestCase(85, 5)]
        [TestCase(100, 5)]
        public void StarBands(int score, int stars)
        {
            Assert.AreEqual(stars, ScoreCalculator.Stars(score, m_Tuning));
        }

        [Test]
        public void FinalScoreIsClamped()
        {
            Assert.AreEqual(100, ScoreCalculator.FinalScore(99f, new[] { 10 }, m_Tuning));
            Assert.AreEqual(0, ScoreCalculator.FinalScore(2f, new[] { 1 }, m_Tuning));
        }
    }
}
