using System;
using System.Collections.Generic;

namespace CircusGame.Night
{
    // The crew at their posts, fatigue and the rolling machine. Split out of BackRoomFactory.cs with no change in behaviour.
    public sealed partial class BackRoomFactory
    {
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
                if (Talents.ReportJobDone(crew.Definition.Id, Roster))
                {
                    TalentUnlocked?.Invoke(crew.Definition.Id);
                }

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

            // The cigar press only works while the factory is open; the wrapping hands rest at any time (#46).
            changed |= Cigars.Tick(deltaTime, IsOpen);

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
                working ? deltaTime * WorkFatigueFactor(crew) : deltaTime, working);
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
        /// How much faster than normal this crew member tires at a post: their nature (the fat man, CA-5), a talent (the
        /// tireless dwarf, CA-7) and their wage mood.
        /// </summary>
        float WorkFatigueFactor(CrewMemberState crew)
        {
            var id = crew.Definition.Id;
            return crew.Definition.FatigueFactor * Talents.FatigueFactor(id) * Wages.FatigueFactor(id);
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

        /// <summary>Why the crew member at a post is idle, in English, or an empty string while they work.</summary>
        public string CrewWaitReason(CrewMemberState crew)
        {
            if (crew.IsAsleep)
            {
                return "asleep at the station: wake with E";
            }

            if (crew.Post != FactoryTarget.None && !Wages.WillWork(crew.Definition.Id))
            {
                return "on strike: no wages";
            }

            if (crew.Post == FactoryTarget.None || CanWork(crew))
            {
                return string.Empty;
            }

            if (!IsOpen)
            {
                return "waiting for night";
            }

            if (crew.Post == FactoryTarget.BlendBowl)
            {
                if (TobaccoStock <= 0)
                {
                    return "out of tobacco on the shelf";
                }

                return m_Bowl.HasTobacco ? "waiting for the bowl to free up" : "no room for the blend";
            }

            if (RollingBlend.IsEmpty)
            {
                return "no blend at the rolling table";
            }

            if (PaperStock <= 0)
            {
                return "out of rolling paper";
            }

            return m_PackHolder.IsFull ? "the pack holder is full" : "the workbench is full";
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
            if (CaravanStages.NeedsBigTopRoom(target) && !Expansions.Has(Expansion.BigTopRoom))
            {
                return false;
            }

            switch (target)
            {
                case FactoryTarget.RollingMachine:
                    return Expansions.Has(Expansion.RollingMachine);
                case FactoryTarget.SecretRoom:
                    return Expansions.Has(Expansion.SecretRoom);
                case FactoryTarget.CigarBench:
                    return Expansions.Has(Expansion.CigarBench);
                default:
                    return true;
            }
        }

        float JobSecondsAt(CrewMemberState crew)
        {
            switch (crew.Post)
            {
                case FactoryTarget.RollingMachine:
                    return crew.Definition.JobSeconds * ExpansionTuning.MachineCrewJobFactor * crew.Definition.MachineJobFactor;
                case FactoryTarget.BlendBowl:
                    // The fortune teller and the mime are quick at the bowl (#67, FA-3).
                    return crew.Definition.JobSeconds * crew.Definition.BowlJobFactor;
                default:
                    return crew.Definition.JobSeconds;
            }
        }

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

            if (!machine)
            {
                // The blind man's golden nose (#61, CA-7).
                quality = Math.Min(100, quality + Talents.QualityBonus(crew.Definition.Id));
            }

            quality = Math.Max(0, quality - Wages.QualityPenalty(crew.Definition.Id));
            if (RollQuality.FallsApart(quality))
            {
                CigarettesFellApart++;
                return;
            }

            if (!machine && Talents.ReportHandRolled(crew.Definition.Id, Roster))
            {
                TalentUnlocked?.Invoke(crew.Definition.Id);
            }

            m_PackHolder.Add(new NightItem(NightItemKind.Cigarette, blend.Additive, quality));
        }
    }
}
