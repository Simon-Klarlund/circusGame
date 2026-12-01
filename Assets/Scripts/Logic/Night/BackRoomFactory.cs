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
        readonly Dictionary<ulong, float> m_RollStarts = new Dictionary<ulong, float>();
        readonly List<NightItem> m_Workbench = new List<NightItem>();
        readonly BlendingBowl m_Bowl = new BlendingBowl();
        readonly PackHolder m_PackHolder = new PackHolder();
        readonly PlantBox[] m_Boxes = CreateBoxes();
        readonly int[] m_DemandLeft = new int[CustomerDefinition.All.Count];
        readonly CrewMemberState[] m_Crew = new CrewMemberState[CrewDefinition.All.Count];

        public BackRoomFactory(int tobacco = StartingTobacco, int papers = StartingPapers)
        {
            TobaccoStock = Math.Max(0, tobacco);
            PaperStock = Math.Max(0, papers);
            ResetDemand();
            for (var i = 0; i < m_Crew.Length; i++)
            {
                m_Crew[i] = new CrewMemberState(CrewDefinition.All[i]);
            }
        }

        static PlantBox[] CreateBoxes()
        {
            var boxes = new PlantBox[GrowTuning.PlantBoxCount];
            for (var i = 0; i < boxes.Length; i++)
            {
                boxes[i] = new PlantBox();
            }

            return boxes;
        }

        /// <summary>The plant boxes (#37), in the order of <see cref="FactoryTarget.PlantBox1"/> to <see cref="FactoryTarget.PlantBox4"/>.</summary>
        public IReadOnlyList<PlantBox> PlantBoxes => m_Boxes;

        /// <summary>The drying rack (#37).</summary>
        public DryingRack Rack { get; } = new DryingRack();

        /// <summary>The one-time expansions the crew has bought (#38).</summary>
        public FactoryExpansions Expansions { get; } = new FactoryExpansions();

        /// <summary>The secret room's hidden packs (#38). Only usable once <see cref="Expansion.SecretRoom"/> is bought.</summary>
        public SecretStash Secret { get; } = new SecretStash();

        float m_MachineCooldown;
        float m_Clock;

        /// <summary>Unlocks an expansion after the shop took the money (server only). Returns false if the crew had it.</summary>
        public bool UnlockExpansion(Expansion expansion)
        {
            if (!Expansions.Unlock(expansion))
            {
                return false;
            }

            if (expansion == Expansion.BiggerRack)
            {
                Rack.MakeBigger();
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Loads the expansions part of a state received from the server. Clients only; call before the rack is loaded.</summary>
        public void LoadExpansions(int mask, IEnumerable<NightItem> secretPacks)
        {
            Expansions.Load(mask);
            if (Expansions.Has(Expansion.BiggerRack))
            {
                Rack.MakeBigger();
            }

            Secret.Load(secretPacks);
        }

        /// <summary>Index of a plant box target in <see cref="PlantBoxes"/>, or -1 if the target is not a plant box.</summary>
        public static int PlantBoxIndex(FactoryTarget target)
        {
            var index = (int)target - (int)FactoryTarget.PlantBox1;
            return index >= 0 && index < GrowTuning.PlantBoxCount ? index : -1;
        }

        /// <summary>
        /// True if this dried tobacco is the shelf's own kind. Home-grown tobacco has its own quality, so it is never put
        /// back on the shelf (that would flatten it to the starter quality); it goes on the workbench instead.
        /// </summary>
        public static bool GoesToShelf(NightItem item) =>
            item.Kind == NightItemKind.DriedTobacco && item.Quality == StartingTobaccoQuality;

        /// <summary>The crew members (#33), indexed by <see cref="CrewId"/>. They rest at the bunks until called.</summary>
        public IReadOnlyList<CrewMemberState> Crew => m_Crew;

        /// <summary>Who of <see cref="Crew"/> is actually hired (CR-1). Only Stefan at the start; the others are not there yet.</summary>
        public CrewRoster Roster { get; } = new CrewRoster();

        /// <summary>What the crew is paid and how they take it (#36, WG-1). Server decides, clients mirror it.</summary>
        public CrewWages Wages { get; } = new CrewWages();

        /// <summary>A new morning (#36): unpaid crew count one more unpaid day and everyone is due a wage again. Server only.</summary>
        public void StartNewMorning()
        {
            Wages.StartNewDay(Roster);
            Changed?.Invoke();
        }

        /// <summary>
        /// Pays the crew's wages in cigarettes from the packs on the workbench (WG-6). Server only; returns what
        /// was paid so the caller can tell the players.
        /// </summary>
        public WagePaymentResult PayWages()
        {
            var result = WagePayment.Pay(Wages, Roster, m_Workbench);
            if (result.Paid.Count > 0)
            {
                Changed?.Invoke();
            }

            return result;
        }

        /// <summary>Hires a crew member (server only; the shop has taken the money). Tells listeners when it worked.</summary>
        public HireResult HireCrew(CrewId id)
        {
            var result = Roster.TryHire(id);
            if (result == HireResult.Hired)
            {
                Changed?.Invoke();
            }

            return result;
        }

        /// <summary>The additive in the last blend a player took from the bowl. Crew at the bowl blends by it.</summary>
        public Additive RecipeAdditive { get; private set; }

        /// <summary>The scoops in the last blend a player took from the bowl (0 means plain tobacco).</summary>
        public int RecipeScoops { get; private set; }

        /// <summary>The crew member following <paramref name="player"/>, or null.</summary>
        public CrewMemberState CrewFollowing(ulong player)
        {
            foreach (var crew in m_Crew)
            {
                if (crew.Following == player)
                {
                    return crew;
                }
            }

            return null;
        }

        /// <summary>The crew member working <paramref name="post"/>, or null.</summary>
        public CrewMemberState CrewAt(FactoryTarget post)
        {
            foreach (var crew in m_Crew)
            {
                if (crew.Post == post && post != FactoryTarget.None)
                {
                    return crew;
                }
            }

            return null;
        }

        static CrewMemberState CrewFor(CrewMemberState[] crew, FactoryTarget target)
        {
            var definition = CrewDefinition.ForTarget(target);
            return definition != null ? crew[(int)definition.Id] : null;
        }

        /// <summary>
        /// Raised on the server after a pack was sold, with the seller and the price in lei. The network layer pays it
        /// into the shared wallet as dirty money; this class doesn't know about the wallet.
        /// </summary>
        public event Action<ulong, int> Sold;

        /// <summary>Packs sold since the night started. For the morning board.</summary>
        public int PacksSoldTonight { get; private set; }

        /// <summary>Lei earned since the night started. For the morning board.</summary>
        public int EarnedTonight { get; private set; }

        /// <summary>Packs the customer at <paramref name="index"/> in <see cref="CustomerDefinition.All"/> still buys tonight.</summary>
        public int DemandLeft(int index) => index >= 0 && index < m_DemandLeft.Length ? m_DemandLeft[index] : 0;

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

        /// <summary>The blend lying on the rolling table, or empty.</summary>
        public NightItem RollingBlend { get; private set; }

        /// <summary>The pack holder next to the rolling table.</summary>
        public PackHolder PackHolder => m_PackHolder;

        /// <summary>Cigarettes rolled this session, including those that fell apart. For the morning board.</summary>
        public int CigarettesRolled { get; private set; }

        /// <summary>Cigarettes that fell apart this session (spec, section 7: the morning board shows them).</summary>
        public int CigarettesFellApart { get; private set; }

        /// <summary>The bowl on the blending table.</summary>
        public BlendingBowl Bowl => m_Bowl;

        /// <summary>The additive in a jar target, or <see cref="Additive.None"/> if the target is not a jar.</summary>
        public static Additive JarAdditive(FactoryTarget target)
        {
            switch (target)
            {
                case FactoryTarget.CherryJar:
                    return Additive.Cherry;
                case FactoryTarget.ChiliJar:
                    return Additive.Chili;
                case FactoryTarget.WizardDustJar:
                    return Additive.WizardDust;
                default:
                    return Additive.None;
            }
        }

        /// <summary>True while it is night. Set from the day/night cycle by <see cref="NightDirector"/>.</summary>
        public bool IsNight { get; private set; } = true;

        /// <summary>A developer switch on the host that keeps the factory open by day, for testing.</summary>
        public bool ForcedOpen { get; private set; }

        /// <summary>The back room is a factory only at night (#29), unless a developer forced it open.</summary>
        public bool IsOpen => IsNight || ForcedOpen;

        /// <summary>
        /// The shortest time a hand roll can really take. With <see cref="RequireRollStart"/> on, a finished roll sent
        /// sooner after its start is rejected (QA #5).
        /// </summary>
        public const float MinRollSeconds = 2f;

        /// <summary>
        /// When true (the networked host), <see cref="SubmitRoll"/> only accepts one roll per started roll
        /// (<see cref="FactoryAction.StartRolling"/> through <see cref="Interact"/>), and a finished cigarette only after
        /// <see cref="MinRollSeconds"/> of <see cref="Tick"/> time, so a modified client cannot submit perfect rolls in
        /// a loop (QA #5). Off by default so rules can be tested without starting each roll.
        /// </summary>
        public bool RequireRollStart { get; set; }

        public NightItem GetHeld(ulong player) => m_Hands.TryGetValue(player, out var item) ? item : NightItem.Empty;

        /// <summary>What the interact key on <paramref name="target"/> would do for <paramref name="player"/> right now.</summary>
        public FactoryAction Plan(ulong player, FactoryTarget target)
        {
            // By day the stations are closed, but you can always put down what you carry.
            if (!IsOpen && target != FactoryTarget.Hands)
            {
                return FactoryAction.None;
            }

            var crewTarget = CrewFor(m_Crew, target);
            if (crewTarget != null)
            {
                if (!Roster.IsHired(crewTarget.Definition.Id))
                {
                    return FactoryAction.None;
                }

                if (crewTarget.IsAsleep)
                {
                    return FactoryAction.WakeCrew;
                }

                if (crewTarget.Following == player)
                {
                    return FactoryAction.DismissCrew;
                }

                return !crewTarget.IsFollowing && CrewFollowing(player) == null ? FactoryAction.CallCrew : FactoryAction.None;
            }

            // With a crew member in tow, E on a free post puts them to work there (spec section 6).
            if (CrewDefinition.IsPost(target) && IsStationAvailable(target) && CrewFollowing(player) != null && CrewAt(target) == null)
            {
                return FactoryAction.AssignCrew;
            }

            var held = GetHeld(player);
            switch (target)
            {
                case FactoryTarget.TobaccoShelf:
                    if (held.IsEmpty)
                    {
                        return TobaccoStock > 0 ? FactoryAction.TakeTobacco : FactoryAction.None;
                    }

                    return GoesToShelf(held) ? FactoryAction.ReturnTobacco : FactoryAction.None;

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

                    return held.Kind == NightItemKind.Seed || GoesToShelf(held) || m_Workbench.Count < WorkbenchCapacity
                        ? FactoryAction.Drop
                        : FactoryAction.None;

                case FactoryTarget.BlendBowl:
                    if (held.IsEmpty)
                    {
                        return m_Bowl.HasTobacco ? FactoryAction.TakeBlend : FactoryAction.None;
                    }

                    return held.Kind == NightItemKind.DriedTobacco && !m_Bowl.HasTobacco
                        ? FactoryAction.PutTobaccoInBowl
                        : FactoryAction.None;

                case FactoryTarget.RollingTable:
                    if (held.IsEmpty)
                    {
                        if (RollingBlend.IsEmpty)
                        {
                            return FactoryAction.None;
                        }

                        return PaperStock > 0 ? FactoryAction.StartRolling : FactoryAction.TakeBlendFromRollingTable;
                    }

                    return held.Kind == NightItemKind.Blend && RollingBlend.IsEmpty
                        ? FactoryAction.PutBlendOnRollingTable
                        : FactoryAction.None;

                case FactoryTarget.PackHolder:
                    if (held.IsEmpty)
                    {
                        return m_PackHolder.Count > 0 ? FactoryAction.TakePack : FactoryAction.None;
                    }

                    return m_PackHolder.CanAdd(held) ? FactoryAction.PutCigaretteInHolder : FactoryAction.None;

                case FactoryTarget.DropOffBaker:
                case FactoryTarget.DropOffChurch:
                case FactoryTarget.DropOffDocks:
                    return held.Kind == NightItemKind.Pack && DemandLeft(CustomerDefinition.IndexOf(target)) > 0
                        ? FactoryAction.SellPack
                        : FactoryAction.None;

                case FactoryTarget.CherryJar:
                case FactoryTarget.ChiliJar:
                case FactoryTarget.WizardDustJar:
                    // Scooping needs a free hand for the spoon.
                    return held.IsEmpty && m_Bowl.CanScoop(JarAdditive(target)) ? FactoryAction.ScoopAdditive : FactoryAction.None;

                case FactoryTarget.SeedTray:
                    return held.IsEmpty ? FactoryAction.TakeSeed : FactoryAction.None;

                case FactoryTarget.PlantBox1:
                case FactoryTarget.PlantBox2:
                case FactoryTarget.PlantBox3:
                case FactoryTarget.PlantBox4:
                    var box = m_Boxes[PlantBoxIndex(target)];
                    if (box.CanHarvest)
                    {
                        return held.IsEmpty ? FactoryAction.HarvestPlant : FactoryAction.None;
                    }

                    if (box.CanPlant)
                    {
                        return held.Kind == NightItemKind.Seed ? FactoryAction.PlantSeed : FactoryAction.None;
                    }

                    // Watering needs no free hand: the can is by the box.
                    return box.CanWater ? FactoryAction.WaterPlant : FactoryAction.None;

                case FactoryTarget.DryingRack:
                    if (held.Kind == NightItemKind.FreshLeaves)
                    {
                        return Rack.HasFreeHook ? FactoryAction.HangLeaves : FactoryAction.None;
                    }

                    return held.IsEmpty && Rack.HasFinished ? FactoryAction.TakeDried : FactoryAction.None;

                case FactoryTarget.RollingMachine:
                    // The machine rolls from the blend on the rolling table; the cigarette lands in the pack holder or your hands.
                    return IsStationAvailable(target) && held.IsEmpty && !RollingBlend.IsEmpty && PaperStock > 0
                        ? FactoryAction.MachineRoll
                        : FactoryAction.None;

                case FactoryTarget.SecretRoom:
                    if (!IsStationAvailable(target))
                    {
                        return FactoryAction.None;
                    }

                    if (held.Kind == NightItemKind.Pack)
                    {
                        return Secret.IsFull ? FactoryAction.None : FactoryAction.StashPack;
                    }

                    return held.IsEmpty && Secret.Count > 0 ? FactoryAction.TakeStashedPack : FactoryAction.None;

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
                    if (dropped.Kind == NightItemKind.Seed)
                    {
                        // The seed tray never runs out, so a dropped seed simply goes back.
                    }
                    else if (GoesToShelf(dropped))
                    {
                        TobaccoStock++;
                    }
                    else
                    {
                        m_Workbench.Add(dropped);
                    }

                    SetHeld(player, NightItem.Empty);
                    break;

                case FactoryAction.PutTobaccoInBowl:
                    m_Bowl.PutTobacco(GetHeld(player));
                    SetHeld(player, NightItem.Empty);
                    break;

                case FactoryAction.ScoopAdditive:
                    m_Bowl.Scoop(JarAdditive(target));
                    break;

                case FactoryAction.TakeBlend:
                    RecipeAdditive = m_Bowl.Additive;
                    RecipeScoops = m_Bowl.Scoops;
                    SetHeld(player, m_Bowl.TakeBlend());
                    break;

                case FactoryAction.TakeSeed:
                    SetHeld(player, new NightItem(NightItemKind.Seed));
                    break;

                case FactoryAction.PlantSeed:
                    m_Boxes[PlantBoxIndex(target)].Plant();
                    SetHeld(player, NightItem.Empty);
                    break;

                case FactoryAction.WaterPlant:
                    m_Boxes[PlantBoxIndex(target)].TryWater();
                    break;

                case FactoryAction.HarvestPlant:
                    SetHeld(player, m_Boxes[PlantBoxIndex(target)].Harvest());
                    break;

                case FactoryAction.HangLeaves:
                    var leaves = GetHeld(player);
                    Rack.TryHang(leaves.Quality);
                    SetHeld(player, leaves.WithCount(leaves.Count - 1));
                    break;

                case FactoryAction.TakeDried:
                    SetHeld(player, Rack.TakeFinished());
                    break;

                case FactoryAction.MachineRoll:
                    if (m_MachineCooldown > 0f)
                    {
                        return FactoryAction.None;
                    }

                    m_MachineCooldown = ExpansionTuning.MachineCooldownSeconds;
                    RollByMachine(player);
                    break;

                case FactoryAction.StashPack:
                    Secret.TryAdd(GetHeld(player));
                    SetHeld(player, NightItem.Empty);
                    break;

                case FactoryAction.TakeStashedPack:
                    SetHeld(player, Secret.TakeLast());
                    break;

                case FactoryAction.CallCrew:
                    var called = CrewFor(m_Crew, target);
                    called.Post = FactoryTarget.None;
                    called.Following = player;
                    called.Progress = 0f;
                    break;

                case FactoryAction.DismissCrew:
                    CrewFor(m_Crew, target).Following = CrewMemberState.NoPlayer;
                    break;

                case FactoryAction.WakeCrew:
                    var sleeper = CrewFor(m_Crew, target);
                    sleeper.IsAsleep = false;
                    sleeper.FatigueLevel = Math.Min(sleeper.FatigueLevel, CrewFatigue.AfterWakeUp);
                    break;

                case FactoryAction.AssignCrew:
                    var follower = CrewFollowing(player);
                    follower.Following = CrewMemberState.NoPlayer;
                    follower.Post = target;
                    follower.Progress = 0f;
                    break;

                case FactoryAction.PutBlendOnRollingTable:
                    RollingBlend = GetHeld(player);
                    SetHeld(player, NightItem.Empty);
                    break;

                case FactoryAction.TakeBlendFromRollingTable:
                    SetHeld(player, RollingBlend);
                    RollingBlend = NightItem.Empty;
                    break;

                case FactoryAction.StartRolling:
                    // The minigame runs on the player's machine; the host only notes the start and acts on SubmitRoll.
                    m_RollStarts[player] = m_Clock;
                    return action;

                case FactoryAction.PutCigaretteInHolder:
                    m_PackHolder.Add(GetHeld(player));
                    SetHeld(player, NightItem.Empty);
                    break;

                case FactoryAction.TakePack:
                    SetHeld(player, m_PackHolder.TakePack());
                    break;

                case FactoryAction.SellPack:
                    var index = CustomerDefinition.IndexOf(target);
                    var price = SalePricing.Price(CustomerDefinition.All[index], GetHeld(player));
                    m_DemandLeft[index]--;
                    SetHeld(player, NightItem.Empty);
                    PacksSoldTonight++;
                    EarnedTonight += price;
                    Changed?.Invoke();
                    Sold?.Invoke(player, price);
                    return action;

                default:
                    return FactoryAction.None;
            }

            Changed?.Invoke();
            return action;
        }

        /// <summary>A new night: every customer wants their full demand again and tonight's tally starts over. Server only.</summary>
        public void StartNewNight()
        {
            ResetDemand();
            PacksSoldTonight = 0;
            EarnedTonight = 0;
            Changed?.Invoke();
        }

        /// <summary>Loads the market part of a state received from the server. Call before <see cref="LoadState"/>.</summary>
        public void LoadMarket(IReadOnlyList<int> demandLeft, int packsSold, int earned)
        {
            for (var i = 0; i < m_DemandLeft.Length; i++)
            {
                m_DemandLeft[i] = i < demandLeft.Count ? Math.Max(0, demandLeft[i]) : 0;
            }

            PacksSoldTonight = Math.Max(0, packsSold);
            EarnedTonight = Math.Max(0, earned);
        }

        void ResetDemand()
        {
            for (var i = 0; i < m_DemandLeft.Length; i++)
            {
                m_DemandLeft[i] = CustomerDefinition.All[i].DemandPerNight;
            }
        }

        /// <summary>Tells the factory whether it is night. Raises <see cref="Changed"/> only when it changes.</summary>
        public void SetNight(bool isNight)
        {
            if (IsNight != isNight)
            {
                IsNight = isNight;
                Changed?.Invoke();
            }
        }

        /// <summary>Sets the developer switch. Server only; clients get it with the state.</summary>
        public void SetForcedOpen(bool forcedOpen)
        {
            if (ForcedOpen != forcedOpen)
            {
                ForcedOpen = forcedOpen;
                Changed?.Invoke();
            }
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
        /// The result of a player's rolling minigame. Uses one paper and, unless the paper tore, one portion of the
        /// blend on the table. A finished cigarette goes into the pack holder if it fits, otherwise into the
        /// player's hands. Server only; the inputs come from the client and are clamped.
        /// </summary>
        public RollOutcome SubmitRoll(ulong player, float amount, float tempo, RollFailure failure)
        {
            if (failure == RollFailure.Cancelled)
            {
                m_RollStarts.Remove(player);
                return RollOutcome.Cancelled;
            }

            if (RequireRollStart)
            {
                // One submit per started roll; a quick tear is fine, a finished cigarette takes real time.
                if (!m_RollStarts.TryGetValue(player, out var started)
                    || (failure == RollFailure.None && m_Clock - started < MinRollSeconds))
                {
                    return RollOutcome.Rejected;
                }

                m_RollStarts.Remove(player);
            }

            if (!IsOpen || RollingBlend.IsEmpty || PaperStock <= 0 || !GetHeld(player).IsEmpty)
            {
                return RollOutcome.Rejected;
            }

            PaperStock--;
            if (failure == RollFailure.Torn)
            {
                Changed?.Invoke();
                return RollOutcome.Torn;
            }

            var blend = RollingBlend;
            RollingBlend = blend.WithCount(blend.Count - 1);

            RollOutcome outcome;
            if (failure == RollFailure.Overfilled || amount >= RollQuality.OverfilledFrom)
            {
                outcome = RollOutcome.Overfilled;
            }
            else
            {
                CigarettesRolled++;
                var quality = RollQuality.Compute(blend.Quality, amount, tempo);
                if (RollQuality.FallsApart(quality))
                {
                    CigarettesFellApart++;
                    outcome = RollOutcome.FellApart;
                }
                else
                {
                    var cigarette = new NightItem(NightItemKind.Cigarette, blend.Additive, quality);
                    if (m_PackHolder.CanAdd(cigarette))
                    {
                        m_PackHolder.Add(cigarette);
                    }
                    else
                    {
                        SetHeld(player, cigarette);
                    }

                    outcome = RollQuality.IsTopQuality(quality) ? RollOutcome.TopQuality : RollOutcome.Normal;
                }
            }

            Changed?.Invoke();
            return outcome;
        }

        /// <summary>Loads the rolling table part of a state received from the server. Call before <see cref="LoadState"/>.</summary>
        public void LoadRolling(NightItem blend, int packCount, Additive packAdditive, int packQualitySum, int rolled,
            int fellApart)
        {
            RollingBlend = blend.Kind == NightItemKind.Blend ? blend : NightItem.Empty;
            m_PackHolder.Load(packCount, packAdditive, packQualitySum);
            CigarettesRolled = Math.Max(0, rolled);
            CigarettesFellApart = Math.Max(0, fellApart);
        }

        /// <summary>
        /// Lets the crew at their posts work for <paramref name="deltaTime"/> seconds (#33). At the bowl they blend a
        /// bundle from the shelf by the last recipe and put the blend on the rolling table, or on the workbench if the
        /// table is taken. At the rolling table they roll the blend there into the pack holder and move a full pack to
        /// the workbench. They wait when they lack input or room. Raises <see cref="Changed"/> only when a job finishes.
        /// Server only.
        /// </summary>
        public void Tick(float deltaTime, Random random)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            m_Clock += deltaTime;
            m_MachineCooldown = Math.Max(0f, m_MachineCooldown - deltaTime);
            var changed = false;
            foreach (var crew in m_Crew)
            {
                changed |= UpdateFatigue(crew, deltaTime);
                if (crew.Post == FactoryTarget.None || crew.IsAsleep || !IsOpen || !CanWork(crew)
                    || !Wages.WillWork(crew.Definition.Id))
                {
                    continue;
                }

                crew.Progress += deltaTime * CrewFatigue.Speed(crew.FatigueLevel) * Wages.Speed(crew.Definition.Id);
                if (crew.Progress < JobSecondsAt(crew))
                {
                    continue;
                }

                crew.Progress = 0f;
                if (crew.Post == FactoryTarget.BlendBowl)
                {
                    BlendByCrew();
                }
                else
                {
                    RollByCrew(crew, random, crew.Post == FactoryTarget.RollingMachine);
                }

                changed = true;
            }

            // Plants grow and leaves dry while the factory is open (decision GD-4); the crew doesn't tend them (GD-5).
            if (IsOpen)
            {
                foreach (var box in m_Boxes)
                {
                    changed |= box.Tick(deltaTime);
                }

                changed |= Rack.Tick(deltaTime);
            }

            if (changed)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Night shifts tire the crew (#34): standing at a post at night tires, the bunk and the day rest. Followers and
        /// crew asleep at their post neither tire nor rest at night. Returns true when the whole number or sleep changed, so clients only hear about it
        /// every few seconds.
        /// </summary>
        bool UpdateFatigue(CrewMemberState crew, float deltaTime)
        {
            if ((crew.IsFollowing || crew.IsAsleep) && IsNight)
            {
                return false;
            }

            var before = crew.Fatigue;
            var wasAsleep = crew.IsAsleep;
            var working = IsNight && crew.Post != FactoryTarget.None;
            crew.FatigueLevel = CrewFatigue.Step(crew.FatigueLevel,
                working ? deltaTime * Wages.FatigueFactor(crew.Definition.Id) : deltaTime, working);
            if (working && CrewFatigue.IsExhausted(crew.FatigueLevel))
            {
                crew.IsAsleep = true;
            }
            else if (!IsNight)
            {
                // Everyone wakes up in the morning.
                crew.IsAsleep = false;
            }

            return crew.Fatigue != before || crew.IsAsleep != wasAsleep;
        }

        /// <summary>
        /// Coffee from the phone shop (#83): takes <see cref="CrewFatigue.Coffee"/> off at once and wakes them. Server
        /// only.
        /// </summary>
        public void GiveCoffee(CrewId id)
        {
            var crew = m_Crew[(int)id];
            crew.FatigueLevel = Math.Max(0f, crew.FatigueLevel - CrewFatigue.Coffee);
            crew.IsAsleep = false;
            Changed?.Invoke();
        }

        /// <summary>
        /// The loud whistle ability (#72): wakes every sleeping crew member, like a player would, without a post visit.
        /// Server only. Returns how many woke up.
        /// </summary>
        public int WakeAllCrew()
        {
            var woken = 0;
            foreach (var crew in m_Crew)
            {
                if (crew.IsAsleep)
                {
                    crew.IsAsleep = false;
                    crew.FatigueLevel = Math.Min(crew.FatigueLevel, CrewFatigue.AfterWakeUp);
                    woken++;
                }
            }

            if (woken > 0)
            {
                Changed?.Invoke();
            }

            return woken;
        }

        /// <summary>Why the crew member at a post is idle, in Danish, or an empty string while they work.</summary>
        public string CrewWaitReason(CrewMemberState crew)
        {
            if (crew.IsAsleep)
            {
                return "sover ved stationen: væk med E";
            }

            if (crew.Post != FactoryTarget.None && !Wages.WillWork(crew.Definition.Id))
            {
                return "strejker: ingen løn";
            }

            if (crew.Post == FactoryTarget.None || CanWork(crew))
            {
                return string.Empty;
            }

            if (!IsOpen)
            {
                return "venter på natten";
            }

            if (crew.Post == FactoryTarget.BlendBowl)
            {
                if (TobaccoStock <= 0)
                {
                    return "mangler tobak på hylden";
                }

                return m_Bowl.HasTobacco ? "venter på at skålen bliver fri" : "har ikke plads til blandingen";
            }

            if (RollingBlend.IsEmpty)
            {
                return "mangler en blanding på rullebordet";
            }

            if (PaperStock <= 0)
            {
                return "mangler rullepapir";
            }

            return m_PackHolder.IsFull ? "pakkeholderen er fuld" : "arbejdsbordet er fuldt";
        }

        bool CanWork(CrewMemberState crew)
        {
            switch (crew.Post)
            {
                case FactoryTarget.BlendBowl:
                    // The bowl is shared with players: crew only starts when it is empty and the blend has somewhere to go.
                    return TobaccoStock > 0 && !m_Bowl.HasTobacco
                        && (RollingBlend.IsEmpty || m_Workbench.Count < WorkbenchCapacity);

                case FactoryTarget.RollingTable:
                case FactoryTarget.RollingMachine:
                    if (!IsStationAvailable(crew.Post) || RollingBlend.IsEmpty || PaperStock <= 0)
                    {
                        return false;
                    }

                    var cigarette = new NightItem(NightItemKind.Cigarette, RollingBlend.Additive, 0);
                    return m_PackHolder.CanAdd(cigarette)
                        || ((m_PackHolder.IsFull || m_PackHolder.HoldsOtherBlend(cigarette.Additive))
                            && m_Workbench.Count < WorkbenchCapacity);

                default:
                    return false;
            }
        }

        void BlendByCrew()
        {
            TobaccoStock--;
            var tobacco = new NightItem(NightItemKind.DriedTobacco, Additive.None, StartingTobaccoQuality);
            var blend = BlendCalculator.Mix(tobacco, RecipeAdditive, RecipeScoops);
            if (RollingBlend.IsEmpty)
            {
                RollingBlend = blend;
            }
            else
            {
                m_Workbench.Add(blend);
            }
        }

        /// <summary>False for the stations that only exist after a purchase (#38) until the crew has bought them.</summary>
        bool IsStationAvailable(FactoryTarget target)
        {
            switch (target)
            {
                case FactoryTarget.RollingMachine:
                    return Expansions.Has(Expansion.RollingMachine);
                case FactoryTarget.SecretRoom:
                    return Expansions.Has(Expansion.SecretRoom);
                default:
                    return true;
            }
        }

        float JobSecondsAt(CrewMemberState crew) =>
            crew.Post == FactoryTarget.RollingMachine
                ? crew.Definition.JobSeconds * ExpansionTuning.MachineCrewJobFactor
                : crew.Definition.JobSeconds;

        /// <summary>A player pressed the rolling machine: one steady cigarette, no minigame, no tearing (#38).</summary>
        void RollByMachine(ulong player)
        {
            var blend = RollingBlend;
            PaperStock--;
            RollingBlend = blend.WithCount(blend.Count - 1);
            CigarettesRolled++;

            var cigarette = new NightItem(NightItemKind.Cigarette, blend.Additive, RollQuality.MachineQuality(blend.Quality));
            if (m_PackHolder.CanAdd(cigarette))
            {
                m_PackHolder.Add(cigarette);
            }
            else
            {
                SetHeld(player, cigarette);
            }
        }

        void RollByCrew(CrewMemberState crew, Random random, bool machine)
        {
            if (m_PackHolder.IsFull || m_PackHolder.HoldsOtherBlend(RollingBlend.Additive))
            {
                // Packing is part of the job: a full pack, or a partial pack of another blend, goes on the workbench.
                m_Workbench.Add(m_PackHolder.TakePack());
            }

            var blend = RollingBlend;
            PaperStock--;
            RollingBlend = blend.WithCount(blend.Count - 1);
            CigarettesRolled++;

            // The machine's steady quality does not depend on the crew member's hands (#38), so even the mouse rolls well.
            var quality = machine ? RollQuality.MachineQuality(blend.Quality) : crew.Definition.RollCigarette(blend.Quality, random);
            if (!machine && CrewFatigue.IsTired(crew.FatigueLevel))
            {
                quality = Math.Max(0, quality - CrewFatigue.TiredQualityPenalty);
            }

            quality = Math.Max(0, quality - Wages.QualityPenalty(crew.Definition.Id));
            if (RollQuality.FallsApart(quality))
            {
                CigarettesFellApart++;
                return;
            }

            m_PackHolder.Add(new NightItem(NightItemKind.Cigarette, blend.Additive, quality));
        }

        /// <summary>Loads the wages part of a state received from the server (#36).</summary>
        public void LoadWages(IReadOnlyList<int> missedDays, int paidMask) => Wages.Load(missedDays, paidMask);

        /// <summary>Loads the crew part of a state received from the server. Call before <see cref="LoadState"/>.</summary>
        public void LoadCrew(IReadOnlyList<FactoryTarget> posts, IReadOnlyList<ulong> following, Additive recipeAdditive,
            int recipeScoops, IReadOnlyList<int> fatigue = null, IReadOnlyList<bool> asleep = null, int? rosterMask = null)
        {
            if (rosterMask.HasValue)
            {
                Roster.Load(rosterMask.Value);
            }

            for (var i = 0; i < m_Crew.Length; i++)
            {
                m_Crew[i].FatigueLevel = fatigue != null && i < fatigue.Count ? Math.Max(0, Math.Min(100, fatigue[i])) : 0;
                m_Crew[i].IsAsleep = asleep != null && i < asleep.Count && asleep[i];
                m_Crew[i].Post = i < posts.Count && CrewDefinition.IsPost(posts[i]) ? posts[i] : FactoryTarget.None;
                m_Crew[i].Following = i < following.Count ? following[i] : CrewMemberState.NoPlayer;
            }

            RecipeScoops = Math.Max(0, Math.Min(BlendCalculator.MaxScoops, recipeScoops));
            RecipeAdditive = RecipeScoops > 0 ? recipeAdditive : Additive.None;
        }

        /// <summary>
        /// A player left. What they carried is put on the workbench so the night doesn't lose it, unless the bench is
        /// full (spec, section 10: their goods stay behind).
        /// </summary>
        public void RemovePlayer(ulong player)
        {
            m_RollStarts.Remove(player);
            var changed = false;
            var follower = CrewFollowing(player);
            if (follower != null)
            {
                follower.Following = CrewMemberState.NoPlayer;
                changed = true;
            }

            if (m_Hands.TryGetValue(player, out var item))
            {
                // Same rules as Drop (QA #4): starter tobacco back on the shelf, a seed back in the tray, everything
                // else on the workbench, even past its capacity, so nothing a leaving player carried is lost.
                m_Hands.Remove(player);
                if (GoesToShelf(item))
                {
                    TobaccoStock++;
                }
                else if (item.Kind != NightItemKind.Seed)
                {
                    m_Workbench.Add(item);
                }

                changed = true;
            }

            if (changed)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>Replaces everything with a state received from the server. Clients only.</summary>
        public void LoadState(bool forcedOpen, int tobacco, int papers, IEnumerable<NightItem> workbench,
            IEnumerable<KeyValuePair<ulong, NightItem>> hands, NightItem bowlTobacco = default,
            Additive bowlAdditive = Additive.None, int bowlScoops = 0, bool isNight = true)
        {
            m_Bowl.Load(bowlTobacco, bowlAdditive, bowlScoops);
            ForcedOpen = forcedOpen;
            IsNight = isNight;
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
                case FactoryTarget.BlendBowl:
                    return "Blandeskålen";
                case FactoryTarget.CherryJar:
                    return "Krukke med kirsebær";
                case FactoryTarget.ChiliJar:
                    return "Krukke med chili";
                case FactoryTarget.WizardDustJar:
                    return "Krukke med troldmandsstøv";
                case FactoryTarget.DropOffBaker:
                case FactoryTarget.DropOffChurch:
                case FactoryTarget.DropOffDocks:
                    return CustomerDefinition.All[CustomerDefinition.IndexOf(target)].Name;
                case FactoryTarget.RollingTable:
                    return "Rullebordet";
                case FactoryTarget.PackHolder:
                    return "Pakkeholderen";
                case FactoryTarget.SeedTray:
                    return "Frøbakken";
                case FactoryTarget.PlantBox1:
                case FactoryTarget.PlantBox2:
                case FactoryTarget.PlantBox3:
                case FactoryTarget.PlantBox4:
                    return $"Plantekasse {PlantBoxIndex(target) + 1}";
                case FactoryTarget.DryingRack:
                    return "Tørrestativet";
                case FactoryTarget.RollingMachine:
                    return "Rullemaskinen";
                case FactoryTarget.SecretRoom:
                    return "Det hemmelige rum";
                case FactoryTarget.CrewStefan:
                case FactoryTarget.CrewMouse:
                case FactoryTarget.CrewBlindMan:
                    return CrewDefinition.ForTarget(target).Name;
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
                case FactoryAction.TakeSeed:
                    return "Tag et tobaksfrø";
                case FactoryAction.PlantSeed:
                    return "Sæt frøet i kassen";
                case FactoryAction.WaterPlant:
                    return m_Boxes[PlantBoxIndex(target)].Percent <= GrowTuning.WaterWindowSeconds / GrowTuning.GrowSeconds * 100f
                        ? "Vand planten (nu er det i tide)"
                        : "Vand planten (lidt sent)";
                case FactoryAction.HarvestPlant:
                    return $"Høst bladene ({GrowTuning.BundlesPerHarvest} bundter)";
                case FactoryAction.HangLeaves:
                    return $"Hæng et bundt blade op ({Rack.FreeHookCount} kroge fri)";
                case FactoryAction.MachineRoll:
                    return $"Tryk på rullemaskinen ({RollingBlend.Count} portioner, {PaperStock} papir)";
                case FactoryAction.StashPack:
                    return $"Skjul pakken i det hemmelige rum ({Secret.Count}/{ExpansionTuning.SecretRoomPacks})";
                case FactoryAction.TakeStashedPack:
                    return $"Tag den sidste skjulte pakke ({Secret.Count} skjult)";
                case FactoryAction.TakeDried:
                    var finished = Rack.FinishedHook();
                    return Rack.StateOf(finished) == HookState.Crisp
                        ? "Tag den tørre tobak (den er blevet sprød: lavere kvalitet)"
                        : "Tag den tørre tobak";
                case FactoryAction.PutOnWorkbench:
                    return $"Læg {GetHeld(player).DisplayName.ToLowerInvariant()} på bordet";
                case FactoryAction.TakeFromWorkbench:
                    return $"Tag {m_Workbench[m_Workbench.Count - 1].DisplayName.ToLowerInvariant()}";
                case FactoryAction.Drop:
                    return GoesToShelf(GetHeld(player))
                        ? "Smid tobakken (tilbage på hylden)"
                        : $"Smid {GetHeld(player).DisplayName.ToLowerInvariant()} (på bordet)";
                case FactoryAction.PutTobaccoInBowl:
                    return "Læg tobakken i skålen";
                case FactoryAction.ScoopAdditive:
                    return $"Kom en skefuld {NightItem.AdditiveName(JarAdditive(target))} i ({m_Bowl.Scoops} i skålen)";
                case FactoryAction.PutBlendOnRollingTable:
                    return "Læg blandingen på rullebordet";
                case FactoryAction.TakeBlendFromRollingTable:
                    return "Tag blandingen (der er ikke mere rullepapir)";
                case FactoryAction.StartRolling:
                    return $"Rul en cigaret ({RollingBlend.Count} portioner, {PaperStock} papir)";
                case FactoryAction.PutCigaretteInHolder:
                    return $"Sæt cigaretten i ({m_PackHolder.Count}/{PackHolder.CigarettesPerPack})";
                case FactoryAction.TakePack:
                    return m_PackHolder.IsFull
                        ? "Tag pakken"
                        : $"Tag den halve pakke ({m_PackHolder.Count}/{PackHolder.CigarettesPerPack}, sælges for mindre)";
                case FactoryAction.SellPack:
                    var customer = CustomerDefinition.All[CustomerDefinition.IndexOf(target)];
                    var pack = GetHeld(player);
                    var line = SalePricing.IsRightBlend(customer, pack) ? customer.HappyLine : customer.SourLine;
                    return $"Sælg pakken for {SalePricing.Price(customer, pack)} lei. \"{line}\"";
                case FactoryAction.CallCrew:
                    var called = CrewFor(m_Crew, target);
                    if (called.Post == FactoryTarget.None)
                    {
                        return $"Sig \"Kom med\" til {called.Definition.Name} ({CrewFatigue.Mood(called.FatigueLevel, false)})";
                    }

                    var wait = CrewWaitReason(called);
                    var status = wait.Length > 0 ? wait : $"arbejder, {CrewFatigue.Mood(called.FatigueLevel, false)}";
                    return $"Tag {called.Definition.Name} af {TargetName(called.Post).ToLowerInvariant()} ({status})";
                case FactoryAction.WakeCrew:
                    return $"Væk {CrewFor(m_Crew, target).Definition.Name} (sover og snorker)";
                case FactoryAction.DismissCrew:
                    return $"Send {CrewFor(m_Crew, target).Definition.Name} hen til køjerne";
                case FactoryAction.AssignCrew:
                    var follower = CrewFollowing(player).Definition.Name;
                    return target == FactoryTarget.BlendBowl
                        ? $"Sæt {follower} til at blande ({RecipeText()})"
                        : $"Sæt {follower} til at rulle og pakke";
                case FactoryAction.TakeBlend:
                    return $"Tag blandingen ({BlendCalculator.SmokeHint(m_Bowl.Additive, m_Bowl.Scoops).ToLowerInvariant()})";
                default:
                    return ExplainNoAction(player, target);
            }
        }

        /// <summary>Danish text for the crew's blending recipe, for example "3 skefulde kirsebær".</summary>
        public string RecipeText() =>
            RecipeScoops == 0 ? "ren tobak" : $"{RecipeScoops} skefulde {NightItem.AdditiveName(RecipeAdditive)}";

        /// <summary>Danish hint about what to do with <paramref name="item"/> next, or an empty string.</summary>
        public static string NextStepHint(NightItem item)
        {
            switch (item.Kind)
            {
                case NightItemKind.DriedTobacco:
                    return "Læg tobakken i blandeskålen ved sydvæggen, og kom tilsætning i fra en krukke.";
                case NightItemKind.Seed:
                    return "Sæt frøet i en tom plantekasse og vand planten.";
                case NightItemKind.FreshLeaves:
                    return "Hæng et bundt ad gangen op på tørrestativet.";
                case NightItemKind.Blend:
                    return "Læg blandingen på rullebordet og rul cigaretter af den.";
                case NightItemKind.Cigarette:
                    return "Sæt cigaretten i pakkeholderen. 10 af samme blanding giver en pakke.";
                case NightItemKind.Pack:
                    return "Sælg pakken til en kunde ved et drop-off point (bageriet, kirken, broen).";
                case NightItemKind.None:
                    return string.Empty;
                default:
                    return "Smid med G, eller læg det på arbejdsbordet.";
            }
        }

        /// <summary>Danish reason why nothing happens on <paramref name="target"/>, or an empty string.</summary>
        public string ExplainNoAction(ulong player, FactoryTarget target)
        {
            if (!IsOpen && target != FactoryTarget.Hands)
            {
                return "Fabrikken åbner, når det bliver nat";
            }

            var held = GetHeld(player);
            switch (target)
            {
                case FactoryTarget.TobaccoShelf:
                    if (held.IsEmpty)
                    {
                        return "Hylden er tom";
                    }

                    return held.Kind == NightItemKind.DriedTobacco
                        ? "Hjemmedyrket tobak hører ikke på hylden: brug blandeskålen"
                        : "Du har allerede noget i hænderne";
                case FactoryTarget.SeedTray:
                    return "Du har allerede noget i hænderne";
                case FactoryTarget.PlantBox1:
                case FactoryTarget.PlantBox2:
                case FactoryTarget.PlantBox3:
                case FactoryTarget.PlantBox4:
                    var plant = m_Boxes[PlantBoxIndex(target)];
                    if (plant.CanPlant)
                    {
                        return "Tom kasse: kom et frø i (tag et fra frøbakken)";
                    }

                    return plant.CanHarvest ? "Du skal have hænderne fri til at høste" : $"Planten gror ({plant.Percent} %)";
                case FactoryTarget.DryingRack:
                    if (held.Kind == NightItemKind.FreshLeaves)
                    {
                        return "Alle krogene er optaget";
                    }

                    return Rack.FreeHookCount == Rack.HookCount
                        ? "Hæng friske blade op her"
                        : "Bladene tørrer endnu (brun betyder færdig)";
                case FactoryTarget.RollingMachine:
                    if (held.IsEmpty)
                    {
                        return RollingBlend.IsEmpty ? "Læg en blanding på rullebordet først" : "Der er ikke mere rullepapir";
                    }

                    return "Du skal have hænderne fri til maskinen";
                case FactoryTarget.SecretRoom:
                    if (held.Kind == NightItemKind.Pack)
                    {
                        return "Det hemmelige rum er fyldt";
                    }

                    return held.IsEmpty
                        ? "Tomt. Politibjørnen finder aldrig det, du gemmer her: kun pakker"
                        : "Her kan man kun gemme pakker";
                case FactoryTarget.Workbench:
                    return held.IsEmpty ? "Bordet er tomt" : "Bordet er fyldt";
                case FactoryTarget.Hands:
                    return held.IsEmpty ? string.Empty : "Bordet er fyldt, så du kan ikke smide det";
                case FactoryTarget.BlendBowl:
                    if (held.IsEmpty)
                    {
                        return "Skålen er tom: læg tørret tobak i";
                    }

                    return m_Bowl.HasTobacco ? "Der er allerede tobak i skålen" : "Kun tørret tobak kan blandes";
                case FactoryTarget.RollingTable:
                    if (held.IsEmpty)
                    {
                        return "Læg en blanding på bordet";
                    }

                    return RollingBlend.IsEmpty ? "Kun en blanding kan rulles" : "Du skal have hænderne fri for at rulle";
                case FactoryTarget.PackHolder:
                    if (held.IsEmpty || held.Kind != NightItemKind.Cigarette)
                    {
                        return $"{m_PackHolder.Count}/{PackHolder.CigarettesPerPack} cigaretter";
                    }

                    return m_PackHolder.IsFull
                        ? "Pakken er fuld: tag den først"
                        : $"Der er {NightItem.AdditiveName(m_PackHolder.Additive)} i pakken: én blanding pr. pakke. Tag den halve pakke først";
                case FactoryTarget.DropOffBaker:
                case FactoryTarget.DropOffChurch:
                case FactoryTarget.DropOffDocks:
                    var buyer = CustomerDefinition.All[CustomerDefinition.IndexOf(target)];
                    if (DemandLeft(CustomerDefinition.IndexOf(target)) <= 0)
                    {
                        return "\"Jeg har nok for i nat.\"";
                    }

                    return $"Vil have: {buyer.Wish}. Kom med en pakke i hænderne.";
                case FactoryTarget.CrewStefan:
                case FactoryTarget.CrewMouse:
                case FactoryTarget.CrewBlindMan:
                    var crew = CrewFor(m_Crew, target);
                    if (crew.IsFollowing)
                    {
                        return $"{crew.Definition.Name} følger en anden";
                    }

                    var mine = CrewFollowing(player);
                    return mine != null ? $"Du har allerede {mine.Definition.Name} med" : string.Empty;
                case FactoryTarget.CherryJar:
                case FactoryTarget.ChiliJar:
                case FactoryTarget.WizardDustJar:
                    if (!held.IsEmpty)
                    {
                        return "Du skal have en hånd fri til skeen";
                    }

                    if (!m_Bowl.HasTobacco)
                    {
                        return "Læg tobak i skålen først";
                    }

                    return m_Bowl.Scoops >= BlendCalculator.MaxScoops
                        ? "Skålen er fuld"
                        : $"Der er allerede {NightItem.AdditiveName(m_Bowl.Additive)} i: én tilsætning pr. blanding";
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
