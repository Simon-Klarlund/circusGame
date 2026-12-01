using System;
using System.Collections.Generic;

namespace CircusGame.Night
{
    /// <summary>
    /// What the crew is paid and how they take it (#36). Every morning each hired crew member expects a wage in
    /// cigarettes (<see cref="WageTuning"/>). Paid crew are content. A crew member who was not paid by the next
    /// morning counts one more unpaid morning; grumpy and on-strike follow from that count (WG-3). Paying clears the
    /// count at once. Plain C# owned by <see cref="BackRoomFactory"/>: the server decides, clients copy
    /// <see cref="MissedDays"/> and <see cref="PaidMask"/>.
    /// </summary>
    public sealed class CrewWages
    {
        const int k_MaxMissed = 99;

        readonly int[] m_Missed = new int[CrewDefinition.All.Count];
        int m_PaidMask;

        /// <summary>Who has been paid since this morning, one bit per <see cref="CrewId"/>. Sent to clients.</summary>
        public int PaidMask => m_PaidMask;

        /// <summary>Unpaid mornings in a row, indexed by <see cref="CrewId"/>. Sent to clients.</summary>
        public IReadOnlyList<int> MissedDays => m_Missed;

        /// <summary>Wage points a crew member asks for each day. Stefan's is the smallest (WG-5).</summary>
        public static int WagePoints(CrewId id)
        {
            switch (id)
            {
                case CrewId.Mouse:
                    return WageTuning.MouseWage;
                case CrewId.BlindMan:
                    return WageTuning.BlindManWage;
                case CrewId.SnakeMan:
                    return WageTuning.SnakeManWage;
                case CrewId.Bear:
                    return ArtistTuning.BearWage;
                case CrewId.Tiger:
                    return ArtistTuning.TigerWage;
                case CrewId.Dwarf:
                    return ArtistTuning.DwarfWage;
                case CrewId.FatMan:
                    return ArtistTuning.FatManWage;
                case CrewId.KnifeThrower:
                    return FreakshowTuning.KnifeThrowerWage;
                case CrewId.TwoHeadedMan:
                    return FreakshowTuning.TwoHeadedManWage;
                case CrewId.CannonballMan:
                    return FreakshowTuning.CannonballManWage;
                case CrewId.FireEater:
                    return FreakshowTuning.FireEaterWage;
                case CrewId.Fakir:
                    return FreakshowTuning.FakirWage;
                case CrewId.CigaretteWoman:
                    return FreakshowTuning.CigaretteWomanWage;
                case CrewId.GlassStrongman:
                    return FreakshowTuning.GlassStrongmanWage;
                case CrewId.FortuneTeller:
                    return FreakshowTuning.FortuneTellerWage;
                case CrewId.Hypnotist:
                    return FreakshowTuning.HypnotistWage;
                case CrewId.SmallestHorse:
                    return FreakshowTuning.SmallestHorseWage;
                case CrewId.TattooedGrandmother:
                    return FreakshowTuning.TattooedGrandmotherWage;
                case CrewId.Mime:
                    return FreakshowTuning.MimeWage;
                case CrewId.Clown:
                    return FreakshowTuning.ClownWage;
                default:
                    return WageTuning.StefanWage;
            }
        }

        /// <summary>What one cigarette of this quality counts for in a wage: the good stuff counts extra (WG-2).</summary>
        public static int CigarettePoints(int quality) =>
            quality >= WageTuning.GoodQualityFrom ? WageTuning.GoodCigarettePoints : WageTuning.NormalCigarettePoints;

        public bool IsPaid(CrewId id) => (m_PaidMask & (1 << (int)id)) != 0;

        /// <summary>Wage points still owed to <paramref name="id"/> today: 0 when paid or not hired.</summary>
        public int Due(CrewRoster roster, CrewId id) => roster.IsHired(id) && !IsPaid(id) ? WagePoints(id) : 0;

