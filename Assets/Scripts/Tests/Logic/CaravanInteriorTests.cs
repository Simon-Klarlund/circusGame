using System;
using CircusGame.Night;
using NUnit.Framework;

namespace CircusGame.Tests
{
    public sealed class CaravanInteriorTests
    {
        [Test]
        public void EveryStationIsInsideTheRoomAndLeavesTheAisleFree()
        {
            foreach (var s in CaravanInterior.Slots)
            {
                var name = s.Target.ToString();
                Assert.GreaterOrEqual(s.X - s.SizeX * 0.5f, -CaravanInterior.HalfX - 1e-4f, name);
                Assert.LessOrEqual(s.X + s.SizeX * 0.5f, CaravanInterior.HalfX + 1e-4f, name);
                Assert.GreaterOrEqual(s.Z - s.SizeZ * 0.5f, -CaravanInterior.HalfZ - 1e-4f, name);
                Assert.LessOrEqual(s.Z + s.SizeZ * 0.5f, CaravanInterior.HalfZ + 1e-4f, name);
                Assert.LessOrEqual(s.Y + s.SizeY * 0.5f, CaravanInterior.CeilingY - CaravanInterior.FloorY, name);
                // The jars stand on the table, so only the floor-standing pieces must keep out of the walkway.
                if (s.Y - s.SizeY * 0.5f < 0.01f)
                {
                    Assert.GreaterOrEqual(Math.Abs(s.X) - s.SizeX * 0.5f, CaravanInterior.AisleHalf - 1e-4f, name + " blocks the aisle");
                }
            }
        }

        [Test]
        public void StationsDoNotOverlapEachOther()
        {
            var all = new System.Collections.Generic.List<CaravanSlot>(CaravanInterior.Slots) { CaravanInterior.BlendingTable };
            for (var i = 0; i < all.Count; i++)
            {
                for (var j = i + 1; j < all.Count; j++)
                {
                    Assert.IsFalse(Overlap(all[i], all[j]), all[i].Target + " overlaps " + all[j].Target);
                }
            }
        }

        [Test]
        public void OnlyTheCaravanStationsAreInsideAndTheBigTopOnesStayOut()
        {
            foreach (var s in CaravanInterior.Slots)
            {
                Assert.IsFalse(CaravanStages.NeedsBigTopRoom(s.Target), s.Target + " needs the big top room");
            }

            foreach (FactoryTarget t in Enum.GetValues(typeof(FactoryTarget)))
            {
                if (CaravanStages.NeedsBigTopRoom(t))
                {
                    Assert.IsFalse(CaravanInterior.Has(t), t.ToString());
                }
            }

            // Blending and rolling with their furniture all have a place.
            foreach (var t in new[] { FactoryTarget.TobaccoShelf, FactoryTarget.Workbench, FactoryTarget.BlendBowl, FactoryTarget.CherryJar, FactoryTarget.ChiliJar,
                FactoryTarget.WizardDustJar, FactoryTarget.RollingTable, FactoryTarget.PackHolder })
            {
                Assert.IsTrue(CaravanInterior.Has(t), t.ToString());
            }
        }

        [Test]
        public void EveryStationIsReachableFromTheAisle()
        {
            // The server checks the distance to the station's box (3.5 m): somewhere in the aisle must be within that for each one.
            foreach (var s in CaravanInterior.Slots)
            {
                var z = Math.Max(-CaravanInterior.HalfZ, Math.Min(CaravanInterior.HalfZ, s.Z));
                var dx = Math.Max(0f, Math.Abs(s.X) - s.SizeX * 0.5f);
                Assert.LessOrEqual(dx, 1.5f, s.Target.ToString());
                Assert.LessOrEqual(Math.Abs(z - s.Z), s.SizeZ);
            }
        }

        [Test]
        public void ParkedCaravanClearsTheBigTopAndTheBackRoom()
        {
            // Footprint incl. drawbar (4 m to the hitch), rear steps (0.5 m) and wheels (1.6 m each side), in world axes after the quarter turn.
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var x in new[] { -1.6f, 1.6f })
            {
                foreach (var z in new[] { -3.1f, 4.0f })
                {
                    CaravanInterior.ToWorld(CaravanInterior.ParkedX, CaravanInterior.ParkedZ, CaravanInterior.ParkedYaw, x, z, out var wx, out var wz);
                    minX = Math.Min(minX, wx);
                    maxX = Math.Max(maxX, wx);
                    minZ = Math.Min(minZ, wz);
                    maxZ = Math.Max(maxZ, wz);
                }
            }

            // Back room: x -8.15..8.15, z 20..29.5. Big top: ring centre (0, 12), reach 12.5.
            Assert.Less(maxX, -8.15f - 2.5f, "too close to the back room");
            var nx = Math.Max(minX, Math.Min(0f, maxX));
            var nz = Math.Max(minZ, Math.Min(12f, maxZ));
            var dist = Math.Sqrt(nx * nx + (nz - 12f) * (nz - 12f));
            Assert.Greater(dist, 12.5 + 3.0, "under the canopy");
            Assert.Greater(minX, -30f);
            Assert.Less(maxZ, 30f);
        }

        [Test]
        public void ToWorldTurnsTheRearTowardsTheBackRoom()
        {
            // Local -Z is the rear doorway; at the parked yaw it points east (+X).
            CaravanInterior.ToWorld(0f, 0f, CaravanInterior.ParkedYaw, 0f, -1f, out var wx, out var wz);
            Assert.AreEqual(1f, wx, 1e-4f);
            Assert.AreEqual(0f, wz, 1e-4f);
            CaravanInterior.ToWorld(0f, 0f, CaravanInterior.ParkedYaw, 1f, 0f, out wx, out wz);
            Assert.AreEqual(0f, wx, 1e-4f);
            Assert.AreEqual(1f, wz, 1e-4f);
            CaravanInterior.WorldSize(CaravanInterior.ParkedYaw, 0.5f, 2f, out var sx, out var sz);
            Assert.AreEqual(2f, sx);
            Assert.AreEqual(0.5f, sz);
        }

        static bool Overlap(CaravanSlot a, CaravanSlot b)
        {
            const float e = 1e-3f;
            return Math.Abs(a.X - b.X) < (a.SizeX + b.SizeX) * 0.5f - e
                && Math.Abs(a.Y - b.Y) < (a.SizeY + b.SizeY) * 0.5f - e
                && Math.Abs(a.Z - b.Z) < (a.SizeZ + b.SizeZ) * 0.5f - e;
        }
    }
}
