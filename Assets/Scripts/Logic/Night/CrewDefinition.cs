using System;
using System.Collections.Generic;

namespace CircusGame.Night
{
    /// <summary>
    /// What a crew member is like at the stations (#33, milestone 3 spec section 6): how long a job takes and how good
    /// the cigarettes they roll are. Right artist in the right place matters (Q38). Plain data so more artists (the
    /// bear, the tiger, the dwarf) can be added later without new code. Numbers are guesses to tune.
    /// </summary>
    public sealed class CrewDefinition
    {
        /// <summary>The grey-box crew, indexed by <see cref="CrewId"/>.</summary>
        public static readonly IReadOnlyList<CrewDefinition> All = new[]
        {
            new CrewDefinition(CrewId.Stefan, FactoryTarget.CrewStefan, "Stefan Lazar", 12f, 90, 90),
            new CrewDefinition(CrewId.Mouse, FactoryTarget.CrewMouse, "The Mouse", 5f, 0, 40),
            new CrewDefinition(CrewId.BlindMan, FactoryTarget.CrewBlindMan, "The Blind Man", 8f, 65, 85),
            // Slangemennesket (CR-3): folds into corners the others can't reach, so quick, but loose-handed.
            // Show role idea: folds himself through the ring of fire and into the trunk for the finale.
            new CrewDefinition(CrewId.SnakeMan, FactoryTarget.CrewSnakeMan, "The Contortionist", 7f, 50, 75),
            // The later artists (#62 to #66, CA-1 to CA-6). Every number is in ArtistTuning. English names (CH-1).
            new CrewDefinition(CrewId.Bear, FactoryTarget.CrewBear, "The Bear", ArtistTuning.BearJobSeconds,
                ArtistTuning.BearRollQualityMin, ArtistTuning.BearRollQualityMax),
            new CrewDefinition(CrewId.Tiger, FactoryTarget.CrewTiger, "The Tiger", ArtistTuning.TigerJobSeconds, 0, 0,
                canStaffPosts: false),
            new CrewDefinition(CrewId.Dwarf, FactoryTarget.CrewDwarf, "The Dwarf", ArtistTuning.DwarfJobSeconds,
                ArtistTuning.DwarfRollQualityMin, ArtistTuning.DwarfRollQualityMax,
                machineJobFactor: ArtistTuning.DwarfMachineJobFactor),
            new CrewDefinition(CrewId.FatMan, FactoryTarget.CrewFatMan, "The Very Fat Man", ArtistTuning.FatManJobSeconds,
                ArtistTuning.FatManRollQualityMin, ArtistTuning.FatManRollQualityMax,
                fatigueFactor: ArtistTuning.FatManFatigueFactor),
        };

        const float k_BlendWeight = 0.25f;

        CrewDefinition(CrewId id, FactoryTarget target, string name, float jobSeconds, int rollQualityMin,
            int rollQualityMax, bool canStaffPosts = true, float fatigueFactor = 1f, float machineJobFactor = 1f)
        {
            CanStaffPosts = canStaffPosts;
            FatigueFactor = fatigueFactor;
            MachineJobFactor = machineJobFactor;
            Id = id;
            Target = target;
            Name = name;
            JobSeconds = jobSeconds;
            RollQualityMin = rollQualityMin;
            RollQualityMax = rollQualityMax;
        }

        public CrewId Id { get; }

        /// <summary>The target players use to talk to this crew member.</summary>
        public FactoryTarget Target { get; }

        /// <summary>English name shown to players.</summary>
        public string Name { get; }

        /// <summary>Seconds per job at a station: one cigarette at the rolling table, one blend at the bowl.</summary>
        public float JobSeconds { get; }

        /// <summary>Range of the quality of a cigarette this crew member rolls (before the blend counts).</summary>
        public int RollQualityMin { get; }

        public int RollQualityMax { get; }

        /// <summary>False for the tiger (CA-3): it follows a player around, but never works a station.</summary>
        public bool CanStaffPosts { get; }

        /// <summary>How much faster than normal this crew member tires at a post (the fat man: 2, CA-5).</summary>
        public float FatigueFactor { get; }

        /// <summary>Share of the normal crew machine time this crew member needs at the rolling machine (the dwarf, CA-4).</summary>
        public float MachineJobFactor { get; }

        /// <summary>
        /// Whether this crew member may carry goods out to the truck (Q38, CA-6). The blind man never does. No crew job
        /// carries goods to the truck yet; when one is built it must ask this first.
        /// </summary>
        public bool CanCarryToTruck => Id != CrewId.BlindMan;

        /// <summary>
        /// The quality of one cigarette this crew member rolls from a blend: mostly their own hands, a quarter the
        /// blend, like a player's roll (<see cref="RollQuality"/>). Below <see cref="RollQuality.FallsApartBelow"/> it
        /// falls apart, which with the mouse happens about half the time (spec section 6: fun to fail, visibly).
        /// </summary>
        public int RollCigarette(int blendQuality, Random random)
        {
            var hands = random.Next(RollQualityMin, RollQualityMax + 1);
            var quality = (int)Math.Round(hands * (1f - k_BlendWeight) + blendQuality * k_BlendWeight);
            return Math.Max(0, Math.Min(100, quality));
        }

        public static CrewDefinition Get(CrewId id) => All[(int)id];

        /// <summary>The crew member a target talks to, or null.</summary>
        public static CrewDefinition ForTarget(FactoryTarget target)
        {
            foreach (var crew in All)
            {
                if (crew.Target == target)
                {
                    return crew;
                }
            }

            return null;
        }

        /// <summary>True for the stations crew can work in the grey-box night.</summary>
        public static bool IsPost(FactoryTarget target) =>
            target == FactoryTarget.BlendBowl || target == FactoryTarget.RollingTable || target == FactoryTarget.RollingMachine;
    }
}
