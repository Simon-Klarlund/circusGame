using System;
using System.Collections.Generic;

namespace CircusGame.Night
{
    // The Danish names, prompts and hints the HUD shows. Split out of BackRoomFactory.cs with no change in behaviour.
    public sealed partial class BackRoomFactory
    {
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
                case FactoryTarget.CigarBench:
                    return "Cigar bench";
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
                case FactoryAction.PutLeafOnCigarBench:
                    return $"Lay the leaf on the bench (cigar quality {CigarBench.Quality(GetHeld(player).Quality)})";
                case FactoryAction.WrapCigar:
                    return $"Wrap the leaf (turn {Cigars.Turns + 1} of {CigarTuning.WrapTurns})";
                case FactoryAction.TakeCigar:
                    return $"Take the cigar (quality {Cigars.CigarQuality})";
                case FactoryAction.SellCigar:
                    var smoker = CustomerDefinition.All[CustomerDefinition.IndexOf(target)];
                    return $"Sell the cigar for {SalePricing.CigarPrice(smoker, GetHeld(player))} lei";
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
                case NightItemKind.Cigar:
                    return "Sell the cigar at a drop-off point. Keep it away from the police bear: it only fits in your hands.";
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
                case FactoryTarget.CigarBench:
                    return ExplainCigarBench(held);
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

                    return $"Wants: {buyer.Wish}. Bring a pack or a cigar in your hands.";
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

        /// <summary>Why nothing happens at the cigar bench (#46), in English (CH-1).</summary>
        string ExplainCigarBench(NightItem held)
        {
            switch (Cigars.State)
            {
                case CigarBenchState.Empty:
                    if (held.Kind == NightItemKind.DriedTobacco)
                    {
                        return "Shelf tobacco is cut for blending: a cigar needs a whole home-grown leaf from the drying rack";
                    }

                    return "Lay a home-grown dried leaf here (grow it, dry it on the rack)";
                case CigarBenchState.Wrapping:
                    return "You need both hands free to wrap the leaf";
                case CigarBenchState.Pressing:
                    return $"The cigar is in the press ({Cigars.PressPercent} %)";
                case CigarBenchState.Ready:
                    return "You need a free hand to take the cigar";
                default:
                    return string.Empty;
            }
        }
    }
}
