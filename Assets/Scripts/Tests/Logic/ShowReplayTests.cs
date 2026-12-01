using System;
using System.Collections.Generic;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The show replay and highlight reel (#20, #21, RP-1 to RP-8).</summary>
    public sealed class ShowReplayTests
    {
        const ulong k_Anna = 1;
        const ulong k_Bo = 2;

        static ShowMoment Stunt(double time, TrickType trick, ulong actor, float gain) =>
            ShowMoment.ForStunt(time, trick, actor, gain, 0f, 0f, 0f);

        static ShowMoment Fail(double time, FailType fail, ulong actor) => ShowMoment.ForFail(time, fail, actor, 0f, 0f, 0f);

        static List<HighlightClip> Pick(params ShowMoment[] moments)
        {
            var clips = new List<HighlightClip>();
            HighlightReel.Pick(moments, clips);
            return clips;
        }

        // ---------------------------------------------------------------- Picking the reel

        [Test]
        public void NoMomentsMeansNoReel()
        {
            Assert.IsEmpty(Pick());
        }

        [Test]
        public void SmallStuntsNeverMakeTheReel()
        {
            Assert.IsEmpty(Pick(Stunt(10, TrickType.HoldSteady, ShowMoment.NoActor, 1f), Stunt(20, TrickType.Bow, k_Anna, 1.5f)));
        }

        [Test]
        public void AFlipAndItsLandingAreOneClip()
        {
            var clips = Pick(Stunt(10, TrickType.Flip, k_Anna, 7.5f), Stunt(11, TrickType.Landing, k_Anna, 5f));

            Assert.AreEqual(1, clips.Count);
            Assert.AreEqual(ClipTag.BestStunt, clips[0].Tag);
            Assert.AreEqual(TrickType.Flip, clips[0].Trick);
            Assert.AreEqual(10 - ReplayTuning.PreSeconds, clips[0].Start, 1e-6);
            Assert.AreEqual(11 + ReplayTuning.PostSeconds, clips[0].End, 1e-6);
            Assert.AreEqual(12.5f, clips[0].Score, 1e-4f);
        }

        [Test]
        public void DifferentPerformersAreNotMerged()
        {
            var clips = Pick(Stunt(10, TrickType.Flip, k_Anna, 7.5f), Stunt(30, TrickType.RingDive, k_Bo, 7f));

            Assert.AreEqual(2, clips.Count);
            Assert.AreEqual(k_Anna, clips[0].Actor);
            Assert.AreEqual(k_Bo, clips[1].Actor);
        }

        [Test]
        public void ALongStreakIsCutIntoSeveralEvents()
        {
            var moments = new List<ShowMoment>();
            for (var i = 0; i < 10; i++)
            {
                moments.Add(Stunt(10 + i, TrickType.TrampolineBounce, k_Anna, 3f));
            }

            var clips = new List<HighlightClip>();
            HighlightReel.Pick(moments, clips);

            foreach (var clip in clips)
            {
                Assert.LessOrEqual(clip.Duration, ReplayTuning.MaxEventSeconds + ReplayTuning.PreSeconds + ReplayTuning.PostSeconds + 1e-6);
            }
        }

        [Test]
        public void TheReelHasTheBestStuntAndTheBestFailInTimeOrder()
        {
            var clips = Pick(
                Stunt(10, TrickType.SmokeRing, k_Bo, 6f),
                Fail(40, FailType.LadderFell, k_Anna),
                Stunt(70, TrickType.Flip, k_Anna, 7.5f),
                Fail(100, FailType.Coughed, k_Bo));

            Assert.AreEqual(4, clips.Count);
            Assert.AreEqual(ClipTag.Stunt, clips[0].Tag);
            Assert.AreEqual(ClipTag.BestFail, clips[1].Tag);
            Assert.AreEqual(ClipTag.BestStunt, clips[2].Tag);
            Assert.AreEqual(ClipTag.Fail, clips[3].Tag);
            for (var i = 1; i < clips.Count; i++)
            {
                Assert.Less(clips[i - 1].Start, clips[i].Start);
            }
        }

        [Test]
        public void ABestFailMakesTheReelEvenWhenStuntsScoreHigher()
        {
            var moments = new List<ShowMoment>();
            for (var i = 0; i < 8; i++)
            {
                moments.Add(Stunt(10 + i * 20, TrickType.Flip, k_Anna, 20f));
            }

            moments.Add(Fail(300, FailType.Coughed, k_Bo));
            var clips = new List<HighlightClip>();
            HighlightReel.Pick(moments, clips);

            Assert.AreEqual(ReplayTuning.MaxClips, clips.Count);
            Assert.IsTrue(clips.Exists(c => c.Tag == ClipTag.BestFail));
        }

        [Test]
        public void TheReelNeverHasMoreThanMaxClips()
        {
            var moments = new List<ShowMoment>();
            for (var i = 0; i < 20; i++)
            {
                moments.Add(Stunt(10 + i * 20, TrickType.RingDive, k_Anna, 7f + i));
            }

            var clips = new List<HighlightClip>();
            HighlightReel.Pick(moments, clips);

            Assert.AreEqual(ReplayTuning.MaxClips, clips.Count);
            // The best ones win: the last (highest) stunt is in it, the first (lowest) is not.
            Assert.IsTrue(clips.Exists(c => Math.Abs(c.MomentTime - (10 + 19 * 20)) < 1e-6));
            Assert.IsFalse(clips.Exists(c => Math.Abs(c.MomentTime - 10) < 1e-6));
        }

        [Test]
        public void OverlappingClipsAreNotBothPlayed()
        {
            var clips = Pick(Stunt(10, TrickType.Flip, k_Anna, 7.5f), Stunt(11, TrickType.SmokeRing, k_Bo, 6f));

            Assert.AreEqual(1, clips.Count);
            Assert.AreEqual(k_Anna, clips[0].Actor);
        }

        [Test]
        public void AStuntThenAFailBySamePerformerIsSoClose()
        {
            var clips = Pick(
                Stunt(10, TrickType.JumpFromLadder, k_Anna, 4f),
                Fail(11, FailType.LandedBadly, k_Anna),
                Stunt(60, TrickType.Flip, k_Bo, 7.5f),
                Fail(120, FailType.MissedBeard, k_Bo));

            var soClose = clips.Find(c => c.Tag == ClipTag.SoClose);
            Assert.IsTrue(soClose.HasStunt && soClose.HasFail);
            Assert.AreEqual(TrickType.JumpFromLadder, soClose.Trick);
            Assert.AreEqual(FailType.LandedBadly, soClose.Fail);
            Assert.AreEqual(11, soClose.MomentTime, 1e-6, "The fail is the punchline, so the slow motion is on it.");
            Assert.AreEqual((4f + HighlightReel.FailWeight(FailType.LandedBadly)) * ReplayTuning.SoCloseBonus, soClose.Score, 1e-4f);
        }

        [Test]
        public void AFailWithNobodyKeepsItsFocusPoint()
        {
            var clips = Pick(ShowMoment.ForFail(30, FailType.StageCollapsed, ShowMoment.NoActor, 1f, 2f, 3f));

            Assert.AreEqual(1, clips.Count);
            Assert.IsFalse(clips[0].HasActor);
            Assert.AreEqual(1f, clips[0].FocusX);
            Assert.AreEqual(2f, clips[0].FocusY);
            Assert.AreEqual(3f, clips[0].FocusZ);
        }

        [Test]
        public void BigFallsAreFunnierThanCoughs()
        {
            Assert.Greater(HighlightReel.FailWeight(FailType.LadderFell), HighlightReel.FailWeight(FailType.Coughed));
            Assert.Greater(HighlightReel.FailWeight(FailType.LandedBadly), HighlightReel.FailWeight(FailType.LadderNotPlaced));
        }

        // ---------------------------------------------------------------- Captions

        [Test]
        public void CaptionsAreEnglish()
        {
            var flip = Pick(Stunt(10, TrickType.Flip, k_Anna, 7.5f))[0];
            Assert.AreEqual("Best stunt: Flip by Player 2", HighlightTexts.Caption(flip, "Player 2"));

            var fall = Pick(Fail(10, FailType.LadderFell, k_Anna))[0];
            Assert.AreEqual("Fail of the night: Player 1 fell off the ladder", HighlightTexts.Caption(fall, "Player 1"));

            var ladder = Pick(Fail(10, FailType.LadderFell, ShowMoment.NoActor))[0];
            Assert.AreEqual("Fail of the night: The ladder fell over", HighlightTexts.Caption(ladder, null));

            Assert.AreEqual("Clip 2 of 5", HighlightTexts.Counter(1, 5));
        }

        [Test]
        public void EveryTrickAndFailHasAnEnglishName()
        {
            foreach (TrickType trick in Enum.GetValues(typeof(TrickType)))
            {
                Assert.AreNotEqual("Trick", HighlightTexts.TrickName(trick), trick.ToString());
            }

            foreach (FailType fail in Enum.GetValues(typeof(FailType)))
            {
                StringAssert.DoesNotContain("messed up", HighlightTexts.FailLine(fail, "Anna"), fail.ToString());
            }
        }

        // ---------------------------------------------------------------- Recording

        [Test]
        public void TheBufferSamplesTenTimesASecond()
        {
            var buffer = new ReplayBuffer(100);
            var samples = 0;
            for (var frame = 0; frame <= 120; frame++)
            {
                var now = frame / 60.0;
                if (buffer.ShouldSample(now) && buffer.Record(now) != null)
                {
                    samples++;
                }
            }

            Assert.AreEqual(21, samples, "Two seconds at 60 fps give a sample every 6th frame, plus the first.");
        }

        [Test]
        public void TheBufferOverwritesTheOldestFrameWhenFull()
        {
            var buffer = new ReplayBuffer(3);
            for (var i = 0; i < 5; i++)
            {
                buffer.Record(i);
            }

            Assert.AreEqual(3, buffer.Count);
            Assert.AreEqual(2.0, buffer.OldestTime);
            Assert.AreEqual(4.0, buffer.NewestTime);
            Assert.AreEqual(3.0, buffer.Get(1).Time);
        }

        [Test]
        public void TheBufferRefusesTimeGoingBackwards()
        {
            var buffer = new ReplayBuffer(10);
            Assert.IsNotNull(buffer.Record(5));
            Assert.IsNull(buffer.Record(5));
            Assert.IsNull(buffer.Record(4.9));
            Assert.AreEqual(1, buffer.Count);
        }

        [Test]
        public void BracketFindsTheFramesAroundATimeAndClampsAtTheEnds()
        {
            var buffer = new ReplayBuffer(10);
            for (var i = 0; i < 5; i++)
            {
                buffer.Record(i * 0.1);
            }

            Assert.IsTrue(buffer.TryBracket(0.25, out var before, out var after, out var t));
            Assert.AreEqual(0.2, before.Time, 1e-9);
            Assert.AreEqual(0.3, after.Time, 1e-9);
            Assert.AreEqual(0.5f, t, 1e-4f);

            Assert.IsTrue(buffer.TryBracket(-1, out before, out after, out _));
            Assert.AreSame(before, after);
            Assert.AreEqual(0.0, before.Time);

            Assert.IsTrue(buffer.TryBracket(9, out before, out _, out _));
            Assert.AreEqual(0.4, before.Time, 1e-9);

            Assert.IsTrue(buffer.Covers(0.2));
            Assert.IsFalse(buffer.Covers(0.5));
            Assert.IsFalse(new ReplayBuffer(4).TryBracket(0, out _, out _, out _));
        }

        [Test]
        public void ClearEmptiesTheBuffer()
        {
            var buffer = new ReplayBuffer(4);
            buffer.Record(1);
            buffer.Record(2);
            buffer.Clear();

            Assert.AreEqual(0, buffer.Count);
            Assert.IsTrue(buffer.ShouldSample(0));
            Assert.IsNotNull(buffer.Record(0.5));
        }

        [Test]
        public void FramesKeepEachPlayerOnce()
        {
            var frame = new ReplayFrame();
            frame.Reset(1);
            Assert.IsTrue(frame.AddActor(k_Anna, ReplayPose.FromYaw(1f, 0f, 0f, 90f)));
            Assert.IsFalse(frame.AddActor(k_Anna, ReplayPose.FromYaw(2f, 0f, 0f, 0f)));
            for (ulong id = 10; id < 20; id++)
            {
                frame.AddActor(id, ReplayPose.FromYaw(0f, 0f, 0f, 0f));
            }

            Assert.AreEqual(ReplayTuning.MaxActors, frame.ActorCount);
            Assert.IsTrue(frame.TryGetActor(k_Anna, out var pose));
            Assert.AreEqual(1f, pose.X);
            Assert.IsFalse(frame.TryGetActor(99, out _));
        }

        [Test]
        public void PosesBlendInAStraightLineAndSnapOnTeleports()
        {
            var a = ReplayPose.FromYaw(0f, 0f, 0f, 0f);
            var b = ReplayPose.FromYaw(2f, 1f, 0f, 90f, 30f);
            var middle = ReplayPose.Blend(a, b, 0.5f);

            Assert.AreEqual(1f, middle.X, 1e-5f);
            Assert.AreEqual(0.5f, middle.Y, 1e-5f);
            Assert.AreEqual(15f, middle.Pitch, 1e-5f);
            var expected = ReplayPose.FromYaw(0f, 0f, 0f, 45f);
            Assert.AreEqual(expected.Qy, middle.Qy, 1e-4f);
            Assert.AreEqual(expected.Qw, middle.Qw, 1e-4f);

            var far = ReplayPose.FromYaw(50f, 0f, 0f, 0f);
            Assert.AreEqual(0f, ReplayPose.Blend(a, far, 0.4f).X);
            Assert.AreEqual(50f, ReplayPose.Blend(a, far, 0.6f).X);
            Assert.IsFalse(ReplayPose.Blend(ReplayPose.Hidden, a, 0.2f).Visible);
        }

        [Test]
        public void RotationsBlendTheShortWayRound()
        {
            var a = ReplayPose.FromYaw(0f, 0f, 0f, 170f);
            var b = ReplayPose.FromYaw(0f, 0f, 0f, -170f);
            var middle = ReplayPose.Blend(a, b, 0.5f);
            var expected = ReplayPose.FromYaw(0f, 0f, 0f, 180f);

            Assert.AreEqual(Math.Abs(expected.Qy), Math.Abs(middle.Qy), 1e-4f);
            Assert.AreEqual(0f, middle.Qw, 1e-4f);
        }

        // ---------------------------------------------------------------- Playback

        [Test]
        public void PlaybackSlowsDownAroundTheMomentAndMovesThroughClips()
        {
            var clips = Pick(Stunt(10, TrickType.Flip, k_Anna, 7.5f), Fail(40, FailType.FellDown, k_Bo));
            var playback = new ReplayPlayback();
            var finished = 0;
            playback.Finished += () => finished++;

            Assert.IsTrue(playback.Begin(clips));
            Assert.AreEqual(clips[0].Start, playback.SourceTime, 1e-9);
            Assert.IsFalse(playback.InSlowMotion);

            playback.Advance(1f);
            Assert.AreEqual(clips[0].Start + 1.0, playback.SourceTime, 1e-6);

            // Walk up to the moment: there the reel runs at slow-motion speed.
            playback.Advance(ReplayTuning.PreSeconds - 1f);
            Assert.IsTrue(playback.InSlowMotion);
            var before = playback.SourceTime;
            playback.Advance(0.1f);
            Assert.AreEqual(before + 0.1 * ReplayTuning.SlowMotionSpeed, playback.SourceTime, 1e-5);

            for (var i = 0; i < 200 && playback.ClipIndex == 0; i++)
            {
                playback.Advance(0.1f);
            }

            Assert.AreEqual(1, playback.ClipIndex);
            Assert.AreEqual(clips[1].Start, playback.SourceTime, 1e-9);
            Assert.AreEqual(0f, playback.ClipSeconds);

            playback.NextClip();
            Assert.IsFalse(playback.IsPlaying);
            Assert.AreEqual(1, finished);
        }

        [Test]
        public void SkippingEndsTheReelOnce()
        {
            var playback = new ReplayPlayback();
            var finished = 0;
            playback.Finished += () => finished++;

            Assert.IsFalse(playback.Begin(new List<HighlightClip>()));
            Assert.IsFalse(playback.IsPlaying);

            playback.Begin(Pick(Stunt(10, TrickType.Flip, k_Anna, 7.5f)));
            playback.Stop();
            playback.Stop();
            playback.Advance(1f);

            Assert.IsFalse(playback.IsPlaying);
            Assert.AreEqual(1, finished);
        }

        // ---------------------------------------------------------------- The host's log

        [Test]
        public void TheLogKeepsTheBestMomentsWhenFull()
        {
            var log = new MomentLog();
            Assert.IsFalse(log.Add(Stunt(1, TrickType.HoldSteady, ShowMoment.NoActor, 1f)));

            for (var i = 0; i < ReplayTuning.MaxMoments; i++)
            {
                Assert.IsTrue(log.Add(Stunt(i, TrickType.TrampolineBounce, k_Anna, 3f)));
            }

            Assert.IsFalse(log.Add(Stunt(500, TrickType.TrampolineBounce, k_Anna, 3f)), "Not better than the weakest.");
            Assert.IsTrue(log.Add(Stunt(501, TrickType.Flip, k_Bo, 7.5f)));
            Assert.AreEqual(ReplayTuning.MaxMoments, log.Count);

            log.Clear();
            Assert.AreEqual(0, log.Count);
        }
    }
}
