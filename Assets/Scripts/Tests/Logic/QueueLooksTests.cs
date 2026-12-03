using System.Collections.Generic;
using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class QueueLooksTests
    {
        [Test]
        public void TheLineIsVariedFixedAndWithoutCircusHats()
        {
            var skins = new HashSet<int>();
            var shirts = new HashSet<uint>();
            var hair = new HashSet<HairStyle>();
            for (var i = -3; i < 20; i++)
            {
                var look = QueueLooks.For(i);
                Assert.AreEqual(look.ShirtRgb, QueueLooks.For(i).ShirtRgb, "the same person looks the same on every machine");
                Assert.That(look.Height, Is.InRange(0.9f, 1.06f));
                Assert.That(look.Weight, Is.InRange(0f, 1f));
                var hat = look.Extras.Hat;
                Assert.IsTrue(hat == Hat.None || hat == Hat.FlatCap || hat == Hat.Bowler || hat == Hat.Beanie, $"person {i} wears {hat}");
                skins.Add(look.Skin);
                shirts.Add(look.ShirtRgb);
                hair.Add(look.Hair);
            }

            Assert.GreaterOrEqual(skins.Count, 3);
            Assert.GreaterOrEqual(shirts.Count, 6);
            Assert.GreaterOrEqual(hair.Count, 3);
        }
    }
}
