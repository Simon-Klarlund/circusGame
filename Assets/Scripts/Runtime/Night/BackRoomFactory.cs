using System;
using System.Collections.Generic;

namespace CircusGame.Night
{
    /// <summary>
    /// The rules of the night factory in the back room (#29): the stock on the shelves, what each player carries and
    /// what lies on the workbench. Plain C# with no Unity or Netcode dependency, so it can be tested in EditMode.
    /// The server owns the real instance and is the only one that calls <see cref="Interact"/>; clients keep a mirror
    /// filled by <see cref="LoadState"/> so they can show what the interact key would do.
    /// A player carries one item at a time (milestone 3 spec, section 4).
    /// </summary>
    public sealed class BackRoomFactory
    {
        /// <summary>Stefan's starting stock of dried tobacco on the first night [guess, tune after playtest].</summary>
        public const int StartingTobacco = 6;

        /// <summary>Stefan's starting stack of rolling papers on the first night (spec, section 3).</summary>
        public const int StartingPapers = 20;

        /// <summary>Quality of the starting tobacco [guess].</summary>
        public const int StartingTobaccoQuality = 60;

        public const int WorkbenchCapacity = 8;

        readonly Dictionary<ulong, NightItem> m_Hands = new Dictionary<ulong, NightItem>();
        readonly List<NightItem> m_Workbench = new List<NightItem>();

        public BackRoomFactory(int tobacco = StartingTobacco, int papers = StartingPapers)
        {
            TobaccoStock = Math.Max(0, tobacco);
            PaperStock = Math.Max(0, papers);
        }

        /// <summary>Raised after any change, on the server after an interaction and on clients after a new state.</summary>
        public event Action Changed;

        /// <summary>Bundles of dried tobacco left on the shelf.</summary>
        public int TobaccoStock { get; private set; }

        /// <summary>Rolling papers left. The rolling table uses them.</summary>
        public int PaperStock { get; private set; }

        /// <summary>What each player carries, keyed by client id. Players with empty hands are not listed.</summary>
        public IReadOnlyDictionary<ulong, NightItem> Hands => m_Hands;

        /// <summary>Items on the workbench, oldest first. Taking picks the newest.</summary>
        public IReadOnlyList<NightItem> Workbench => m_Workbench;

        public NightItem GetHeld(ulong player) => m_Hands.TryGetValue(player, out var item) ? item : NightItem.Empty;

        /// <summary>What the interact key on <paramref name="target"/> would do for <paramref name="player"/> right now.</summary>
        public FactoryAction Plan(ulong player, FactoryTarget target)
        {
            var held = GetHeld(player);
            switch (target)
            {
                case FactoryTarget.TobaccoShelf:
                    if (held.IsEmpty)
                    {
                        return TobaccoStock > 0 ? FactoryAction.TakeTobacco : FactoryAction.None;
                    }

                    return held.Kind == NightItemKind.DriedTobacco ? FactoryAction.ReturnTobacco : FactoryAction.None;

                case FactoryTarget.Workbench:
                    if (held.IsEmpty)
                    {
                        return m_Workbench.Count > 0 ? FactoryAction.TakeFromWorkbench : FactoryAction.None;
                    }

                    return m_Workbench.Count < WorkbenchCapacity ? FactoryAction.PutOnWorkbench : FactoryAction.None;

                case FactoryTarget.Hands:
                    if (held.IsEmpty)
                    {
                        return FactoryAction.None;
                    }

                    return held.Kind == NightItemKind.DriedTobacco || m_Workbench.Count < WorkbenchCapacity
                        ? FactoryAction.Drop
                        : FactoryAction.None;

                default:
                    return FactoryAction.None;
            }
        }

        /// <summary>
        /// Does what <see cref="Plan"/> says. Returns the action that happened, or <see cref="FactoryAction.None"/> if
        /// nothing could. Server only.
        /// </summary>
        public FactoryAction Interact(ulong player, FactoryTarget target)
        {
            var action = Plan(player, target);
            switch (action)
            {
                case FactoryAction.TakeTobacco:
                    TobaccoStock--;
                    SetHeld(player, new NightItem(NightItemKind.DriedTobacco, Additive.None, StartingTobaccoQuality));
                    break;

                case FactoryAction.ReturnTobacco:
                    TobaccoStock++;
                    SetHeld(player, NightItem.Empty);
                    break;

                case FactoryAction.PutOnWorkbench:
                    m_Workbench.Add(GetHeld(player));
                    SetHeld(player, NightItem.Empty);
                    break;

                case FactoryAction.TakeFromWorkbench:
                    var last = m_Workbench.Count - 1;
                    SetHeld(player, m_Workbench[last]);
                    m_Workbench.RemoveAt(last);
                    break;

                case FactoryAction.Drop:
                    // Goods never lie loose on the floor (decision M3-PT1): they go back where they are kept.
                    var dropped = GetHeld(player);
                    if (dropped.Kind == NightItemKind.DriedTobacco)
                    {
                        TobaccoStock++;
                    }
                    else
                    {
                        m_Workbench.Add(dropped);
                    }

                    SetHeld(player, NightItem.Empty);
                    break;

                default:
                    return FactoryAction.None;
            }

            Changed?.Invoke();
            return action;
        }

