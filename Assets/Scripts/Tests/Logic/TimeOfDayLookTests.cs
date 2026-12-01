using CircusGame.DayNight;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class TimeOfDayLookTests
    {
        [Test]
        public void NoonIsNeutral()
        {
            var look = TimeOfDayLook.For(false, 0.5);
            Assert.AreEqual(0f, look.Golden, 1e-5f);
            Assert.AreEqual(0f, look.Night, 1e-5f);
        }

        [Test]
        public void DawnAndDuskAreGolden()
        {
            Assert.AreEqual(1f, TimeOfDayLook.For(false, 0.0).Golden, 1e-5f);
            Assert.AreEqual(1f, TimeOfDayLook.For(false, 1.0).Golden, 1e-5f);
        }

        [Test]
        public void MidnightIsFullNight()
        {
            var look = TimeOfDayLook.For(true, 0.5);
            Assert.AreEqual(1f, look.Night, 1e-5f);
            Assert.AreEqual(0f, look.Golden, 1e-5f);
        }

        [Test]
        public void NoJumpAcrossDuskOrDawn()
        {
            var endOfDay = TimeOfDayLook.For(false, 1.0);
            var startOfNight = TimeOfDayLook.For(true, 0.0);
            Assert.AreEqual(endOfDay.Golden, startOfNight.Golden, 1e-5f);
            Assert.AreEqual(endOfDay.Night, startOfNight.Night, 1e-5f);

            var endOfNight = TimeOfDayLook.For(true, 1.0);
            var startOfDay = TimeOfDayLook.For(false, 0.0);
            Assert.AreEqual(endOfNight.Golden, startOfDay.Golden, 1e-5f);
            Assert.AreEqual(endOfNight.Night, startOfDay.Night, 1e-5f);
        }

        [Test]
        public void SmallStepsGiveSmallChanges()
        {
            // Smoothstep's steepest slope is 1.5, so a 1/200 step over the 0.12 night fade can move up to 0.0625.
            const float maxStep = 1.5f / 200f / (float)TimeOfDayLook.NightFadeWidth + 1e-4f;
            foreach (var night in new[] { false, true })
            {
                var previous = TimeOfDayLook.For(night, 0.0);
                for (var i = 1; i <= 200; i++)
                {
                    var look = TimeOfDayLook.For(night, i / 200.0);
                    Assert.Less(System.Math.Abs(look.Golden - previous.Golden), maxStep);
                    Assert.Less(System.Math.Abs(look.Night - previous.Night), maxStep);
                    previous = look;
                }
            }
        }

        [Test]
        public void OutOfRangeProgressIsClamped()
        {
            Assert.AreEqual(TimeOfDayLook.For(false, 0.0).Golden, TimeOfDayLook.For(false, -3.0).Golden, 1e-5f);
            Assert.AreEqual(TimeOfDayLook.For(true, 1.0).Night, TimeOfDayLook.For(true, 7.0).Night, 1e-5f);
        }

        [Test]
        public void GradeMatchesItsKeyframes()
        {
            Assert.AreEqual(ScreenGradeValues.Noon.Temperature, ScreenGradeValues.For(TimeOfDayLook.Noon).Temperature, 1e-5f);
            Assert.AreEqual(ScreenGradeValues.GoldenHour.Bloom, ScreenGradeValues.For(TimeOfDayLook.For(false, 0.0)).Bloom, 1e-5f);
            Assert.AreEqual(ScreenGradeValues.Night.Exposure, ScreenGradeValues.For(TimeOfDayLook.For(true, 0.5)).Exposure, 1e-5f);
        }

        [Test]
        public void GoldenHourIsWarmerThanNoonAndNightIsColder()
        {
            Assert.Greater(ScreenGradeValues.GoldenHour.Temperature, ScreenGradeValues.Noon.Temperature);
            Assert.Less(ScreenGradeValues.Night.Temperature, ScreenGradeValues.Noon.Temperature);
            Assert.Less(ScreenGradeValues.Night.Exposure, ScreenGradeValues.Noon.Exposure);
        }
    }
}
