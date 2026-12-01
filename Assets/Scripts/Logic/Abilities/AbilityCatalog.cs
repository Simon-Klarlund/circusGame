using System;
using System.Collections.Generic;
using CircusGame.World;

namespace CircusGame.Abilities
{
    /// <summary>
    /// The demo pool (#72): 9 abilities (4 common, 3 rare, 2 legendary) plus 3 pranks (#73: 2 common, 1 rare), plus
    /// one town-unique ability per town that only that town's NPC gives (#74: Braila charm). Town-unique abilities are
    /// never drawn at random (<see cref="PoolOf"/>). Tobacco only, slapstick and circus.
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
        public const string BrailaCharm = "braila-charm";

        static readonly AbilityDefinition[] s_All =
        {
            new AbilityDefinition(SmokeRing, "Perfect smoke ring", "A flawless smoke ring that hangs in the air and gets people clapping.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.None, 0f, 0f, "blows a perfect smoke ring!"),
            new AbilityDefinition(LoudWhistle, "Loud whistle", "An ear-splitting whistle that wakes all sleeping crew.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.WakeCrew, 0f, 0f, "whistles so loud the crew wakes up!"),
            new AbilityDefinition(Juggling, "Juggling", "Three pins in the air. Gives a few extra points in the show.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.ShowBonus,
                AbilityTuning.SmallShowBonus, AbilityTuning.LongEffectSeconds, "juggles three pins!"),
            new AbilityDefinition(LongJump, "Extra long jump", "A jump so long your legs barely keep up.",
                AbilityRarity.Common, AbilityTuning.CommonCooldown, AbilityEffectKind.JumpBoost,
                AbilityTuning.JumpBonus, AbilityTuning.ShortEffectSeconds, "jumps higher than ever!"),
            new AbilityDefinition(BellyFlop, "Belly flop", "A wild belly flop the crowd laughs at.",
                AbilityRarity.Rare, AbilityTuning.RareCooldown, AbilityEffectKind.AudienceLaugh,
                AbilityTuning.LaughBonus, AbilityTuning.LongEffectSeconds, "does a belly flop and the crowd howls with laughter!"),
            new AbilityDefinition(SweetTalk, "Smooth talk", "Flatter a customer to get a better price for the pack.",
                AbilityRarity.Rare, AbilityTuning.RareCooldown, AbilityEffectKind.SalesPrice,
                AbilityTuning.SalesBonus, AbilityTuning.LongEffectSeconds, "sweet-talks the customer!"),
            new AbilityDefinition(Handstand, "Handstand trick", "A handstand with a cigarette in your mouth. Counts in the show.",
                AbilityRarity.Rare, AbilityTuning.RareCooldown, AbilityEffectKind.ShowBonus,
                AbilityTuning.BigShowBonus, AbilityTuning.LongEffectSeconds, "does a handstand with the cigarette in their mouth!"),
            new AbilityDefinition(SmokeVanish, "Smoke cloud vanish", "Vanish in a cloud of smoke so the police bear loses you.",
                AbilityRarity.Legendary, AbilityTuning.LegendaryCooldown, AbilityEffectKind.PoliceEscape,
                1f, AbilityTuning.PoliceEscapeSeconds, "vanishes in a thick cloud of smoke!"),
            new AbilityDefinition(GrandFinale, "Grand finale", "The show's big ending. Gives loads of extra points.",
                AbilityRarity.Legendary, AbilityTuning.LegendaryCooldown, AbilityEffectKind.ShowBonus,
                AbilityTuning.FinaleShowBonus, AbilityTuning.ShortEffectSeconds, "delivers a grand finale with confetti!"),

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

            // Town-unique (#74, NA-3): only Braila's town NPC gives it, once per player and session.
            new AbilityDefinition(BrailaCharm, AbilityTexts.BrailaCharmName, AbilityTexts.BrailaCharmDescription,
                AbilityRarity.Rare, AbilityTuning.RareCooldown, AbilityEffectKind.SalesPrice,
                AbilityTuning.BrailaCharmSalesBonus, AbilityTuning.LongEffectSeconds, AbilityTexts.BrailaCharmUseText, TourRoute.BrailaId),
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

        /// <summary>Every ability of a rarity, town-unique ones included. Random draws use <see cref="PoolOf"/>.</summary>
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

        /// <summary>The random pool of a rarity: every ability of it except the town-unique ones (#74, NA-3).</summary>
        public static IEnumerable<AbilityDefinition> PoolOf(AbilityRarity rarity)
        {
            foreach (var candidate in OfRarity(rarity))
            {
                if (!candidate.IsTownUnique)
                {
                    yield return candidate;
                }
            }
        }

        /// <summary>The town-unique ability of a tour city (#74), or null when that town has none yet.</summary>
        public static AbilityDefinition TownAbilityFor(string townId)
        {
            if (string.IsNullOrEmpty(townId))
            {
                return null;
            }

            foreach (var candidate in s_All)
            {
                if (candidate.TownId == townId)
                {
                    return candidate;
                }
            }

            return null;
        }

        /// <summary>
        /// Picks a random ability of a rarity from its pool (<see cref="PoolOf"/>, so never a town-unique one). Abilities the player doesn't hold yet are preferred; when they hold all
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
            foreach (var candidate in PoolOf(rarity))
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
