using CircusGame.Audio;
using CircusGame.Show;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class ShowMusicScoreTests
    {
        static bool InChord(int bar, int note)
        {
            foreach (var chordNote in ShowMusicScore.ChordNotes(bar))
            {
                if (chordNote % 12 == note % 12)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void ConcertAIs440Hz()
        {
            Assert.AreEqual(440f, ShowMusicScore.MidiToFrequency(69), 0.01f);
            Assert.AreEqual(880f, ShowMusicScore.MidiToFrequency(81), 0.05f);
        }

        [Test]
        public void LoopIsEightBarsOfThreeBeats()
        {
            Assert.AreEqual(24, ShowMusicScore.TotalBeats);
            Assert.AreEqual(24 * 60f / AudioTuning.MusicBaseBpm, ShowMusicScore.LoopSeconds, 0.0001f);
        }

        [Test]
        public void EveryMelodyNoteIsInTheChordOfItsBar()
        {
            for (var beat = 0; beat < ShowMusicScore.TotalBeats; beat++)
            {
                Assert.IsTrue(InChord(beat / ShowMusicScore.BeatsPerBar, ShowMusicScore.MelodyNote(beat)), $"melody beat {beat} is not in its chord");
            }
        }

        [Test]
        public void BassIsTheRootOfTheChord()
        {
            for (var bar = 0; bar < ShowMusicScore.Bars; bar++)
            {
                Assert.IsTrue(InChord(bar, ShowMusicScore.BassNote(bar)), $"bar {bar} bass is not in its chord");
            }
        }

        [Test]
        public void NotesWrapAroundTheLoop()
        {
            Assert.AreEqual(ShowMusicScore.MelodyNote(0), ShowMusicScore.MelodyNote(ShowMusicScore.TotalBeats));
            Assert.AreEqual(ShowMusicScore.BassNote(ShowMusicScore.Bars - 1), ShowMusicScore.BassNote(-1));
        }

        [Test]
        public void TempoRisesWithHypeAndStaysInRange()
        {
            Assert.AreEqual(AudioTuning.MusicTempoMin, ShowMusicScore.TempoScale(0f), 0.0001f);
            Assert.AreEqual(AudioTuning.MusicTempoMax, ShowMusicScore.TempoScale(100f), 0.0001f);
            Assert.Greater(ShowMusicScore.TempoScale(80f), ShowMusicScore.TempoScale(30f));
            Assert.AreEqual(AudioTuning.MusicTempoMax, ShowMusicScore.TempoScale(500f), 0.0001f);
            Assert.AreEqual(AudioTuning.MusicTempoMin, ShowMusicScore.TempoScale(-20f), 0.0001f);
        }

        [Test]
        public void BrightLayerComesInWhenTheCrowdWarmsUp()
        {
            Assert.AreEqual(0f, ShowMusicScore.BrightLayer(0f), 0.0001f);
            Assert.AreEqual(0f, ShowMusicScore.BrightLayer(AudioTuning.MusicBrightStart * 100f), 0.0001f);
            Assert.AreEqual(1f, ShowMusicScore.BrightLayer(100f), 0.0001f);
            Assert.Greater(ShowMusicScore.BrightLayer(90f), ShowMusicScore.BrightLayer(60f));
        }

        [Test]
        public void MusicPlaysOnlyInTheShowProper()
        {
            Assert.IsFalse(ShowMusicScore.PlaysIn(ShowPhase.Lobby));
            Assert.IsFalse(ShowMusicScore.PlaysIn(ShowPhase.PrepRoom));
            Assert.IsTrue(ShowMusicScore.PlaysIn(ShowPhase.Entre));
            Assert.IsTrue(ShowMusicScore.PlaysIn(ShowPhase.Act));
            Assert.IsTrue(ShowMusicScore.PlaysIn(ShowPhase.Finale));
            Assert.IsFalse(ShowMusicScore.PlaysIn(ShowPhase.Results));
        }

        [Test]
        public void FadesInAndOutWithinTheirTimes()
        {
            var level = 0f;
            for (var t = 0f; t < AudioTuning.MusicFadeInSeconds + 0.1f; t += 0.02f)
            {
                level = ShowMusicScore.FadeStep(level, true, 0.02f);
            }

            Assert.AreEqual(1f, level, 0.0001f);
            level = ShowMusicScore.FadeStep(level, false, AudioTuning.MusicFadeOutSeconds / 2f);
            Assert.AreEqual(0.5f, level, 0.01f);
            level = ShowMusicScore.FadeStep(level, false, 10f);
            Assert.AreEqual(0f, level, 0.0001f);
        }
    }
}
