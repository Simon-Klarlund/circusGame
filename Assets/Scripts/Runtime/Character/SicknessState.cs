using System;
using UnityEngine;

namespace CircusGame.Character
{
    /// <summary>
    /// How strong each <see cref="SicknessEffect"/> is on a character, in 16 steps from 0 (none) to 15 (full).
    /// Packed into one <see cref="ulong"/> (4 bits per effect) so it is cheap to compare and send. Only the server
    /// changes it, through <see cref="CharacterAppearanceNetwork.SetSickness"/>; the rules that decide when a
    /// smoker gets sick (AD3 trigger and escalation) are not designed yet and will call that.
    /// </summary>
    [Serializable]
    public readonly struct SicknessState : IEquatable<SicknessState>
    {
        public const int EffectCount = 11;
        public const int MaxLevel = 15;

        const ulong k_UsedBits = (1UL << (EffectCount * 4)) - 1UL;

        readonly ulong m_Levels;

        SicknessState(ulong levels)
        {
            m_Levels = levels & k_UsedBits;
        }

        public static SicknessState Healthy => default;

        /// <summary>Raw bits, for sending over the network.</summary>
        public ulong Packed => m_Levels;

        public bool IsHealthy => m_Levels == 0;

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
            var clamped = (ulong)Mathf.Clamp(level, 0, MaxLevel);
            return new SicknessState((m_Levels & ~(0xFUL << shift)) | (clamped << shift));
        }

        /// <summary>A copy with one effect set to a strength from 0 to 1, rounded to the nearest level.</summary>
        public SicknessState With(SicknessEffect effect, float strength)
        {
            return WithLevel(effect, Mathf.RoundToInt(Mathf.Clamp01(strength) * MaxLevel));
        }

        public bool Equals(SicknessState other) => m_Levels == other.m_Levels;

        public override bool Equals(object obj) => obj is SicknessState other && Equals(other);

        public override int GetHashCode() => m_Levels.GetHashCode();

        public static bool operator ==(SicknessState left, SicknessState right) => left.Equals(right);

        public static bool operator !=(SicknessState left, SicknessState right) => !left.Equals(right);

        public override string ToString() => m_Levels.ToString("X11");
    }
}