        /// <summary>Total wage points owed to the whole crew today.</summary>
        public int TotalDue(CrewRoster roster)
        {
            var total = 0;
            for (var i = 0; i < CrewDefinition.All.Count; i++)
            {
                total += Due(roster, (CrewId)i);
            }

            return total;
        }

        public WageMood Mood(CrewId id)
        {
            if (IsPaid(id))
            {
                return WageMood.Content;
            }

            var missed = m_Missed[(int)id];
            if (missed >= WageTuning.StrikeFrom)
            {
                return WageMood.OnStrike;
            }

            return missed >= WageTuning.GrumpyFrom ? WageMood.Grumpy : WageMood.Content;
        }

        /// <summary>False for a crew member on strike.</summary>
        public bool WillWork(CrewId id) => Mood(id) != WageMood.OnStrike;

        /// <summary>1 when content, <see cref="WageTuning.GrumpySpeed"/> when grumpy.</summary>
        public float Speed(CrewId id) => Mood(id) == WageMood.Grumpy ? WageTuning.GrumpySpeed : 1f;

        public int QualityPenalty(CrewId id) => Mood(id) == WageMood.Grumpy ? WageTuning.GrumpyQualityPenalty : 0;

        public float FatigueFactor(CrewId id) => Mood(id) == WageMood.Grumpy ? WageTuning.GrumpyFatigueFactor : 1f;

        /// <summary>A new morning: unpaid crew count one more unpaid day, paid crew start fresh, and everyone is due again.</summary>
        public void StartNewDay(CrewRoster roster)
        {
            for (var i = 0; i < m_Missed.Length; i++)
            {
                var id = (CrewId)i;
                if (!roster.IsHired(id))
                {
                    m_Missed[i] = 0;
                }
                else
                {
                    m_Missed[i] = IsPaid(id) ? 0 : Math.Min(k_MaxMissed, m_Missed[i] + 1);
                }
            }

            m_PaidMask = 0;
        }

        /// <summary>Marks a crew member paid: content from now on and the unpaid count starts over.</summary>
        public void MarkPaid(CrewId id)
        {
            m_PaidMask |= 1 << (int)id;
            m_Missed[(int)id] = 0;
        }

        /// <summary>Copies the server's wages on a client.</summary>
        public void Load(IReadOnlyList<int> missed, int paidMask)
        {
            for (var i = 0; i < m_Missed.Length; i++)
            {
                m_Missed[i] = missed != null && i < missed.Count ? Math.Max(0, Math.Min(k_MaxMissed, missed[i])) : 0;
            }

            m_PaidMask = paidMask & ((1 << CrewDefinition.All.Count) - 1);
        }

