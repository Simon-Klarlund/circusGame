using System;
using System.Collections.Generic;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class TownLifeTests
    {
        static readonly TownBlocks s_Blocks = BrailaTownBlocks.Generate();
        static readonly TownGreenContent s_Greens = TownGreens.Generate(s_Blocks);

        static List<PortProp> Of(PortPropKind kind) => s_Greens.Props.FindAll(p => p.Kind == kind);

        [Test]
        public void TheParksGetCampsWithAFireBenchesAndTents()
        {
            var fires = Of(PortPropKind.Campfire);
            Assert.AreEqual(TownGreens.CampCount, fires.Count);
            foreach (var fire in fires)
            {
                Assert.AreEqual(3, Of(PortPropKind.Tent).FindAll(t => Distance(t, fire.X, fire.Z) < TownGreens.TentRing + 0.1f).Count);
                Assert.AreEqual(3, Of(PortPropKind.LogBench).FindAll(t => Distance(t, fire.X, fire.Z) < TownGreens.BenchRing + 0.1f).Count);
                foreach (var street in BrailaTownLayout.AllStreets)
                {
                    Assert.Greater(street.DistanceTo(fire.X, fire.Z), street.Width * 0.5f + TownGreens.TentRing + 1f, "camp on " + street.Name);
                }
            }
        }

        [Test]
        public void EveryKindOfTownLifeIsPlaced()
        {
            for (var kind = PortPropKind.Campfire; kind <= PortPropKind.HayBale; kind++)
            {
                Assert.Greater(Of(kind).Count, 0, kind.ToString());
            }

            TestContext.Progress.WriteLine("TOWNLIFE " + string.Join(", ", Array.ConvertAll((PortPropKind[])Enum.GetValues(typeof(PortPropKind)), k => k + " " + Of(k).Count)));
        }

        [Test]
        public void TownLifeStaysOffStreetsAndOutOfHouses()
        {
            foreach (var prop in s_Greens.Props)
            {
                if (prop.Kind < PortPropKind.Campfire || prop.Kind == PortPropKind.StreetBunting)
                {
                    continue;
                }

                foreach (var street in BrailaTownLayout.AllStreets)
                {
                    Assert.Greater(street.DistanceTo(prop.X, prop.Z), street.Width * 0.5f, $"{prop.Kind} at ({prop.X:0.0}, {prop.Z:0.0}) on {street.Name}");
                }

                if (prop.Kind == PortPropKind.Poster)
                {
                    continue; // pasted on the wall
                }

                foreach (var b in s_Blocks.Buildings)
                {
                    Assert.Greater(b.DistanceTo(prop.X, prop.Z), 0.1f, $"{prop.Kind} at ({prop.X:0.0}, {prop.Z:0.0}) inside a {b.Kind}");
                }
            }
        }

        [Test]
        public void BuntingHangsHighEnoughForTheTruckAndReachesBothKerbs()
        {
            foreach (var bunting in Of(PortPropKind.StreetBunting))
            {
                var street = Nearest(bunting.X, bunting.Z);
                Assert.Greater(bunting.Variant, street.Width, street.Name);
                var yaw = bunting.Yaw * Math.PI / 180.0;
                foreach (var side in new[] { -0.5f, 0.5f })
                {
                    var px = bunting.X + (float)Math.Cos(yaw) * bunting.Variant * side;
                    var pz = bunting.Z - (float)Math.Sin(yaw) * bunting.Variant * side;
                    foreach (var other in BrailaTownLayout.AllStreets)
                    {
                        Assert.Greater(other.DistanceTo(px, pz), other.Width * 0.5f, $"bunting pole at ({px:0.0}, {pz:0.0}) on {other.Name}");
                    }
                }

                var parts = TownLifeMeshes.Build(PortPropKind.StreetBunting, bunting.Variant);
                for (var i = 0; i < parts.Accent.VertexCount; i++)
                {
                    Assert.Greater(parts.Accent.Y(i), 4f, "a flag or bulb hangs too low");
                }
            }
        }

        [Test]
        public void FlagsSpanTheWholeArrivalRouteWithNoLongGaps()
        {
            var along = new List<float>();
            foreach (var bunting in Of(PortPropKind.StreetBunting))
            {
                if (BrailaTownLayout.TryMeasureArrival(bunting.X, bunting.Z, 0.5f, out var meters))
                {
                    along.Add(meters);
                }
            }

            along.Sort();
            TestContext.Progress.WriteLine("TRAIL " + string.Join(" ", along.ConvertAll(m => m.ToString("0"))));
            Assert.GreaterOrEqual(along.Count, 8);
            Assert.Less(along[0], 3f * TownGreens.TrailSpacing, "the trail starts near the port square");
            for (var i = 1; i < along.Count; i++)
            {
                Assert.LessOrEqual(along[i] - along[i - 1], 3f * TownGreens.TrailSpacing, $"gap in the trail after {along[i - 1]:0} m");
            }
        }

        [Test]
        public void EveryPosterDesignStaysInBudget()
        {
            for (var variant = 0; variant < TownLifeMeshes.PosterDesigns; variant++)
            {
                foreach (var kind in new[] { PortPropKind.Poster, PortPropKind.Billboard, PortPropKind.PosterColumn })
                {
                    var parts = PortMeshes.Build(kind, variant);
                    Assert.Greater(parts.Accent.TriangleCount, 20, kind + " " + variant + " has no picture");
                    Assert.LessOrEqual(parts.TriangleCount, PortMeshes.PropTriangles, kind + " " + variant);
                }
            }
        }

        static float Distance(PortProp p, float x, float z) => (float)Math.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z));

        static StreetSegment Nearest(float x, float z)
        {
            var best = BrailaTownLayout.AllStreets[0];
            foreach (var street in BrailaTownLayout.AllStreets)
            {
                if (street.DistanceTo(x, z) < best.DistanceTo(x, z))
                {
                    best = street;
                }
            }

            return best;
        }
    }
}
