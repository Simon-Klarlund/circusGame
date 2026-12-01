using System;
using CircusGame.Police;

namespace CircusGame.Pickpocket
{
    /// <summary>
    /// The engine-free rules of pickpocketing the audience (#51): how close, whether the audience member is looking,
    /// the chance of being noticed, the size of the wallet and where the called bear shows up. The server calls these
    /// with its own random numbers; tests pass fixed ones.
    /// </summary>
    public static class PickpocketRules
    {
        /// <summary>True when the thief stands within reach of the seat.</summary>
        public static bool InReach(PlanePoint seat, PlanePoint thief) => seat.DistanceTo(thief) <= PickpocketTuning.ReachMetres;

        /// <summary>
        /// True when the audience member (sitting at <paramref name="seat"/> and facing the ring) can see the thief: the
        /// thief is within <see cref="PickpocketTuning.LookingHalfAngleDegrees"/> of the facing direction.
        /// </summary>
        public static bool IsLooking(PlanePoint seat, PlanePoint ringCenter, PlanePoint thief)
        {
            var facingX = ringCenter.X - seat.X;
            var facingZ = ringCenter.Z - seat.Z;
            var toThiefX = thief.X - seat.X;
            var toThiefZ = thief.Z - seat.Z;
            var facingLength = Math.Sqrt(facingX * facingX + facingZ * facingZ);
            var toThiefLength = Math.Sqrt(toThiefX * toThiefX + toThiefZ * toThiefZ);
            if (facingLength < 0.0001 || toThiefLength < 0.0001)
            {
                // Standing right on the seat: counts as looking, the safe guess for the audience.
                return true;
            }

            var cos = (facingX * toThiefX + facingZ * toThiefZ) / (facingLength * toThiefLength);
            var limit = Math.Cos(PickpocketTuning.LookingHalfAngleDegrees * Math.PI / 180.0);
            return cos >= limit;
        }

        /// <summary>The chance (0 to 1) of being noticed, given the tries already made today and whether they look.</summary>
        public static float NoticeChance(int triesToday, bool looking)
        {
            var chance = PickpocketTuning.BaseNoticeChance + PickpocketTuning.NoticeChancePerPriorTry * Math.Max(0, triesToday);
            if (looking)
            {
                chance += PickpocketTuning.LookingBonus;
            }

            return Math.Min(PickpocketTuning.MaxNoticeChance, chance);
        }

        /// <summary>The lei in a wallet for a roll in [0, 1).</summary>
        public static int LootFor(double roll)
        {
            var clamped = Math.Max(0.0, Math.Min(0.999999, roll));
            var span = PickpocketTuning.MaxLoot - PickpocketTuning.MinLoot + 1;
            return PickpocketTuning.MinLoot + (int)(clamped * span);
        }

        /// <summary>
        /// Where the called bear shows up: just outside the tent yard's nearest edge, pulled at most
        /// <see cref="PickpocketTuning.BearArrivalDistance"/> towards the thief.
        /// </summary>
        public static PlanePoint BearArrivalPoint(PlanePoint thief)
        {
            var left = thief.X - PoliceTuning.YardMinX;
            var right = PoliceTuning.YardMaxX - thief.X;
            var south = thief.Z - PoliceTuning.YardMinZ;
            var north = PoliceTuning.YardMaxZ - thief.Z;
            var edge = Math.Min(Math.Min(left, right), Math.Min(south, north));
            PlanePoint arrival;
            if (edge == left)
            {
                arrival = new PlanePoint(PoliceTuning.YardMinX - 1f, thief.Z);
            }
            else if (edge == right)
            {
                arrival = new PlanePoint(PoliceTuning.YardMaxX + 1f, thief.Z);
            }
            else if (edge == south)
            {
                arrival = new PlanePoint(thief.X, PoliceTuning.YardMinZ - 1f);
            }
            else
            {
                arrival = new PlanePoint(thief.X, PoliceTuning.YardMaxZ + 1f);
            }

            var distance = arrival.DistanceTo(thief);
            if (distance <= PickpocketTuning.BearArrivalDistance)
            {
                return arrival;
            }

            var t = PickpocketTuning.BearArrivalDistance / distance;
            return new PlanePoint(thief.X + (arrival.X - thief.X) * t, thief.Z + (arrival.Z - thief.Z) * t);
        }
    }
}
