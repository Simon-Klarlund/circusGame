using System;
using System.Collections.Generic;
using CircusGame.Character;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public class CharacterMeshTests
    {
        static readonly BodyBuild[] k_Builds = { BodyBuild.Lanky, BodyBuild.Average, BodyBuild.Broad, BodyBuild.Heavy };

        static IEnumerable<(string name, MeshData mesh)> AllParts(BodyBuild build)
        {
            yield return ("Torso", BodyMeshes.Torso(build));
            yield return ("TorsoShell", BodyMeshes.TorsoShell(build));
            yield return ("Pelvis", BodyMeshes.Pelvis(build));
            yield return ("Belt", BodyMeshes.Belt(build));
            yield return ("Buckle", BodyMeshes.Buckle(build));
            yield return ("Neck", BodyMeshes.Neck(build));
            yield return ("UpperArm", BodyMeshes.UpperArm(build));
            yield return ("Forearm", BodyMeshes.Forearm(build));
            yield return ("Cuff", BodyMeshes.Cuff(build));
            yield return ("Thigh", BodyMeshes.Thigh(build));
            yield return ("Shin", BodyMeshes.Shin(build));
            yield return ("Hand", BodyMeshes.Hand());
            yield return ("HandRight", BodyMeshes.Hand().Mirrored());
            yield return ("Boot", BodyMeshes.Boot());
            yield return ("BootSole", BodyMeshes.BootSole());
            yield return ("ToeCap", BodyMeshes.ToeCap());
            yield return ("Head", BodyMeshes.Head());
            yield return ("Nose", BodyMeshes.Nose());
            yield return ("Ear", BodyMeshes.Ear());
            yield return ("EarLeft", BodyMeshes.Ear().Mirrored());
            yield return ("Brow", BodyMeshes.Brow());
            yield return ("Beard", BodyMeshes.Beard());
            yield return ("Moustache", BodyMeshes.Moustache());
        }

        static bool IsSymmetricInX(MeshData mesh)
        {
            for (var i = 0; i < mesh.VertexCount; i++)
            {
                var found = false;
                for (var j = 0; j < mesh.VertexCount && !found; j++)
                {
                    found = Math.Abs(mesh.X(j) + mesh.X(i)) < 1e-4f && Math.Abs(mesh.Y(j) - mesh.Y(i)) < 1e-4f && Math.Abs(mesh.Z(j) - mesh.Z(i)) < 1e-4f;
                }

                if (!found)
                {
                    return false;
                }
            }

            return true;
        }

        static void Extent(MeshData mesh, out float minX, out float maxX, out float minZ, out float maxZ)
        {
            minX = minZ = float.MaxValue;
            maxX = maxZ = float.MinValue;
            for (var i = 0; i < mesh.VertexCount; i++)
            {
                minX = Math.Min(minX, mesh.X(i));
                maxX = Math.Max(maxX, mesh.X(i));
                minZ = Math.Min(minZ, mesh.Z(i));
                maxZ = Math.Max(maxZ, mesh.Z(i));
            }
        }

        [Test]
        public void EveryPartIsClosedOutwardWoundAndHasUnitNormals()
        {
            foreach (var build in k_Builds)
            {
                foreach (var (name, mesh) in AllParts(build))
                {
                    Assert.Greater(mesh.TriangleCount, 0, name);
                    Assert.AreEqual(0, mesh.OpenEdgeCount(), $"{name} ({build}) has holes or flipped faces");
                    Assert.Greater(mesh.SignedVolume(), 0f, $"{name} ({build}) faces inward");
                    var normals = mesh.Normals;
                    Assert.AreEqual(mesh.VertexCount * 3, normals.Length, name);
                    for (var i = 0; i < mesh.VertexCount; i++)
                    {
                        var length = Math.Sqrt(normals[i * 3] * normals[i * 3] + normals[i * 3 + 1] * normals[i * 3 + 1] + normals[i * 3 + 2] * normals[i * 3 + 2]);
                        Assert.AreEqual(1.0, length, 1e-3, name);
                    }

                    foreach (var shade in mesh.Shades)
                    {
                        Assert.That(shade, Is.InRange(0f, 1f), name);
                    }
                }
            }
        }

        [Test]
        public void PrimitivesKeepUnitySizesAndAreClosed()
        {
            var sphere = PrimitiveMeshes.Sphere();
            Assert.AreEqual(168, sphere.TriangleCount);
            Assert.AreEqual(0, sphere.OpenEdgeCount());
            Assert.That(sphere.SignedVolume(), Is.InRange(0.40f, 0.5236f));

            var capsule = PrimitiveMeshes.Capsule();
            Assert.AreEqual(0, capsule.OpenEdgeCount());
            Assert.Greater(capsule.SignedVolume(), 0f);
            var cylinder = PrimitiveMeshes.Cylinder();
            Assert.AreEqual(0, cylinder.OpenEdgeCount());
            Assert.Greater(cylinder.SignedVolume(), 0f);

            var box = PrimitiveMeshes.RoundedBox();
            Assert.AreEqual(108, box.TriangleCount);
            Assert.AreEqual(0, box.OpenEdgeCount());
            Assert.That(box.SignedVolume(), Is.InRange(0.85f, 1f));
            Extent(box, out var minX, out var maxX, out _, out _);
            Assert.AreEqual(-0.5f, minX, 1e-4f);
            Assert.AreEqual(0.5f, maxX, 1e-4f);
        }

        [Test]
        public void SymmetricPartsAreSymmetricAndMirroringFlipsAHand()
        {
            foreach (var build in k_Builds)
            {
                Assert.IsTrue(IsSymmetricInX(BodyMeshes.Torso(build)), $"torso {build}");
                Assert.IsTrue(IsSymmetricInX(BodyMeshes.Neck(build)), $"neck {build}");
                Assert.IsTrue(IsSymmetricInX(BodyMeshes.Thigh(build)), $"thigh {build}");
            }

            Assert.IsTrue(IsSymmetricInX(BodyMeshes.Head()));
            Assert.IsTrue(IsSymmetricInX(BodyMeshes.Boot()));
            Assert.IsTrue(IsSymmetricInX(BodyMeshes.Beard()));

            var left = BodyMeshes.Hand();
            var right = left.Mirrored();
            Extent(left, out var lMin, out var lMax, out _, out _);
            Extent(right, out var rMin, out var rMax, out _, out _);
            Assert.AreEqual(-lMax, rMin, 1e-4f);
            Assert.AreEqual(-lMin, rMax, 1e-4f);
            Assert.AreEqual(left.SignedVolume(), right.SignedVolume(), 1e-5f);
            Assert.AreNotEqual(lMax, rMax, "the thumb should sit on the inner side of each hand");
        }

        [Test]
        public void TriangleBudgetStaysBetweenOnePointFiveAndFourThousand()
        {
            foreach (var build in k_Builds)
            {
                var count = CharacterMeshBudget.CoreTriangles(build);
                Assert.That(count, Is.InRange(CharacterMeshBudget.MinTriangles, CharacterMeshBudget.MaxTriangles), $"{build}: {count}");
            }
        }

        [Test]
        public void BuildsPickedFromWeightAndTheirSilhouettesDiffer()
        {
            Assert.AreEqual(BodyBuild.Lanky, BodyBuilds.Pick(0f));
            Assert.AreEqual(BodyBuild.Average, BodyBuilds.Pick(0.5f));
            Assert.AreEqual(BodyBuild.Broad, BodyBuilds.Pick(0.8f));
            Assert.AreEqual(BodyBuild.Heavy, BodyBuilds.Pick(1f));
            Assert.AreEqual(BodyBuild.Heavy, BodyBuilds.Pick(2f));

            float Shoulder(BodyBuild b) { BodyMeshes.TorsoAt(b, 1.30f, out var rx, out _, out _); return rx; }
            float Waist(BodyBuild b) { BodyMeshes.TorsoAt(b, 0.82f, out var rx, out _, out _); return rx; }
            float Front(BodyBuild b) { BodyMeshes.TorsoAt(b, 0.95f, out _, out var rz, out var cz); return rz + cz; }

            Assert.Less(Shoulder(BodyBuild.Lanky), Shoulder(BodyBuild.Average));
            Assert.Less(Shoulder(BodyBuild.Average), Shoulder(BodyBuild.Broad));
            Assert.Greater(Waist(BodyBuild.Heavy), Waist(BodyBuild.Broad) * 1.3f, "heavy is wide at the waist");
            Assert.Less(Waist(BodyBuild.Broad), Shoulder(BodyBuild.Broad) * 0.65f, "broad is a V shape");
            Assert.Greater(Front(BodyBuild.Heavy), Front(BodyBuild.Broad) * 1.4f, "heavy has a belly");
            Assert.Greater(BodyBuilds.Dims(BodyBuild.Lanky).ArmFactor, BodyBuilds.Dims(BodyBuild.Heavy).ArmFactor);
        }

        [Test]
        public void HeadSurfaceFollowsTheFaceAndFeaturesStickOut()
        {
            var front = BodyMeshes.HeadSurfaceZ(0f, 0.03f, 1f);
            Assert.That(front, Is.InRange(0.13f, 0.15f));
            Assert.Less(BodyMeshes.HeadSurfaceZ(0.1f, 0.03f, 1f), front, "the face curves away at the sides");
            Assert.Greater(BodyMeshes.HeadSurfaceZ(0f, -0.1f, 1f), 0.1f, "the chin is forward");

            Extent(BodyMeshes.Head(), out _, out _, out _, out var headFront);
            Assert.Greater(headFront, front, "the brow ridge pokes out past the face");
            var nose = BodyMeshes.Nose();
            Extent(nose, out _, out _, out var noseBack, out var noseFront);
            Assert.Greater(noseFront - noseBack, 0.05f, "a big nose");
        }

        [Test]
        public void MeshOperationsKeepClosedMeshesClosed()
        {
            var box = PrimitiveMeshes.RoundedBox().Scale(-1f, 2f, 3f).RotateX(33f).RotateY(12f).RotateZ(-80f).Translate(1f, 2f, 3f);
            Assert.AreEqual(0, box.OpenEdgeCount());
            Assert.Greater(box.SignedVolume(), 0f);

            var combined = PrimitiveMeshes.Sphere().Append(PrimitiveMeshes.RoundedBox());
            Assert.AreEqual(168 + 108, combined.TriangleCount);
            Assert.AreEqual(0, combined.OpenEdgeCount());
        }

        [Test]
        public void LoftNeedsTwoRingsAndThreeSegments()
        {
            Assert.Throws<ArgumentException>(() => RingLoft.Build(new[] { new LoftRing(0f, 1f, 1f) }, 8));
            Assert.Throws<ArgumentException>(() => RingLoft.Build(new[] { new LoftRing(0f, 1f, 1f), new LoftRing(1f, 1f, 1f) }, 2));
        }
    }
}
