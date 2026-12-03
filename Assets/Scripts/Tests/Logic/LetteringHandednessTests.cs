using System;
using CircusGame.Art;
using CircusGame.Character;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>
    /// Lettering and logos on vehicles, items and walls must face outwards and read left to right for a viewer outside. Unity is
    /// left-handed: the viewer's right is Out x Up, and a front face is clockwise seen from the viewer, which is the triangle whose
    /// (b - a) x (c - a) (same component formula as Unity's Vector3.Cross) points at the viewer.
    /// </summary>
    public sealed class LetteringHandednessTests
    {
        static readonly (string name, WallFrame frame)[] s_Frames =
        {
            ("FrontAt", Frames.FrontAt(1.5f)),
            ("BackAt", Frames.BackAt(-1.5f)),
            ("SideAt right", Frames.SideAt(1, 1.2f)),
            ("SideAt left", Frames.SideAt(-1, 1.2f)),
            ("FrontWall", WallFrame.FrontWall(4f)),
            ("BackWall", WallFrame.BackWall(4f)),
            ("LeftWall", WallFrame.LeftWall(2f)),
            ("RightWall", WallFrame.RightWall(2f)),
            ("World", WallFrame.World),
            ("DashFace", CabShapes.DashFace(1f)),
            ("DoorInside left", CabShapes.DoorInside(-1, 1.1f)),
            ("DoorInside right", CabShapes.DoorInside(1, 1.1f)),
        };

        static Pt Cross(Pt a, Pt b) => new Pt(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

        static float Dot(Pt a, Pt b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        static Pt Vertex(float[] p, int i) => new Pt(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]);

        static void AssertFacesOut(string name, MeshData m, Pt outward)
        {
            var p = m.Positions;
            var t = m.Triangles;
            Assert.Greater(t.Length, 0, name);
            for (var i = 0; i < t.Length; i += 3)
            {
                var a = Vertex(p, t[i]);
                var n = Cross(Vertex(p, t[i + 1]) - a, Vertex(p, t[i + 2]) - a);
                Assert.Greater(Dot(n, outward), 0f, name + " triangle " + i / 3 + " is a back face");
            }
        }

        // Fan triangles of a concave logo polygon can fold back, so a logo is judged by its area-weighted normal.
        static void AssertNetFacesOut(string name, MeshData m, Pt outward)
        {
            var p = m.Positions;
            var t = m.Triangles;
            float net = 0f;
            for (var i = 0; i < t.Length; i += 3)
            {
                var a = Vertex(p, t[i]);
                net += Dot(Cross(Vertex(p, t[i + 1]) - a, Vertex(p, t[i + 2]) - a), outward);
            }

            Assert.Greater(net, 0f, name + " faces inwards");
        }

        static float Centroid(MeshData m, Pt axis)
        {
            var p = m.Positions;
            float sum = 0f;
            for (var i = 0; i < m.VertexCount; i++)
            {
                sum += Dot(Vertex(p, i), axis);
            }

            return sum / m.VertexCount;
        }

        [Test]
        public void TextAndLogosOnEveryFrameFaceOutwards()
        {
            foreach (var (name, f) in s_Frames)
            {
                var text = new MeshData();
                Decals.Text(text, f, "CIRCUL", 0f, 1f, 0.02f, 0.003f, 1f);
                AssertFacesOut(name + " text", text, f.Out);

                foreach (LogoShape shape in Enum.GetValues(typeof(LogoShape)))
                {
                    var logo = new MeshData();
                    Decals.Logo(logo, f, shape, 0.3f, 1f, 0.2f, 0.003f, 1f);
                    AssertNetFacesOut(name + " logo " + shape, logo, f.Out);
                }
            }
        }

        [Test]
        public void TextAdvancesAlongTheViewersRightOnEveryFrame()
        {
            foreach (var (name, f) in s_Frames)
            {
                var viewerRight = Cross(f.Out, f.Up);
                // "L " has its ink in the left half of the centred text, " L" in the right half.
                var left = new MeshData();
                Decals.Text(left, f, "L ", 0f, 1f, 0.02f, 0.003f, 1f);
                var right = new MeshData();
                Decals.Text(right, f, " L", 0f, 1f, 0.02f, 0.003f, 1f);
                var origin = Dot(f.At(0f, 0f, 0f), viewerRight);
                Assert.Less(Centroid(left, viewerRight), origin, name + ": the first letter is on the viewer's left");
                Assert.Greater(Centroid(right, viewerRight), origin, name + ": the last letter is on the viewer's right");
            }
        }

        [Test]
        public void TextKeepsItsPlaceWhenAFrameIsMirrored()
        {
            // Callers compute u from world positions, so a text at u = 0.5 must stay centred where the frame puts u = 0.5.
            foreach (var (name, f) in s_Frames)
            {
                var m = new MeshData();
                Decals.Text(m, f, "I", 0.5f, 1f, 0.02f, 0.003f, 1f);
                var at = f.At(0.5f, 1f, 0f);
                var viewerRight = Cross(f.Out, f.Up);
                Assert.AreEqual(Dot(at, viewerRight), Centroid(m, viewerRight), 0.05f, name);
            }
        }

        [Test]
        public void TextAroundACylinderReadsLeftToRightFromOutside()
        {
            foreach (var facing in new[] { 0f, 1f, 2.5f, -2f })
            {
                var outward = new Pt((float)Math.Cos(facing), 0f, (float)Math.Sin(facing));
                var viewerRight = Cross(outward, new Pt(0f, 1f, 0f));
                var first = new MeshData();
                Decals.TextAround(first, 0f, 0f, 0f, 0.5f, facing, "L ", 0.01f, 0.001f, 1f);
                var last = new MeshData();
                Decals.TextAround(last, 0f, 0f, 0f, 0.5f, facing, " L", 0.01f, 0.001f, 1f);
                Assert.Less(Centroid(first, viewerRight), 0f, "first letter on the left, facing " + facing);
                Assert.Greater(Centroid(last, viewerRight), 0f, "last letter on the right, facing " + facing);
                var p = first.Positions;
                var t = first.Triangles;
                for (var i = 0; i < t.Length; i += 3)
                {
                    var a = Vertex(p, t[i]);
                    var n = Cross(Vertex(p, t[i + 1]) - a, Vertex(p, t[i + 2]) - a);
                    Assert.Greater(Dot(n, outward), 0f, "cylinder text faces out, facing " + facing);
                }
            }
        }

        [Test]
        public void ReadableFramesFollowUnitysRule()
        {
            foreach (var (name, f) in s_Frames)
            {
                var r = f.Readable;
                var expected = Cross(r.Out, r.Up);
                Assert.AreEqual(expected.X, r.Right.X, 1e-5f, name);
                Assert.AreEqual(expected.Y, r.Right.Y, 1e-5f, name);
                Assert.AreEqual(expected.Z, r.Right.Z, 1e-5f, name);
            }

            Assert.IsTrue(Frames.FrontAt(1f).IsMirrored, "FrontAt keeps its placement rule");
            Assert.IsFalse(CabShapes.DashFace(1f).IsMirrored);
        }
    }
}
