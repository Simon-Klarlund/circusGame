using System;
using System.Collections.Generic;

namespace CircusGame.Night
{
    // The English names, prompts and hints the HUD shows. Split out of BackRoomFactory.cs with no change in behaviour.
    public sealed partial class BackRoomFactory
    {
        /// <summary>English name of a target, shown when a player looks at it.</summary>
        public static string TargetName(FactoryTarget target)
        {
            switch (target)
            {
                case FactoryTarget.TobaccoShelf:
                    return "Tobacco shelf";
                case FactoryTarget.Workbench:
                    return "Workbench";
                case FactoryTarget.Hands:
                    return "Hands";
                case FactoryTarget.BlendBowl:
                    return "Blending bowl";
                case FactoryTarget.CherryJar:
                    return "Jar of cherry";
                case FactoryTarget.ChiliJar:
                    return "Jar of chili";
                case FactoryTarget.WizardDustJar:
                    return "Jar of wizard dust";
                case FactoryTarget.DropOffBaker:
                case FactoryTarget.DropOffChurch:
                case FactoryTarget.DropOffDocks:
                    return CustomerDefinition.All[CustomerDefinition.IndexOf(target)].Name;
                case FactoryTarget.RollingTable:
                    return "Rolling table";
                case FactoryTarget.PackHolder:
                    return "Pack holder";
                case FactoryTarget.SeedTray:
                    return "Seed tray";
                case FactoryTarget.PlantBox1:
                case FactoryTarget.PlantBox2:
                case FactoryTarget.PlantBox3:
                case FactoryTarget.PlantBox4:
                    return $"Plant box {PlantBoxIndex(target) + 1}";
                case FactoryTarget.DryingRack:
                    return "Drying rack";
                case FactoryTarget.RollingMachine:
                    return "Rolling machine";
                case FactoryTarget.SecretRoom:
                    return "Secret room";
                case FactoryTarget.CigarBench:
                    return "Cigar bench";
                default:
                    // Every crew member, the later artists included (#62 to #65).
                    var crewMember = CrewDefinition.ForTarget(target);
                    return crewMember != null ? crewMember.Name : string.Empty;
            }
        }

        /// <summary>English prompt for the interact key, for example "Take dried tobacco (5 left)".</summary>
        public string Prompt(ulong player, FactoryTarget target)
        {
            switch (Plan(player, target))
            {
                case FactoryAction.TakeTobacco:
                    return $"Take dried tobacco ({TobaccoStock} left)";
                case FactoryAction.ReturnTobacco:
                    return "Put the tobacco back";
                case FactoryAction.TakeSeed:
                    return "Take a tobacco seed";
                case FactoryAction.PlantSeed:
                    return "Plant the seed in the box";
                case FactoryAction.WaterPlant:
                    return m_Boxes[PlantBoxIndex(target)].Percent <= GrowTuning.WaterWindowSeconds / GrowTuning.GrowSeconds * 100f
                        ? "Water the plant (right on time)"
                        : "Water the plant (a bit late)";
                case FactoryAction.HarvestPlant:
                    return $"Harvest the leaves ({GrowTuning.BundlesPerHarvest} bundles)";
                case FactoryAction.HangLeaves:
                    return $"Hang up a bundle of leaves ({Rack.FreeHookCount} hooks free)";
                case FactoryAction.MachineRoll:
                    return $"Press the rolling machine ({RollingBlend.Count} portions, {PaperStock} paper)";
                case FactoryAction.StashPack:
                    return $"Hide the pack in the secret room ({Secret.Count}/{ExpansionTuning.SecretRoomPacks})";
                case FactoryAction.TakeStashedPack:
                    return $"Take the last hidden pack ({Secret.Count} hidden)";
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
                        ? "Take the dried tobacco (it went crisp: lower quality)"
                        : "Take the dried tobacco";
                case FactoryAction.PutOnWorkbench:
                    return $"Put {GetHeld(player).DisplayName.ToLowerInvariant()} on the table";
                case FactoryAction.TakeFromWorkbench:
                    return $"Take {m_Workbench[m_Workbench.Count - 1].DisplayName.ToLowerInvariant()}";
                case FactoryAction.Drop:
                    return GoesToShelf(GetHeld(player))
                        ? "Drop the tobacco (back on the shelf)"
                        : $"Drop {GetHeld(player).DisplayName.ToLowerInvariant()} (on the table)";
                case FactoryAction.PutTobaccoInBowl:
                    return "Put the tobacco in the bowl";
                case FactoryAction.ScoopAdditive:
                    return $"Add a scoop of {NightItem.AdditiveName(JarAdditive(target))} ({m_Bowl.Scoops} in the bowl)";
                case FactoryAction.PutBlendOnRollingTable:
                    return "Put the blend on the rolling table";
                case FactoryAction.TakeBlendFromRollingTable:
                    return "Take the blend (no more rolling paper)";
                case FactoryAction.StartRolling:
                    return $"Roll a cigarette ({RollingBlend.Count} portions, {PaperStock} paper)";
                case FactoryAction.PutCigaretteInHolder:
                    return $"Put the cigarette in ({m_PackHolder.Count}/{PackHolder.CigarettesPerPack})";
                case FactoryAction.TakePack:
                    return m_PackHolder.IsFull
                        ? "Take the pack"
                        : $"Take the half pack ({m_PackHolder.Count}/{PackHolder.CigarettesPerPack}, sells for less)";
                case FactoryAction.SellPack:
                    var customer = CustomerDefinition.All[CustomerDefinition.IndexOf(target)];
                    var pack = GetHeld(player);
                    var line = SalePricing.IsRightBlend(customer, pack) ? customer.HappyLine : customer.SourLine;
                    return $"Sell the pack for {SalePricing.Price(customer, pack)} lei. \"{line}\"";
                case FactoryAction.CallCrew:
                    var called = CrewFor(m_Crew, target);
                    if (called.Post == FactoryTarget.None)
                    {
                        // The detail line in brackets also names a weak artist's hidden talent (#61, CA-8).
                        var mood = CrewFatigue.Mood(called.FatigueLevel, false);
                        var id = called.Definition.Id;
                        var talent = CrewTalents.TalentOf(id) == CrewTalent.None ? string.Empty
                            : Talents.IsUnlocked(id) ? $", talent: {CrewTalents.Name(CrewTalents.TalentOf(id))}" : ", hidden talent: ?";
                        return $"Say \"Come along\" to {called.Definition.Name} ({mood}{talent})";
                    }

                    var wait = CrewWaitReason(called);
                    var status = wait.Length > 0 ? wait : $"working, {CrewFatigue.Mood(called.FatigueLevel, false)}";
                    return $"Take {called.Definition.Name} off the {TargetName(called.Post).ToLowerInvariant()} ({status})";
                case FactoryAction.WakeCrew:
                    return $"Wake {CrewFor(m_Crew, target).Definition.Name} (asleep and snoring)";
                case FactoryAction.DismissCrew:
                    return $"Send {CrewFor(m_Crew, target).Definition.Name} to the bunks";
                case FactoryAction.AssignCrew:
                    var follower = CrewFollowing(player).Definition.Name;
                    return target == FactoryTarget.BlendBowl
                        ? $"Put {follower} on blending ({RecipeText()})"
                        : $"Put {follower} on rolling and packing";
                case FactoryAction.TakeBlend:
                    return $"Take the blend ({BlendCalculator.SmokeHint(m_Bowl.Additive, m_Bowl.Scoops).ToLowerInvariant()})";
                default:
                    return ExplainNoAction(player, target);
            }
        }

