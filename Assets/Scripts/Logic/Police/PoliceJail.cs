namespace CircusGame.Police
{
    /// <summary>
    /// A static read of the jail, so other systems (the show) can ask <see cref="IsJailed"/> without knowing about
    /// the police runtime. <c>PoliceNetwork</c> binds the session's roster here and unbinds it when the session ends.
    /// </summary>
    public static class PoliceJail
    {
        static JailRoster s_Roster;

        /// <summary>True while the player sits in the cell. False when no session runs.</summary>
        public static bool IsJailed(ulong clientId) => s_Roster != null && s_Roster.IsJailed(clientId);

        /// <summary>How many players sit in the cell right now, for the morning board.</summary>
        public static int Count => s_Roster != null ? s_Roster.Count : 0;

        /// <summary>Points the static read at a roster. Pass null to unbind.</summary>
        public static void Bind(JailRoster roster) => s_Roster = roster;
    }
}