        /// <summary>
        /// Takes what <paramref name="player"/> carries out of their hands if it is a <paramref name="kind"/>, for a
        /// place outside the back room that stores goods (the truck's hidden crate). Server only.
        /// </summary>
        public bool TryTakeHeld(ulong player, NightItemKind kind, out NightItem item)
        {
            item = GetHeld(player);
            if (item.IsEmpty || item.Kind != kind)
            {
                item = NightItem.Empty;
                return false;
            }

            SetHeld(player, NightItem.Empty);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Puts <paramref name="item"/> in the player's hands if they are empty. Server only.</summary>
        public bool TryGiveToHands(ulong player, NightItem item)
        {
            if (item.IsEmpty || !GetHeld(player).IsEmpty)
            {
                return false;
            }

            SetHeld(player, item);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// A player left. What they carried is put on the workbench so the night doesn't lose it, unless the bench is
        /// full (spec, section 10: their goods stay behind).
        /// </summary>
        public void RemovePlayer(ulong player)
        {
            if (!m_Hands.TryGetValue(player, out var item))
            {
                return;
            }

            m_Hands.Remove(player);
            if (m_Workbench.Count < WorkbenchCapacity)
            {
                m_Workbench.Add(item);
            }

            Changed?.Invoke();
        }

        /// <summary>Replaces everything with a state received from the server. Clients only.</summary>
        public void LoadState(int tobacco, int papers, IEnumerable<NightItem> workbench,
            IEnumerable<KeyValuePair<ulong, NightItem>> hands)
        {
            TobaccoStock = Math.Max(0, tobacco);
            PaperStock = Math.Max(0, papers);

            m_Workbench.Clear();
            foreach (var item in workbench)
            {
                if (!item.IsEmpty && m_Workbench.Count < WorkbenchCapacity)
                {
                    m_Workbench.Add(item);
                }
            }

            m_Hands.Clear();
            foreach (var pair in hands)
            {
                SetHeld(pair.Key, pair.Value);
            }

            Changed?.Invoke();
        }

        /// <summary>Danish name of a target, shown when a player looks at it.</summary>
        public static string TargetName(FactoryTarget target)
        {
            switch (target)
            {
                case FactoryTarget.TobaccoShelf:
                    return "Tobakshylden";
                case FactoryTarget.Workbench:
                    return "Arbejdsbordet";
                case FactoryTarget.Hands:
                    return "Hænderne";
                default:
                    return string.Empty;
            }
        }

        /// <summary>Danish prompt for the interact key, for example "Tag tørret tobak (5 tilbage)".</summary>
        public string Prompt(ulong player, FactoryTarget target)
        {
            switch (Plan(player, target))
            {
                case FactoryAction.TakeTobacco:
                    return $"Tag tørret tobak ({TobaccoStock} tilbage)";
                case FactoryAction.ReturnTobacco:
                    return "Læg tobakken tilbage";
                case FactoryAction.PutOnWorkbench:
                    return $"Læg {GetHeld(player).DisplayName.ToLowerInvariant()} på bordet";
                case FactoryAction.TakeFromWorkbench:
                    return $"Tag {m_Workbench[m_Workbench.Count - 1].DisplayName.ToLowerInvariant()}";
                case FactoryAction.Drop:
                    return GetHeld(player).Kind == NightItemKind.DriedTobacco
                        ? "Smid tobakken (tilbage på hylden)"
                        : $"Smid {GetHeld(player).DisplayName.ToLowerInvariant()} (på bordet)";
                default:
                    return ExplainNoAction(player, target);
            }
        }

        /// <summary>
        /// Danish hint about what to do with <paramref name="item"/> next, or an empty string. The later stations
        /// (blending, rolling, packing) are not in the back room yet, so for now the hint says so.
        /// </summary>
        public static string NextStepHint(NightItem item)
        {
            switch (item.Kind)
            {
                case NightItemKind.DriedTobacco:
                    return "Næste trin (blandeskål og rullebord) er ikke bygget endnu. Læg tobakken på bordet, eller smid den med G.";
                case NightItemKind.None:
                    return string.Empty;
                default:
                    return "Smid med G, eller læg det på arbejdsbordet.";
            }
        }

        /// <summary>Danish reason why nothing happens on <paramref name="target"/>, or an empty string.</summary>
        public string ExplainNoAction(ulong player, FactoryTarget target)
        {
            var held = GetHeld(player);
            switch (target)
            {
                case FactoryTarget.TobaccoShelf:
                    return held.IsEmpty ? "Hylden er tom" : "Du har allerede noget i hænderne";
                case FactoryTarget.Workbench:
                    return held.IsEmpty ? "Bordet er tomt" : "Bordet er fyldt";
                case FactoryTarget.Hands:
                    return held.IsEmpty ? string.Empty : "Bordet er fyldt, så du kan ikke smide det";
                default:
                    return string.Empty;
            }
        }

        void SetHeld(ulong player, NightItem item)
        {
            if (item.IsEmpty)
            {
                m_Hands.Remove(player);
            }
            else
            {
                m_Hands[player] = item;
            }
        }
    }
}
