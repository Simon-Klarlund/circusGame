using UnityEngine;

namespace CircusGame.Abilities
{
    /// <summary>
    /// Static questions other systems can ask about running ability effects, so they never need to know single
    /// abilities. Every machine can answer for every player, because the host tells everyone when an ability is used.
    /// Everything answers "no effect" (0 or false) outside a session. Only <see cref="AdjustSalePrice"/> is wired in so
    /// far (the drop-off sale); the show, the jump and the police bear can read the others when they want to.
    /// </summary>
    public static class AbilityEffectQuery
    {
        static float Read(ulong clientId, AbilityEffectKind kind)
        {
            var network = AbilityNetwork.Current;
            return network == null ? 0f : network.Effects.Magnitude(clientId, kind, Time.timeAsDouble);
        }

        /// <summary>Extra show score for this player as a fraction (0.1 = +10 %), from juggling, handstand and the finale.</summary>
        public static float ShowBonus(ulong clientId) => Read(clientId, AbilityEffectKind.ShowBonus);

        /// <summary>Extra audience hype for this player as a fraction, from the belly flop.</summary>
        public static float AudienceLaughBonus(ulong clientId) => Read(clientId, AbilityEffectKind.AudienceLaugh);

        /// <summary>What a pack sells for as a multiplier (1 = normal) while this player sweet-talks.</summary>
        public static float SalePriceFactor(ulong clientId) => 1f + Read(clientId, AbilityEffectKind.SalesPrice);

        /// <summary>Jump height as a multiplier (1 = normal) for this player.</summary>
        public static float JumpHeightFactor(ulong clientId) => 1f + Read(clientId, AbilityEffectKind.JumpBoost);

        /// <summary>True while the police bear can't see this player (the smoke-cloud vanish).</summary>
        public static bool PoliceBlind(ulong clientId) => Read(clientId, AbilityEffectKind.PoliceEscape) > 0f;

        /// <summary>The price a seller gets after sweet talk; never lower than <paramref name="price"/>.</summary>
        public static int AdjustSalePrice(ulong clientId, int price) =>
            Mathf.Max(price, Mathf.RoundToInt(price * SalePriceFactor(clientId)));
    }
}
