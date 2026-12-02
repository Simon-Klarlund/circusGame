using System.Collections.Generic;

namespace CircusGame.PreShow
{
    /// <summary>
    /// Who has which job before the show (SH-2): one player per job and one job per player, taken and left freely.
    /// Plain C#, the host owns the real one.
    /// </summary>
    public sealed class PreShowRoles
    {
        readonly Dictionary<PreShowRole, ulong> m_Holders = new Dictionary<PreShowRole, ulong>();

        /// <summary>How many jobs there are.</summary>
        public const int JobCount = 4;

        /// <summary>True when somebody has this job.</summary>
        public bool IsTaken(PreShowRole role) => role != PreShowRole.None && m_Holders.ContainsKey(role);

        /// <summary>Who has this job, or false when it is free.</summary>
        public bool TryGetHolder(PreShowRole role, out ulong clientId) => m_Holders.TryGetValue(role, out clientId);

        /// <summary>The job this player has, or <see cref="PreShowRole.None"/>.</summary>
        public PreShowRole RoleOf(ulong clientId)
        {
            foreach (var pair in m_Holders)
            {
                if (pair.Value == clientId)
                {
                    return pair.Key;
                }
            }

            return PreShowRole.None;
        }

        /// <summary>
        /// Gives the player the job. Fails when somebody else has it. A player who already has another job leaves
        /// it, and a player who asks for the job they have already keeps it.
        /// </summary>
        public bool TryTake(ulong clientId, PreShowRole role)
        {
            if (role == PreShowRole.None)
            {
                return false;
            }

            if (m_Holders.TryGetValue(role, out var holder))
            {
                return holder == clientId;
            }

            Leave(clientId);
            m_Holders[role] = clientId;
            return true;
        }

        /// <summary>The player gives up whatever job they have. Returns true when they had one.</summary>
        public bool Leave(ulong clientId)
        {
            var role = RoleOf(clientId);
            return role != PreShowRole.None && m_Holders.Remove(role);
        }

        /// <summary>Everyone puts their job down (the show starts, or a new game).</summary>
        public void Clear() => m_Holders.Clear();
    }
}
