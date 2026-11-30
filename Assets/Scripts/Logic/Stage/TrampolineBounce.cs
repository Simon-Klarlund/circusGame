using System;

namespace CircusGame.Stage
{
    /// <summary>
    /// How high a built trampoline throws you (SB-8). Every bounce straight after another one goes a little higher,
    /// up to a cap, so you can pump yourself up like on a real trampoline. Landing anywhere else resets the chain.
    /// Speeds are in m/s upwards; with the player's gravity of 20 m/s² the first bounce is about 2 m and the
    /// highest about 4.9 m. All numbers are guesses for playtest.
    /// </summary>
    [Serializable]
    public sealed class TrampolineBounce
    {
        public float BaseSpeed = 9f;
        public float SpeedPerChain = 1.5f;
        public float MaxSpeed = 14f;

        /// <summary>Holding jump as you land adds this much (a "pumped" bounce).</summary>
        public float PumpBonus = 1.5f;

        /// <summary>Bounces before the chain stops growing.</summary>
        public int MaxChain => SpeedPerChain <= 0f ? 0 : (int)Math.Ceiling((MaxSpeed - BaseSpeed) / SpeedPerChain);

        /// <summary>Upward speed for a bounce. <paramref name="chain"/> is how many bounces came straight before it.</summary>
        public float SpeedFor(int chain, bool pumped)
        {
            var speed = BaseSpeed + SpeedPerChain * Math.Max(0, chain) + (pumped ? PumpBonus : 0f);
            return Math.Min(MaxSpeed, speed);
        }

        /// <summary>The chain after a landing: one more on a trampoline, back to zero anywhere else.</summary>
        public static int NextChain(int chain, bool landedOnTrampoline) => landedOnTrampoline ? Math.Max(0, chain) + 1 : 0;

        /// <summary>Height in metres reached by an upward speed under <paramref name="gravity"/> (positive, m/s²).</summary>
        public static float HeightFor(float speed, float gravity) => gravity <= 0f ? 0f : speed * speed / (2f * gravity);
    }
}