        /// <summary>What a crew member says about their pay, in English, or an empty string when content (WG-4).</summary>
        public static string Grumble(CrewId id, WageMood mood)
        {
            if (mood == WageMood.Content)
            {
                return string.Empty;
            }

            var strike = mood == WageMood.OnStrike;
            switch (id)
            {
                case CrewId.Mouse:
                    return strike ? "The Mouse has lain down on its back: no cigarettes, no work."
                        : "The Mouse squeaks sourly: \"Where are my cigarettes?\"";
                case CrewId.BlindMan:
                    return strike ? "The Blind Man crosses his arms: \"I can smell that I haven't been paid.\""
                        : "The Blind Man grumbles: \"I didn't hear a single pack rattle today.\"";
                case CrewId.SnakeMan:
                    return strike ? "The Contortionist has folded into a suitcase and refuses to come out."
                        : "The Contortionist hisses: \"Wages. Cigarettes. Now.\"";
                case CrewId.Bear:
                    return strike ? "The Bear has gone back to hibernating. No cigarettes, no paws on the table."
                        : "The Bear growls at the empty workbench.";
                case CrewId.Tiger:
                    return strike ? "The Tiger lies in the sun and lets the police bear walk right past."
                        : "The Tiger paces the yard, tail twitching: \"Where is my pay?\"";
                case CrewId.Dwarf:
                    return strike ? "The Dwarf has locked himself inside the rolling machine."
                        : "The Dwarf mutters: \"Short man, short patience. Pay up.\"";
                case CrewId.FatMan:
                    return strike ? "The Very Fat Man has sat down on his bunk and will not get up."
                        : "The Very Fat Man sighs: \"A man my size needs a lot of smoke.\"";
                case CrewId.KnifeThrower:
                    return strike ? "The Blind Knife Thrower has put his knives away: \"I don't cut for free.\""
                        : "The Blind Knife Thrower sharpens a knife, slowly, in your direction.";
                case CrewId.TwoHeadedMan:
                    return strike ? "Both heads of the Two-Headed Man refuse to work, and for once they agree."
                        : "The Two-Headed Man argues with himself about who forgot his pay.";
                case CrewId.CannonballMan:
                    return strike ? "The Cannonball Man has climbed into his cannon and pulled the lid shut."
                        : "The Cannonball Man fumes: \"I'll blow my top if I'm not paid!\"";
                case CrewId.FireEater:
                    return strike ? "The Fire Eater has gone to bed with a hot water bottle. Achoo. No work."
                        : "The Fire Eater sniffles: \"A man with a cold needs his smokes.\"";
                case CrewId.Fakir:
                    return strike ? "The Fakir lies on his nails and will not get up until he is paid."
                        : "The Fakir stares at you, very calmly, very unpaid.";
                case CrewId.CigaretteWoman:
                    return strike ? "The Woman with 40 Cigarettes is down to her last one, and so is her patience. She won't work."
                        : "The Woman with 40 Cigarettes counts: \"Thirty-nine... where's my pay?\"";
                case CrewId.GlassStrongman:
                    return strike ? "The Glass-Boned Strongman says lifting a finger unpaid might break it."
                        : "The Glass-Boned Strongman flexes, carefully: \"Pay me before I crack.\"";
                case CrewId.FortuneTeller:
                    return strike ? "The Fortune Teller sees no work in her future. Not until she is paid."
                        : "The Fortune Teller looks into her ball: \"I see... unpaid wages.\"";
                case CrewId.Hypnotist:
                    return strike ? "The Hypnotist swings his watch at the workbench: \"You are getting... nothing from me.\""
                        : "The Hypnotist murmurs: \"You will pay me. You will pay me.\"";
                case CrewId.SmallestHorse:
                    return strike ? "The Smallest Horse in the World lies down in the straw and won't come out."
                        : "The Smallest Horse in the World stamps a tiny hoof.";
                case CrewId.TattooedGrandmother:
                    return strike ? "The Tattooed Grandmother has put her knitting down and her feet up."
                        : "The Tattooed Grandmother tuts: \"In my day we paid our people.\"";
                case CrewId.Mime:
                    return strike ? "The Mime is trapped in an invisible box marked \"on strike\"."
                        : "The Mime pulls out invisible empty pockets.";
                case CrewId.Clown:
                    return strike ? "The Clown Who Hates Children honks his horn once and refuses to work."
                        : "The Clown Who Hates Children grumbles: \"Worse than kids, you lot.\"";
                default:
                    return strike ? "Stefan Lazar sits down on his bunk: \"No cigarettes, no sweat.\""
                        : "Stefan Lazar mumbles into his beard: \"A man needs something to smoke, too.\"";
            }
        }

        /// <summary>One short English line about a crew member's pay for the morning panel.</summary>
        public string StatusLine(CrewId id)
        {
            var name = CrewDefinition.Get(id).Name;
            if (IsPaid(id))
            {
                return $"{name}: paid";
            }

            var due = $"{name}: {WagePoints(id)} points";
            switch (Mood(id))
            {
                case WageMood.OnStrike:
                    return $"{due} (on strike)";
                case WageMood.Grumpy:
                    return $"{due} (grumpy)";
                default:
                    return due;
            }
        }
    }
}
