using System;
using System.Collections.Generic;
using CircusGame.Night;

namespace CircusGame.Show
{
    /// <summary>
    /// The show shelf in the prep room (M4-4, SC-1): packs from the night wait here to be taken into the show. A pack on
    /// the shelf can't be sold until it is taken down again, which is the choice between money tonight and a better
    /// show tomorrow. Plain data; the server owns the only real one and clients get a copy.
    /// </summary>
    public sealed class ShowShelf
    {
        public const int DefaultCapacity = 6;

        readonly List<NightItem> m_Packs = new List<NightItem>();

        public ShowShelf(int capacity = DefaultCapacity)
        {
            Capacity = Math.Max(1, capacity);
        }

        public int Capacity { get; }

        public int Count => m_Packs.Count;

        public bool IsFull => m_Packs.Count >= Capacity;

        /// <summary>The packs, oldest first. The first one is the next a performer gets.</summary>
        public IReadOnlyList<NightItem> Packs => m_Packs;

        public event Action Changed;

        /// <summary>What pressing E at the shelf does for this player right now.</summary>
        /// <param name="performerInShow">The player is a performer and a show is running.</param>
        /// <param name="inPrepRoomPhase">The show is in its prep room phase, the only time a performer picks a pack.</param>
        /// <param name="hasSmoked">The performer has smoked from their show pack already.</param>
        /// <param name="held">What the player carries from the night.</param>
        public ShelfAction Plan(bool performerInShow, bool inPrepRoomPhase, bool hasSmoked, NightItem held)
        {
            if (performerInShow)
            {
                if (!inPrepRoomPhase)
                {
                    return ShelfAction.None;
                }

                if (hasSmoked)
                {
                    return ShelfAction.AlreadySmoked;
                }

                return Count > 0 ? ShelfAction.ChooseForShow : ShelfAction.Empty;
            }

            if (held.Kind == NightItemKind.Pack)
            {
                return IsFull ? ShelfAction.Full : ShelfAction.Put;
            }

            if (held.IsEmpty)
            {
                return Count > 0 ? ShelfAction.TakeDown : ShelfAction.Empty;
            }

            return ShelfAction.None;
        }

        /// <summary>The pack an action would hand out (the oldest for the show, the newest to take down), or empty.</summary>
        public NightItem PackFor(ShelfAction action)
        {
            if (m_Packs.Count == 0)
            {
                return NightItem.Empty;
            }

            switch (action)
            {
                case ShelfAction.ChooseForShow: return m_Packs[0];
                case ShelfAction.TakeDown: return m_Packs[m_Packs.Count - 1];
                default: return NightItem.Empty;
            }
        }

        /// <summary>Puts a pack on the shelf. Only packs fit, and only while there is room.</summary>
        public bool TryPut(NightItem pack)
        {
            if (pack.Kind != NightItemKind.Pack || IsFull)
            {
                return false;
            }

            m_Packs.Add(pack);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Takes the newest pack down again.</summary>
        public bool TryTakeLast(out NightItem pack)
        {
            if (m_Packs.Count == 0)
            {
                pack = NightItem.Empty;
                return false;
            }

            pack = m_Packs[m_Packs.Count - 1];
            m_Packs.RemoveAt(m_Packs.Count - 1);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// A performer picks the next pack for the show: they get the oldest pack, and the shelf pack they had
        /// (<paramref name="current"/>, or empty for Stefan's standard pack) goes back at the end. Pressing again
        /// steps through the shelf.
        /// </summary>
        public bool TryCycle(NightItem current, out NightItem next)
        {
            if (m_Packs.Count == 0)
            {
                next = NightItem.Empty;
                return false;
            }

            next = m_Packs[0];
            m_Packs.RemoveAt(0);
            if (current.Kind == NightItemKind.Pack)
            {
                m_Packs.Add(current);
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Puts back a pack that was taken for the show but never smoked. It goes back even if the shelf filled up in
        /// the meantime, so a pack is never lost.
        /// </summary>
        public void Return(NightItem pack)
        {
            if (pack.Kind != NightItemKind.Pack)
            {
                return;
            }

            m_Packs.Add(pack);
            Changed?.Invoke();
        }

        /// <summary>Replaces the contents (a client's copy of the server's shelf, or a new session).</summary>
        public void Load(IEnumerable<NightItem> packs)
        {
            m_Packs.Clear();
            if (packs != null)
            {
                foreach (var pack in packs)
                {
                    if (pack.Kind == NightItemKind.Pack)
                    {
                        m_Packs.Add(pack);
                    }
                }
            }

            Changed?.Invoke();
        }
    }
}
