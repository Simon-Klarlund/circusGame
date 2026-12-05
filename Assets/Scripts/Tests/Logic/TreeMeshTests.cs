using System;
using CircusGame.Character;
using CircusGame.World;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class TreeMeshTests
    {
        static readonly Func<MeshData>[] k_Trees = { TreeMeshes.Round, TreeMeshes.Pine };

        [Test]
        public void TreesStayInTheBudgetAndInTheUnitBox()
        {
            foreach (var build in k_Trees)
            {
                var mesh = build();
                Assert.Greater(mesh.TriangleCount, 40, "more detail than the old lathe tree");
                Assert.LessOrEqual(mesh.TriangleCount, TreeMeshes.MaxTriangles);
                for (var i = 0; i < mesh.VertexCount; i++)
                {
                    Assert.LessOrEqual(Math.Abs(mesh.X(i)), 1.05f);
                    Assert.LessOrEqual(Math.Abs(mesh.Z(i)), 1.05f);
                    Assert.GreaterOrEqual(mesh.Y(i), -0.001f);
                    Assert.LessOrEqual(mesh.Y(i), 1.001f);
                }
            }
        }

        [Test]
        public void EveryFaceHasAreaAndTheTrunkIsBrown()
        {
            foreach (var build in k_Trees)
            {
                var mesh = build();
                var triangles = mesh.Triangles;
                for (var t = 0; t < triangles.Length; t += 3)
                {
                    int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                    float ux = mesh.X(b) - mesh.X(a), uy = mesh.Y(b) - mesh.Y(a), uz = mesh.Z(b) - mesh.Z(a);
                    float vx = mesh.X(c) - mesh.X(a), vy = mesh.Y(c) - mesh.Y(a), vz = mesh.Z(c) - mesh.Z(a);
                    float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
                    Assert.Greater(nx * nx + ny * ny + nz * nz, 1e-10f, $"triangle {t / 3} is degenerate");
                }

                Assert.Greater(mesh.TintR(0), mesh.TintB(0), "the first part is the brown trunk");
                Assert.AreEqual(1f, mesh.TintG(mesh.VertexCount - 1), 1e-4f, "leaves take the material colour");
            }
        }

        [Test]
        public void TheTrunkStandsUpright()
        {
            foreach (var build in k_Trees)
            {
                var mesh = build();
                float top = 0f, reach = 0f;
                for (var i = 0; i < mesh.VertexCount && mesh.TintB(i) < 0.9f; i++)
                {
                    top = System.Math.Max(top, mesh.Y(i));
                    reach = System.Math.Max(reach, System.Math.Abs(mesh.Z(i)));
                }

                Assert.GreaterOrEqual(top, 0.29f, "the trunk reaches up into the crown");
                Assert.Less(reach, 0.15f, "the trunk lay flat along z, so the crown floated (#566)");
            }
        }
    }
}
