using System.Collections.Generic;

namespace CircusGame.Night
{
    /// <summary>
    /// The secret room's hidden shelf (#38, UD-5): up to <see cref="ExpansionTuning.SecretRoomPacks"/> packs. The police
    /// bear only ever takes what a player carries, so packs in here are never lost to a catch. Plain C#; the server owns
    /// it and clients mirror it with <see cref="Load"/>.
    /// </summary>
    public sealed class SecretStash
    {
        readonly List<NightItem> m_Packs = new List<NightItem>();

        public int Count => m_Packs.Count;

        public bool IsFull => m_Packs.Count >= ExpansionTuning.SecretRoomPacks;

        public IReadOnlyList<NightItem> Packs => m_Packs;

        /// <summary>Hides a pack. Returns false if it is not a pack or the shelf is full.</summary>
        public bool TryAdd(NightItem pack)
        {
            if (pack.Kind != NightItemKind.Pack || IsFull)
            {
                return false;
            }

            m_Packs.Add(pack);
            return true;
        }

        /// <summary>Takes the pack that was hidden last, or <see cref="NightItem.Empty"/> if there is none.</summary>
        public NightItem TakeLast()
        {
            if (m_Packs.Count == 0)
            {
                return NightItem.Empty;
            }

            var pack = m_Packs[m_Packs.Count - 1];
            m_Packs.RemoveAt(m_Packs.Count - 1);
            return pack;
        }

        /// <summary>Replaces the contents with what the server sent. Clients only.</summary>
        public void Load(IEnumerable<NightItem> packs)
        {
            m_Packs.Clear();
            if (packs == null)
            {
                return;
            }

            foreach (var pack in packs)
            {
                if (pack.Kind == NightItemKind.Pack && !IsFull)
                {
                    m_Packs.Add(pack);
                }
            }
        }
    }
}
