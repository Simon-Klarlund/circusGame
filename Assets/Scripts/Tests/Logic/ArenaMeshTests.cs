using System;
using CircusGame.Art;
using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    /// <summary>The generated big top, prep room and booth meshes (#479): sane data, and the real size of the primitive they replace.</summary>
    public sealed class ArenaMeshTests
    {
        static readonly Rgb k_Wood = new Rgb(0.66f, 0.52f, 0.38f);

        static void Sane(string name, MeshData m)
        {
            Assert.Greater(m.TriangleCount, 0, name);
            Assert.AreEqual(m.VertexCount * 3, m.Tints.Length, name);
            foreach (var v in m.Positions)
            {
                Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), name);
            }

            foreach (var index in m.Triangles)
            {
                Assert.That(index, Is.InRange(0, m.VertexCount - 1), name);
            }

            foreach (var value in m.Shades)
            {
                Assert.That(value, Is.InRange(0f, 1f), name);
            }

            foreach (var value in m.Tints)
            {
                Assert.That(value, Is.InRange(0f, 1f), name);
            }
        }

        static void Size(MeshData m, float w, float h, float d)
        {
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (var i = 0; i < m.VertexCount; i++)
            {
                minX = Math.Min(minX, m.X(i));
                maxX = Math.Max(maxX, m.X(i));
                minY = Math.Min(minY, m.Y(i));
                maxY = Math.Max(maxY, m.Y(i));
                minZ = Math.Min(minZ, m.Z(i));
                maxZ = Math.Max(maxZ, m.Z(i));
            }

            Assert.AreEqual(w, maxX - minX, 0.1f, "width");
            Assert.AreEqual(h, maxY - minY, 0.1f, "height");
            Assert.AreEqual(d, maxZ - minZ, 0.1f, "depth");
        }

        [Test]
        public void EveryBuilderMakesSaneMeshes()
        {
            Sane("wall", ArenaMeshes.Planked(0.2f, 2.8f, 6f, k_Wood));
            Sane("roof", ArenaMeshes.Planked(6.2f, 0.1f, 6.2f, k_Wood));
            Sane("curb", ArenaMeshes.Curb(0.35f, 0.3f, 1.2f, Rgb.Red));
            Sane("pole", ArenaMeshes.Pole(9f, 0.15f));
            Sane("pennant", ArenaMeshes.Pennant(0.05f, 0.5f, 0.8f, Rgb.Red));
            Sane("bench", ArenaMeshes.Bench(0.8f, 0.9f, 3f, k_Wood));
            Sane("pedestal", ArenaMeshes.Pedestal(0.6f, 1f, Rgb.Steel));
            Sane("button", ArenaMeshes.Button(0.45f, 0.12f, Rgb.Red));
            Sane("rug", ArenaMeshes.Rug(1.6f, 0.04f, 1.2f, Rgb.Red));
            Sane("frame", ArenaMeshes.MirrorFrame(1.1f, 1.7f, 0.04f, k_Wood));
            Sane("pack", ArenaMeshes.Pack(0.12f, 0.14f, 0.06f, Rgb.Cream));
            Sane("rack", ArenaMeshes.Rack(0.4f, 0.2f, 1.4f, k_Wood));
            Sane("table", ArenaMeshes.Table(1.2f, 0.9f, 0.6f, k_Wood));
            Sane("shelf", ArenaMeshes.Shelf(2.4f, 1.5f, 1f, k_Wood));
            Sane("narrow shelf", ArenaMeshes.Shelf(0.5f, 1.5f, 0.8f, k_Wood));
            Sane("planter", ArenaMeshes.Planter(1f, 0.5f, 1.2f, k_Wood));
            Sane("drying frame", ArenaMeshes.DryingFrame(3f, 1.6f, 0.4f, k_Wood));
            Sane("drying frame z", ArenaMeshes.DryingFrame(0.4f, 1.6f, 3f, k_Wood));
            Sane("machine", ArenaMeshes.Machine(1f, 1.1f, 0.9f, Rgb.Steel));
            Sane("machine z", ArenaMeshes.Machine(0.5f, 1.1f, 1.4f, Rgb.Steel));
            Sane("hatch", ArenaMeshes.Hatch(1.2f, 1.6f, 0.8f, k_Wood));
        }

        [Test]
        public void MeshesKeepTheSizeOfThePrimitiveTheyReplace()
        {
            Size(ArenaMeshes.Planked(0.2f, 2.8f, 6f, k_Wood), 0.24f, 2.8f, 6.04f);
            Size(ArenaMeshes.Planked(4f, 0.1f, 1f, k_Wood), 4f, 0.1f, 1f);
            Size(ArenaMeshes.Curb(0.35f, 0.3f, 1.2f, Rgb.Red), 0.35f, 0.3f, 1.18f);
            Size(ArenaMeshes.Pole(9f, 0.15f), 0.66f, 9f, 0.66f);
            Size(ArenaMeshes.Bench(0.8f, 0.9f, 3f, k_Wood), 0.8f, 0.9f, 3f);
            Size(ArenaMeshes.Table(1.2f, 0.9f, 0.6f, k_Wood), 1.2f, 0.9f, 0.6f);
            Size(ArenaMeshes.Shelf(2.4f, 1.5f, 1f, k_Wood), 2.4f, 1.5f, 1f);
            Size(ArenaMeshes.Planter(1f, 0.5f, 1.2f, k_Wood), 1.03f, 0.5f, 1.2f);
            Size(ArenaMeshes.Rack(0.4f, 0.2f, 1.4f, k_Wood), 0.4f, 0.2f, 1.4f);
        }

        [Test]
        public void PlankedMeshesAreDeterministic()
        {
            Assert.AreEqual(ArenaMeshes.Planked(2f, 2.8f, 0.2f, k_Wood, 5u).Shades, ArenaMeshes.Planked(2f, 2.8f, 0.2f, k_Wood, 5u).Shades);
        }
    }
}
