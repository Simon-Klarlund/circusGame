using System;
using System.Collections.Generic;
using CircusGame.Abilities;
using CircusGame.World;

namespace CircusGame.Townsfolk
{
    /// <summary>
    /// Who the townsfolk are, where they stand in town and which one is "the town's NPC" (#74, NA-1, NA-2).
    /// Positions are plain x/z metres on the ground (the runtime turns them into a <c>Vector3</c>), so a dotnet
    /// test can check they stay clear of the other E spots. They stand where their story is (docs/braila-town.md,
    /// #408, #496): Vasile on the quay by the old port's square, Rodica on the bakery street, Petru on the square itself.
    /// </summary>
    public static class TownsfolkCatalog
    {
        static readonly Townsperson[] s_All = { Townsperson.Fisherman, Townsperson.Baker, Townsperson.Accordionist };

        /// <summary>Every townsperson, in network order.</summary>
        public static IReadOnlyList<Townsperson> All => s_All;

        /// <summary>The tour city a townsperson lives in. All of them are from Braila in the demo (K7).</summary>
        public static string HomeTownId(Townsperson npc) => TourRoute.BrailaId;

        /// <summary>
        /// The townsperson who stands in for a town's NPC (<see cref="TourCity.Npc"/>). Braila's is Stefan Lazar, who
        /// is already crew from the intro on, so old Petru the accordion player stands in for her (NA-2).
        /// False for a town with no townsfolk yet.
        /// </summary>
        public static bool TryGetTownNpc(string townId, out Townsperson npc)
        {
            if (townId == TourRoute.BrailaId)
            {
                npc = Townsperson.Accordionist;
                return true;
            }

            npc = default;
            return false;
        }

        /// <summary>
        /// True when this townsperson is their town's NPC and the town has a town-unique ability to give; such a
        /// townsperson gives that instead of a common ability (NA-3).
        /// </summary>
        public static bool IsTownNpc(Townsperson npc)
        {
            var town = HomeTownId(npc);
            return TryGetTownNpc(town, out var townNpc) && townNpc == npc && AbilityCatalog.TownAbilityFor(town) != null;
        }

        /// <summary>The town-unique ability a town NPC gives, or null for an ordinary townsperson.</summary>
        public static AbilityDefinition TownGiftOf(Townsperson npc) => IsTownNpc(npc) ? AbilityCatalog.TownAbilityFor(HomeTownId(npc)) : null;

        /// <summary>Where a townsperson stands, x in metres (east is positive).</summary>
        public static float X(Townsperson npc)
        {
            switch (npc)
            {
                case Townsperson.Fisherman: return 164f;
                case Townsperson.Baker: return 66f;
                case Townsperson.Accordionist: return 126f;
                default: throw new ArgumentOutOfRangeException(nameof(npc));
            }
        }

        /// <summary>Where a townsperson stands, z in metres (north is positive).</summary>
        public static float Z(Townsperson npc)
        {
            switch (npc)
            {
                case Townsperson.Fisherman: return BrailaTownLayout.FanZ - 12f;
                case Townsperson.Baker: return 108f;
                case Townsperson.Accordionist: return BrailaTownLayout.FanZ + 18f;
                default: throw new ArgumentOutOfRangeException(nameof(npc));
            }
        }

        /// <summary>Which way a townsperson faces, in degrees around the up axis (0 = north, towards the tent).</summary>
        public static float Yaw(Townsperson npc)
        {
            switch (npc)
            {
                case Townsperson.Fisherman: return 90f;
                case Townsperson.Baker: return 180f;
                case Townsperson.Accordionist: return 200f;
                default: throw new ArgumentOutOfRangeException(nameof(npc));
            }
        }

        /// <summary>Flat distance in metres between two x/z points.</summary>
        public static float FlatDistance(float ax, float az, float bx, float bz)
        {
            var dx = ax - bx;
            var dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The townsperson within <paramref name="radius"/> of a point, nearest first, if any.</summary>
        public static bool TryFindNear(float x, float z, float radius, out Townsperson npc)
        {
            var best = float.MaxValue;
            npc = default;
            foreach (var candidate in s_All)
            {
                var distance = FlatDistance(x, z, X(candidate), Z(candidate));
                if (distance <= radius && distance < best)
                {
                    best = distance;
                    npc = candidate;
                }
            }

            return best <= radius;
        }
    }
}
