namespace CircusGame.Abilities
{
    /// <summary>Every number of the ability system in one place, so it can be retuned (EV-1 to EV-8). All are guesses.</summary>
    public static class AbilityTuning
    {
        /// <summary>Slots per player (Q31).</summary>
        public const int SlotCount = 12;

        /// <summary>Chance that a successful drop-off sale also grants the seller a rare ability (EV-5).</summary>
        public const float DeliveryGrantChance = 0.12f;

        // Cooldowns in seconds: common are short, legendary are long.
        public const float CommonCooldown = 30f;
        public const float RareCooldown = 90f;
        public const float LegendaryCooldown = 180f;

        // Effect strengths and lengths.
        public const float SmallShowBonus = 0.05f;
        public const float BigShowBonus = 0.10f;
        public const float FinaleShowBonus = 0.25f;
        public const float LaughBonus = 0.15f;
        public const float SalesBonus = 0.25f;
        public const float JumpBonus = 0.6f;
        public const float PoliceEscapeSeconds = 20f;
        public const float ShortEffectSeconds = 20f;
        public const float LongEffectSeconds = 45f;

        /// <summary>Braila charm (#74, NA-3): Braila's town-unique ability, a smaller cousin of sweet talk (+10 % sale price).</summary>
        public const float BrailaCharmSalesBonus = 0.10f;
    }
}
