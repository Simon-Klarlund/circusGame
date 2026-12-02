using System.Collections.Generic;
using CircusGame.Character;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class NpcLookTests
    {
        [Test]
        public void AudienceLooksAreTheSameForTheSameSeat()
        {
            for (var seat = 0; seat < 27; seat++)
            {
                Assert.AreEqual(AudienceLooks.For(7, seat), AudienceLooks.For(7, seat));
            }
        }

        [Test]
        public void AudienceLooksStayInRangeAndFollowTheRules()
        {
            for (var seat = 0; seat < 200; seat++)
            {
                var look = AudienceLooks.For(7, seat);
                Assert.That(look.Skin, Is.InRange(0, AudienceLooks.SkinToneCount - 1));
                Assert.That(look.HairColor, Is.InRange(0, AudienceLooks.NaturalHairColors - 1));
                Assert.That(look.Height, Is.InRange(0.9f, 1.06f));
                Assert.That(look.Width, Is.InRange(0.9f, 1.1f));
                Assert.IsTrue(look.Hat == Hat.None || look.Hat == Hat.FlatCap || look.Hat == Hat.Bowler);
                Assert.IsTrue(look.Hair == HairStyle.Bald || look.Hair == HairStyle.Short || look.Hair == HairStyle.Long
                    || look.Hair == HairStyle.Slicked || look.Hair == HairStyle.Mohawk);
                if (look.Hair == HairStyle.Long)
                {
                    Assert.AreEqual(FacialHair.None, look.Beard, "long hair is clean-shaven");
                }

                if (look.Hair == HairStyle.Mohawk)
                {
                    Assert.AreEqual(Hat.None, look.Hat, "a mohawk goes bare-headed");
                }
            }
        }

        [Test]
        public void AudienceBenchesAreVaried()
        {
            var builds = new HashSet<BodyBuild>();
            var shirts = new HashSet<uint>();
            var skins = new HashSet<int>();
            var hair = new HashSet<HairStyle>();
            for (var seat = 0; seat < 27; seat++)
            {
                var look = AudienceLooks.For(7, seat);
                builds.Add(look.Build);
                shirts.Add(look.ShirtRgb);
                skins.Add(look.Skin);
                hair.Add(look.Hair);
            }

            Assert.GreaterOrEqual(builds.Count, 3);
            Assert.GreaterOrEqual(shirts.Count, 5);
            Assert.GreaterOrEqual(skins.Count, 4);
            Assert.GreaterOrEqual(hair.Count, 3);
        }

        [Test]
        public void EveryHumanCrewMemberHasADistinctLookInRange()
        {
            var seen = new HashSet<string>();
            foreach (CrewId id in System.Enum.GetValues(typeof(CrewId)))
            {
                if (!CrewLooks.IsHuman(id))
                {
                    continue;
                }

                var look = CrewLooks.For(id);
                Assert.That(look.Skin, Is.InRange(0, 6), id.ToString());
                Assert.That(look.HairColor, Is.InRange(0, 8), id.ToString());
                Assert.That(look.Height, Is.InRange(0.5f, 1.1f), id.ToString());
                Assert.IsTrue(seen.Add($"{look.Weight}/{look.Skin}/{look.Hair}/{look.HairColor}/{look.Beard}/{look.ShirtRgb:X6}/{look.Extras.Packed}"),
                    $"{id} looks like another crew member");
            }
        }

        [Test]
        public void TheAnimalsHaveNoHumanLook()
        {
            Assert.IsFalse(CrewLooks.IsHuman(CrewId.Bear));
            Assert.IsFalse(CrewLooks.IsHuman(CrewId.Tiger));
            Assert.IsFalse(CrewLooks.IsHuman(CrewId.SmallestHorse));
            Assert.IsTrue(CrewLooks.IsHuman(CrewId.Mouse));
        }

        [Test]
        public void SpecialCrewKeepTheirTraits()
        {
            var stefan = CrewLooks.For(CrewId.Stefan);
            Assert.AreEqual(FacialHair.Beard, stefan.Beard, "Stefan keeps her beard");
            Assert.AreEqual(BodyBuild.Heavy, CrewLooks.For(CrewId.FatMan).Build);
            Assert.Less(CrewLooks.For(CrewId.Dwarf).Height, 0.7f, "the dwarf is short");
            Assert.AreEqual(Hat.TopHat, CrewLooks.For(CrewId.Hypnotist).Extras.Hat);
            Assert.AreEqual(Hat.ClownCone, CrewLooks.For(CrewId.Clown).Extras.Hat);
        }

        [Test]
        public void CustomersDifferAndWrapAround()
        {
            Assert.AreNotEqual(CustomerLooks.For(0).ShirtRgb, CustomerLooks.For(1).ShirtRgb);
            Assert.AreNotEqual(CustomerLooks.For(1).Skin, CustomerLooks.For(2).Skin);
            Assert.AreEqual(CustomerLooks.For(0).ShirtRgb, CustomerLooks.For(CustomerLooks.Count).ShirtRgb);
        }
    }
}
