using System;
using System.Collections.Generic;

namespace CircusGame.Night
{
    // What the interact key would do (Plan). Split out of BackRoomFactory.cs with no change in behaviour.
    public sealed partial class BackRoomFactory
    {
        /// <summary>What the interact key on <paramref name="target"/> would do for <paramref name="player"/> right now.</summary>
        public FactoryAction Plan(ulong player, FactoryTarget target)
        {
            // By day the stations are closed, but you can always put down what you carry.
            if (!IsOpen && target != FactoryTarget.Hands)
            {
                return FactoryAction.None;
            }

            // The caravan has no growing, drying or expansion stations (LOT-7).
            if (!IsStationAvailable(target))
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
            // The tiger follows, but never works a station (CA-3).
            var follower = CrewFollowing(player);
            if (CrewDefinition.IsPost(target) && IsStationAvailable(target) && follower != null && follower.Definition.CanStaffPosts
                && CrewAt(target) == null)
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
                    if (DemandLeft(CustomerDefinition.IndexOf(target)) <= 0)
                    {
                        return FactoryAction.None;
                    }

                    if (held.Kind == NightItemKind.Cigar)
                    {
                        return FactoryAction.SellCigar;
                    }

                    return held.Kind == NightItemKind.Pack ? FactoryAction.SellPack : FactoryAction.None;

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

                case FactoryTarget.CigarBench:
                    return PlanCigarBench(target, held);

                default:
                    return FactoryAction.None;
            }
        }

        /// <summary>The cigar bench (#46): lay a home-grown leaf on it, wrap it turn by turn, take the pressed cigar.</summary>
        FactoryAction PlanCigarBench(FactoryTarget target, NightItem held)
        {
            if (!IsStationAvailable(target))
            {
                return FactoryAction.None;
            }

            switch (Cigars.State)
            {
                case CigarBenchState.Empty:
                    return CigarBench.IsWrapLeaf(held) ? FactoryAction.PutLeafOnCigarBench : FactoryAction.None;
                case CigarBenchState.Wrapping:
                    // Wrapping needs both hands. The rest between turns is checked in Interact, so the prompt doesn't flicker.
                    return held.IsEmpty ? FactoryAction.WrapCigar : FactoryAction.None;
                case CigarBenchState.Ready:
                    return held.IsEmpty ? FactoryAction.TakeCigar : FactoryAction.None;
                default:
                    return FactoryAction.None;
            }
        }
    }
}
