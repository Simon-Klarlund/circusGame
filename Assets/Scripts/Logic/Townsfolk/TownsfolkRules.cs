using System.Collections.Generic;

namespace CircusGame.Townsfolk
{
    /// <summary>
    /// The host's rules for talking to the townsfolk (#74, Q40, K14). By day an ordinary townsperson gives the player
    /// who talks to them a common ability, once per in-game day per townsperson and player; the town's NPC gives the
    /// town-unique ability instead, once per player and session. Each player claims their own, so what one player has,
    /// the others don't. At night everybody has gone home. Plain C# with no Unity or Netcode, so it is dotnet-tested;
    /// the runtime asks <see cref="Check"/>, hands out the ability and only then calls <see cref="Record"/>, so a
    /// failed grant claims nothing.
    /// </summary>
    public sealed class TownsfolkRules
    {
        readonly Dictionary<(ulong, Townsperson), int> m_LastDay = new Dictionary<(ulong, Townsperson), int>();
        readonly HashSet<(ulong, Townsperson)> m_Gifts = new HashSet<(ulong, Townsperson)>();

        /// <summary>Has this player already got today's ability from this townsperson?</summary>
        public bool HasTalkedToday(ulong clientId, Townsperson npc, int dayNumber) =>
            m_LastDay.TryGetValue((clientId, npc), out var day) && day == dayNumber;

        /// <summary>Has this town NPC already given this player the town-unique ability?</summary>
        public bool HasTownGift(ulong clientId, Townsperson npc) => m_Gifts.Contains((clientId, npc));

        /// <summary>What talking would give right now, without claiming anything.</summary>
        public TownsfolkResult Check(ulong clientId, Townsperson npc, int dayNumber, bool isNight)
        {
            if (isNight)
            {
                return TownsfolkResult.AwayAtNight;
            }

            if (TownsfolkCatalog.IsTownNpc(npc))
            {
                return HasTownGift(clientId, npc) ? TownsfolkResult.GiftAlreadyGiven : TownsfolkResult.TownGift;
            }

            return HasTalkedToday(clientId, npc, dayNumber) ? TownsfolkResult.AlreadyTalkedToday : TownsfolkResult.CommonGranted;
        }

        /// <summary>Claims what <see cref="Check"/> said, after the ability was handed out. Other results change nothing.</summary>
        public void Record(ulong clientId, Townsperson npc, int dayNumber, TownsfolkResult result)
        {
            if (result == TownsfolkResult.CommonGranted)
            {
                m_LastDay[(clientId, npc)] = dayNumber;
            }
            else if (result == TownsfolkResult.TownGift)
            {
                m_Gifts.Add((clientId, npc));
            }
        }

        /// <summary>Forgets a player who left, so a recycled client id doesn't inherit their claims.</summary>
        public void Forget(ulong clientId)
        {
            var stale = new List<(ulong, Townsperson)>();
            foreach (var key in m_LastDay.Keys)
            {
                if (key.Item1 == clientId)
                {
                    stale.Add(key);
                }
            }

            foreach (var key in stale)
            {
                m_LastDay.Remove(key);
            }

            m_Gifts.RemoveWhere(entry => entry.Item1 == clientId);
        }

        /// <summary>New session: nothing claimed.</summary>
        public void Reset()
        {
            m_LastDay.Clear();
            m_Gifts.Clear();
        }
    }
}