        /// <summary>English text for the crew's blending recipe, for example "3 scoops of cherry".</summary>
        public string RecipeText() =>
            RecipeScoops == 0 ? "plain tobacco" : $"{RecipeScoops} scoops of {NightItem.AdditiveName(RecipeAdditive)}";

        /// <summary>English hint about what to do with <paramref name="item"/> next, or an empty string.</summary>
        public static string NextStepHint(NightItem item)
        {
            switch (item.Kind)
            {
                case NightItemKind.DriedTobacco:
                    return "Put the tobacco in the blending bowl by the south wall, and add something from a jar.";
                case NightItemKind.Seed:
                    return "Put the seed in an empty plant box and water the plant.";
                case NightItemKind.FreshLeaves:
                    return "Hang one bundle at a time on the drying rack.";
                case NightItemKind.Blend:
                    return "Put the blend on the rolling table and roll cigarettes from it.";
                case NightItemKind.Cigarette:
                    return "Put the cigarette in the pack holder. 10 of the same blend make a pack.";
                case NightItemKind.Pack:
                    return "Sell the pack to a customer at a drop-off point (the bakery, the church, the bridge).";
                case NightItemKind.Cigar:
                    return "Sell the cigar at a drop-off point. Keep it away from the police bear: it only fits in your hands.";
                case NightItemKind.None:
                    return string.Empty;
                default:
                    return "Drop it with G, or put it on the workbench.";
            }
        }

