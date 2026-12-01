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
    public sealed partial class BackRoomFactory
    {
        /// <summary>Stefan's starting stock of dried tobacco on the first night [guess, tune after playtest].</summary>
        public const int StartingTobacco = 6;

        /// <summary>Stefan's starting stack of rolling papers on the first night (spec, section 3).</summary>
        public const int StartingPapers = 20;

        /// <summary>Quality of the starting tobacco [guess].</summary>
        public const int StartingTobaccoQuality = 60;

        public const int WorkbenchCapacity = 8;

        readonly Dictionary<ulong, PlayerBag> m_Bags = new Dictionary<ulong, PlayerBag>();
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

        /// <summary>The cigar bench (#46). Only usable once <see cref="Expansion.CigarBench"/> is bought.</summary>
        public CigarBench Cigars { get; } = new CigarBench();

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

        /// <summary>Loads the cigar bench part of a state received from the server (#46). Clients only.</summary>
        public void LoadCigarBench(CigarBenchState state, int leafQuality, int turns, int pressPercent) =>
            Cigars.Load(state, leafQuality, turns, pressPercent);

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

        /// <summary>The hidden talents of the weak artists (#61, CA-7). Server decides, clients mirror the mask.</summary>
        public CrewTalents Talents { get; } = new CrewTalents();

        /// <summary>
        /// True while the tiger guards the circus (#63, CA-3): hired and not on strike. The police bear then sees less far
        /// (<see cref="ArtistTuning.TigerGuardSightRange"/>).
        /// </summary>
        public bool TigerOnGuard => Roster.IsHired(CrewId.Tiger) && Wages.WillWork(CrewId.Tiger);

        /// <summary>Raised on the server when a hidden talent unlocks (#61), so the game can tell the players.</summary>
        public event Action<CrewId> TalentUnlocked;

        /// <summary>
        /// Server: a top-quality blend was smoked on stage (#61, CA-7). Unlocks the fat man's talent if he is on the crew.
        /// Returns true when it did.
        /// </summary>
        public bool ReportTopBlendSmokedOnStage()
        {
            if (!Talents.ReportTopBlendSmokedOnStage(Roster))
            {
                return false;
            }

            TalentUnlocked?.Invoke(CrewId.FatMan);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Loads the talents part of a state received from the server (#61).</summary>
        public void LoadTalents(int mask) => Talents.Load(mask);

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
        /// <summary>What each player has in hand (their bag's selected slot), for code that only cares about hands.</summary>
        public IReadOnlyDictionary<ulong, NightItem> Hands
        {
            get
            {
                var hands = new Dictionary<ulong, NightItem>();
                foreach (var pair in m_Bags)
                {
                    if (!pair.Value.Held.IsEmpty)
                    {
                        hands[pair.Key] = pair.Value.Held;
                    }
                }

                return hands;
            }
        }

        /// <summary>Every player's bag (BAG-1). The selected slot is the hands.</summary>
        public IReadOnlyDictionary<ulong, PlayerBag> Bags => m_Bags;

        /// <summary>The bag of <paramref name="player"/>, or null if they never carried anything.</summary>
        public PlayerBag BagOf(ulong player) => m_Bags.TryGetValue(player, out var bag) ? bag : null;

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

        public NightItem GetHeld(ulong player) => m_Bags.TryGetValue(player, out var bag) ? bag.Held : NightItem.Empty;

        /// <summary>Puts hotbar slot <paramref name="slot"/> in the player's hand (BAG-1). Server only.</summary>
        public bool SelectSlot(ulong player, int slot)
        {
            if (!Bag(player).Select(slot))
            {
                return false;
            }

            m_RollStarts.Remove(player);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// What E would do at <paramref name="target"/> if the player first switched to another slot: the hand
        /// first, then the other slots in order (BAG-2). Lets one press pick up into a free slot, or sell the pack
        /// in slot 4 while holding tobacco. Returns the action and sets <paramref name="slot"/> to the slot it
        /// needs (the selected one when no switch is needed). Pure: the selection is put back.
        /// </summary>
        public FactoryAction PlanAnySlot(ulong player, FactoryTarget target, out int slot)
        {
            var bag = Bag(player);
            slot = bag.Selected;
            var action = Plan(player, target);
            if (action != FactoryAction.None || target == FactoryTarget.Hands || target == FactoryTarget.None)
            {
                return action;
            }

            // A free slot first (so E picks up into the bag), then the filled slots in order.
            var original = bag.Selected;
            var empty = bag.FirstEmpty();
            if (empty >= 0 && empty != original && TryPlanWith(bag, player, target, empty, out action))
            {
                slot = empty;
                return action;
            }

            for (var i = 0; i < PlayerBag.SlotCount; i++)
            {
                if (i != original && !bag.Get(i).IsEmpty && TryPlanWith(bag, player, target, i, out action))
                {
                    slot = i;
                    return action;
                }
            }

            return FactoryAction.None;
        }

        /// <summary>The prompt for <see cref="PlanAnySlot"/>: what E does, naming the slot it switches to.</summary>
        public string PromptAnySlot(ulong player, FactoryTarget target)
        {
            var bag = Bag(player);
            var original = bag.Selected;
            if (PlanAnySlot(player, target, out var slot) == FactoryAction.None || slot == original)
            {
                return Prompt(player, target);
            }

            bag.Select(slot);
            var prompt = Prompt(player, target);
            bag.Select(original);
            return prompt;
        }

        bool TryPlanWith(PlayerBag bag, ulong player, FactoryTarget target, int slot, out FactoryAction action)
        {
            var original = bag.Selected;
            bag.Select(slot);
            action = Plan(player, target);
            bag.Select(original);
            return action != FactoryAction.None;
        }

        /// <summary>
        /// The item a station that wants <paramref name="wanted"/> (the truck crate, the show shelf, the cargo bed) would
        /// see after <see cref="PrepareHands"/>: the hand if it holds one, else the first slot that does, else a free
        /// slot when the hand is full. Lets prompts outside the back room match what E will do (BAG-2).
        /// </summary>
        public NightItem HeldFor(ulong player, NightItemKind wanted)
        {
            var bag = BagOf(player);
            return bag != null ? bag.Get(SlotFor(bag, wanted)) : NightItem.Empty;
        }

        /// <summary>Selects the slot <see cref="HeldFor"/> picks, so the one-item rules of that station just work. Server only.</summary>
        public void PrepareHands(ulong player, NightItemKind wanted)
        {
            var bag = BagOf(player);
            if (bag != null)
            {
                var slot = SlotFor(bag, wanted);
                if (slot != bag.Selected)
                {
                    SelectSlot(player, slot);
                }
            }
        }

        /// <summary>True when any slot of the player's bag matches <paramref name="match"/> (for the police: anything illegal).</summary>
        public bool Carries(ulong player, Predicate<NightItem> match)
        {
            var bag = BagOf(player);
            if (bag == null)
            {
                return false;
            }

            foreach (var item in bag.Slots)
            {
                if (!item.IsEmpty && match(item))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Empties every slot that matches <paramref name="match"/> and returns what was taken. Server only.</summary>
        public List<NightItem> TakeWhere(ulong player, Predicate<NightItem> match)
        {
            var taken = new List<NightItem>();
            var bag = BagOf(player);
            if (bag == null)
            {
                return taken;
            }

            for (var i = 0; i < PlayerBag.SlotCount; i++)
            {
                var item = bag.Get(i);
                if (!item.IsEmpty && match(item))
                {
                    taken.Add(item);
                    bag.Set(i, NightItem.Empty);
                }
            }

            if (taken.Count > 0)
            {
                Changed?.Invoke();
            }

            return taken;
        }

        static int SlotFor(PlayerBag bag, NightItemKind wanted)
        {
            if (!bag.Held.IsEmpty && bag.Held.Kind == wanted)
            {
                return bag.Selected;
            }

            var match = bag.IndexOf(wanted);
            if (match >= 0)
            {
                return match;
            }

            if (!bag.Held.IsEmpty)
            {
                var empty = bag.FirstEmpty();
                if (empty >= 0)
                {
                    return empty;
                }
            }

            return bag.Selected;
        }

        PlayerBag Bag(ulong player)
        {
            if (!m_Bags.TryGetValue(player, out var bag))
            {
                bag = new PlayerBag();
                m_Bags[player] = bag;
            }

            return bag;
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

                case FactoryAction.PutLeafOnCigarBench:
                    Cigars.TryPutLeaf(GetHeld(player));
                    SetHeld(player, NightItem.Empty);
                    break;

                case FactoryAction.WrapCigar:
                    if (!Cigars.TryWrap())
                    {
                        // The hands rest between turns, like the machine's cooldown.
                        return FactoryAction.None;
                    }

                    break;

                case FactoryAction.TakeCigar:
                    SetHeld(player, Cigars.TakeCigar());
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
                case FactoryAction.SellCigar:
                    // A cigar takes one of the customer's sales tonight, like a pack (CG-5).
                    var index = CustomerDefinition.IndexOf(target);
                    var price = SalePricing.PriceOf(CustomerDefinition.All[index], GetHeld(player));
                    m_DemandLeft[index]--;
                    SetHeld(player, NightItem.Empty);
                    if (action == FactoryAction.SellPack)
                    {
                        PacksSoldTonight++;
                    }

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

            if (m_Bags.TryGetValue(player, out var bag))
            {
                // Same rules as Drop (QA #4): starter tobacco back on the shelf, a seed back in the tray, everything
                // else on the workbench, even past its capacity, so nothing a leaving player carried is lost.
                m_Bags.Remove(player);
                foreach (var item in bag.TakeAll())
                {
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

            m_Bags.Clear();
            foreach (var pair in hands)
            {
                SetHeld(pair.Key, pair.Value);
            }

            Changed?.Invoke();
        }

        /// <summary>Replaces every bag with the server's (BAG-1). Clients only; call right after <see cref="LoadState"/>.</summary>
        public void LoadBags(IEnumerable<KeyValuePair<ulong, PlayerBag>> bags)
        {
            m_Bags.Clear();
            foreach (var pair in bags)
            {
                Bag(pair.Key).Load(pair.Value.Selected, pair.Value.Slots);
            }

            Changed?.Invoke();
        }

        void SetHeld(ulong player, NightItem item)
        {
            if (item.IsEmpty && !m_Bags.ContainsKey(player))
            {
                return;
            }

            Bag(player).Held = item;
        }
    }
}
