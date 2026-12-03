using System;
using System.Collections.Generic;
using CircusGame.Lot;

namespace CircusGame.Night
{
    /// <summary>One back room station inside the caravan, in the caravan's own axes (x across, z along, +z to the hitch, y above the floor).</summary>
    public readonly struct CaravanSlot
    {
        public CaravanSlot(FactoryTarget target, float x, float y, float z, float sx, float sy, float sz)
        {
            Target = target;
            X = x;
            Y = y;
            Z = z;
            SizeX = sx;
            SizeY = sy;
            SizeZ = sz;
        }

        public FactoryTarget Target { get; }

        public float X { get; }

        /// <summary>Centre height above the floor.</summary>
        public float Y { get; }

        public float Z { get; }

        public float SizeX { get; }

        public float SizeY { get; }

        public float SizeZ { get; }
    }

    /// <summary>
    /// The caravan is the back room until the big top room is bought (#501, LOT-7): where it stands once unhitched, the walkable
    /// interior box and where each station sits inside it. Engine-free, so the placement rules are tested; the runtime
    /// (<c>CaravanLayout</c>, <c>CaravanView</c>) only turns these local numbers into world poses. Growing, drying and every
    /// expansion (<see cref="CaravanStages.NeedsBigTopRoom"/>) are not here: they stay in the big top room.
    /// </summary>
    public static class CaravanInterior
    {
        /// <summary>West of the back room, clear of the big top's canopy (centre of the ring at (0, 12), reach 12.5 m) and of the back room walls.</summary>
        public const float ParkedX = -14f;

        public const float ParkedZ = 25f;

        /// <summary>Degrees; the rear doorway (local -Z) faces east, towards the back room and the tent.</summary>
        public const float ParkedYaw = 270f;

        /// <summary>Walkable inside, from the inner skin of the walls.</summary>
        public const float HalfX = CaravanMeshes.HalfWidth - CaravanMeshes.WallThick - CaravanMeshes.SkinThick;

        public const float HalfZ = CaravanMeshes.HalfLength - CaravanMeshes.WallThick - CaravanMeshes.SkinThick;

        public const float FloorY = CaravanMeshes.FloorTop;

        public const float CeilingY = CaravanMeshes.EaveY - CaravanMeshes.WallThick - CaravanMeshes.SkinThick;

        /// <summary>Half the width of the strip down the middle that no station may block (the doorway is 1 m wide).</summary>
        public const float AisleHalf = 0.5f;

        const float k_Wall = 0.78f;

        public static readonly IReadOnlyList<CaravanSlot> Slots = new[]
        {
            new CaravanSlot(FactoryTarget.TobaccoShelf, -k_Wall, 0.75f, 2.0f, 0.5f, 1.5f, 0.8f),
            new CaravanSlot(FactoryTarget.BlendBowl, -k_Wall, 1.0f, 0.6f, 0.45f, 0.2f, 0.45f),
            new CaravanSlot(FactoryTarget.CherryJar, -k_Wall, 1.08f, 0.0f, 0.3f, 0.35f, 0.3f),
            new CaravanSlot(FactoryTarget.ChiliJar, -k_Wall, 1.08f, 1.0f, 0.3f, 0.35f, 0.3f),
            new CaravanSlot(FactoryTarget.WizardDustJar, -k_Wall, 1.08f, 1.3f, 0.3f, 0.35f, 0.3f),
            new CaravanSlot(FactoryTarget.Workbench, k_Wall, 0.45f, 1.4f, 0.5f, 0.9f, 2.0f),
            new CaravanSlot(FactoryTarget.PackHolder, k_Wall, 0.55f, 0.15f, 0.4f, 1.1f, 0.4f),
            new CaravanSlot(FactoryTarget.RollingTable, k_Wall, 0.45f, -1.2f, 0.5f, 0.9f, 1.3f),
        };

        /// <summary>The blending table the bowl and jars stand on (plain furniture, not a station).</summary>
        public static readonly CaravanSlot BlendingTable = new CaravanSlot(FactoryTarget.None, -k_Wall, 0.45f, 0.6f, 0.5f, 0.9f, 1.9f);

        public static bool Has(FactoryTarget target)
        {
            foreach (var slot in Slots)
            {
                if (slot.Target == target)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Caravan-local (x across, z along) to world x and z for a caravan standing at <paramref name="px"/>, <paramref name="pz"/> turned by <paramref name="yawDegrees"/>.</summary>
        public static void ToWorld(float px, float pz, float yawDegrees, float x, float z, out float wx, out float wz)
        {
            var yaw = yawDegrees * (float)Math.PI / 180f;
            float c = (float)Math.Cos(yaw), s = (float)Math.Sin(yaw);
            wx = px + x * c + z * s;
            wz = pz - x * s + z * c;
        }

        /// <summary>World-axis size of a local box: a quarter turn swaps its x and z extents (colliders stay axis-aligned).</summary>
        public static void WorldSize(float yawDegrees, float sx, float sz, out float wsx, out float wsz)
        {
            var quarter = Math.Abs(Math.Sin(yawDegrees * Math.PI / 180.0)) > 0.5;
            wsx = quarter ? sz : sx;
            wsz = quarter ? sx : sz;
        }

        /// <summary>Where a crew member stands at a post inside the caravan: in the aisle, facing the station. <paramref name="localYaw"/> is relative to the caravan.</summary>
        public static void CrewSpot(FactoryTarget post, out float x, out float z, out float localYaw)
        {
            if (post == FactoryTarget.BlendBowl)
            {
                x = -0.05f;
                z = 0.6f;
                localYaw = 270f; // faces the blending table on the -X side
                return;
            }

            x = 0.05f;
            z = -1.2f;
            localYaw = 90f; // faces the rolling table on the +X side
        }

        /// <summary>Where idle crew wait: beside the caravan on its +X side, clear of the wheels (two rows of four).</summary>
        public static void BunkSpot(int slot, out float x, out float z)
        {
            x = 2.1f + slot / 4 * 1.2f;
            z = -1.9f + slot % 4 * 1.3f;
        }
    }
}