        /// <summary>English reason why nothing happens on <paramref name="target"/>, or an empty string.</summary>
        public string ExplainNoAction(ulong player, FactoryTarget target)
        {
            if (!IsOpen && target != FactoryTarget.Hands)
            {
                return "The factory opens when night falls";
            }

            // The tiger follows you around, but it guards the yard instead of working a station (CA-3).
            var tiger = CrewFollowing(player);
            if (tiger != null && !tiger.Definition.CanStaffPosts && CrewDefinition.IsPost(target) && IsStationAvailable(target))
            {
                return $"{tiger.Definition.Name} won't work a station: it guards the yard against the police bear";
            }

            var held = GetHeld(player);
            switch (target)
            {
                case FactoryTarget.TobaccoShelf:
                    if (held.IsEmpty)
                    {
                        return "The shelf is empty";
                    }

                    return held.Kind == NightItemKind.DriedTobacco
                        ? "Home-grown tobacco doesn't belong on the shelf: use the blending bowl"
                        : "You already have something in your hands";
                case FactoryTarget.SeedTray:
                    return "You already have something in your hands";
                case FactoryTarget.PlantBox1:
                case FactoryTarget.PlantBox2:
                case FactoryTarget.PlantBox3:
                case FactoryTarget.PlantBox4:
                    var plant = m_Boxes[PlantBoxIndex(target)];
                    if (plant.CanPlant)
                    {
                        return "Empty box: plant a seed (take one from the seed tray)";
                    }

                    return plant.CanHarvest ? "You need free hands to harvest" : $"The plant is growing ({plant.Percent}%)";
                case FactoryTarget.DryingRack:
                    if (held.Kind == NightItemKind.FreshLeaves)
                    {
                        return "All the hooks are taken";
                    }

                    return Rack.FreeHookCount == Rack.HookCount
                        ? "Hang fresh leaves here"
                        : "The leaves are still drying (brown means done)";
                case FactoryTarget.RollingMachine:
                    if (held.IsEmpty)
                    {
                        return RollingBlend.IsEmpty ? "Put a blend on the rolling table first" : "There's no more rolling paper";
                    }

                    return "You need free hands for the machine";
                case FactoryTarget.SecretRoom:
                    if (held.Kind == NightItemKind.Pack)
                    {
                        return "The secret room is full";
                    }

                    return held.IsEmpty
                        ? "Empty. The police bear never finds what you hide here: packs only"
                        : "You can only hide packs here";
                case FactoryTarget.CigarBench:
                    return ExplainCigarBench(held);
                case FactoryTarget.Workbench:
                    return held.IsEmpty ? "The table is empty" : "The table is full";
                case FactoryTarget.Hands:
                    return held.IsEmpty ? string.Empty : "The table is full, so you can't drop it";
                case FactoryTarget.BlendBowl:
                    if (held.IsEmpty)
                    {
                        return "The bowl is empty: put dried tobacco in";
                    }

                    return m_Bowl.HasTobacco ? "There's already tobacco in the bowl" : "Only dried tobacco can be blended";
                case FactoryTarget.RollingTable:
                    if (held.IsEmpty)
                    {
                        return "Put a blend on the table";
                    }

                    return RollingBlend.IsEmpty ? "Only a blend can be rolled" : "You need free hands to roll";
                case FactoryTarget.PackHolder:
                    if (held.IsEmpty || held.Kind != NightItemKind.Cigarette)
                    {
                        return $"{m_PackHolder.Count}/{PackHolder.CigarettesPerPack} cigarettes";
                    }

                    return m_PackHolder.IsFull
                        ? "The pack is full: take it first"
                        : $"The pack has {NightItem.AdditiveName(m_PackHolder.Additive)} in it: one blend per pack. Take the half pack first";
                case FactoryTarget.DropOffBaker:
                case FactoryTarget.DropOffChurch:
                case FactoryTarget.DropOffDocks:
                    var buyer = CustomerDefinition.All[CustomerDefinition.IndexOf(target)];
                    if (DemandLeft(CustomerDefinition.IndexOf(target)) <= 0)
                    {
                        return "\"I've got enough for tonight.\"";
                    }

                    return $"Wants: {buyer.Wish}. Bring a pack or a cigar in your hands.";
                case FactoryTarget.CrewStefan:
                case FactoryTarget.CrewMouse:
                case FactoryTarget.CrewBlindMan:
                case FactoryTarget.CrewSnakeMan:
                case FactoryTarget.CrewBear:
                case FactoryTarget.CrewTiger:
                case FactoryTarget.CrewDwarf:
                case FactoryTarget.CrewFatMan:
                case FactoryTarget.CrewKnifeThrower:
                case FactoryTarget.CrewTwoHeadedMan:
                case FactoryTarget.CrewCannonballMan:
                case FactoryTarget.CrewFireEater:
                case FactoryTarget.CrewFakir:
                case FactoryTarget.CrewCigaretteWoman:
                case FactoryTarget.CrewGlassStrongman:
                case FactoryTarget.CrewFortuneTeller:
                case FactoryTarget.CrewHypnotist:
                case FactoryTarget.CrewSmallestHorse:
                case FactoryTarget.CrewTattooedGrandmother:
                case FactoryTarget.CrewMime:
                case FactoryTarget.CrewClown:
                    var crew = CrewFor(m_Crew, target);
                    if (!Roster.IsHired(crew.Definition.Id))
                    {
                        return string.Empty;
                    }

                    if (crew.IsFollowing)
                    {
                        return $"{crew.Definition.Name} is following someone else";
                    }

                    var mine = CrewFollowing(player);
                    return mine != null ? $"You already have {mine.Definition.Name} with you" : string.Empty;
                case FactoryTarget.CherryJar:
                case FactoryTarget.ChiliJar:
                case FactoryTarget.WizardDustJar:
                    if (!held.IsEmpty)
                    {
                        return "You need a free hand for the spoon";
                    }

                    if (!m_Bowl.HasTobacco)
                    {
                        return "Put tobacco in the bowl first";
                    }

                    return m_Bowl.Scoops >= BlendCalculator.MaxScoops
                        ? "The bowl is full"
                        : $"There's already {NightItem.AdditiveName(m_Bowl.Additive)} in it: one additive per blend";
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
