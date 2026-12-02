using CircusGame.Pickpocket;
using CircusGame.Police;

namespace CircusGame.PreShow
{
    /// <summary>
    /// Pickpocketing the people waiting in the ticket line (SH-3). The reach, notice chance, loot and daily tries are the
    /// same as for the seated audience (<see cref="PickpocketRules"/>, <see cref="PickpocketTuning"/>); only "is the
    /// person looking" differs: everyone in the line faces the booth, which is towards +z. Plain C#; the host calls it.
    /// </summary>
    public static class QueueTheft
    {
        /// <summary>Added to a person's serial so a line pocket never collides with a seat number in the shared ledger.</summary>
        public const int SerialBase = 1000;

        /// <summary>True when the thief stands in front of the person (closer to the booth) and so can be seen.</summary>
        public static bool IsLooking(PlanePoint person, PlanePoint thief) => thief.Z > person.Z + 0.1f;

        /// <summary>Settles one try on the person at <paramref name="slotPoint"/>. The caller has checked reach.</summary>
        public static PickpocketOutcome Resolve(PickpocketLedger ledger, ulong clientId, int serial, int day,
            PlanePoint slotPoint, PlanePoint thief, double noticeRoll, double lootRoll) =>
            ledger.Resolve(clientId, SerialBase + serial, day, IsLooking(slotPoint, thief), noticeRoll, lootRoll);
    }
}
