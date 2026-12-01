using System;
using System.Collections.Generic;

namespace CircusGame.Abilities
{
    /// <summary>
    /// The demo pool (#72): 9 abilities (4 common, 3 rare, 2 legendary) plus 3 pranks (#73: 2 common, 1 rare).
    /// Tobacco only, slapstick and circus.
    /// The index of an ability in <see cref="All"/> is what the network sends, so only ever append to the list.
    /// </summary>
    public static class AbilityCatalog
    {
        public const string SmokeRing = "smoke-ring";
        public const string LoudWhistle = "loud-whistle";
        public const string Juggling = "juggling";
        public const string LongJump = "long-jump";
        public const string BellyFlop = "belly-flop";
        public const string SweetTalk = "sweet-talk";
        public const string Handstand = "handstand";
        public const string SmokeVanish = "smoke-vanish";
        public const string GrandFinale = "grand-finale";
        public const string SmokeInEyes = "prank-smoke-eyes";
        public const string JellyLegs = "prank-jelly-legs";
        public const string UpsideDown = "prank-upside-down";

        static readonly AbilityDefinition[] s_All =
        {
            new AbilityDefinition(SmokeRing, "Perfekt røgring", "En fuldendt røgring, der hænger i luften og får folk til at klappe.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.None, 0f, 0f, "puster en perfekt røgring!"),
            new AbilityDefinition(LoudWhistle, "Højt fløjt", "Et øresønderrivende fløjt, der vækker alt sovende crew.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.WakeCrew, 0f, 0f, "fløjter så højt, at crewet vågner!"),
            new AbilityDefinition(Juggling, "Jonglering", "Tre kegler i luften. Giver lidt ekstra point i showet.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.ShowBonus,
                AbilityTuning.SmallShowBonus, AbilityTuning.LongEffectSeconds, "jonglerer med tre kegler!"),
            new AbilityDefinition(LongJump, "Ekstra langt hop", "Et hop så langt, at benene knap når med.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.JumpBoost,
                AbilityTuning.JumpBonus, AbilityTuning.ShortEffectSeconds, "springer højere end nogensinde!"),
            new AbilityDefinition(BellyFlop, "Maveplasker", "Et vildt maveplask, som publikum ler af.",
                AbilityRarity.Rare, AbilityTuning.RareCooldown, AbilityEffectKind.AudienceLaugh,
                AbilityTuning.LaughBonus, AbilityTuning.LongEffectSeconds, "laver et maveplask, og publikum hyler af grin!"),
            new AbilityDefinition(SweetTalk, "Sleske ord", "Smigr en kunde, så du får en bedre pris for pakken.",
                AbilityRarity.Rare, AbilityTuning.RareCooldown, AbilityEffectKind.SalesPrice,
                AbilityTuning.SalesBonus, AbilityTuning.LongEffectSeconds, "sleske ord til kunden!"),
            new AbilityDefinition(Handstand, "Håndstandstrick", "En håndstand med cigaret i munden. Tæller med i showet.",
                AbilityRarity.Rare, AbilityTuning.RareCooldown, AbilityEffectKind.ShowBonus,
                AbilityTuning.BigShowBonus, AbilityTuning.LongEffectSeconds, "står på hænder med cigaretten i munden!"),
            new AbilityDefinition(SmokeVanish, "Røgsky-forsvinding", "Forsvind i en sky af røg, så politibjørnen mister dig.",
                AbilityRarity.Legendary, AbilityTuning.LegendaryCooldown, AbilityEffectKind.PoliceEscape,
                1f, AbilityTuning.PoliceEscapeSeconds, "forsvinder i en tyk sky af røg!"),
            new AbilityDefinition(GrandFinale, "Grande finale", "Showets store afslutning. Giver masser af ekstra point.",
                AbilityRarity.Legendary, AbilityTuning.LegendaryCooldown, AbilityEffectKind.ShowBonus,
                AbilityTuning.FinaleShowBonus, AbilityTuning.ShortEffectSeconds, "leverer en grande finale med konfetti!"),

            // Pranks (#73, PK-1): aimed at the nearest player in front; the landed line is built from the name (PrankTexts.LandedLine).
            new AbilityDefinition(SmokeInEyes, "Smoke in the eyes", "Blow smoke right in another player's face so they can't see a thing.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.PrankSmokeEyes,
                1f, PrankTuning.SmokeEyesSeconds, "blows smoke in the eyes of"),
            new AbilityDefinition(JellyLegs, "Jelly legs", "A little kick behind the knee, and another player wobbles about like a newborn calf.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.PrankJellyLegs,
                PrankTuning.JellyLegsSpeedFactor, PrankTuning.JellyLegsSeconds, "gives jelly legs to"),
            new AbilityDefinition(UpsideDown, "Upside down", "Turn another player's world upside down for a few seconds.",
                AbilityRarity.Rare, AbilityTuning.RareCooldown, AbilityEffectKind.PrankUpsideDown,
                1f, PrankTuning.UpsideDownSeconds, "turns the world upside down for"),
        };

        public static IReadOnlyList<AbilityDefinition> All => s_All;

        public static bool TryGet(string id, out AbilityDefinition ability)
        {
            foreach (var candidate in s_All)
            {
                if (candidate.Id == id)
                {
                    ability = candidate;
                    return true;
                }
            }

            ability = null;
            return false;
        }

        /// <summary>Position in <see cref="All"/>, or -1.</summary>
        public static int IndexOf(string id)
        {
            for (var i = 0; i < s_All.Length; i++)
            {
                if (s_All[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }

        public static AbilityDefinition ByIndex(int index) => index >= 0 && index < s_All.Length ? s_All[index] : null;

        public static IEnumerable<AbilityDefinition> OfRarity(AbilityRarity rarity)
        {
            foreach (var candidate in s_All)
            {
                if (candidate.Rarity == rarity)
                {
                    yield return candidate;
                }
            }
        }

        /// <summary>
        /// Picks a random ability of a rarity. Abilities the player doesn't hold yet are preferred; when they hold all
        /// of that rarity, any of them can be picked again (EV-4).
        /// </summary>
        public static AbilityDefinition Pick(AbilityRarity rarity, Random random, AbilityInventory owner = null)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var fresh = new List<AbilityDefinition>();
            var all = new List<AbilityDefinition>();
            foreach (var candidate in OfRarity(rarity))
            {
                all.Add(candidate);
                if (owner == null || !owner.Owns(candidate.Id))
                {
                    fresh.Add(candidate);
                }
            }

            var pool = fresh.Count > 0 ? fresh : all;
            return pool.Count == 0 ? null : pool[random.Next(pool.Count)];
        }
    }
}
