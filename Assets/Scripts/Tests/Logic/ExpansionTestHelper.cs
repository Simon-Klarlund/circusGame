using CircusGame.Night;

namespace CircusGame.Tests
{
    /// <summary>Tests of the purchased stations need the big top's real back room first (LOT-7), so this unlocks it before the extra.</summary>
    internal static class ExpansionTestHelper
    {
        public static bool Extra(BackRoomFactory factory, Expansion expansion)
        {
            factory.UnlockExpansion(Expansion.BigTopRoom);
            return factory.UnlockExpansion(expansion);
        }
    }
}
