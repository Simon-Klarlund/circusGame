using System;
using CircusGame.Lot;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class CaravanMeshTests
    {
        [Test]
        public void CircusNameIsPaintableAndLaidOutInsideItsWidth()
        {
            foreach (var c in CaravanLettering.CircusName)
            {
                Assert.IsTrue(CaravanLettering.Supports(c), "letter " + c);
            }

            foreach (var word in new[] { "Circul", "Lazar" })
            {
                var strokes = CaravanLettering.Layout(word, 0.32f);
                Assert.Greater(strokes.Count, word.Length, word);
                var width = CaravanLettering.Width(word, 0.32f);
                foreach (var s in strokes)
                {
                    foreach (var x in new[] { s.X0, s.X1 })
                    {
                        Assert.GreaterOrEqual(x, -0.02f, word);
                        Assert.LessOrEqual(x, width + 0.1f, word); // slant and wobble add a little
                    }

                    foreach (var y in new[] { s.Y0, s.Y1 })
                    {
                        Assert.GreaterOrEqual(y, -0.02f, word);
                        Assert.LessOrEqual(y, 0.32f + 0.02f, word);
                    }
                }
            }
        }

        [Test]
        public void LetteringIsDeterministicAndSkipsUnknownCharacters()
        {
            var a = CaravanLettering.Layout("Circul", 0.3f);
            var b = CaravanLettering.Layout("Circul", 0.3f);
            Assert.AreEqual(a.Count, b.Count);
            for (var i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].X0, b[i].X0);
                Assert.AreEqual(a[i].Y1, b[i].Y1);
            }

            Assert.AreEqual(0, CaravanLettering.Layout("?!", 0.3f).Count);
            Assert.IsFalse(CaravanLettering.Supports('?'));
        }

        [Test]
        public void RoofIsABarrelThatMeetsTheWalls()
        {
            Assert.AreEqual(CaravanMeshes.EaveY + CaravanMeshes.RoofRise, CaravanMeshes.RoofY(0f), 1e-4f);
            Assert.AreEqual(CaravanMeshes.EaveY, CaravanMeshes.RoofY(CaravanMeshes.RoofHalf), 1e-4f);
            Assert.AreEqual(CaravanMeshes.RoofY(-0.6f), CaravanMeshes.RoofY(0.6f), 1e-4f);
        }

        [Test]
        public void CaravanStaysWithinItsFootprintAndTriangleBudget()
        {
            var parts = CaravanMeshes.Build();
            var triangles = 0;
            foreach (var pair in parts)
            {
                var m = pair.Value;
                triangles += m.TriangleCount;
                var tri = m.Triangles;
                foreach (var index in tri)
                {
                    Assert.Less(index, m.VertexCount, pair.Key.ToString());
                }

                for (var i = 0; i < m.VertexCount; i++)
                {
                    Assert.GreaterOrEqual(m.Y(i), -0.001f, pair.Key + " below the ground");
                    Assert.LessOrEqual(Math.Abs(m.X(i)), 1.8f, pair.Key + " too wide for the gap beside the back room");
                    Assert.LessOrEqual(m.Z(i), 4.2f, pair.Key + " beyond the hitch");
                    Assert.GreaterOrEqual(m.Z(i), -3.2f, pair.Key + " behind the steps");
                    Assert.LessOrEqual(m.Y(i), 3.9f, pair.Key + " too tall");
                }
            }

            Assert.GreaterOrEqual(triangles, 2500);
            Assert.LessOrEqual(triangles, 6000);
        }

        [Test]
        public void EveryPartHasGeometryAndSolidPartsFaceOutwards()
        {
            var parts = CaravanMeshes.Build();
            foreach (var pair in parts)
            {
                Assert.Greater(pair.Value.TriangleCount, 0, pair.Key.ToString());
            }

            Assert.Greater(parts[CaravanPart.Tyre].SignedVolume(), 0f);
            Assert.Greater(parts[CaravanPart.Roof].SignedVolume(), 0f);
            Assert.Greater(parts[CaravanPart.Jacks].SignedVolume(), 0f);
        }

        [Test]
        public void RearDoorwayIsOpenAndTheRoomIsClosedAroundIt()
        {
            // Nothing solid in the doorway: no body, inner or trim vertex stands inside the opening between the floor and the header.
            var parts = CaravanMeshes.Build();
            foreach (var part in new[] { CaravanPart.Body, CaravanPart.Inner })
            {
                var m = parts[part];
                for (var i = 0; i < m.VertexCount; i++)
                {
                    var inDoor = Math.Abs(m.X(i)) < CaravanMeshes.RearDoorHalf - 0.001f && m.Z(i) < -CaravanMeshes.HalfLength + 0.2f
                        && m.Y(i) > CaravanMeshes.FloorTop + 0.01f && m.Y(i) < CaravanMeshes.RearDoorTop - 0.01f;
                    Assert.IsFalse(inDoor, part + " vertex in the doorway");
                }
            }

            Assert.Greater(parts[CaravanPart.Inner].TriangleCount, 0);
        }
    }
}
