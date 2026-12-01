using System;

namespace CircusGame.Character
{
    /// <summary>
    /// How strong each <see cref="SicknessEffect"/> is on a character, in 16 steps from 0 (none) to 15 (full).
    /// Packed into one <see cref="ulong"/> (4 bits per effect) so it is cheap to compare and send. Only the server
    /// changes it, through <c>CharacterAppearanceNetwork.SetSickness</c>, fed by <see cref="SicknessModel"/> (the AD3
    /// triggers and escalation, SY-1..). Engine-free so the rules can be tested with plain dotnet.
    /// The four bits after the effects (44 to 47) hold the nicotine stain on the fingers (GF-1..), also 0 to 15. It is
    /// not a sickness: it never counts against <see cref="IsHealthy"/> and nothing flares or cures it, but it rides in
    /// the same packed value, so it reaches every machine and refreshes the avatars with no extra message.
    /// </summary>
    [Serializable]
    public readonly struct SicknessState : IEquatable<SicknessState>
    {
        public const int EffectCount = 11;
        public const int MaxLevel = 15;

        const int k_StainShift = EffectCount * 4;
        const ulong k_EffectBits = (1UL << k_StainShift) - 1UL;
        const ulong k_UsedBits = (1UL << (k_StainShift + 4)) - 1UL;

        readonly ulong m_Levels;

        SicknessState(ulong levels)
        {
            m_Levels = levels & k_UsedBits;
        }

        public static SicknessState Healthy => default;

        /// <summary>Raw bits, for sending over the network.</summary>
        public ulong Packed => m_Levels;

        /// <summary>True when no sickness effect is showing. The nicotine stain does not count.</summary>
        public bool IsHealthy => (m_Levels & k_EffectBits) == 0;

        /// <summary>How yellow the fingers are, from 0 to <see cref="MaxLevel"/> (GF-1..).</summary>
        public int StainLevel => (int)((m_Levels >> k_StainShift) & 0xF);

        /// <summary>How yellow the fingers are, from 0 (clean) to 1 (fully yellow-brown).</summary>
        public float Stain => StainLevel / (float)MaxLevel;

        /// <summary>A copy with the nicotine stain set to a level (clamped to 0..<see cref="MaxLevel"/>).</summary>
        public SicknessState WithStainLevel(int level)
        {
            var clamped = (ulong)Math.Max(0, Math.Min(MaxLevel, level));
            return new SicknessState((m_Levels & ~(0xFUL << k_StainShift)) | (clamped << k_StainShift));
        }

        /// <summary>Rebuilds a state from network data. Unused bits are dropped.</summary>
        public static SicknessState FromPacked(ulong levels) => new SicknessState(levels);

        /// <summary>The effect's level from 0 to <see cref="MaxLevel"/>.</summary>
        public int GetLevel(SicknessEffect effect) => (int)((m_Levels >> ((int)effect * 4)) & 0xF);

        /// <summary>The effect's strength from 0 to 1.</summary>
        public float Get(SicknessEffect effect) => GetLevel(effect) / (float)MaxLevel;

        /// <summary>A copy with one effect set to a level (clamped to 0..<see cref="MaxLevel"/>).</summary>
        public SicknessState WithLevel(SicknessEffect effect, int level)
        {
            var shift = (int)effect * 4;
            var clamped = (ulong)Math.Max(0, Math.Min(MaxLevel, level));
            return new SicknessState((m_Levels & ~(0xFUL << shift)) | (clamped << shift));
        }

        /// <summary>A copy with one effect set to a strength from 0 to 1, rounded to the nearest level.</summary>
        public SicknessState With(SicknessEffect effect, float strength)
        {
            var clamped = Math.Max(0f, Math.Min(1f, strength));
            return WithLevel(effect, (int)Math.Round(clamped * MaxLevel, MidpointRounding.AwayFromZero));
        }

        /// <summary>A copy with the nicotine stain set to a strength from 0 to 1, rounded to the nearest level.</summary>
        public SicknessState WithStain(float strength)
        {
            var clamped = Math.Max(0f, Math.Min(1f, strength));
            return WithStainLevel((int)Math.Round(clamped * MaxLevel, MidpointRounding.AwayFromZero));
        }

        public bool Equals(SicknessState other) => m_Levels == other.m_Levels;

        public override bool Equals(object obj) => obj is SicknessState other && Equals(other);

        public override int GetHashCode() => m_Levels.GetHashCode();

        public static bool operator ==(SicknessState left, SicknessState right) => left.Equals(right);

        public static bool operator !=(SicknessState left, SicknessState right) => !left.Equals(right);

        /// <summary>Per effect, the stronger of the two levels. Used to layer test sliders over the triggered sickness.</summary>
        public static SicknessState Max(SicknessState a, SicknessState b)
        {
            var result = a.WithStainLevel(Math.Max(a.StainLevel, b.StainLevel));
            for (var i = 0; i < EffectCount; i++)
            {
                var effect = (SicknessEffect)i;
                var level = b.GetLevel(effect);
                if (level > result.GetLevel(effect))
                {
                    result = result.WithLevel(effect, level);
                }
            }

            return result;
        }

        public override string ToString() => m_Levels.ToString("X12");
    }
}
