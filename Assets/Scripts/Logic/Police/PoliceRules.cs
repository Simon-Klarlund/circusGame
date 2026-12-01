using CircusGame.DayNight;
using CircusGame.Night;

namespace CircusGame.Police
{
    /// <summary>
    /// The engine-free rules of the police bear: what counts as illegal, where the bear can see, when a chase is over
    /// and what a catch costs. <c>PoliceBear</c> and the server code ask these, so they can be unit tested.
    /// </summary>
    public static class PoliceRules
    {
        /// <summary>Tobacco in any form is illegal to carry around; rolling paper alone is not.</summary>
        public static bool IsIllegal(NightItem item)
        {
            switch (item.Kind)
            {
                case NightItemKind.DriedTobacco:
                case NightItemKind.FreshLeaves:
                case NightItemKind.Blend:
                case NightItemKind.Cigarette:
                case NightItemKind.Pack:
                case NightItemKind.Cigar:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>True inside the tent yard, where the bear never looks.</summary>
        public static bool InTentYard(PlanePoint point) =>
            point.X >= PoliceTuning.YardMinX && point.X <= PoliceTuning.YardMaxX &&
            point.Z >= PoliceTuning.YardMinZ && point.Z <= PoliceTuning.YardMaxZ;

        /// <summary>
        /// Whether the bear at <paramref name="bear"/> notices this player: on foot (not seated in the truck), carrying
        /// illegal goods, outside the tent yard and within sight range. Goods in the truck's hidden crate are never
        /// seen, because only what is in the player's hands counts.
        /// </summary>
        public static bool CanNotice(PlanePoint bear, PoliceTarget target) => CanNotice(bear, target, PoliceTuning.SightRange);

        /// <summary>Like <see cref="CanNotice(PlanePoint, PoliceTarget)"/> with the bear's current sight range.</summary>
        public static bool CanNotice(PlanePoint bear, PoliceTarget target, float sightRange) =>
            target.CarriesIllegalGoods && !target.IsSeated && (target.IsWanted || !InTentYard(target.Position)) &&
            bear.DistanceTo(target.Position) <= sightRange;

        /// <summary>
        /// How far the bear sees tonight: less while the crew's tiger guards the circus (#63, CA-3), because the bear
        /// keeps its distance and looks less carefully.
        /// </summary>
        public static float SightRange(bool tigerOnGuard) =>
            tigerOnGuard ? ArtistTuning.TigerGuardSightRange : PoliceTuning.SightRange;

        /// <summary>
        /// True when the bear gives up: time is up, the player got away, dropped the goods, hid in the truck or
        /// reached the tent yard.
        /// </summary>
        public static bool ChaseOver(PlanePoint bear, PoliceTarget target, float secondsLeft) =>
            secondsLeft <= 0f || !target.CarriesIllegalGoods || target.IsSeated || (!target.IsWanted && InTentYard(target.Position)) ||
            bear.DistanceTo(target.Position) > PoliceTuning.GiveUpDistance;

        public static bool IsCaught(PlanePoint bear, PoliceTarget target) =>
            bear.DistanceTo(target.Position) <= PoliceTuning.CatchDistance;

        /// <summary>The fine for a catch: <see cref="PoliceTuning.FinePercent"/> of the dirty money, rounded down.</summary>
        public static long FineFor(long dirtyMoney) => FineFor(dirtyMoney, PoliceTuning.FinePercent);

        /// <summary>The fine at a given percent of the dirty money, rounded down.</summary>
        public static long FineFor(long dirtyMoney, int percent)
        {
            if (dirtyMoney <= 0)
            {
                return 0;
            }

            return dirtyMoney / 100 * percent + dirtyMoney % 100 * percent / 100;
        }

        /// <summary>The fine percent for a crew with or without the secret room (#38, UD-6).</summary>
        public static int FinePercentFor(bool hasSecretRoom) =>
            hasSecretRoom ? ExpansionTuning.SecretRoomFinePercent : PoliceTuning.FinePercent;

        /// <summary>What a player loses when caught holding <paramref name="held"/> with <paramref name="dirtyMoney"/> in the wallet.</summary>
        public static CatchPenalty PenaltyFor(NightItem held, long dirtyMoney) => new CatchPenalty(held, FineFor(dirtyMoney));

        /// <summary>Like <see cref="PenaltyFor(NightItem, long)"/>, with a smaller fine if the crew has the secret room (#38, UD-6).</summary>
        public static CatchPenalty PenaltyFor(NightItem held, long dirtyMoney, bool hasSecretRoom) =>
            new CatchPenalty(held, FineFor(dirtyMoney, FinePercentFor(hasSecretRoom)));

        /// <summary>
        /// The day on which someone caught at <paramref name="now"/> is released at noon: the next day if caught at
        /// night (a night belongs to the day before it) or after noon, and the same day if caught before noon.
        /// </summary>
        public static int ReleaseDay(DayNightState now)
        {
            if (!now.IsNight && now.PhaseProgress < PoliceTuning.ReleaseDayProgress)
            {
                return now.DayNumber;
            }

            return now.DayNumber + 1;
        }

        /// <summary>True once the clock has reached noon of <paramref name="releaseDay"/> (M4-9).</summary>
        public static bool IsReleaseDue(DayNightState now, int releaseDay)
        {
            if (now.DayNumber != releaseDay)
            {
                return now.DayNumber > releaseDay;
            }

            return now.IsNight || now.PhaseProgress >= PoliceTuning.ReleaseDayProgress;
        }
    }
}
