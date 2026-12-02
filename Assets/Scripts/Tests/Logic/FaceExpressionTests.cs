using System;
using CircusGame.Character;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class FaceExpressionTests
    {
        static SicknessState With(SicknessEffect effect, int level) => SicknessState.FromPacked((ulong)level << ((int)effect * 4));

        [Test]
        public void CoughBeatsSmokingBeatsTimedBeatsSickBeatsIdle()
        {
            var idle = FaceExpression.Smile;
            Assert.AreEqual(FaceExpression.Cough, ExpressionRules.Pick(true, true, FaceExpression.Laugh, 1f, idle));
            Assert.AreEqual(FaceExpression.Smoking, ExpressionRules.Pick(false, true, FaceExpression.Laugh, 1f, idle));
            Assert.AreEqual(FaceExpression.Laugh, ExpressionRules.Pick(false, false, FaceExpression.Laugh, 1f, idle));
            Assert.AreEqual(FaceExpression.Sick, ExpressionRules.Pick(false, false, null, 1f, idle));
            Assert.AreEqual(FaceExpression.Smile, ExpressionRules.Pick(false, false, null, 0.1f, idle));
        }

        [Test]
        public void SickSeverityReadsOnlyVisibleEffects()
        {
            Assert.AreEqual(0f, ExpressionRules.SickSeverity(SicknessState.Healthy));
            Assert.AreEqual(1f, ExpressionRules.SickSeverity(With(SicknessEffect.Sweat, 15)), 1e-5f);
            Assert.AreEqual(0f, ExpressionRules.SickSeverity(With(SicknessEffect.Obesity, 15)), "weight alone is not a sick face");
            Assert.AreEqual(0f, ExpressionRules.SickSeverity(With(SicknessEffect.RedNose, 15)));
            Assert.GreaterOrEqual(ExpressionRules.SickSeverity(With(SicknessEffect.GreenFace, 8)), ExpressionRules.SickThreshold);
        }

        [Test]
        public void CrowdReactionsMapToFaces()
        {
            Assert.IsTrue(ExpressionRules.TryFromReaction(CrowdReaction.Cheer, out var e));
            Assert.AreEqual(FaceExpression.Smile, e);
            Assert.IsTrue(ExpressionRules.TryFromReaction(CrowdReaction.Laugh, out e));
            Assert.AreEqual(FaceExpression.Laugh, e);
            Assert.IsTrue(ExpressionRules.TryFromReaction(CrowdReaction.Boo, out e));
            Assert.AreEqual(FaceExpression.Frown, e);
            Assert.IsTrue(ExpressionRules.TryFromReaction(CrowdReaction.Gasp, out e));
            Assert.AreEqual(FaceExpression.Shock, e);
            Assert.IsFalse(ExpressionRules.TryFromReaction(CrowdReaction.DrumRoll, out _));
            Assert.IsFalse(ExpressionRules.TryFromReaction(CrowdReaction.Cymbal, out _));
        }

        [Test]
        public void IdleIsDeterministicSmilesAboutATenthOfTheTimeAndDiffersBySeed()
        {
            var smiles = 0;
            const int steps = 2300;
            for (var i = 0; i < steps; i++)
            {
                var t = i * 0.01f;
                Assert.AreEqual(ExpressionRules.Idle(t, 3), ExpressionRules.Idle(t, 3));
                if (ExpressionRules.Idle(t, 3) == FaceExpression.Smile)
                {
                    smiles++;
                }
            }

            Assert.That(smiles / (float)steps, Is.InRange(0.07f, 0.13f));
            var differs = false;
            for (var i = 0; i < 100 && !differs; i++)
            {
                differs = ExpressionRules.Idle(i * 0.2f, 1) != ExpressionRules.Idle(i * 0.2f, 2);
            }

            Assert.IsTrue(differs);
        }

        [Test]
        public void MoodHoldsATimedReactionThenReturnsToIdle()
        {
            var mood = new ExpressionMood();
            mood.Trigger(FaceExpression.Shock, 10f, 2f);
            Assert.AreEqual(FaceExpression.Shock, mood.Current(11f, false, false, SicknessState.Healthy, 0));
            Assert.AreEqual(FaceExpression.Cough, mood.Current(11f, true, false, SicknessState.Healthy, 0));
            var after = mood.Current(12.5f, false, false, SicknessState.Healthy, 0);
            Assert.AreEqual(ExpressionRules.Idle(12.5f, 0), after);
            mood.Trigger(FaceExpression.Frown, 20f, 5f);
            mood.Clear();
            Assert.AreNotEqual(FaceExpression.Frown, mood.Current(21f, false, false, SicknessState.Healthy, 0));
        }

        [Test]
        public void PosesAreDistinctAndReadable()
        {
            var neutral = FacePoses.For(FaceExpression.Neutral);
            Assert.AreEqual(0f, neutral.MouthOpen);
            Assert.AreEqual(1f, neutral.MouthWidth);
            Assert.Greater(FacePoses.For(FaceExpression.Smile).Smile, 0.3f);
            Assert.Less(FacePoses.For(FaceExpression.Frown).Smile, -0.3f);
            Assert.Greater(FacePoses.For(FaceExpression.Frown).BrowAngle, 10f, "angry brows");
            Assert.Less(FacePoses.For(FaceExpression.Sick).BrowAngle, -10f, "sad brows");
            Assert.Greater(FacePoses.For(FaceExpression.Laugh).MouthOpen, 0.5f);
            Assert.Greater(FacePoses.For(FaceExpression.Shock).EyeScale, 1f);
            Assert.Less(FacePoses.For(FaceExpression.Shock).PupilScale, 1f);
            Assert.Less(FacePoses.For(FaceExpression.Smoking).MouthWidth, 0.7f, "pursed");
            Assert.Greater(FacePoses.For(FaceExpression.Cough).LidClose, 0.5f);

            for (var a = 0; a < 8; a++)
            {
                for (var b = a + 1; b < 8; b++)
                {
                    Assert.AreNotEqual(FacePoses.For((FaceExpression)a), FacePoses.For((FaceExpression)b), $"{(FaceExpression)a} vs {(FaceExpression)b}");
                }
            }
        }

        [Test]
        public void BlendingReachesTheTargetWithoutOvershoot()
        {
            var from = FacePoses.For(FaceExpression.Neutral);
            var to = FacePoses.For(FaceExpression.Laugh);
            Assert.AreEqual(from.MouthOpen, FacePose.Lerp(from, to, 0f).MouthOpen);
            Assert.AreEqual(to.MouthOpen, FacePose.Lerp(from, to, 1f).MouthOpen, 1e-5f);
            Assert.AreEqual(to.Smile, FacePose.Lerp(from, to, 2f).Smile, 1e-5f, "t is clamped");
            var pose = from;
            for (var i = 0; i < 120; i++)
            {
                pose = FacePose.Approach(pose, to, 1f / 60f, FacePoses.BlendRate);
                Assert.LessOrEqual(pose.MouthOpen, to.MouthOpen + 1e-5f);
            }

            Assert.AreEqual(to.MouthOpen, pose.MouthOpen, 0.01f);
            Assert.AreEqual(from, FacePose.Approach(from, to, 0f, FacePoses.BlendRate));
        }

        [Test]
        public void MouthShapeOpensSmilesAndHasValidTriangles()
        {
            Assert.AreEqual(18, MouthShape.VertexCount);
            Assert.AreEqual(48, MouthShape.Triangles.Length);
            foreach (var index in MouthShape.Triangles)
            {
                Assert.That(index, Is.InRange(0, MouthShape.VertexCount - 1));
            }

            MouthShape.Column(4, 0.04f, -0.06f, 0f, 0f, out var x, out var up, out var low);
            Assert.AreEqual(0f, x, 1e-6f);
            Assert.AreEqual(0.004f, up - low, 1e-5f, "closed mouth is a thin line");
            MouthShape.Column(4, 0.04f, -0.06f, 0f, 1f, out _, out var upOpen, out var lowOpen);
            Assert.Greater(upOpen - lowOpen, 0.04f);

            MouthShape.Column(0, 0.04f, -0.06f, 1f, 0f, out var cornerX, out var cornerUp, out _);
            MouthShape.Column(4, 0.04f, -0.06f, 1f, 0f, out _, out var middleUp, out _);
            Assert.AreEqual(-0.04f, cornerX, 1e-6f);
            Assert.Greater(cornerUp, middleUp, "a smile lifts the corners");
            MouthShape.Column(0, 0.04f, -0.06f, -1f, 0f, out _, out var frownUp, out _);
            Assert.Less(frownUp, middleUp, "a frown drops them");
        }
    }
}
