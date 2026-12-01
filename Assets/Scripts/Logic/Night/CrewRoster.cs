using System;

namespace CircusGame.Night
{
    /// <summary>Why a hire worked or not (CR-1).</summary>
    public enum HireResult
    {
        Hired,
        AlreadyHired,
        CrewFull,

        /// <summary>Stefan is not for hire: she is there from the intro on.</summary>
        NotForHire,
    }

    /// <summary>
    /// Who is on the crew (#58, #59, CR-1). The crew starts with Stefan only (Q34); the mouse, the blind man and the
    /// snake man are hired through the phone shop, with clean money (CR-2). Plain C# owned by
    /// <see cref="BackRoomFactory"/>: the server decides, clients copy the <see cref="Mask"/>. All numbers are guesses.
    /// </summary>
    public sealed class CrewRoster
    {
        /// <summary>The most crew at once, Stefan included (raised from 4 to 6 for the later artists, CA-1).</summary>
        public const int MaxCrew = ArtistTuning.MaxCrew;

        public const int MousePrice = 120;
        public const int BlindManPrice = 350;
        public const int SnakeManPrice = 450;

        int m_Mask = 1 << (int)CrewId.Stefan;

        /// <summary>Who is hired, one bit per <see cref="CrewId"/>. Stefan's bit is always set. Sent to clients.</summary>
        public int Mask => m_Mask;

        public int Count
        {
            get
            {
                var count = 0;
                for (var i = 0; i < CrewDefinition.All.Count; i++)
                {
                    if (IsHired((CrewId)i))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool IsHired(CrewId id) => (m_Mask & (1 << (int)id)) != 0;

        /// <summary>Clean lei it costs to hire someone. Stefan costs nothing, she is already there.</summary>
        public static int Price(CrewId id)
        {
            switch (id)
            {
                case CrewId.Mouse:
                    return MousePrice;
                case CrewId.BlindMan:
                    return BlindManPrice;
                case CrewId.SnakeMan:
                    return SnakeManPrice;
                case CrewId.Bear:
                    return ArtistTuning.BearPrice;
                case CrewId.Tiger:
                    return ArtistTuning.TigerPrice;
                case CrewId.Dwarf:
                    return ArtistTuning.DwarfPrice;
                case CrewId.FatMan:
                    return ArtistTuning.FatManPrice;
                case CrewId.KnifeThrower:
                    return FreakshowTuning.KnifeThrowerPrice;
                case CrewId.TwoHeadedMan:
                    return FreakshowTuning.TwoHeadedManPrice;
                case CrewId.CannonballMan:
                    return FreakshowTuning.CannonballManPrice;
                case CrewId.FireEater:
                    return FreakshowTuning.FireEaterPrice;
                case CrewId.Fakir:
                    return FreakshowTuning.FakirPrice;
                case CrewId.CigaretteWoman:
                    return FreakshowTuning.CigaretteWomanPrice;
                case CrewId.GlassStrongman:
                    return FreakshowTuning.GlassStrongmanPrice;
                case CrewId.FortuneTeller:
                    return FreakshowTuning.FortuneTellerPrice;
                case CrewId.Hypnotist:
                    return FreakshowTuning.HypnotistPrice;
                case CrewId.SmallestHorse:
                    return FreakshowTuning.SmallestHorsePrice;
                case CrewId.TattooedGrandmother:
                    return FreakshowTuning.TattooedGrandmotherPrice;
                case CrewId.Mime:
                    return FreakshowTuning.MimePrice;
                case CrewId.Clown:
                    return FreakshowTuning.ClownPrice;
                default:
                    return 0;
            }
        }

        /// <summary>Says whether <paramref name="id"/> could be hired right now, without hiring.</summary>
        public HireResult Check(CrewId id)
        {
            if (id == CrewId.Stefan || (int)id >= CrewDefinition.All.Count)
            {
                return HireResult.NotForHire;
            }

            if (IsHired(id))
            {
                return HireResult.AlreadyHired;
            }

            return Count >= MaxCrew ? HireResult.CrewFull : HireResult.Hired;
        }

        public HireResult TryHire(CrewId id)
        {
            var result = Check(id);
            if (result == HireResult.Hired)
            {
                m_Mask |= 1 << (int)id;
            }

            return result;
        }

        /// <summary>Hires everyone, past <see cref="MaxCrew"/>. For tests and debug; the game hires through the shop.</summary>
        public void HireAll() => m_Mask = (1 << CrewDefinition.All.Count) - 1;

        /// <summary>Copies the server's roster on a client. Unknown bits are dropped and Stefan is always there.</summary>
        public void Load(int mask)
        {
            m_Mask = (mask & ((1 << CrewDefinition.All.Count) - 1)) | (1 << (int)CrewId.Stefan);
        }

        /// <summary>The phone shop item id that hires <paramref name="id"/>, or null.</summary>
        public static string ShopItemId(CrewId id) => id == CrewId.Stefan ? null : "hire_" + id.ToString().ToLowerInvariant();

        /// <summary>The crew member a hire shop item stands for, or false.</summary>
        public static bool TryFromShopItem(string itemId, out CrewId id)
        {
            for (var i = 1; i < CrewDefinition.All.Count; i++)
            {
                if (string.Equals(ShopItemId((CrewId)i), itemId, StringComparison.Ordinal))
                {
                    id = (CrewId)i;
                    return true;
                }
            }

            id = CrewId.Stefan;
            return false;
        }
    }
}
