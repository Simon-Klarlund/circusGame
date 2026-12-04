using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class TownGreensTests
    {
        static readonly TownBlocks s_Blocks = BrailaTownBlocks.Generate();
        static readonly TownGreenContent s_Greens = TownGreens.Generate(s_Blocks);

        [Test]
        public void TheTownGetsLawnsHillsTreesAndProps()
        {
            var trees = 0;
            foreach (var patch in s_Greens.Trees)
            {
                trees += patch.Trees.Count;
            }

            int pots = 0, benches = 0, lamps = 0;
            foreach (var prop in s_Greens.Props)
            {
                pots += prop.Kind == PortPropKind.FlowerPot ? 1 : 0;
                benches += prop.Kind == PortPropKind.Bench ? 1 : 0;
                lamps += prop.Kind == PortPropKind.Lamp ? 1 : 0;
            }

            TestContext.WriteLine($"lawns {s_Greens.Lawns.Count}, hills {s_Greens.Hills.Count}, trees {trees}, pots {pots}, benches {benches}, lamps {lamps}");
            Assert.Greater(s_Greens.Lawns.Count, 20);
            Assert.Greater(s_Greens.Hills.Count, 2);
            Assert.Greater(trees, 50);
            Assert.Greater(pots, 100);
            Assert.Greater(benches, 10);
            Assert.Greater(lamps, 30);
        }

        [Test]
        public void LawnsAndHillsKeepOffStreetsBuildingsAndTheLot()
        {
            foreach (var lawn in s_Greens.Lawns)
            {
                Assert.IsFalse(lawn.Overlaps(TownGreens.Lot));
                for (var x = lawn.MinX; x <= lawn.MaxX; x += 1f)
                {
                    for (var z = lawn.MinZ; z <= lawn.MaxZ; z += 1f)
                    {
                        foreach (var street in BrailaTownLayout.AllStreets)
                        {
                            Assert.Greater(street.DistanceTo(x, z), street.Width * 0.5f, $"lawn on {street.Name} at {x},{z}");
                        }
                    }
                }

                foreach (var b in s_Blocks.Buildings)
                {
                    Assert.IsFalse(b.Rect.Overlaps(lawn), $"lawn under a {b.Kind} at {b.X},{b.Z}");
                }
            }

            foreach (var hill in s_Greens.Hills)
            {
                Assert.LessOrEqual(hill.Height / hill.Radius, 0.25f, "gentle enough to walk and drive");
                foreach (var b in s_Blocks.Buildings)
                {
                    Assert.Greater(b.DistanceTo(hill.X, hill.Z), hill.Radius, $"hill runs into a {b.Kind}");
                }

                foreach (var street in BrailaTownLayout.AllStreets)
                {
                    Assert.Greater(street.DistanceTo(hill.X, hill.Z), hill.Radius + street.Width * 0.5f, $"hill runs onto {street.Name}");
                }
            }
        }

        [Test]
        public void PropsAndParkTreesStandOffTheStreetsAndOutOfHouses()
        {
            foreach (var prop in s_Greens.Props)
            {
                foreach (var street in BrailaTownLayout.AllStreets)
                {
                    Assert.Greater(street.DistanceTo(prop.X, prop.Z), street.Width * 0.5f, $"{prop.Kind} on {street.Name} at {prop.X},{prop.Z}");
                }

                foreach (var b in s_Blocks.Buildings)
                {
                    Assert.Greater(b.DistanceTo(prop.X, prop.Z), 0f, $"{prop.Kind} inside a {b.Kind} at {prop.X},{prop.Z}");
                }
            }

            foreach (var patch in s_Greens.Trees)
            {
                foreach (var tree in patch.Trees)
                {
                    foreach (var b in s_Blocks.Buildings)
                    {
                        Assert.Greater(b.DistanceTo(tree.X, tree.Z), 0.5f, $"tree in a {b.Kind} at {tree.X},{tree.Z}");
                    }

                    foreach (var street in BrailaTownLayout.AllStreets)
                    {
                        Assert.Greater(street.DistanceTo(tree.X, tree.Z), street.Width * 0.5f, $"tree on {street.Name}");
                    }
                }
            }
        }

        [Test]
        public void TheSameTownEveryTime()
        {
            var again = TownGreens.Generate(BrailaTownBlocks.Generate());
            Assert.AreEqual(s_Greens.Lawns.Count, again.Lawns.Count);
            Assert.AreEqual(s_Greens.Props.Count, again.Props.Count);
            Assert.AreEqual(s_Greens.Props[s_Greens.Props.Count - 1].X, again.Props[again.Props.Count - 1].X);
        }
    }
}
