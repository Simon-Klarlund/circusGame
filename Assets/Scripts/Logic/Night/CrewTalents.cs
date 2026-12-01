using System;

namespace CircusGame.Night
{
    /// <summary>
    /// The hidden talents of the weak artists (#61, Q42, CA-7, CA-8): the very fat man, the blind man and the dwarf each
    /// have one talent that unlocks once, after one condition, and stays for the rest of the session. Only a hired artist
    /// can unlock his talent. Plain C# owned by <see cref="BackRoomFactory"/>: the server counts and decides, clients copy
    /// <see cref="Mask"/> (one bit per <see cref="CrewId"/>), which travels at the end of the back room state message.
    /// Every number is in <see cref="ArtistTuning"/>.
    /// </summary>
    public sealed class CrewTalents
    {
        int m_Mask;
        int m_BlindManRolls;
        int m_DwarfJobs;

        /// <summary>Whose talent is unlocked, one bit per <see cref="CrewId"/>. Sent to clients.</summary>
        public int Mask => m_Mask;

        /// <summary>The talent an artist hides, or <see cref="CrewTalent.None"/>.</summary>
        public static CrewTalent TalentOf(CrewId id)
        {
            switch (id)
            {
                case CrewId.FatMan:
                    return CrewTalent.AudienceFavourite;
                case CrewId.BlindMan:
                    return CrewTalent.GoldenNose;
                case CrewId.Dwarf:
                    return CrewTalent.Tireless;
                default:
                    return CrewTalent.None;
            }
        }

        public bool IsUnlocked(CrewId id) => (m_Mask & (1 << (int)id)) != 0;

        /// <summary>
        /// Server: a top-quality blend was smoked on stage. The fat man shares a drag and the audience falls for him.
        /// Returns true when this unlocked his talent.
        /// </summary>
        public bool ReportTopBlendSmokedOnStage(CrewRoster roster) => Unlock(CrewId.FatMan, roster);

        /// <summary>
        /// Server: a crew member rolled a cigarette by hand that held together. The blind man finds his golden nose after
        /// <see cref="ArtistTuning.GoldenNoseAfterRolls"/>. Returns true when this unlocked it.
        /// </summary>
        public bool ReportHandRolled(CrewId id, CrewRoster roster)
        {
            if (id != CrewId.BlindMan || IsUnlocked(id) || !roster.IsHired(id))
            {
                return false;
            }

            m_BlindManRolls++;
            return m_BlindManRolls >= ArtistTuning.GoldenNoseAfterRolls && Unlock(id, roster);
        }

        /// <summary>
        /// Server: a crew member finished a job at a post. The dwarf turns tireless after
        /// <see cref="ArtistTuning.TirelessAfterJobs"/>. Returns true when this unlocked it.
        /// </summary>
        public bool ReportJobDone(CrewId id, CrewRoster roster)
        {
            if (id != CrewId.Dwarf || IsUnlocked(id) || !roster.IsHired(id))
            {
                return false;
            }

            m_DwarfJobs++;
            return m_DwarfJobs >= ArtistTuning.TirelessAfterJobs && Unlock(id, roster);
        }

        /// <summary>Extra quality on each cigarette this crew member rolls by hand.</summary>
        public int QualityBonus(CrewId id) =>
            id == CrewId.BlindMan && IsUnlocked(id) ? ArtistTuning.GoldenNoseQualityBonus : 0;

        /// <summary>How fast this crew member tires at a post because of a talent, 1 without one.</summary>
        public float FatigueFactor(CrewId id) =>
            id == CrewId.Dwarf && IsUnlocked(id) ? ArtistTuning.TirelessFatigueFactor : 1f;

        /// <summary>Hype the audience gives at the start of a show while the audience favourite is hired.</summary>
        public float ShowStartHype(CrewRoster roster) =>
            roster.IsHired(CrewId.FatMan) && IsUnlocked(CrewId.FatMan) ? ArtistTuning.AudienceFavouriteHype : 0f;

        /// <summary>Copies the server's talents on a client. Bits of artists without a talent are dropped.</summary>
        public void Load(int mask)
        {
            m_Mask = 0;
            foreach (CrewId id in Enum.GetValues(typeof(CrewId)))
            {
                if (TalentOf(id) != CrewTalent.None && (mask & (1 << (int)id)) != 0)
                {
                    m_Mask |= 1 << (int)id;
                }
            }
        }

        /// <summary>Player-facing name of a talent.</summary>
        public static string Name(CrewTalent talent)
        {
            switch (talent)
            {
                case CrewTalent.AudienceFavourite:
                    return "Audience favourite";
                case CrewTalent.GoldenNose:
                    return "Golden nose";
                case CrewTalent.Tireless:
                    return "Tireless";
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// One line for the phone and the crew prompts: the talent and its effect once unlocked, a hint at the condition
        /// before, or an empty string for artists without a hidden talent.
        /// </summary>
        public string Line(CrewId id)
        {
            var talent = TalentOf(id);
            if (talent == CrewTalent.None)
            {
                return string.Empty;
            }

            if (IsUnlocked(id))
            {
                switch (talent)
                {
                    case CrewTalent.AudienceFavourite:
                        return $"Talent: {Name(talent)} (+{ArtistTuning.AudienceFavouriteHype:0} hype at the start of every show)";
                    case CrewTalent.GoldenNose:
                        return $"Talent: {Name(talent)} (+{ArtistTuning.GoldenNoseQualityBonus} quality on his hand-rolled cigarettes)";
                    default:
                        return $"Talent: {Name(talent)} (tires half as fast at a station)";
                }
            }

            switch (talent)
            {
                case CrewTalent.AudienceFavourite:
                    return "Hidden talent: ? (he perks up when someone smokes top quality on stage)";
                case CrewTalent.GoldenNose:
                    return "Hidden talent: ? (he gets better the more he rolls by hand)";
                default:
                    return "Hidden talent: ? (he grows into the job the more he works)";
            }
        }

        /// <summary>The line everyone sees when a talent unlocks.</summary>
        public static string UnlockedLine(CrewId id)
        {
            switch (TalentOf(id))
            {
                case CrewTalent.AudienceFavourite:
                    return "The Very Fat Man takes a drag of the good stuff and waves at the crowd. They love him! Hidden talent: Audience favourite.";
                case CrewTalent.GoldenNose:
                    return "The blind man sniffs the blend and smiles: he can smell a good cigarette now. Hidden talent: Golden nose.";
                case CrewTalent.Tireless:
                    return "The Dwarf cracks his knuckles. He could do this all night. Hidden talent: Tireless.";
                default:
                    return string.Empty;
            }
        }

        bool Unlock(CrewId id, CrewRoster roster)
        {
            if (IsUnlocked(id) || !roster.IsHired(id))
            {
                return false;
            }

            m_Mask |= 1 << (int)id;
            return true;
        }
    }
}
