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

        [Test]
        public void NameAndClownAreOnTheOuterSideOfTheWallNotInsideOrInTheSkin()
        {
            // #508: the painted Circul Lazar and the clown sit on the -X wall, just outside the wall's outer face (x = -HalfWidth) and
            // never inside the room or the inner skin, so they neither vanish nor fight the wall.
            var parts = CaravanMeshes.Build();
            var lettering = parts[CaravanPart.PaintYellow];
            var wall = -CaravanMeshes.HalfWidth;
            var onWall = 0;
            foreach (var part in new[] { CaravanPart.PaintWhite, CaravanPart.PaintBlue, CaravanPart.PaintRed, CaravanPart.PaintYellow, CaravanPart.PaintPink,
                CaravanPart.PaintBlack, CaravanPart.PaintGrey })
            {
                var m = parts[part];
                for (var i = 0; i < m.VertexCount; i++)
                {
                    if (m.X(i) < -1.1f)
                    {
                        onWall++;
                        Assert.Less(m.X(i), wall - 0.002f, part + " would z-fight the wall or sit inside it");
                        Assert.Greater(m.X(i), wall - 0.15f, part + " floats too far off the wall");
                        Assert.That(m.Z(i), Is.InRange(-CaravanMeshes.HalfLength, CaravanMeshes.HalfLength), part + " runs past the wagon");
                        Assert.That(m.Y(i), Is.InRange(CaravanMeshes.FloorY, CaravanMeshes.EaveY), part + " off the wall's height");
                    }
                }
            }

            Assert.Greater(onWall, 200, "the lettering and the clown are built");

            // The inner skin lies inside the outer face, so nothing painted can be behind it.
            var inner = parts[CaravanPart.Inner];
            for (var i = 0; i < inner.VertexCount; i++)
            {
                Assert.Greater(inner.X(i), wall + CaravanMeshes.WallThick - 0.001f, "the skin is inside the wall");
            }

            // The clown's hair (grey) and pink cheeks only exist on that wall; the name's yellow and white letters read from +Z (the viewer's left) to -Z.
            Assert.Greater(parts[CaravanPart.PaintGrey].TriangleCount, 0);
            Assert.Greater(parts[CaravanPart.PaintPink].TriangleCount, 0);
            float minZ = float.MaxValue, maxZ = float.MinValue;
            for (var i = 0; i < lettering.VertexCount; i++)
            {
                if (lettering.X(i) < -1.1f && lettering.Y(i) > 1.5f && lettering.Y(i) < 2f)
                {
                    minZ = Math.Min(minZ, lettering.Z(i));
                    maxZ = Math.Max(maxZ, lettering.Z(i));
                }
            }

            Assert.That(minZ, Is.InRange(0.3f, 0.75f), "'Circul' ends near z 0.6 (its last letter, on the viewer's right)");
            Assert.That(maxZ, Is.InRange(2.2f, 2.5f), "and starts near z 2.3 (its first letter, on the viewer's left)");
        }
    }
}
