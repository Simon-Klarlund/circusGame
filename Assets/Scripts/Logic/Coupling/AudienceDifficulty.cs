using System;

namespace CircusGame.Coupling
{
    /// <summary>
    /// How much harder the audience is to win than in the first season (issue #10, NS-3). The only place the season
    /// reaches the ticket and hype rules: <see cref="RunState.TryRecordShow"/> uses <see cref="ApplyFill"/>, and
    /// <c>RunDirector</c> uses <see cref="ApplyStartHype"/> and <see cref="ApplyIdlePerSecond"/> on the show's tuning.
    /// Stored as differences from normal, so <c>default</c> is the first season's audience.
    /// </summary>
    public readonly struct AudienceDifficulty : IEquatable<AudienceDifficulty>
    {
        public AudienceDifficulty(double fillDrop, float startHypeDrop, float extraIdle)
        {
            FillDrop = Clamp01(fillDrop);
            StartHypeDrop = float.IsNaN(startHypeDrop) ? 0f : Math.Max(0f, startHypeDrop);
            ExtraIdle = float.IsNaN(extraIdle) ? 0f : Math.Max(0f, extraIdle);
        }

        /// <summary>The first season's audience: nothing changes.</summary>
        public static AudienceDifficulty Normal => default;

        /// <summary>Share of the fill that stays home (0.1 = 10 % fewer of the seats fill).</summary>
        public double FillDrop { get; }

        /// <summary>Hype points the audience starts with below normal.</summary>
        public float StartHypeDrop { get; }

        /// <summary>Extra share of hype lost per idle second (0.5 = they get bored 50 % faster).</summary>
        public float ExtraIdle { get; }

        public bool IsNormal => FillDrop <= 0.0 && StartHypeDrop <= 0f && ExtraIdle <= 0f;

        /// <summary>The fill after the harder audience, never below 0.</summary>
        public double ApplyFill(double fill) => Math.Max(0.0, fill * (1.0 - FillDrop));

        /// <summary>The start hype after the harder audience, never below 0.</summary>
        public float ApplyStartHype(float startHype) => Math.Max(0f, startHype - StartHypeDrop);

        /// <summary>The idle hype loss per second after the harder audience.</summary>
        public float ApplyIdlePerSecond(float idlePerSecond) => idlePerSecond * (1f + ExtraIdle);

        public bool Equals(AudienceDifficulty other) =>
            FillDrop.Equals(other.FillDrop) && StartHypeDrop.Equals(other.StartHypeDrop) && ExtraIdle.Equals(other.ExtraIdle);

        public override bool Equals(object obj) => obj is AudienceDifficulty other && Equals(other);

        public override int GetHashCode() =>
            FillDrop.GetHashCode() ^ (StartHypeDrop.GetHashCode() * 397) ^ (ExtraIdle.GetHashCode() * 17);

        static double Clamp01(double value) => double.IsNaN(value) ? 0.0 : value < 0.0 ? 0.0 : value > 1.0 ? 1.0 : value;
    }
}
