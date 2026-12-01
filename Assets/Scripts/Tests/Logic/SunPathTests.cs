using CircusGame.DayNight;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class SunPathTests
    {
        static void AssertSame(SunPath a, SunPath b, float headingOffset = 0f)
        {
            Assert.AreEqual(a.Elevation, b.Elevation, 1e-3f, "elevation");
            Assert.AreEqual(a.Heading, b.Heading + headingOffset, 1e-3f, "heading");
            Assert.AreEqual(a.Intensity, b.Intensity, 1e-3f, "intensity");
            Assert.AreEqual(a.Ambient, b.Ambient, 1e-3f, "ambient");
            Assert.AreEqual(a.MoonBlend, b.MoonBlend, 1e-3f, "moon blend");
            Assert.AreEqual(a.DayArc, b.DayArc, 1e-3f, "day arc");
        }

        [Test]
        public void NoJumpAtDusk()
        {
            AssertSame(SunPath.For(false, 1.0), SunPath.For(true, 0.0));
        }

        [Test]
        public void NoJumpAtDawnApartFromAFullTurn()
        {
            AssertSame(SunPath.For(true, 1.0), SunPath.For(false, 0.0), 360f);
        }

        [Test]
        public void HeadingKeepsTurningTheSameWay()
        {
            foreach (var night in new[] { false, true })
            {
                var previous = SunPath.For(night, 0.0).Heading;
                for (var i = 1; i <= 100; i++)
                {
                    var heading = SunPath.For(night, i / 100.0).Heading;
                    Assert.Greater(heading, previous);
                    Assert.Less(heading - previous, 5f);
                    previous = heading;
                }
            }
        }

        [Test]
        public void NoonAndMidnightKeepTheOldLook()
        {
            var noon = SunPath.For(false, 0.5);
            Assert.AreEqual(SunPath.NoonElevation, noon.Elevation, 1e-3f);
            Assert.AreEqual(1f, noon.Intensity, 1e-3f);
            Assert.AreEqual(1f, noon.Ambient, 1e-3f);

            var midnight = SunPath.For(true, 0.5);
            Assert.AreEqual(SunPath.MoonElevation, midnight.Elevation, 1e-3f);
            Assert.AreEqual(SunPath.MoonHighIntensity, midnight.Intensity, 1e-3f);
            Assert.AreEqual(SunPath.NightAmbient, midnight.Ambient, 1e-3f);
            Assert.AreEqual(1f, midnight.MoonBlend, 1e-3f);
        }
    }
}
